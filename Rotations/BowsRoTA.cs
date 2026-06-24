using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Helpers;
using ImGuiNET;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using static DieselExileTools.ExileCore2.DXT.Tooltip;
using static System.Runtime.InteropServices.JavaScript.JSType;
using SColor = System.Drawing.Color;
using SVector2 = System.Numerics.Vector2;
using SVector4 = System.Numerics.Vector4;

namespace SkillFlow;

public class BowsRoTA_Rotation : BaseRotation {
    public BowsRoTA_Rotation(Plugin plugin) : base(plugin) { }
    public override string Name => "Bows RoTA";
    public override string Author => "Diesel";
    public override string Description => "Follow Fubguns Iceshot build and this will carry you from level 1 to end game.";

    public override void Initialize() { }


    //~~~~~| SETTINGS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    public DefaultSettings Settings = new DefaultSettings();

    public class RaritySettings {
        public bool Normal;
        public bool Magic;
        public bool Rare;
        public bool Unique;
    }
    public class ProfileSettings {
        public bool SettingsOpen = true;

        public RaritySettings BarrageSnipe = new();
        public RaritySettings BarrageIceTipped = new();
        public RaritySettings BarrageIceShot = new();
        public RaritySettings FrostBomb = new();

        public RaritySettings IceTipped = new();
        public RaritySettings TornadoShot = new();
        public RaritySettings FreezingMark = new();
        public RaritySettings FreezingMarkBuff = new();

        public RaritySettings FreezingSalvo = new();
        public RaritySettings LightningRod = new();

        public bool LigntningArrow_RangeCheck = true;
        public bool IceShot_RangeCheck = true;

        public int RodRequiredCount = 0;
        public int BarragedRodRequiredCount = 0;
    }
    public class DefaultSettings {
        public bool RotationSettingsOpen = true;
        public bool HotkeySettingsOpen = true;

        public int TargetCursorRadius = 20;
        public bool TargetCursorRadiusTest = false;
        public int RodCursorRadius = 20;
        public int TornadoCursorRadius = 20;
        public bool RodCursorRadiusTest = false;
        public bool BindMouseButtons = false;
        public bool SnipeTest = false;

        public Keys Profile1_Key = Keys.F13;
        public Keys Profile2_Key = Keys.F14;
        public Keys Profile3_Key = Keys.F15;

        public Keys Barrage_Key = Keys.Oemcomma;
        public Keys Snipe_Key = Keys.B;
        public Keys Iceshot_Key = Keys.V;

        public Keys FrostBomb_Key = Keys.N;
        public Keys LightningRod_Key = Keys.E;
        public Keys LightningArrow_Key = Keys.V;
        public Keys IceTipArrow_Key = Keys.M;
        public Keys FreezingSalvo_Key = Keys.T;
        public Keys FreezingMark_Key = Keys.F;
        public Keys TornadoShot_Key = Keys.R;

        public ProfileSettings[] Profiles = [
            // Profile 1 Defaults
            new() {
                BarrageSnipe     = new() { Unique = true },
                BarrageIceTipped = new() { },
                BarrageIceShot   = new() { },
                FrostBomb        = new() { Rare = true, Unique = true },
                IceTipped        = new() { Normal = true, Magic = true, Rare = true, Unique = true },
                FreezingMark     = new() { Rare = true, Unique = true },
                FreezingMarkBuff = new() { Normal = true, Magic = true, Rare = true, Unique = true },
                TornadoShot      = new() { Rare = true, Unique = true },
                FreezingSalvo    = new() { Rare = true, Unique = true },
                LightningRod     = new() { Rare = true, Unique = true },

                RodRequiredCount = 2,
                BarragedRodRequiredCount = 3,
            },
            // Profile 2 Defaults
            new() {
                BarrageSnipe     = new() { },
                BarrageIceTipped = new() { Unique = true },
                BarrageIceShot   = new() { },
                FrostBomb        = new() { Rare = true, Unique = true},
                IceTipped        = new() { Magic = true, Rare = true, Unique = true},
                FreezingMark     = new() { Rare = true, Unique = true },
                FreezingMarkBuff = new() { Normal = true, Magic = true, Rare = true, Unique = true },
                TornadoShot      = new() { Rare = true, Unique = true},
                FreezingSalvo    = new() { },
                LightningRod     = new() { },

                RodRequiredCount = 1,
                BarragedRodRequiredCount = 2,
            },
            new() { // 3
                BarrageSnipe     = new() { },
                BarrageIceTipped = new() { },
                BarrageIceShot   = new() { },
                FrostBomb        = new() { Unique = true },
                IceTipped        = new() { Rare = true, Unique = true },
                FreezingMark     = new() { Rare = true, Unique = true },
                FreezingMarkBuff = new() { },
                TornadoShot      = new() { Rare = true, Unique = true },
                FreezingSalvo    = new() { Normal = true, Magic = true, Rare = true, Unique = true },
                LightningRod     = new() { },

                RodRequiredCount = 1,
                BarragedRodRequiredCount = 2,
            },
        ];
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
    public void DrawHotkey(string name, ref Keys key) {
        DXT.Button.Draw("##" + name, new DXT.Button.Options {
            Label = $"{key.ToString()} ",
            Width = 100,
            Height = 22,
        });
        if (ImGui.IsItemHovered()) {
            ImGui.SetTooltip("Hover and press ANY key to bind it instantly!");

            var io = ImGui.GetIO();
            for (int i = 1; i < 255; i++) {
                if ((GetAsyncKeyState(i) & 0x8000) != 0) {
                    if ((i == 1 || i == 2) && !Settings.BindMouseButtons) continue;
                    key = (System.Windows.Forms.Keys)i;
                    break;
                }
            }
        }
        ImGui.SameLine();
        ImGui.Text($"{name}");
    }

    public static void DrawSkillTargetRow(string id, RaritySettings settings, string title, string description) {

        void DrawCheckbox(string suffix, ref bool val, SVector4 color, string tooltip) {
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1.0f);
            ImGui.PushStyleColor(ImGuiCol.Border, color);
            ImGui.PushStyleColor(ImGuiCol.CheckMark, color);

            ImGui.Checkbox($"##{id}_{suffix}", ref val);

            ImGui.PopStyleColor(2);
            ImGui.PopStyleVar();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
            ImGui.SameLine();
        }

        DrawCheckbox("norm", ref settings.Normal, SColor.White.ToImguiVec4(), "Use on Normal Target");
        DrawCheckbox("mag", ref settings.Magic, DXTC.Palettes.Material.LightBlue.LightBlueA700.Color.ToImguiVec4(), "Use on Magic Target");
        DrawCheckbox("rare", ref settings.Rare, DXTC.Colors.ControlYellow.ToImguiVec4(), "Use on Rare Target");
        DrawCheckbox("uniq", ref settings.Unique, DXTC.Palettes.Material.Orange.OrangeA700.Color.ToImguiVec4(), "Use on Unique Target");

        ImGui.TextColored(DXTC.Colors.TextYellow.ToImguiVec4(), title);
        ImGui.SameLine();
        ImGui.TextColored(DXTC.Colors.Text.ToImguiVec4(), description);
    }
    public static void DrawSkillTargetRow(string id, ref bool check, string title, string description) {


        ImGui.Checkbox($"##{id}_check", ref check);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Enable");
        ImGui.SameLine();

        ImGui.TextColored(DXTC.Colors.TextYellow.ToImguiVec4(), title);
        ImGui.SameLine();
        ImGui.TextColored(DXTC.Colors.Text.ToImguiVec4(), description);
    }


    public override void DrawSettings() {

        if (DXT.CollapsingHeader("Rotation Settings", ref Settings.RotationSettingsOpen)) {
            ImGui.Indent();
            ImGui.PushItemWidth(100);

            ImGui.Checkbox("Test Snipe", ref Settings.SnipeTest);            

            ImGui.SliderInt("##TargetCursorRadius", ref Settings.TargetCursorRadius, 10, 50);
            ImGui.SameLine();
            ImGui.Checkbox("##TargetCursorRadiusTest", ref Settings.TargetCursorRadiusTest);
            if (ImGui.IsItemHovered()) {
                ImGui.BeginTooltip();
                ImGui.Text("Draw a circle around the cursor showing nearby monster radius.");
                ImGui.EndTooltip();
            }
            ImGui.SameLine();
            ImGui.Text("Monster Search Radius around cursor");

            ImGui.SliderInt("##RodCursorRadius", ref Settings.RodCursorRadius, 10, 50);
            ImGui.SameLine();
            ImGui.Checkbox("##RodCursorRadiusTest", ref Settings.RodCursorRadiusTest);
            if (ImGui.IsItemHovered()) {
                ImGui.BeginTooltip();
                ImGui.Text("Draws a circle around the cursor showing the radius searched for active lightning rods.");
                ImGui.EndTooltip();
            }
            ImGui.SameLine();
            ImGui.Text("Rod Search Radius around cursor");

            ImGui.SliderInt("##TornadoCursorRadius", ref Settings.TornadoCursorRadius, 10, 50);
            ImGui.SameLine();
            ImGui.Text("Tornado Search Radius around cursor");

            ImGui.PopItemWidth();

            ImGui.Unindent();
        }

        if (DXT.CollapsingHeader("Rotation Hotkeys", ref Settings.HotkeySettingsOpen)) {
            ImGui.Indent();

            ImGui.Checkbox("Allow Mouse Button Binding", ref Settings.BindMouseButtons);

            DrawHotkey("Profile 1", ref Settings.Profile1_Key);
            DrawHotkey("Profile 2", ref Settings.Profile2_Key);
            DrawHotkey("Profile 3", ref Settings.Profile3_Key);
            ImGui.Separator();
            DrawHotkey("Snipe", ref Settings.Snipe_Key);
            DrawHotkey("Barrage", ref Settings.Barrage_Key);
            DrawHotkey("Frost Bomb", ref Settings.FrostBomb_Key);
            DrawHotkey("Ice Tipped Arrows", ref Settings.IceTipArrow_Key);
            DrawHotkey("Freezing Mark", ref Settings.FreezingMark_Key);
            DrawHotkey("Freezing Salvo", ref Settings.FreezingSalvo_Key);
            DrawHotkey("Tornado Shot", ref Settings.TornadoShot_Key);
            DrawHotkey("Lightning Rod", ref Settings.LightningRod_Key);
            DrawHotkey("Lightning Arrow", ref Settings.LightningArrow_Key);
            DrawHotkey("Iceshot", ref Settings.Iceshot_Key);

            ImGui.Unindent();
        }

        for (int i = 0; i < Settings.Profiles.Length; i++) {
            var profile = Settings.Profiles[i];
            string prefix = $"##Profile{i + 1}";
            if (DXT.CollapsingHeader($"Profile {i + 1} Settings", ref profile.SettingsOpen)) {
                ImGui.Indent();

                DrawSkillTargetRow($"{prefix}_BarrageSnipe", profile.BarrageSnipe, "Barrage + Snipe:", "Use Barrage to set up a Snipe on frozen targets");
                DrawSkillTargetRow($"{prefix}_BarrageIceTipped", profile.BarrageIceTipped, "Barrage + Ice Tipped:", "Use Barrage for empowered Ice Shot when Ice Tipped Arrows is active");
                DrawSkillTargetRow($"{prefix}_BarrageIceShot", profile.BarrageIceShot, "Barrage + Ice Shot:", "Use Barrage for empowered Ice Shot");

                DrawSkillTargetRow($"{prefix}_FrostBomb", profile.FrostBomb, "Frost Bomb:", "Use Frost Bomb on targets with no Elemental Exposure.");

                DrawSkillTargetRow($"{prefix}_IceTipArrow", profile.IceTipped, "Ice Tipped Arrows:", "Use Ice Tipped Arrows if the buff is not active.");

                DrawSkillTargetRow($"{prefix}_FreezingMark", profile.FreezingMark, "Freezing Mark:", "Apply Freezing Mark when a target does not have the debuff.");
                DrawSkillTargetRow($"{prefix}_FreezingMarkBuff", profile.FreezingMarkBuff, "Freezing Mark Buff:", "Use Freezing Mark when the player buff is not active.");

                DrawSkillTargetRow($"{prefix}_TornadoShot", profile.TornadoShot, "Tornado Shot:", "Use Tornado Shot when a target is near the cursor.");

                DrawSkillTargetRow($"{prefix}_FreezingSalvo", profile.FreezingSalvo, "Freezing Salvo:", "Use Freezing Salvo when the target is not frozen and salvo has more than 8 seals.");
                DrawSkillTargetRow($"{prefix}_LightningRod", profile.LightningRod, "Lightning Rod:", "Deploy Lightning Rods when a target is in range of the cursor (uses Barrage to empower them when available)");

                DrawSkillTargetRow($"{prefix}_LightningArrow", ref profile.LigntningArrow_RangeCheck, "Lightning Arrow:", "When Enabled will only use this skill if in range of the cursor");
                DrawSkillTargetRow($"{prefix}_IceShot", ref profile.IceShot_RangeCheck, "Ice Shot:", "When Enabled will only use this skill if in range of the cursor");

                ImGui.PushItemWidth(100);
                ImGui.SliderInt($"{prefix}_RodRequiredCount", ref profile.RodRequiredCount, 1, 10); ImGui.SameLine(); ImGui.Text("Rod Count");
                ImGui.SliderInt($"{prefix}_BarragedRodRequiredCount", ref profile.BarragedRodRequiredCount, 1, 10); ImGui.SameLine(); ImGui.Text("Barraged Rod Count");
                ImGui.PopItemWidth();

                ImGui.Unindent();
            }
        }

    }

    //~~~~~| RENDER |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    public override void Render() {
        var player = GameController?.Player;
        if (player == null) return;

        if (Settings.TargetCursorRadiusTest) {
            var cursorGridPos = GameController?.IngameState?.ServerData?.WorldMousePosition;
            if (cursorGridPos == null) return;

            var cursorWorldPos = new Vector3(cursorGridPos.Value.X, cursorGridPos.Value.Y, player.Pos.Z);
            Graphics.DrawCircleInWorld(cursorWorldPos, Settings.TargetCursorRadius * 11f, Color.Yellow, 1, 32);
        }
        if (Settings.RodCursorRadiusTest) {
            var cursorGridPos = GameController?.IngameState?.ServerData?.WorldMousePosition;
            if (cursorGridPos == null) return;

            var cursorWorldPos = new Vector3(cursorGridPos.Value.X, cursorGridPos.Value.Y, player.Pos.Z);
            Graphics.DrawCircleInWorld(cursorWorldPos, Settings.RodCursorRadius * 11f, Color.Blue, 1, 32);
        }

    }
    //~~~~~| SNAPSHOT |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private class Buff {
        public string Name { get; set; } = "";
        public string ID { get; set; } = "";
        public bool IsActive { get; set; } = false;
        public float Duration { get; set; } = 0;
        public int Charges { get; set; } = 0;
        public Buff(string name, string id) { Name = name; ID = id; }
        public void Reset() {
            IsActive = false;
            Charges = 0;
            Duration = 0;
        }
        public void Set(ExileCore2.PoEMemory.Components.Buff buff) {
            IsActive = true;
            Charges = buff.BuffCharges;
            Duration = buff.Timer;
        }
        public void Monitor(string type) {
            DBug.Monitor(type, Name + " .IsActive:", IsActive);
            DBug.Monitor("PlayerBuffs", Name + " .Duration:", Duration);
            DBug.Monitor("PlayerBuffs", Name + " .Charges:", Charges);
        }
    }
    private static class PlayerBuffs {
        private static readonly IReadOnlyDictionary<string, Buff> _byId;

        public static readonly Buff Barrage = new("Barrage", "empower_barrage_visual");
        public static readonly Buff IceTip = new("Ice Tip", "shearing_bolts");
        public static readonly Buff FreezingMark = new("Freezing Mark", "freezing_mark_damage_buff");
        public static readonly Buff FreezingSalvo = new("Freezing Salvo", "skill_seals");
        public static readonly Buff Frozen = new("Frozen", "frozen");
        public static readonly Buff ElementalExposure = new("Elemental Exposure", "exposure_elemental");
        public static readonly Buff FreezingMarkDebuff = new("Freezing Mark", "freezing_mark");

        static PlayerBuffs() {
            _byId = typeof(PlayerBuffs)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Buff))
                .Select(f => (Buff)f.GetValue(null)!)
                .ToDictionary(s => s.ID);
        }

        public static void Snapshot(Entity player, bool monitor) {
            foreach (var buff in _byId.Values) buff.Reset();

            foreach (var buff in player.Buffs)
                if (_byId.TryGetValue(buff.Name, out var b)) b.Set(buff);

            if (monitor) {
                foreach (var buff in _byId.Values) buff.Monitor("PlayerBuffs");
            }
        }
    }

    private class Skill {
        public string Name { get; set; } = "";
        public string ID { get; set; } = "";
        public int PreferredWeaponSet { get; set; } = 0;
        public bool CanBeUsed { get; set; } = false;
        public int WardCost { get; set; } = 0;
        public int ManaCost { get; set; } = 0;

        public int CastTime { get; set; } = 0;
        public Skill(string name, string id, int preferredWeaponSet = 0) { Name = name; ID = id; PreferredWeaponSet = preferredWeaponSet; }
        public void Reset() {
            CanBeUsed = false;
            CastTime = 0;
        }
        public void Set(ActorSkill skill) {
            if (skill.Stats.TryGetValue(GameStat.ManaCost, out var manaCost)) ManaCost = manaCost;
            if (skill.Stats.TryGetValue(GameStat.WardCost2, out var wardCost)) WardCost = wardCost;

            CanBeUsed = skill.CanBeUsed;
            CastTime = (int)skill.CastTime.TotalMilliseconds;
        }
    }
    private static class Skills {
        private static readonly IReadOnlyDictionary<string, Skill> _byId;

        public static readonly Skill Barrage = new("Barrage", "BarragePlayer");
        public static readonly Skill Snipe = new("Snipe", "SnipePlayer");
        public static readonly Skill IceShot = new("Ice Shot", "IceShotPlayer");
        public static readonly Skill LightningRod = new("Lightning Rod", "LightningRodPlayer");
        public static readonly Skill FrostBomb = new("Frost Bomb", "FrostBombPlayer");
        public static readonly Skill IceTipArrow = new("Ice Tipped Arrows", "IceTippedArrowsPlayer");
        public static readonly Skill FreezingSalvo = new("Freezing Salvo", "FreezingSalvoPlayer");
        public static readonly Skill LightningArrow = new("Lightning Arrow", "LightningArrowPlayer");
        public static readonly Skill FreezingMark = new("Freezing Mark", "FreezingMarkPlayer", 1);
        public static readonly Skill TornadoShot = new("Tornado Shot", "TornadoShotPlayer");

        static Skills() {
            _byId = typeof(Skills)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Skill))
                .Select(f => (Skill)f.GetValue(null)!)
                .ToDictionary(s => s.ID);
        }

        public static void Snapshot(Actor playerActor, bool monitor) {
            foreach (var skill in _byId.Values) skill.Reset();

            foreach (var skill in playerActor.ActorSkills) {
                if (!_byId.TryGetValue(skill.Name, out var s)) continue;
                // preferred set and it can be used, always take it
                if (skill.WeaponSetBinding == s.PreferredWeaponSet && skill.CanBeUsed) s.Set(skill);
                // fallback - only write if no usable result
                else if (!s.CanBeUsed) s.Set(skill);
            }

            if (monitor) {
                foreach (var skill in _byId.Values) {
                    DBug.Monitor("Skills", skill.Name + " .CanBeUsed:", skill.CanBeUsed);
                    DBug.Monitor("Skills", skill.Name + " .CastTime(ms):", skill.CastTime);
                    DBug.Monitor("Skills", skill.Name + " .WardCost:", skill.WardCost);
                    DBug.Monitor("Skills", skill.Name + " .ManaCost:", skill.ManaCost);
                }
            }
        }
    }

    // Entities
    private static class Targets {
        public static readonly HashSet<string> RadiusFixUnitNames = new() { "Zalmarath, the Colossus", };

        private static bool _targetExists;
        private static MonsterRarity _targetRarity;
        private static int _normalCount;
        private static int _magicCount;
        private static int _rareCount;
        private static int _uniqueCount;

        public static bool TargetExists => _targetExists;
        public static bool TargetIsRareOrHigher => _targetExists && _targetRarity >= MonsterRarity.Rare;
        public static bool TargetIsRare => _targetExists && _targetRarity == MonsterRarity.Rare;
        public static bool TargetIsUnique => _targetExists && _targetRarity == MonsterRarity.Unique;
        public static int InCursorRangeCount => _normalCount + _magicCount + _rareCount + _uniqueCount;
        public static bool RareOrHigher_InCursorRange => (_rareCount + _uniqueCount) > 0;
        public static bool Unique_InCursorRange => _uniqueCount > 0;

        public static void Reset() {
            _targetExists = false;
            _targetRarity = MonsterRarity.White;
            _normalCount = 0;
            _magicCount = 0;
            _rareCount = 0;
            _uniqueCount = 0;
        }

        public static void UpdateTarget(MonsterRarity rarity) {
            _targetExists = true;
            _targetRarity = rarity;
        }

        public static void UpdateNearbyCursor(MonsterRarity rarity) {
            switch (rarity) {
                case MonsterRarity.White: _normalCount++; break;
                case MonsterRarity.Magic: _magicCount++; break;
                case MonsterRarity.Rare: _rareCount++; break;
                case MonsterRarity.Unique: _uniqueCount++; break;
            }
        }

        public static bool IsTargetAllowed(RaritySettings settings) {
            if (!_targetExists) return false;
            return _targetRarity switch {
                MonsterRarity.White => settings.Normal,
                MonsterRarity.Magic => settings.Magic,
                MonsterRarity.Rare => settings.Rare,
                MonsterRarity.Unique => settings.Unique,
                _ => false
            };
        }

        public static bool IsNearbyCursorAllowed(RaritySettings settings) {
            if (_normalCount > 0 && settings.Normal) return true;
            if (_magicCount > 0 && settings.Magic) return true;
            if (_rareCount > 0 && settings.Rare) return true;
            if (_uniqueCount > 0 && settings.Unique) return true;
            return false;
        }

        public static void Monitor() {
            DBug.Monitor("Targets", ".TargetExists", TargetExists);
            DBug.Monitor("Targets", ".TargetIsRareOrHigher", TargetIsRareOrHigher);
            DBug.Monitor("Targets", ".TargetIsRare", TargetIsRare);
            DBug.Monitor("Targets", ".TargetIsUnique", TargetIsUnique);
            DBug.Monitor("Targets", ".InCursorRangeCount", InCursorRangeCount);
            DBug.Monitor("Targets", ".RareOrHigher_InCursorRange", RareOrHigher_InCursorRange);
            DBug.Monitor("Targets", ".Unique_InCursorRange", Unique_InCursorRange);
        }
    }
    private static class TargetDebuffs {
        private static readonly IReadOnlyDictionary<string, Buff> _byId;

        public static readonly Buff Frozen = new("Frozen", "frozen");
        public static readonly Buff ElementalExposure = new("Elemental Exposure", "exposure_elemental");
        public static readonly Buff FreezingMark = new("Freezing Mark", "freezing_mark");

        static TargetDebuffs() {
            _byId = typeof(TargetDebuffs)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Buff))
                .Select(f => (Buff)f.GetValue(null)!)
                .ToDictionary(s => s.ID);
        }

        public static void Reset() {
            foreach (var buff in _byId.Values) buff.Reset();
        }

        public static void Monitor() {
            foreach (var buff in _byId.Values) buff.Monitor("TargetDebuffs");
        }

        public static void SnapshotDebuff(ExileCore2.PoEMemory.Components.Buff debuff) {
            if (_byId.TryGetValue(debuff.Name, out var b)) b.Set(debuff);
        }
    }
    private static bool ActiveTornado = false;
    private static int ActiveRodCount = 0;
    private void SnapshotEntities(GameController gameController, bool monitor) {
        // RESET SNAPSHOT VALUES
        Targets.Reset();
        TargetDebuffs.Reset();
        ActiveTornado = false;
        ActiveRodCount = 0;

        // ITERATE
        var entities = gameController.Entities;
        var cursorGridPos = gameController.IngameState.ServerData.WorldMousePosition.WorldToGrid();

        bool checkRods = Skills.LightningRod.CanBeUsed;
        bool checkTornados = Skills.TornadoShot.CanBeUsed;

        foreach (var entity in entities) {
            if (entity == null || !entity.IsValid) continue;

            if (entity.Type == EntityType.Monster) {
                if (entity.IsDead || entity.IsHidden || !entity.IsHostile) continue;

                float distance = Vector2.Distance(entity.GridPos, cursorGridPos);
                float targetRadius = Targets.RadiusFixUnitNames.Contains(entity.RenderName) ? 40 : Settings.TargetCursorRadius;

                if (distance > targetRadius) continue;
                Targets.UpdateNearbyCursor(entity.Rarity);

                if (entity.GetComponent<Targetable>().isTargeted) {
                    Targets.UpdateTarget(entity.Rarity);

                    foreach (var buff in entity.Buffs) TargetDebuffs.SnapshotDebuff(buff);
                }
                continue;
            }

            // Tornado/Rod logic remains separate
            if (!ActiveTornado && checkTornados && entity.Type == EntityType.MiscellaneousObjects &&
                entity.Path == "Metadata/MiscellaneousObjects/TornadoShotTornado" &&
                Vector2.Distance(entity.GridPos, cursorGridPos) <= Settings.TornadoCursorRadius) {
                ActiveTornado = true;
            }

            if (checkRods && entity.Type == EntityType.MiscellaneousObjects &&
                entity.Path.Contains("LightningRod") &&
                Vector2.Distance(entity.GridPos, cursorGridPos) <= Settings.RodCursorRadius) {
                ActiveRodCount++;
            }
        }

        // MONITOR
        if (monitor) {
            Targets.Monitor();
            TargetDebuffs.Monitor();

            DBug.Monitor("Rotation", "ActiveTornado", ActiveTornado);
            DBug.Monitor("Rotation", "ActiveRodCount", ActiveRodCount);
        }
    }

    //~~~~~| ROTATION |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

    public override RotationAction GetNextAction() {
        if (GameController == null) return null;

        var player = GameController.Player;
        if (!player.TryGetComponent<Actor>(out var player_actor)) return null;
        if (!player.TryGetComponent<Life>(out var player_life)) return null;

        // SNIPE CHECKING
        if (player_actor.Animation == AnimationE.SnipeChannel) {
            // SNIPE Release
            if (player_actor.AnimationController.CurrentAnimationStage > 20) return new RotationAction(Skills.Snipe.Name, "Release Snipe", Settings.Snipe_Key, ActionBehavior.KeyRelease, 200);
            // Snipe Hold
            return new RotationAction(Skills.Snipe.Name, "Holding Snipe", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
        }
        // RUNNING
        bool profile_1 = Input.IsKeyDown(Settings.Profile1_Key);
        bool profile_2 = Input.IsKeyDown(Settings.Profile2_Key);
        bool profile_3 = Input.IsKeyDown(Settings.Profile3_Key);
        int activeProfile = profile_1 ? 0 : profile_2 ? 1 : profile_3 ? 2 : -1;
        if (activeProfile == -1) return null;
        // bail if finishing a snipe
        if (player_actor.Animation == AnimationE.SnipeChannelEnd || player_actor.Animation == AnimationE.SnipeChannelEndPerfect) return null;
        
        // SNAPSHOTTING
        bool monitor = PluginSettings.DXT.DBug.ShowMonitor;
        PlayerBuffs.Snapshot(player, monitor);
        Skills.Snapshot(player_actor, monitor);
        SnapshotEntities(GameController, monitor);

        // BARRAGE snapshot
        var playerWard = player_life.Ward.Current;
        var canBarrage = Skills.Barrage.CanBeUsed && playerWard >= Skills.Barrage.WardCost;
        // Monitor locals
        if (monitor) {
            DBug.Monitor("Rotation", "playerWard", playerWard);
            DBug.Monitor("Rotation", "canBarrage", canBarrage);
        }

        // SNIPE TEST
        if (Settings.SnipeTest) {
            // BARRAGE 
            if (!PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanBeUsed && canBarrage) {
                return new RotationAction(Skills.Barrage.Name, "SnipeTest: [Barrage] !buff_barrage", Settings.Barrage_Key, Skills.Barrage.CastTime);
            }
            // SNIPE
            if (PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanBeUsed) {
                return new RotationAction(Skills.Snipe.Name, $"SnipeTest: [Snipe] buff_barrage, cast time: {Skills.Snipe.CastTime}", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
            }
            if (!Skills.Barrage.CanBeUsed && Skills.Snipe.CanBeUsed) {
                return new RotationAction(Skills.Snipe.Name, $"SnipeTest: [Snipe] cast time: {Skills.Snipe.CastTime}", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
            }
            return null;
        }
        // ROTATION
        var profileSettings = Settings.Profiles[activeProfile];
        // BARRAGE+SNIPE
        if ( Targets.IsTargetAllowed(profileSettings.BarrageSnipe) ) {
            if (TargetDebuffs.Frozen.IsActive && !PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanBeUsed && canBarrage) {
                return new RotationAction(Skills.Barrage.Name, "Debuff_Frozen && !Buff_Barrage", Settings.Barrage_Key, Skills.Barrage.CastTime);
            }
            // SNIPE 
            if (TargetDebuffs.Frozen.IsActive && PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanBeUsed) {
                return new RotationAction(Skills.Snipe.Name, "Debuff_Frozen && Buff_Barrage", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
            }
        }
        // BARRAGE + ICE TIPPED + ICE SHOT
        if (Targets.IsNearbyCursorAllowed(profileSettings.BarrageIceTipped)) {
            // BARRAGE 
            if (!PlayerBuffs.Barrage.IsActive && PlayerBuffs.IceTip.IsActive && Skills.IceShot.CanBeUsed && canBarrage) {
                return new RotationAction(Skills.Barrage.Name, "!Buff_Barrage && Buff_IceTip", Settings.Barrage_Key, Skills.Barrage.CastTime);
            }
            // ICE SHOT
            if (PlayerBuffs.Barrage.IsActive && PlayerBuffs.IceTip.IsActive && Skills.IceShot.CanBeUsed) {
                return new RotationAction(Skills.IceShot.Name, "Buff_Barrage && Buff_IceTip", Settings.Iceshot_Key, Skills.IceShot.CastTime);
            }
        }
        // BARRAGE + ICE SHOT
        if (Targets.IsNearbyCursorAllowed(profileSettings.BarrageIceShot)) {
            // BARRAGE 
            if (!PlayerBuffs.Barrage.IsActive && Skills.IceShot.CanBeUsed && canBarrage) {
                return new RotationAction(Skills.Barrage.Name, "!Buff_Barrage", Settings.Barrage_Key, Skills.Barrage.CastTime);
            }
            // ICE SHOT
            if (PlayerBuffs.Barrage.IsActive && Skills.IceShot.CanBeUsed) {
                return new RotationAction(Skills.IceShot.Name, "Buff_Barrage", Settings.Iceshot_Key, Skills.IceShot.CastTime);
            }
        }
        // FROST BOMB
        if (Targets.IsTargetAllowed(profileSettings.FrostBomb) && !TargetDebuffs.ElementalExposure.IsActive && Skills.FrostBomb.CanBeUsed) {
            return new RotationAction(Skills.FrostBomb.Name, "!Debuff_ElementalExposure", Settings.FrostBomb_Key, Skills.FrostBomb.CastTime);
        }
        // ICE TIPPED ARROWS
        if (Targets.IsNearbyCursorAllowed(profileSettings.IceTipped) && !PlayerBuffs.IceTip.IsActive && Skills.IceTipArrow.CanBeUsed) {
            return new RotationAction(Skills.IceTipArrow.Name, "!Buff_IceTip", Settings.IceTipArrow_Key, Skills.IceTipArrow.CastTime);
        }
        // FREEZING MARK MONSTER DEBUFF
        if (Targets.IsTargetAllowed(profileSettings.FreezingMark) && !TargetDebuffs.FreezingMark.IsActive && Skills.FreezingMark.CanBeUsed) {
            return new RotationAction(Skills.FreezingMark.Name, "!Debuff_FreezingMark", Settings.FreezingMark_Key, Skills.FreezingMark.CastTime);
        }
        // FREEZING MARK PLAYER BUFF
        if (Targets.IsTargetAllowed(profileSettings.FreezingMarkBuff) && !TargetDebuffs.FreezingMark.IsActive && !PlayerBuffs.FreezingMark.IsActive && Skills.FreezingMark.CanBeUsed) {
            return new RotationAction(Skills.FreezingMark.Name, "!Buff_FreezingMark", Settings.FreezingMark_Key, Skills.FreezingMark.CastTime);
        }
        // TORNADO SHOT
        if (Targets.IsNearbyCursorAllowed(profileSettings.TornadoShot) && Skills.TornadoShot.CanBeUsed && !ActiveTornado) {
            return new RotationAction(Skills.TornadoShot.Name, "!ActiveTornado", Settings.TornadoShot_Key, Skills.TornadoShot.CastTime);
        }
        // FREEZING SALVO
        if (Targets.IsTargetAllowed(profileSettings.FreezingSalvo) && !TargetDebuffs.Frozen.IsActive && Skills.FreezingSalvo.CanBeUsed && PlayerBuffs.FreezingSalvo.Charges > 8) {
            return new RotationAction(Skills.FreezingSalvo.Name, "!Debuff_Frozen", Settings.FreezingSalvo_Key, Skills.FreezingSalvo.CastTime);
        }
        // LIGHTNING RODS
        if (Targets.IsNearbyCursorAllowed(profileSettings.LightningRod) && Skills.LightningRod.CanBeUsed) {
            // BARRAGE
            if (!PlayerBuffs.Barrage.IsActive && canBarrage) {
                return new RotationAction(Skills.Barrage.Name, "!Buff_Barrage", Settings.Barrage_Key, Skills.Barrage.CastTime);
            }
            // BARRAGED LIGHTNING ROD
            if (PlayerBuffs.Barrage.IsActive && ActiveRodCount < profileSettings.BarragedRodRequiredCount) {
                return new RotationAction(Skills.LightningRod.Name, "Deploy Barrage Rods", Settings.LightningRod_Key, Skills.LightningRod.CastTime);
            }
            // LIGHTNING ROD
            if (ActiveRodCount < profileSettings.RodRequiredCount) {
                return new RotationAction(Skills.LightningRod.Name, "Deploy Normal Rods", Settings.LightningRod_Key, Skills.LightningRod.CastTime);
            }
        }
        // LIGHTNING ARROW
        if ((!profileSettings.LigntningArrow_RangeCheck || Targets.InCursorRangeCount > 0) && Skills.LightningArrow.CanBeUsed) {
            return new RotationAction(Skills.LightningArrow.Name, "filler", Settings.LightningArrow_Key, Skills.LightningArrow.CastTime);
        }
        // ICE SHOT
        if ((!profileSettings.IceShot_RangeCheck || Targets.InCursorRangeCount > 0) && Skills.IceShot.CanBeUsed) {
            return new RotationAction(Skills.IceShot.Name, "filler", Settings.Iceshot_Key, Skills.IceShot.CastTime);
        }

        return null;
    }

}