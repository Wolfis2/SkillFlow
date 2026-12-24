using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Helpers;
using Hexa.NET.ImGui;
using System.Numerics;

namespace SkillFlow;

public sealed class EviscerateRotation : RotationBase {
    public EviscerateRotation(Plugin plugin) : base(plugin) { }
    public override string Name => "Eviscerate";
    public override string Author => "SkillFlow";
    public override string Description => "Greentusk Engage and Eviscerate rotation for the low-budget build.";

    public sealed class SkillSetting {
        public string Id = "";
        public Keys Key = Keys.None;
    }

    public sealed class RotationSettings {
        public Keys Trigger = Keys.RButton;
        public SkillSetting Engage = new() { Id = "EngagePlayer", Key = Keys.NumPad6 };
        public SkillSetting Eviscerate = new() { Id = "EvisceratePlayer", Key = Keys.XButton1 };
        public SkillSetting Warcry = new() { Key = Keys.Q };
        public SkillSetting InfernalCry = new() { Key = Keys.MButton };
        public SkillSetting Sandblast = new() { Key = Keys.F };
        public SkillSetting Dash = new() { Key = Keys.Y };
        public bool UseDash = true;
        public bool UseWhispers = true;
        public bool WhispersOnNormalMagic = false;
        public bool UseInfernalCry = false;
        public int InfernalCryRange = 40;
        public int InfernalCryEstimatedAttacks = 2;
        public int InfernalCryIntervalSeconds = 8;
        public int DashMinDistance = 35;
        public int DashCooldownSeconds = 5;
        public int TargetRadius = 20;
        public int ExtraCastLockoutMs = 300;
        public bool CompensateForLatency = true;
        public int RandomDelayMaxMs = 10;
        public bool ShowDiagnostics = false;
        public bool UsePatchCastTimeFallback = true;
        public int PatchFallbackCastTimeMs = 1000;
        public int PatchFallbackMaximumGlory = 0;
        public bool UseSandblastIconDetection = true;
    }

    public RotationSettings Settings = new();
    private readonly Dictionary<SkillSetting, Skill> _skills = new();
    private readonly SandblastIconDetector _iconDetector = new();
    private string _lastDecision = "Waiting for trigger";
    private string _iconStatus = "Not sampled";
    private string _iconMetrics = "";
    private long _iconSampleAt;
    private bool _latencyErrorLogged;
    private bool _patchCastTimeWarningLogged;
    private bool _patchGloryWarningLogged;
    private int _attacksSinceInfernalCry;

    private sealed class Skill : RotationSkillBase {
        private readonly SkillSetting _settings;
        public override Keys Key => _settings.Key;
        public Skill(string name, SkillSetting settings) : base(name, settings.Id) => _settings = settings;
    }

    public override void Initialize() {
        _skills[Settings.Engage] = new Skill("Engage", Settings.Engage);
        _skills[Settings.Eviscerate] = new Skill("Eviscerate", Settings.Eviscerate);
        _skills[Settings.Warcry] = new Skill("Whispers", Settings.Warcry);
        _skills[Settings.InfernalCry] = new Skill("Infernal Cry", Settings.InfernalCry);
        _skills[Settings.Sandblast] = new Skill("Sandblast", Settings.Sandblast);
        _skills[Settings.Dash] = new Skill("Rending Dash", Settings.Dash);
    }

    public override void DrawSettings() {
        ImGui.TextWrapped("Select the live skill IDs and match the in-game keys. Hold the trigger over an enemy.");
        DrawKey("Trigger", ref Settings.Trigger);
        DrawSkill("Engage", Settings.Engage);
        DrawSkill("Eviscerate", Settings.Eviscerate);
        DrawSkill("Whispers of the Damned", Settings.Warcry);
        DrawSkill("Infernal Cry", Settings.InfernalCry);
        DrawSkill("Sandblast", Settings.Sandblast);
        DrawSkill("Rending Dash", Settings.Dash);
        ImGui.Checkbox("Use Rending Dash to approach", ref Settings.UseDash);
        ImGui.Checkbox("Use Whispers of the Damned", ref Settings.UseWhispers);
        ImGui.Checkbox("Use Whispers on normal and magic enemies", ref Settings.WhispersOnNormalMagic);
        ImGui.Checkbox("Use Infernal Cry", ref Settings.UseInfernalCry);
        ImGui.SliderInt("Infernal Cry range (grid units)", ref Settings.InfernalCryRange, 10, 100);
        ImGui.SliderInt("Infernal Cry estimated empowered attacks", ref Settings.InfernalCryEstimatedAttacks, 1, 20);
        ImGui.SliderInt("Infernal Cry minimum interval (seconds)", ref Settings.InfernalCryIntervalSeconds, 1, 30);
        ImGui.TextWrapped("Infernal Cry prefers groups of 3 or more, or any nearby rare or unique. Attack count is estimated, not read from the game.");
        ImGui.Checkbox("Show Eviscerate diagnostics", ref Settings.ShowDiagnostics);
        ImGui.SliderInt("Dash minimum distance", ref Settings.DashMinDistance, 10, 100);
        ImGui.SliderInt("Dash minimum interval (seconds)", ref Settings.DashCooldownSeconds, 1, 30);
        ImGui.SliderInt("Enemy search radius at cursor", ref Settings.TargetRadius, 5, 50);
        ImGui.SliderInt("Extra cast protection (ms)", ref Settings.ExtraCastLockoutMs, 100, 1500);
        ImGui.Checkbox("Compensate for reported latency", ref Settings.CompensateForLatency);
        ImGui.Checkbox("Temporary: replace broken 100-second cast times", ref Settings.UsePatchCastTimeFallback);
        ImGui.SliderInt("Temporary fallback cast time (ms)", ref Settings.PatchFallbackCastTimeMs, 250, 3000);
        ImGui.SliderInt("Temporary Sandblast maximum Glory (0 = off)", ref Settings.PatchFallbackMaximumGlory, 0, 500);
        ImGui.TextWrapped("Only used when ExileCore reports a 100-second cast or no Glory maximum. Set Glory to your actual maximum; incorrect values may cast Sandblast early.");
        ImGui.Checkbox("Experimental: detect Sandblast Glory from its icon", ref Settings.UseSandblastIconDetection);
        ImGui.TextWrapped("Used only when Glory is unavailable. The visible icon may be misread or obscured; disable this if behavior is unexpected.");
        ImGui.SliderInt("Maximum random delay (ms)", ref Settings.RandomDelayMaxMs, 0, 30);
        ImGui.TextWrapped("Random delays do not prevent detection or bans.");
        var player = GameController?.Player;
        if (player != null && player.IsValid) {
            var buffs = player.Buffs;
            ImGui.Text($"Frenzy: {buffs.Any(b => b.Name == "frenzy_charge")}  Whispers: {buffs.Any(b => b.Name == "warcry_physical_dark_whispers")}  Sandblast: {buffs.Any(b => b.Name == "sand_vortex")}");
        }
    }

    private void DrawSkill(string label, SkillSetting setting) {
        float width = ImGui.GetContentRegionAvail().X;
        float keyWidth = 100 + ImGui.GetStyle().ItemSpacing.X + ImGui.CalcTextSize(label).X;
        DrawKey(label, ref setting.Key);
        var actor = GameController?.Player?.GetComponent<Actor>();
        var ids = actor?.ActorSkills.Where(s => s.IsOnSkillBar)
            .Select(s => s.Name).Where(s => !string.IsNullOrEmpty(s))
            .Distinct().OrderBy(s => s).ToArray() ?? Array.Empty<string>();
        bool sameLine = width >= keyWidth + 220;
        if (sameLine) ImGui.SameLine();
        ImGui.SetNextItemWidth(Math.Max(60, Math.Min(240, width - (sameLine ? keyWidth : 0) - 80)));
        if (ImGui.BeginCombo($"Skill ID##{label}", string.IsNullOrEmpty(setting.Id) ? "(select)" : setting.Id)) {
            if (ImGui.Selectable($"(none)##{label}", string.IsNullOrEmpty(setting.Id))) setting.Id = "";
            foreach (var id in ids) {
                if (ImGui.Selectable($"{id}##{label}", setting.Id == id)) setting.Id = id;
            }
            ImGui.EndCombo();
        }
        if (!string.IsNullOrEmpty(setting.Id) && !ids.Contains(setting.Id)) {
            ImGui.TextUnformatted("Not on skill bar");
        }
    }

    private static void DrawKey(string label, ref Keys key) {
        ImGui.Button($"{key}##{label}", new Vector2(100, 0));
        if (ImGui.IsItemHovered()) {
            ImGui.SetTooltip("Hover and press the desired key or mouse button.");
            for (int i = 1; i < 255; i++) {
                if ((GetAsyncKeyState(i) & 0x8000) != 0) {
                    key = (Keys)i;
                    break;
                }
            }
        }
        ImGui.SameLine();
        ImGui.TextUnformatted(label);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool ClientToScreen(IntPtr window, ref NativePoint point);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetClientRect(IntPtr window, out NativeRect rect);

    public override void Render() {
        if (!Settings.ShowDiagnostics) return;
        var game = GameController;
        var player = game?.Player;
        if (player == null || !player.IsValid || !player.TryGetComponent<Actor>(out var actor)) return;

        var display = ImGui.GetIO().DisplaySize;
        ImGui.SetNextWindowSizeConstraints(new Vector2(200, 100),
            new Vector2(Math.Max(200, display.X - 32), Math.Max(100, display.Y - 32)));
        if (ImGui.Begin("Eviscerate diagnostics", ref Settings.ShowDiagnostics, ImGuiWindowFlags.AlwaysAutoResize)) {
            var trigger = (GetAsyncKeyState((int)Settings.Trigger) & 0x8000) != 0;
            ImGui.TextUnformatted($"Trigger: {trigger}   Game focused: {game.Window?.IsForeground() == true}");
            ImGui.TextUnformatted($"Reported latency: {game.IngameState?.ServerData?.Latency.ToString() ?? "unavailable"} ms; compensation: {Settings.CompensateForLatency}");
            ImGui.TextUnformatted($"Estimated attacks since Infernal Cry: {_attacksSinceInfernalCry}");
            ImGui.TextWrapped($"Last decision: {_lastDecision}");
            ImGui.TextUnformatted($"Engine lockout remaining: {Plugin.Engine.RemainingLockoutMs:F0} ms; last input: {Plugin.Engine.LastInput}");
            if (Settings.UseSandblastIconDetection) {
                ImGui.TextUnformatted($"Sandblast icon: {_iconStatus}; waiting for consumption: {_iconDetector.WaitingForConsumption}");
                if (_iconSampleAt != 0)
                    ImGui.TextUnformatted($"Last icon sample: {Environment.TickCount64 - _iconSampleAt} ms ago; {_iconMetrics}");
            }
            var target = FindTarget();
            ImGui.TextUnformatted($"Target near cursor: {target?.Rarity.ToString() ?? "none"}");
            var buffs = player.Buffs
                .Where(b => b.Name.Contains("charge", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("whisper", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("warcry", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("infernal", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("sand_vortex", StringComparison.OrdinalIgnoreCase))
                .Select(b => $"{b.Name} ({b.BuffCharges})").ToArray();
            ImGui.TextWrapped("Relevant buffs: " + (buffs.Length == 0 ? "(none)" : string.Join(", ", buffs)));
            var skills = actor.ActorSkills.ToList();
            ImGui.TextUnformatted($"Player action: {actor.Action}; current skill: {actor.CurrentAction?.Skill?.Name ?? "none"}");
            ImGui.TextUnformatted("Skills in use: " + string.Join(", ", skills.Where(s => s.IsUsing).Select(s => s.Name)));
            foreach (var setting in new[] { Settings.Engage, Settings.Eviscerate, Settings.Warcry, Settings.InfernalCry, Settings.Sandblast }) {
                var matching = skills.Where(s => s.Name == setting.Id).ToList();
                if (matching.Count == 0) {
                    ImGui.TextUnformatted($"{setting.Id}: not found");
                    continue;
                }
                foreach (var skill in matching) {
                    ImGui.TextUnformatted($"{setting.Id}: bar={skill.IsOnSkillBar}, usable={skill.CanBeUsed}, weapon={skill.CanBeUsedWithWeapon}, using={skill.IsUsing}, mana={skill.Cost}, life={skill.LifeCost}, ES={skill.EsCost}, cast={skill.CastTime.TotalMilliseconds:F0} ms");
                    if (setting == Settings.Sandblast) {
                        ImGui.TextUnformatted($"Sandblast: allowed={skill.AllowedToCast}, remaining uses={skill.RemainingUses}, cooldown={skill.IsOnCooldown}");
                        ImGui.TextUnformatted($"Sandblast skill: address=0x{skill.Address:X}, id={skill.Id}/{skill.Id2}");
                        if (player.TryGetHashComponent<GloryComponent>(out var gloryComponent)) {
                            var entries = gloryComponent.GloryBySkillAddress;
                            ImGui.TextUnformatted($"Glory component: {entries.Count} entries");
                            foreach (var entry in entries) {
                                var info = entry.Value;
                                ImGui.TextUnformatted($"Glory entry: key=0x{entry.Key:X}, skill=0x{info.SkillAddress:X}, id={info.SkillId}/{info.SkillId2}, value={info.Glory}, raw={info.GloryRaw}");
                            }
                        } else {
                            ImGui.TextUnformatted("Glory component: not found on player");
                        }
                        var gloryStats = skill.Stats.Where(s => s.Key == GameStat.VirtualMaximumAmountOfGlory ||
                                s.Key == GameStat.VirtualAmountOfGloryRequired || s.Key == GameStat.ActiveSkillRequiresXGlory)
                            .Select(s => $"{s.Key}={s.Value}");
                        ImGui.TextUnformatted("Glory stats: " + string.Join(", ", gloryStats));
                    }
                }
            }
        }
        ImGui.End();
    }

    private Entity? FindTarget() {
        var game = GameController;
        var serverData = game?.IngameState?.ServerData;
        if (game == null || serverData == null) return null;
        var cursor = serverData.WorldMousePosition.WorldToGrid();
        return game.Entities.Where(e => e != null && e.IsValid && e.Type == EntityType.Monster &&
                !e.IsDead && !e.IsHidden && e.IsHostile && Vector2.Distance(e.GridPos, cursor) <= Settings.TargetRadius)
            .OrderByDescending(e => e.TryGetComponent<Targetable>(out var t) && t.isTargeted)
            .ThenBy(e => Vector2.Distance(e.GridPos, cursor)).FirstOrDefault();
    }

    private void SetIconStatus(string status, bool error = false) {
        if (error && status != _iconStatus) DBug.Log($"Sandblast icon detection: {status}", false);
        _iconStatus = status;
    }

    private bool? SampleSandblastIcon(GameController game) {
        var matches = game.IngameState?.IngameUi?.SkillBar?.Skills
            .Where(s => s != null && s.IsVisible && s.Skill?.Name == Settings.Sandblast.Id)
            .Take(2).ToList();
        if (matches == null || matches.Count != 1) {
            SetIconStatus("Expected one visible Sandblast icon", true);
            return null;
        }

        var icon = matches[0];
        if (icon.TextureName?.Contains("duelistsandvortex", StringComparison.OrdinalIgnoreCase) != true) {
            SetIconStatus("Unrecognized Sandblast icon texture", true);
            return null;
        }
        var rect = icon.GetClientRect();
        if (!float.IsFinite(rect.X) || !float.IsFinite(rect.Y) ||
            !float.IsFinite(rect.Width) || !float.IsFinite(rect.Height) ||
            rect.Width < 24 || rect.Height < 24 || rect.Width > 512 || rect.Height > 512) {
            SetIconStatus("Invalid Sandblast icon size", true);
            return null;
        }

        int x = (int)Math.Round(rect.X), y = (int)Math.Round(rect.Y);
        int width = (int)Math.Round(rect.Width), height = (int)Math.Round(rect.Height);
        IntPtr window = game.Window.Process.MainWindowHandle;
        if (window == IntPtr.Zero || !GetClientRect(window, out var client) ||
            x < 0 || y < 0 || x + width > client.Right || y + height > client.Bottom) {
            SetIconStatus("Sandblast icon is outside the game window", true);
            return null;
        }
        var position = new NativePoint { X = x, Y = y };
        if (!ClientToScreen(window, ref position)) {
            SetIconStatus("Could not locate game window on screen", true);
            return null;
        }

        try {
            using var bitmap = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var graphics = System.Drawing.Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(position.X, position.Y, 0, 0, new System.Drawing.Size(width, height));
            var measurement = SandblastIconDetector.Measure(width, height, bitmap.GetPixel);
            _iconSampleAt = Environment.TickCount64;
            _iconMetrics = $"rect={x},{y},{width},{height}; top={measurement.Top:F2}, bottom={measurement.Bottom:F2}, left={measurement.Left:F2}, dark={measurement.Dark:F2}, glow={measurement.Glow:F2}";
            SetIconStatus(measurement.IsFull ? "Full-looking icon" : "Not full or icon obscured");
            return measurement.IsFull;
        } catch (System.Runtime.InteropServices.ExternalException ex) {
            SetIconStatus($"Screen read failed: {ex.Message}", true);
            return null;
        }
    }

    public override RotationAction GetNextAction() {
        if ((GetAsyncKeyState((int)Settings.Trigger) & 0x8000) == 0) {
            _iconDetector.ResetSamples();
            return null;
        }
        var game = GameController;
        var ui = game?.IngameState?.IngameUi;
        var player = game?.Player;
        if (game?.Window?.IsForeground() != true || ui == null ||
            ui.ChatTitlePanel.IsVisible || ui.OpenLeftPanel.IsVisible || ui.OpenRightPanel.IsVisible ||
            ui.LargePanels.Any(p => p.IsVisible) || ui.FullscreenPanels.Any(p => p.IsVisible) ||
            player == null || !player.IsValid ||
            !player.TryGetComponent<Actor>(out var actor) || !player.TryGetComponent<Life>(out var life)) {
            _iconDetector.ResetSamples();
            _lastDecision = "Game not focused, a panel is open, or player data unavailable";
            return null;
        }

        int? latency = Settings.CompensateForLatency ? game.IngameState?.ServerData?.Latency : 0;
        if (!latency.HasValue || latency < 0 || latency > 5000) {
            _iconDetector.ResetSamples();
            _lastDecision = "Reported latency unavailable or invalid; rotation paused";
            if (!_latencyErrorLogged) DBug.Log(_lastDecision, false);
            _latencyErrorLogged = true;
            return null;
        }
        _latencyErrorLogged = false;

        var actorSkills = actor.ActorSkills.ToList();
        var gloryBySkill = player.TryGetHashComponent<GloryComponent>(out var gloryComponent)
            ? gloryComponent.GloryBySkillAddress : null;
        bool sandblastGloryFull = false;
        bool sandblastGloryKnown = false;
        foreach (var pair in _skills) {
            pair.Value.Reset();
            if (string.IsNullOrWhiteSpace(pair.Key.Id) || pair.Key.Key == Keys.None || pair.Key.Key == Settings.Trigger)
                continue;
            var live = actorSkills.FirstOrDefault(s => s.Name == pair.Key.Id && s.IsOnSkillBar &&
                s.CanBeUsed && s.CanBeUsedWithWeapon && s.Cost <= life.CurMana &&
                (s.LifeCost <= 0 || s.LifeCost < life.CurHP) && s.EsCost <= life.CurES);
            if (live != null) {
                pair.Value.SnapShot(live, life);
                if (pair.Key == Settings.Sandblast && gloryBySkill != null) {
                    live.Stats.TryGetValue(GameStat.VirtualMaximumAmountOfGlory, out var reportedMaximum);
                    int maximumGlory = EviscerateDecision.MaximumGlory(reportedMaximum, Settings.PatchFallbackMaximumGlory);
                    if (reportedMaximum <= 0 && !_patchGloryWarningLogged) {
                        DBug.Log(maximumGlory > 0
                            ? $"Sandblast maximum Glory unavailable; using configured temporary maximum {maximumGlory}."
                            : "Sandblast maximum Glory unavailable; using icon detection if enabled.", false);
                        _patchGloryWarningLogged = true;
                    }
                    var glory = EviscerateDecision.FindGlory(live.Address,
                        gloryBySkill.Values.Select(info => (info.SkillAddress, info.Glory)));
                    if (glory.HasValue && maximumGlory > 0) {
                        sandblastGloryKnown = true;
                        sandblastGloryFull = EviscerateDecision.GloryIsFull(glory.Value, maximumGlory);
                    }
                }
            }
        }

        var target = FindTarget();
        var buffs = player.Buffs;
        bool hasFrenzy = buffs.Any(b => b.Name == "frenzy_charge");
        bool hasWarcry = buffs.Any(b => b.Name == "warcry_physical_dark_whispers");
        bool whispersTarget = target != null && EviscerateDecision.WhispersTargetAllowed(
            target.Rarity is MonsterRarity.Rare or MonsterRarity.Unique,
            target.Rarity is MonsterRarity.White or MonsterRarity.Magic,
            Settings.WhispersOnNormalMagic);
        var dash = _skills[Settings.Dash];
        var warcry = _skills[Settings.Warcry];
        var infernalCry = _skills[Settings.InfernalCry];
        var sandblast = _skills[Settings.Sandblast];
        var engage = _skills[Settings.Engage];
        var eviscerate = _skills[Settings.Eviscerate];

        var nearby = Settings.UseInfernalCry && target != null && infernalCry.CanUse()
            ? game.Entities.Where(e => e != null && e.IsValid && e.Type == EntityType.Monster &&
                !e.IsDead && !e.IsHidden && e.IsHostile &&
                Vector2.Distance(e.GridPos, player.GridPos) <= Math.Clamp(Settings.InfernalCryRange, 10, 100)).ToList()
            : new List<Entity>();
        bool infernalReady = EviscerateDecision.InfernalCryReady(
            Settings.UseInfernalCry, target != null, infernalCry.CanUse(), nearby.Count,
            nearby.Any(e => e.Rarity == MonsterRarity.Rare || e.Rarity == MonsterRarity.Unique),
            infernalCry.LastSendMS, _attacksSinceInfernalCry,
            Settings.InfernalCryEstimatedAttacks, Settings.InfernalCryIntervalSeconds);

        bool iconGloryFull = false;
        if (!infernalReady && !sandblastGloryKnown && Settings.UseSandblastIconDetection &&
            !string.IsNullOrWhiteSpace(Settings.Sandblast.Id) && Settings.Sandblast.Key != Keys.None &&
            Settings.Sandblast.Key != Settings.Trigger) {
            bool sampled = _iconDetector.Poll(Environment.TickCount64, () => SampleSandblastIcon(game));
            if (_iconDetector.Confirmed && !sampled && sandblast.CanUse()) {
                _lastDecision = "Waiting for fresh Sandblast icon sample";
                return null;
            }
            iconGloryFull = sampled && _iconDetector.Confirmed;
        } else {
            _iconDetector.ResetSamples();
        }

        var state = new EviscerateState(
            true, true, target != null,
            actor.Action == ActionFlags.UsingAbility, hasFrenzy, hasWarcry,
            Settings.UseDash && target != null && Vector2.Distance(target.GridPos, player.GridPos) >= Settings.DashMinDistance &&
                dash.CanUse() && dash.LastSendMS >= Math.Max(1, Settings.DashCooldownSeconds) * 1000L,
            Settings.UseWhispers && whispersTarget && warcry.CanUse() && warcry.LastSendMS > 1500,
            (sandblastGloryFull || iconGloryFull) && sandblast.CanUse() && sandblast.LastSendMS > 500,
            engage.CanUse() && engage.LastSendMS > 150,
            eviscerate.CanUse() && eviscerate.LastSendMS > 500,
            infernalReady);

        var action = EviscerateDecision.Choose(state);
        if (action == EviscerateAction.Sandblast && iconGloryFull) _iconDetector.MarkCast(Environment.TickCount64);
        _lastDecision = $"{action}; frenzy={hasFrenzy}, inUse={state.SkillInUse}, engage={state.CanEngage}, eviscerate={state.CanEviscerate}, whispers={state.CanWarcry}, infernal={infernalReady}, nearby={nearby.Count}, sandblast={state.CanSandblast}, gloryFull={sandblastGloryFull}";
        var skill = action switch {
            EviscerateAction.Dash => dash,
            EviscerateAction.Warcry => warcry,
            EviscerateAction.InfernalCry => infernalCry,
            EviscerateAction.Sandblast => sandblast,
            EviscerateAction.Engage => engage,
            EviscerateAction.Eviscerate => eviscerate,
            _ => null
        };
        if (PluginSettings.DXT.DBug.ShowMonitor) {
            DBug.Monitor("Eviscerate", "Target", target?.Rarity.ToString() ?? "none");
            DBug.Monitor("Eviscerate", "Frenzy", hasFrenzy);
            DBug.Monitor("Eviscerate", "Next", action.ToString());
        }
        if (action == EviscerateAction.InfernalCry) _attacksSinceInfernalCry = 0;
        else if (action is EviscerateAction.Dash or EviscerateAction.Sandblast or
            EviscerateAction.Engage or EviscerateAction.Eviscerate)
            _attacksSinceInfernalCry = Math.Min(_attacksSinceInfernalCry + 1, 20);
        if (skill == null) return null;
        int castTime = EviscerateDecision.EffectiveCastTimeMs(skill.CastTimeMS,
            Settings.UsePatchCastTimeFallback, Settings.PatchFallbackCastTimeMs);
        if (castTime != skill.CastTimeMS && !_patchCastTimeWarningLogged) {
            DBug.Log("ExileCore reported a 100-second cast time; using the temporary Eviscerate fallback. Verify timing and update ExileCore when available.", false);
            _patchCastTimeWarningLogged = true;
        }
        return new RotationAction(skill, action.ToString(),
            EviscerateDecision.LockoutMs(action, castTime, Settings.ExtraCastLockoutMs,
                latency.Value, Random.Shared.Next(Math.Clamp(Settings.RandomDelayMaxMs, 0, 30) + 1)));
    }
}
