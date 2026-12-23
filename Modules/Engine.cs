using DieselExileTools.Common;
using DieselExileTools.Common.Structs;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.FilesInMemory;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Helpers;
using ExileCore2.Shared.Interfaces;
using Hexa.NET.ImGui;
using Microsoft.CodeAnalysis;
using System.Diagnostics;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Security.Policy;
using System.Xml.Linq;
using SDColor = System.Drawing.Color;
using SVector2 = System.Numerics.Vector2;

namespace SkillFlow;

public enum ActionBehavior {
    KeyPress,     // Normal KeyDown + KeyUp instant combo
    AimedKeyPress, // Atuo Aimed Normal KeyDown + KeyUp instant combo
    KeyHold,      // KeyDown only (holds it across frames)
    KeyRelease    // KeyUp only (stops channeling)
}

public class RotationAction {
    public RotationSkillBase Skill { get; set; }
    public string Name { get; set; } = "";
    public string Reason { get; set; } = "";
    public Keys Key { get; set; }
    public SVector2? AimPos { get; set; }

    public ActionBehavior Behavior { get; set; } = ActionBehavior.KeyPress;
    public string BehaviorToString => Behavior switch {
        ActionBehavior.KeyPress => "Press Key",
        ActionBehavior.AimedKeyPress => "Aim & Press Key",
        ActionBehavior.KeyHold => "Hold Key",
        ActionBehavior.KeyRelease => "Release Key",
        _ => Behavior.ToString()
    };
   
    /// <summary>
    /// The duration (in milliseconds) to stall the engine loop after firing.
    /// </summary>
    public int LockoutDuration { get; set; } = 0;

    /// <summary>
    /// Triggers a quick key press and release event (for instant cast skills).
    /// </summary>
    /// <param name="skill">The skill used for the action.</param>
    /// <param name="reason">The reason for the action.</param>
    /// <param name="lockout">The duration (in milliseconds) to stall the engine loop after firing.</param>
    public RotationAction(RotationSkillBase skill, String reason, int lockout = 100) {
        Skill = skill;
        Name = skill.Name;
        Reason = reason;
        Key = skill.Key;
        Behavior = ActionBehavior.KeyPress;
        LockoutDuration = lockout;
    }

    /// <summary>
    /// Triggers a quick key press and release event (for instant cast skills).
    /// </summary>
    /// <param name="skill">The skill used for the action.</param>
    /// <param name="reason">The reason for the action.</param>
    /// <param name="autoAimPos"">The screen position to aim at before pressing the key.</param>
    /// <param name="lockout">The duration (in milliseconds) to stall the engine loop after firing.</param>
    public RotationAction(RotationSkillBase skill, String reason, SVector2 autoAimPos, int lockout = 100) {
        Skill = skill;
        Name = skill.Name;
        Reason = reason;
        Key = skill.Key;
        AimPos = autoAimPos;
        Behavior = ActionBehavior.AimedKeyPress;
        LockoutDuration = lockout;
    }

    /// <summary>
    /// Set a new rotation action
    /// </summary>
    /// <param name="skill">The skill used for the action.</param>
    /// <param name="reason">The reason for the action.</param>
    /// <param name="Behavior">The action behavior to apply when the key is used. </param>
    /// <param name="lockout">The duration (in milliseconds) to stall the engine loop after firing.</param>
    public RotationAction(RotationSkillBase skill, String reason, ActionBehavior behavior, int lockout = 0) {
        Skill = skill;
        Name = skill.Name;
        Reason = reason;
        Key = skill.Key;
        Behavior = behavior;
        LockoutDuration = lockout;
    }

}

public sealed class Engine : PluginModule {
    public Engine(Plugin plugin) : base(plugin) { }

    private float _inputLockoutTimer = 0f;
    private readonly Stopwatch _frameStopwatch = new Stopwatch();
    private RotationAction _latestActionData = null;
    private Keys _currentlyHeldKey = Keys.None;
    private RotationSkillBase _currentlyHeldSkill;
    private SVector2 _savedCursorPos;

    public Keys HeldKey => _currentlyHeldKey;
    public RotationSkillBase HeldSkill => _currentlyHeldSkill;
    public float RemainingLockoutMs => _inputLockoutTimer;
    public string LastInput { get; private set; } = "none";

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeInput {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput {
        public int X, Y;
        public uint MouseData, Flags, Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput {
        public ushort VirtualKey, Scan;
        public uint Flags, Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, NativeInput[] inputs, int size);

    private void SendKey(Keys key, bool down) {
        var (flags, data) = key switch {
            Keys.LButton => (down ? 0x0002u : 0x0004u, 0u),
            Keys.RButton => (down ? 0x0008u : 0x0010u, 0u),
            Keys.MButton => (down ? 0x0020u : 0x0040u, 0u),
            Keys.XButton1 => (down ? 0x0080u : 0x0100u, 1u),
            Keys.XButton2 => (down ? 0x0080u : 0x0100u, 2u),
            _ => (0u, 0u)
        };
        if (flags == 0) {
            if (down) Input.KeyDown(key);
            else Input.KeyUp(key);
            return;
        }

        var input = new NativeInput { Type = 0, Data = new InputUnion {
            Mouse = new MouseInput { Flags = flags, MouseData = data }
        } };
        if (SendInput(1, new[] { input }, Marshal.SizeOf<NativeInput>()) != 1)
            DBug.Log($"Failed to send mouse {(down ? "down" : "up")} for {key} (Win32 error {Marshal.GetLastWin32Error()}).", true);
    }

    public void Initialise() {
        _frameStopwatch.Start();
        return;
    }

    public void Tick() {
        if (!Settings.RunInHideout && GameController.Area.CurrentArea.IsHideout) return;
        if (GameController == null) return;

        // get active rotation
        if (!Plugin.LoadedRotations.TryGetValue(Settings.SelectedRotationName, out var activeRotation)) return;

        var player = GameController.Player;
        if (player == null || !player.IsValid) return;

        if (player.TryGetComponent<Player>(out var playerComp)) {
            Plugin.SetButtonLevel(playerComp.Level);
        }

        if (!player.TryGetComponent<Actor>(out var actor)) return;

        int elapsedMs = (int)_frameStopwatch.ElapsedMilliseconds;
        _frameStopwatch.Restart();

        // key release
        if (_latestActionData != null && _latestActionData.Behavior == ActionBehavior.KeyRelease) {
            ExecuteInputBehavior(_latestActionData);
        }
        // dodge roll dont send skills
        if (_inputLockoutTimer > 0) {
            _inputLockoutTimer -= elapsedMs;

            if (actor.Animation == AnimationE.DodgeRoll || actor.Animation == AnimationE.DodgeRollBack) {
                _inputLockoutTimer = 50;
            }
        }
        else {
            _latestActionData = activeRotation.GetNextAction();
            if (_latestActionData != null && _latestActionData.Behavior != ActionBehavior.KeyRelease && _latestActionData.Key != Keys.None) {
                ExecuteInputBehavior(_latestActionData);

                int lockout = _latestActionData.LockoutDuration;
                if (_latestActionData.Behavior == ActionBehavior.AimedKeyPress || _latestActionData.Behavior == ActionBehavior.KeyPress)
                    lockout = Math.Max(lockout, 50); // test this 
                if (_latestActionData.Behavior == ActionBehavior.AimedKeyPress && _latestActionData.AimPos.HasValue) {
                    lockout += Settings.RotationAimLockout;
                }
                _inputLockoutTimer = lockout;
            }
        }
    }

    private void ExecuteInputBehavior(RotationAction action) {
        LastInput = $"{action.Name} ({action.Key}), lockout={action.LockoutDuration} ms";
        if (action.Behavior == ActionBehavior.KeyRelease) {
            LogAction(action);
            SafeReleaseCurrentKey();
            return;
        }

        if (_currentlyHeldKey != Keys.None && _currentlyHeldKey != action.Key) {
            SafeReleaseCurrentKey();
        }

        if (action.Behavior == ActionBehavior.KeyHold) {
            if (_currentlyHeldKey == Keys.None) {
                LogAction(action);
                if (action.Skill != null) action.Skill.Send();

                SendKey(action.Key, true);
                _currentlyHeldKey = action.Key;
                _currentlyHeldSkill = action.Skill;
            }
            return;
        }

        if (action.Behavior == ActionBehavior.AimedKeyPress) {
            LogAction(action);
            var restoreAim = false;

            using var x = Input.InputManager.BlockUserMouseInput();

            if (action.AimPos.HasValue) {
                var pos = DXT.Mouse.GetCursorPosition();
                _savedCursorPos = new SVector2(pos.X, pos.Y);
                Input.SetCursorPos(action.AimPos.Value);
                restoreAim = true;
                Thread.Sleep(Settings.RotationAimLockout);
            }

            if (action.Skill != null) action.Skill.Send();

            SendKey(action.Key, true);
            SendKey(action.Key, false);

            if (restoreAim) {

                Input.SetCursorPos(_savedCursorPos);
            }

            return;
        }

        if (action.Behavior == ActionBehavior.KeyPress) {
            LogAction(action);
            if (action.Skill != null) action.Skill.Send();

            SendKey(action.Key, true);
            SendKey(action.Key, false);
            return;
        }

    }

    private void SafeReleaseCurrentKey() {
        Log($"Release key: {_currentlyHeldKey}");
        if (_currentlyHeldKey != Keys.None) {
            SendKey(_currentlyHeldKey, false);
            _currentlyHeldKey = Keys.None;
            _currentlyHeldSkill = null;
        }
    }

    public bool IsSkillHeld(RotationSkillBase skill) {
        return _currentlyHeldSkill == skill;
    }
    public bool IsKeyHeld(Keys key) {
        return _currentlyHeldKey == key ;
    }
    private void Log(string msg) {
        if (!string.IsNullOrEmpty(msg)) DBug.Log(msg, !Settings.LogInBackground);
    }
    private void LogAction(RotationAction action) {
        if (action == null) return;

        var logMsg = "";
        if (action.Behavior == ActionBehavior.KeyPress) logMsg = $"[{action.Name}]: {action.Reason}";
        if (action.Behavior == ActionBehavior.KeyHold) logMsg = $"[{action.Name}]: {action.Reason}";
        if (action.Behavior == ActionBehavior.KeyRelease) logMsg = $"[{action.Name}]: {action.Reason}";
        if (action.Behavior == ActionBehavior.AimedKeyPress) logMsg = $"[{action.Name}]: {action.Reason}";
        Log(logMsg);

        _combatLog.Enqueue((Environment.TickCount, action));
        while (_combatLog.Count > Settings.CombatLog_MaxEntries) {
            _combatLog.Dequeue();
        }
    }

    public void Render() {
        DBug.Monitor("Engine", "Lock Active:",  _inputLockoutTimer > 0);
        DBug.Monitor("Engine", "Lock Duration:", $"{_inputLockoutTimer}ms");

        RenderCombatLog();
    }

    //~~~~| Combat LOG HUD |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private readonly Queue<( int timeOfEntry, RotationAction action)> _combatLog = new();

    public void RenderCombatLog() {
        if (!Settings.CombatLog_Show) return;

        var aliveEntries = _combatLog
            .Where(e => (Environment.TickCount - e.timeOfEntry) < (Settings.CombatLog_EntryTTL * 1000f))
            .ToList();
        if (aliveEntries.Count == 0) return;

        ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.AlwaysAutoResize;
        if (Settings.CombatLog_Lock) flags |= ImGuiWindowFlags.NoInputs;

        DXTPadding windowPadding = new(8);
        SVector2 itemSpacing = new(0,3);
        int textSpacing = 10;


        ImGui.PushStyleColor(ImGuiCol.WindowBg, Settings.CombatLog_BGColor.ToImGui());
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new SVector2(0, 0));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 8);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, itemSpacing);
        if (ImGui.Begin("CombatLogWindow", ref Settings.CombatLog_Show, flags)) {
            ImGui.Dummy(new SVector2(0, windowPadding.Top - itemSpacing.Y));

            foreach (var entry in aliveEntries) {
                int entryAge = Environment.TickCount - entry.timeOfEntry;
                float entryTTL = Settings.CombatLog_EntryTTL * 1000f;

                float currentAlpha;
                if (entryAge > (entryTTL - 1000f)) {
                    float timeRemaining = Math.Max(0, entryTTL - entryAge);
                    currentAlpha = 1 * (timeRemaining / 2000f);
                }
                else {
                    currentAlpha = 1;
                }

                var nameColor = Settings.CombatLog_NameColor.ToImguiVec4();
                nameColor.W *= currentAlpha;
                var behaviourColor = Settings.CombatLog_BehaviourColor.ToImguiVec4();
                behaviourColor.W *= currentAlpha;
                var reasonColor = Settings.CombatLog_ReasonColor.ToImguiVec4();
                reasonColor.W *= currentAlpha;

                float totalWidth = ImGui.CalcTextSize(entry.action.Name).X
                                    + textSpacing
                                    + ImGui.CalcTextSize(entry.action.BehaviorToString).X
                                    + textSpacing
                                    + ImGui.CalcTextSize(entry.action.Reason).X;

                float windowWidth = ImGui.GetWindowWidth();
                float leftDummyWidth = Math.Max(windowPadding.Left, (windowWidth - totalWidth) * 0.5f);

                ImGui.Dummy(new SVector2(leftDummyWidth, 0));
                ImGui.SameLine();
                ImGui.TextColored(nameColor, entry.action.Name);
                ImGui.SameLine(0, textSpacing);
                ImGui.TextColored(behaviourColor, entry.action.BehaviorToString);
                ImGui.SameLine(0, textSpacing);
                ImGui.TextColored(reasonColor, entry.action.Reason);
                ImGui.SameLine();
                ImGui.Dummy(new SVector2(windowPadding.Right, 0));
            }

            ImGui.Dummy(new SVector2(0, windowPadding.Bottom - itemSpacing.Y));
        }
        ImGui.End();

        ImGui.PopStyleVar(4);
        ImGui.PopStyleColor();
    }

}






