using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Helpers;
using ExileCore2.Shared.Interfaces;
using ImGuiNET;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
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

public class BowsRoTA_Rotation : RotationBase {
    public BowsRoTA_Rotation(Plugin plugin) : base(plugin) { }
    public override string Name => "Bows RoTA";
    public override string Author => "Diesel";
    public override string Description => "Follow Fubguns Iceshot build and this will carry you from level 1 to end game.";

    //~~~~~| INIT |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    public override void Initialize() {
        Skills.SetSettings(Settings);    
    }

    //~~~~~| SETTINGS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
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

        public RaritySettings BowShotCull = new();
        public RaritySettings BowShotCullThrillKillBuff = new();

        public RaritySettings IceTipped = new();
        public RaritySettings TornadoShot = new();
        public RaritySettings FreezingMark = new();
        public RaritySettings FreezingMarkBuff = new();

        public RaritySettings FreezingSalvo = new();
        public RaritySettings LightningRod = new();        

        public bool LigntningArrow_CheckForTarget = true;
        public bool IceShot_CheckForTarget = true;
        public bool BowShot_CheckForTarget = true;

        public int RodRequiredCount = 0;
        public int BarragedRodRequiredCount = 0;
    }
    public class SkillSettings {
        public string ID;
        public string Name;
        public Keys Key;
        public int WeaponSet = 0;
    }
    public class DefaultSettings {
        public bool RotationSettingsOpen = true;
        public bool SkillSettingsOpen = true;

        public int TargetCursorRadius = 20;
        public bool TargetCursorRadiusTest = false;
        public int RodCursorRadius = 20;
        public int TornadoCursorRadius = 20;
        public int TornadoRedeployCooldownSeconds = 2;
        public bool RodCursorRadiusTest = false;
        public bool BindMouseButtons = false;
        public bool SnipeTest = false;

        public Keys Profile1_Key = Keys.F13;
        public Keys Profile2_Key = Keys.F14;
        public Keys Profile3_Key = Keys.F15;

        // Skills
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<SkillSettings> Skills { get; set; } = new List<SkillSettings> {
            new() { ID = "BarragePlayer",         Name = "Barrage",           Key = Keys.Oemcomma, WeaponSet = 0 },
            new() { ID = "SnipePlayer",           Name = "Snipe",             Key = Keys.B,        WeaponSet = 0 },
            new() { ID = "FrostBombPlayer",       Name = "Frost Bomb",        Key = Keys.N,        WeaponSet = 0 },
            new() { ID = "IceTippedArrowsPlayer", Name = "Ice Tipped Arrows", Key = Keys.M,        WeaponSet = 0 },
            new() { ID = "FreezingMarkPlayer",    Name = "Freezing Mark",     Key = Keys.F,        WeaponSet = 1 },
            new() { ID = "TornadoShotPlayer",     Name = "Tornado Shot",      Key = Keys.R,        WeaponSet = 0 },
            new() { ID = "FreezingSalvoPlayer",   Name = "Freezing Salvo",    Key = Keys.T,        WeaponSet = 0 },
            new() { ID = "LightningRodPlayer",    Name = "Lightning Rod",     Key = Keys.E,        WeaponSet = 0 },

            new() { ID = "LightningArrowPlayer",  Name = "Lightning Arrow",   Key = Keys.V,        WeaponSet = 0 },
            new() { ID = "IceShotPlayer",         Name = "Ice Shot",          Key = Keys.V,        WeaponSet = 0 },

            new() { ID = "MeleeBowPlayer",        Name = "Bow Shot",          Key = Keys.V,        WeaponSet = 0 },
        };
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<ProfileSettings> Profiles { get; set; } = new List<ProfileSettings>{
            // Profile 1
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
            // Profile 2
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
            // Profile 3
            new() {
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
            }
        };

    }
    
    public DefaultSettings Settings = new DefaultSettings();
    private static readonly DefaultSettings _defaultSettings = new();

    //~~~~~| USER INTERFACE |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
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
    public void DrawSkillHotkey(string name, ref Keys key) {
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

            ImGui.SliderInt("##TornadoRedeployCooldown", ref Settings.TornadoRedeployCooldownSeconds, 0, 10, "%d s");
            ImGui.SameLine();
            ImGui.Text("Tornado Redeployment Cooldown");

            ImGui.PopItemWidth();

            ImGui.Unindent();
        }

        if (DXT.CollapsingHeader("Skill Settings", ref Settings.SkillSettingsOpen)) {
            ImGui.Indent();

            ImGui.Checkbox("Allow Mouse Button Binding", ref Settings.BindMouseButtons);

            DrawHotkey("Profile 1", ref Settings.Profile1_Key);
            DrawHotkey("Profile 2", ref Settings.Profile2_Key);
            DrawHotkey("Profile 3", ref Settings.Profile3_Key);
            ImGui.Separator();

            foreach (var defaultSkillSetting in _defaultSettings.Skills) {
                var skillID = defaultSkillSetting.ID;
                if (!Settings.Skills.Any(s => s.ID == skillID)) Settings.Skills.Add(defaultSkillSetting);
                var skillSetting = Settings.Skills.First(s => s.ID == skillID);

                DrawSkillHotkey(skillSetting.Name, ref skillSetting.Key);
                ImGui.SameLine();
                if (skillSetting.WeaponSet > 1) skillSetting.WeaponSet = 1;
                DXT.Select.Draw($"{skillSetting.ID}WeaponSet", ref skillSetting.WeaponSet, new DXT.Select.Options { Width = 100, Height=22, Items = ["Weapon 1", "Weapon 2"] } );
                ImGui.SameLine();
                ImGui.Text(skillSetting.Name);
            }

            ImGui.Unindent();
        }

        for (int i = 0; i < _defaultSettings.Profiles.Count; i++) {
            if (i >= Settings.Profiles.Count) {
                Settings.Profiles.Add(_defaultSettings.Profiles[i]);
            }
            else if (Settings.Profiles[i] == null) {
                Settings.Profiles[i] = _defaultSettings.Profiles[i];
            }
            var profile = Settings.Profiles[i];

            string prefix = $"##Profile{i + 1}";
            if (DXT.CollapsingHeader($"Profile {i + 1} Settings", ref profile.SettingsOpen)) {
                ImGui.Indent();

                DrawSkillTargetRow($"{prefix}_BarrageSnipe", profile.BarrageSnipe, "Barrage + Snipe:", "Use Barrage to set up a Snipe on frozen targets");
                DrawSkillTargetRow($"{prefix}_BarrageIceTipped", profile.BarrageIceTipped, "Barrage + Ice Tipped:", "Use Barrage for empowered Ice Shot when Ice Tipped Arrows is active");
                DrawSkillTargetRow($"{prefix}_BarrageIceShot", profile.BarrageIceShot, "Barrage + Ice Shot:", "Use Barrage for empowered Ice Shot");

                DrawSkillTargetRow($"{prefix}_BowShotCull", profile.BowShotCull, "Bow Shot Cull:", "Cull target with bow shot. Dont enable this unless your bow shot can cull!!!");

                DrawSkillTargetRow($"{prefix}_FrostBomb", profile.FrostBomb, "Frost Bomb:", "Use Frost Bomb on targets with no Elemental Exposure.");
                DrawSkillTargetRow($"{prefix}_IceTipArrow", profile.IceTipped, "Ice Tipped Arrows:", "Use Ice Tipped Arrows if the buff is not active.");

                DrawSkillTargetRow($"{prefix}_FreezingMark", profile.FreezingMark, "Freezing Mark:", "Apply Freezing Mark if the target does not have the debuff.");
                DrawSkillTargetRow($"{prefix}_FreezingMarkBuff", profile.FreezingMarkBuff, "Freezing Mark Buff:", "Use Freezing Mark if the buff is not active.");

                DrawSkillTargetRow($"{prefix}_TornadoShot", profile.TornadoShot, "Tornado Shot:", "Use Tornado Shot if an enemy is near the cursor.");

                DrawSkillTargetRow($"{prefix}_FreezingSalvo", profile.FreezingSalvo, "Freezing Salvo:", "Use Freezing Salvo if the target is not frozen and salvo has more than 8 seals.");
                DrawSkillTargetRow($"{prefix}_LightningRod", profile.LightningRod, "Lightning Rod:", "Deploy Lightning Rods if an enemy is near the cursor (uses Barrage to empower them when available)");

                DrawSkillTargetRow($"{prefix}_LightningArrow", ref profile.LigntningArrow_CheckForTarget, "Lightning Arrow:", "if Enabled will only use this skill if an enemy is near the cursor");
                DrawSkillTargetRow($"{prefix}_IceShot", ref profile.IceShot_CheckForTarget, "Ice Shot:", "if enabled will only use this skill if an enemy is near the cursor");
                DrawSkillTargetRow($"{prefix}_BowShot", ref profile.BowShot_CheckForTarget, "Bow Shot:", "if enabled will only use this skill if an enemy is near the cursor");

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
        public static readonly Buff ThrillKill = new("Thrill of the Kill", "support_thrill_of_the_kill_buff");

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

    private class Skill(string name, string id) : RotationSkillBase(name, id) { }
    private static class Skills {
        private static readonly IReadOnlyDictionary<string, Skill> _byId;
        private static readonly Dictionary<Skill, SkillSettings> _settingCache = new();

        public static readonly Skill Barrage = new("Barrage", "BarragePlayer");
        public static readonly Skill Snipe = new("Snipe", "SnipePlayer");
        public static readonly Skill IceShot = new("Ice Shot", "IceShotPlayer");
        public static readonly Skill LightningRod = new("Lightning Rod", "LightningRodPlayer");
        public static readonly Skill FrostBomb = new("Frost Bomb", "FrostBombPlayer");
        public static readonly Skill IceTipArrow = new("Ice Tipped Arrows", "IceTippedArrowsPlayer");
        public static readonly Skill FreezingSalvo = new("Freezing Salvo", "FreezingSalvoPlayer");
        public static readonly Skill LightningArrow = new("Lightning Arrow", "LightningArrowPlayer");
        public static readonly Skill FreezingMark = new("Freezing Mark", "FreezingMarkPlayer");
        public static readonly Skill TornadoShot = new("Tornado Shot", "TornadoShotPlayer" );
        public static readonly Skill BowShot = new("Bow Shot", "MeleeBowPlayer");

        static Skills() {
            _byId = typeof(Skills)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Skill))
                .Select(f => (Skill)f.GetValue(null)!)
                .ToDictionary(s => s.ID);
        }

        public static void SetSettings(DefaultSettings rotationSettings ) {
            var fields = typeof(Skills).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Skill));
            foreach (var field in fields) {
                var skill = (Skill)field.GetValue(null)!;
                var setting = rotationSettings.Skills.FirstOrDefault(s => s.ID == skill.ID);

                if (setting == null) {
                    DBug.Log($"CRITICAL: No setting found for Skill ID: {skill.ID}. Ensure this skill is defined in your settings file.", false);
                }
                _settingCache[skill] = setting;
            }
        }
        public static Keys GetKey(Skill skill) => _settingCache[skill].Key;
        public static int GetWeaponSet(Skill skill) => _settingCache.GetValueOrDefault(skill)?.WeaponSet ?? 0;
        public static void Snapshot(Actor playerActor, Life playerLife, bool monitor) {
            foreach (var skill in _byId.Values) skill.Reset();

            foreach (var playerSkill in playerActor.ActorSkills) {
                if (!_byId.TryGetValue(playerSkill.Name, out var skill)) continue;
                if (playerSkill.WeaponSetBinding == GetWeaponSet(skill) && playerSkill.CanBeUsed) skill.SnapShot(playerSkill, playerLife);
            }

            if (monitor) {
                foreach (var skill in _byId.Values) {
                    DBug.Monitor($"Skill: {skill.Name}", ".CanUse():", skill.CanUse());
                    DBug.Monitor($"Skill: {skill.Name}", ".LastCastMS:", skill.LastSendMS);
                    DBug.Monitor($"Skill: {skill.Name}", ".CastTimeMS):", skill.CastTimeMS);
                    DBug.Monitor($"Skill: {skill.Name}", ".WardCost:", skill.WardCost);
                    DBug.Monitor($"Skill: {skill.Name}", ".ManaCost:", skill.ManaCost);
                }
            }
        }
    }

    private static class Targets {
        public static readonly HashSet<string> RadiusFixUnitNames = new() { "Zalmarath, the Colossus", };

        private static bool _targetExists;
        private static bool _targetIsCullable;
        private static MonsterRarity _targetRarity;
        private static int _normalCount;
        private static int _magicCount;
        private static int _rareCount;
        private static int _uniqueCount;

        public static bool TargetIsCullable => _targetIsCullable;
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
            _targetIsCullable = false;
        }

        public static void UpdateTarget(Entity entity) {
            _targetExists = true;
            _targetRarity = entity.Rarity;

            if (entity.TryGetComponent<Life>(out var lifeComp)) {
                int threshold = CullRange.Get(_targetRarity);
                if (threshold > 0) {
                    _targetIsCullable = lifeComp.HPPercentage < (threshold / 100.0);
                }         
            }
        }

        public static void UpdateNearbyCursor(MonsterRarity rarity) {
            switch (rarity) {
                case MonsterRarity.White: _normalCount++; break;
                case MonsterRarity.Magic: _magicCount++; break;
                case MonsterRarity.Rare: _rareCount++; break;
                case MonsterRarity.Unique: _uniqueCount++; break;
            }
        }

        public static bool IsTargetValid(RaritySettings settings) {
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
            DBug.Monitor("Targets", ".TargetIsCullable", TargetIsCullable);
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
    private static class CullRange {
        public static int White = 35;
        public static int Magic = 20;
        public static int Rare = 10;
        public static int Unique = 5;

        public static int Get(MonsterRarity monsterRarity) {
            return monsterRarity switch {
                MonsterRarity.White => White,
                MonsterRarity.Magic => Magic,
                MonsterRarity.Rare => Rare,
                MonsterRarity.Unique => Unique,
                _ => -1 
            };
        }
        public static void Snapshot(Entity player) {
            // RESET
            White = 35;
            Magic = 20;
            Rare = 10;
            Unique = 5;
            
            // UPDATE
            if (player.TryGetComponent<Stats>(out var player_stats)) {
                var dict = player_stats.StatDictionary;
                if (dict.TryGetValue(GameStat.DisplayCullNormalLifePctThreshold, out int n)) White = n;
                if (dict.TryGetValue(GameStat.DisplayCullMagicLifePctThreshold, out int m)) Magic = m;
                if (dict.TryGetValue(GameStat.DisplayCullRareLifePctThreshold, out int r)) Rare = r;
                if (dict.TryGetValue(GameStat.DisplayCullUniqueLifePctThreshold, out int u)) Unique = u;
            }
        }
        public static void Monitor() {
            DBug.Monitor("CullRange", ".White", White);
            DBug.Monitor("CullRange", ".Magic", Magic);
            DBug.Monitor("CullRange", ".Rare", Rare);
            DBug.Monitor("CullRange", ".Unique", Unique);
        }
    }
    private readonly HashSet<uint> _trackedTornadoIds = new HashSet<uint>();
    private static bool ActiveTornado = false;
    private static TimeSpan TornadoLastDeployed = TimeSpan.Zero;
    private static long TornadoLastDeployedMS {
        get {
            if (TornadoLastDeployed == TimeSpan.Zero) return long.MaxValue; // Never deployed, so effectively "infinity" ms ago
            var elapsed = DateTimeOffset.UtcNow.TimeOfDay - TornadoLastDeployed;

            if (elapsed.TotalMilliseconds< 0) {
                return (long) (elapsed.TotalMilliseconds + TimeSpan.FromDays(1).TotalMilliseconds);
            }
            return (long) elapsed.TotalMilliseconds;
        }
    }
    private static int ActiveRodCount = 0;
    private void SnapshotEntities(GameController gameController, bool monitor) {
        // RESET SNAPSHOT VALUES
        Targets.Reset();
        TargetDebuffs.Reset();
        ActiveTornado = false;
        ActiveRodCount = 0;
        // Cull Ranges
        CullRange.Snapshot(gameController.Player);
        // ITERATE
        var entities = gameController.Entities;
        var cursorGridPos = gameController.IngameState.ServerData.WorldMousePosition.WorldToGrid();

        bool checkRods = Skills.LightningRod.CanUse();
        bool checkTornados = Skills.TornadoShot.CanUse();

        foreach (var entity in entities) {
            if (entity == null || !entity.IsValid) continue;

            if (entity.Type == EntityType.Monster) {
                if (entity.IsDead || entity.IsHidden || !entity.IsHostile) continue;

                float distance = Vector2.Distance(entity.GridPos, cursorGridPos);
                float targetRadius = Targets.RadiusFixUnitNames.Contains(entity.RenderName) ? 40 : Settings.TargetCursorRadius;

                if (distance > targetRadius) continue;
                Targets.UpdateNearbyCursor(entity.Rarity);

                if (entity.GetComponent<Targetable>().isTargeted) {
                    Targets.UpdateTarget(entity);

                    foreach (var buff in entity.Buffs) TargetDebuffs.SnapshotDebuff(buff);
                }
                continue;
            }

            // Tornado/Rod logic remains separate
            if (entity.Type == EntityType.MiscellaneousObjects && entity.Path == "Metadata/MiscellaneousObjects/TornadoShotTornado") {
                if (Vector2.Distance(entity.GridPos, cursorGridPos) <= Settings.TornadoCursorRadius) ActiveTornado = true;

                if (!_trackedTornadoIds.Contains(entity.Id)) {
                    TornadoLastDeployed = DateTimeOffset.UtcNow.TimeOfDay;
                    _trackedTornadoIds.Add(entity.Id);
                }                
            }

            if (checkRods && entity.Type == EntityType.MiscellaneousObjects &&
                entity.Path.Contains("LightningRod") &&
                Vector2.Distance(entity.GridPos, cursorGridPos) <= Settings.RodCursorRadius) {
                ActiveRodCount++;
            }
        }

        // MONITOR
        if (monitor) {
            CullRange.Monitor();
            Targets.Monitor();
            TargetDebuffs.Monitor();

            DBug.Monitor("Rotation", "TornadoLastDeployedMS", TornadoLastDeployedMS);
            DBug.Monitor("Rotation", "ActiveTornado", ActiveTornado);
            DBug.Monitor("Rotation", "ActiveRodCount", ActiveRodCount);
        }
    }

    //~~~~~| HELPERS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private bool HasTargetInCursorRange(bool checkForTarget) {
        return !checkForTarget || Targets.InCursorRangeCount > 0;
    }
    private bool CanCastTornado() {
        if (!ActiveTornado && Skills.TornadoShot.CanUse() && Skills.TornadoShot.LastSendMS > 1000 && TornadoLastDeployedMS >= (Settings.TornadoRedeployCooldownSeconds * 1000)) return true;
        return false;
    }

    private static readonly Skill RotationStop = new("Rotation Stop", "RotationStop");

    //~~~~~| ROTATION |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private int keyholdLockout = 100;
    private int keyReleaseLockout = 50;
    public override RotationAction GetNextAction() {
        if (GameController == null) return null;

        var player = GameController.Player;
        if (!player.TryGetComponent<Actor>(out var player_actor)) return null;
        if (!player.TryGetComponent<Life>(out var player_life)) return null;

        // SNIPE CHECKING
        if (IsSkillHeld(Skills.Snipe) && player_actor.Animation == AnimationE.SnipeChannel) {
            // SNIPE Release
            if (player_actor.AnimationController.CurrentAnimationStage > 20) return new RotationAction(Skills.Snipe, "Release Snipe", Skills.GetKey(Skills.Snipe), ActionBehavior.KeyRelease, keyReleaseLockout);
            // Snipe Hold
            return new RotationAction(Skills.Snipe, "Holding Snipe", Skills.GetKey(Skills.Snipe), ActionBehavior.KeyHold, keyReleaseLockout);
        }
        // RUNNING
        bool profile_1 = Input.IsKeyDown(Settings.Profile1_Key);
        bool profile_2 = Input.IsKeyDown(Settings.Profile2_Key);
        bool profile_3 = Input.IsKeyDown(Settings.Profile3_Key);
        int activeProfile = profile_1 ? 0 : profile_2 ? 1 : profile_3 ? 2 : -1;
        if (activeProfile == -1) {
            // If we were holding a key, release it!
            if (HeldKey != Keys.None) {
                return new RotationAction(RotationStop, "no profile active", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
            }
            return null;
        }
        // bail if finishing a snipe
        if (player_actor.Animation == AnimationE.SnipeChannelEnd || player_actor.Animation == AnimationE.SnipeChannelEndPerfect) return null;
        
        // SNAPSHOTTING
        bool monitor = PluginSettings.DXT.DBug.ShowMonitor;
        PlayerBuffs.Snapshot(player, monitor);
        Skills.Snapshot(player_actor, player_life, monitor);
        SnapshotEntities(GameController, monitor);

        // Monitor locals
        if (monitor) {
            DBug.Monitor("Player", "Ward", player_life.Ward.Current);
            DBug.Monitor("Player", "Mana", player_life.Mana.Current);
        }

        // SNIPE TEST
        if (Settings.SnipeTest) {
            // BARRAGE 
            if (!PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanUse() && Skills.Barrage.CanUse()) {
                return new RotationAction(Skills.Barrage, "SnipeTest: !buff_barrage", Skills.GetKey(Skills.Barrage), Skills.Barrage.CastTimeMS);
            }
            // SNIPE
            if (PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanUse()) {
                return new RotationAction(Skills.Snipe, $"SnipeTest: buff_barrage, cast time: {Skills.Snipe.CastTimeMS}", Skills.GetKey(Skills.Snipe), ActionBehavior.KeyHold, keyholdLockout);
            }
            if (!Skills.Barrage.CanUse() && Skills.Snipe.CanUse()) {
                return new RotationAction(Skills.Snipe, $"SnipeTest: cast time: {Skills.Snipe.CastTimeMS}", Skills.GetKey(Skills.Snipe), ActionBehavior.KeyHold, keyholdLockout);
            }
            return null;
        }

        // ROTATION
        var profileSettings = Settings.Profiles[activeProfile];

        // LIGHTNING ARROW - RELEASE
        if (IsSkillHeld(Skills.LightningArrow)) {
            if (!HasTargetInCursorRange(profileSettings.LigntningArrow_CheckForTarget)) return new RotationAction(Skills.LightningArrow, "no target", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
            if (!Skills.LightningArrow.CanUse()) return new RotationAction(Skills.LightningArrow, "no mana", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
        }
        // ICE SHOT - RELEASE
        if (IsSkillHeld(Skills.IceShot)) {
            if (!HasTargetInCursorRange(profileSettings.IceShot_CheckForTarget)) return new RotationAction(Skills.IceShot, "no target", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
            if (!Skills.IceShot.CanUse()) return new RotationAction(Skills.IceShot, "no mana", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
        }
        // BOW SHOT - RELEASE
        if (IsSkillHeld(Skills.BowShot)) {
            if (!HasTargetInCursorRange(profileSettings.BowShot_CheckForTarget)) return new RotationAction(Skills.BowShot, "no target", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
            if (!Skills.BowShot.CanUse()) return new RotationAction(Skills.BowShot, "cant use", Keys.None, ActionBehavior.KeyRelease, keyReleaseLockout);
        }

        // BARRAGE+SNIPE
        if ( Targets.IsTargetValid(profileSettings.BarrageSnipe) ) {
            if (TargetDebuffs.Frozen.IsActive && !PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanUse() && Skills.Barrage.CanUse()) {
                return new RotationAction(Skills.Barrage, "Debuff_Frozen && !Buff_Barrage", Skills.GetKey(Skills.Barrage), Skills.Barrage.CastTimeMS);
            }
            // SNIPE 
            if (TargetDebuffs.Frozen.IsActive && PlayerBuffs.Barrage.IsActive && Skills.Snipe.CanUse()) {
                return new RotationAction(Skills.Snipe, "Debuff_Frozen && Buff_Barrage", Skills.GetKey(Skills.Snipe), ActionBehavior.KeyHold, keyholdLockout);
            }
        }
        // BOW SHOT - CULL
        if (Targets.IsTargetValid(profileSettings.BowShotCull) && Targets.TargetIsCullable && Skills.BowShot.CanUse()) {
            return new RotationAction(Skills.BowShot, "Culling", Skills.GetKey(Skills.BowShot), ActionBehavior.KeyHold, keyholdLockout);
        }
        // FROST BOMB
        if (Targets.IsTargetValid(profileSettings.FrostBomb) && !PlayerBuffs.Barrage.IsActive && !TargetDebuffs.ElementalExposure.IsActive && Skills.FrostBomb.CanUse()) {
            return new RotationAction(Skills.FrostBomb, "!Debuff_ElementalExposure", Skills.GetKey(Skills.FrostBomb), Skills.FrostBomb.CastTimeMS);
        }
        // ICE TIPPED ARROWS
        if (Targets.IsNearbyCursorAllowed(profileSettings.IceTipped) && !PlayerBuffs.IceTip.IsActive && Skills.IceTipArrow.CanUse()) {
            return new RotationAction(Skills.IceTipArrow, "!Buff_IceTip", Skills.GetKey(Skills.IceTipArrow), Skills.IceTipArrow.CastTimeMS);
        }
        // FREEZING MARK MONSTER DEBUFF
        if (Targets.IsTargetValid(profileSettings.FreezingMark) && !PlayerBuffs.Barrage.IsActive && !TargetDebuffs.FreezingMark.IsActive && Skills.FreezingMark.CanUse()) {
            return new RotationAction(Skills.FreezingMark, "!Debuff_FreezingMark", Skills.GetKey(Skills.FreezingMark), Skills.FreezingMark.CastTimeMS);
        }
        // FREEZING MARK PLAYER BUFF
        if (Targets.IsTargetValid(profileSettings.FreezingMarkBuff) && !PlayerBuffs.Barrage.IsActive && !TargetDebuffs.FreezingMark.IsActive && !PlayerBuffs.FreezingMark.IsActive && Skills.FreezingMark.CanUse()) {
            return new RotationAction(Skills.FreezingMark, "!Buff_FreezingMark", Skills.GetKey(Skills.FreezingMark), Skills.FreezingMark.CastTimeMS);
        }
        // TORNADO SHOT
        if (Targets.IsNearbyCursorAllowed(profileSettings.TornadoShot) && !PlayerBuffs.Barrage.IsActive && CanCastTornado() ) {
            return new RotationAction(Skills.TornadoShot, "!ActiveTornado", Skills.GetKey(Skills.TornadoShot), Skills.TornadoShot.CastTimeMS);
        }
        // FREEZING SALVO
        if (Targets.IsTargetValid(profileSettings.FreezingSalvo) && !PlayerBuffs.Barrage.IsActive && !TargetDebuffs.Frozen.IsActive && Skills.FreezingSalvo.CanUse() && PlayerBuffs.FreezingSalvo.Charges > 8) {
            return new RotationAction(Skills.FreezingSalvo, "!Debuff_Frozen", Skills.GetKey(Skills.FreezingSalvo), Skills.FreezingSalvo.CastTimeMS);
        }
        // LIGHTNING RODS
        if (Targets.IsNearbyCursorAllowed(profileSettings.LightningRod) && Skills.LightningRod.CanUse()) {
            // BARRAGE
            if (!PlayerBuffs.Barrage.IsActive && Skills.Barrage.CanUse()) {
                return new RotationAction(Skills.Barrage, "!Buff_Barrage", Skills.GetKey(Skills.Barrage), Skills.Barrage.CastTimeMS);
            }
            // BARRAGED LIGHTNING ROD
            if (PlayerBuffs.Barrage.IsActive && ActiveRodCount < profileSettings.BarragedRodRequiredCount) {
                return new RotationAction(Skills.LightningRod, "Deploy Barrage Rods", Skills.GetKey(Skills.LightningRod), Skills.LightningRod.CastTimeMS);
            }
            // LIGHTNING ROD
            if (ActiveRodCount < profileSettings.RodRequiredCount) {
                return new RotationAction(Skills.LightningRod, "Deploy Normal Rods", Skills.GetKey(Skills.LightningRod), Skills.LightningRod.CastTimeMS);
            }
        }
        // BARRAGE + ICE TIPPED + ICE SHOT
        if (Targets.IsNearbyCursorAllowed(profileSettings.BarrageIceTipped) && !PlayerBuffs.Barrage.IsActive && PlayerBuffs.IceTip.IsActive && Skills.IceShot.CanUse() && Skills.Barrage.CanUse()) {
            return new RotationAction(Skills.Barrage, "!Buff_Barrage && Buff_IceTip", Skills.GetKey(Skills.Barrage), Skills.Barrage.CastTimeMS);
        }
        // BARRAGE + ICE SHOT
        if (Targets.IsNearbyCursorAllowed(profileSettings.BarrageIceShot) && !PlayerBuffs.Barrage.IsActive && Skills.IceShot.CanUse() && Skills.Barrage.CanUse()) {
            return new RotationAction(Skills.Barrage, "!Buff_Barrage", Skills.GetKey(Skills.Barrage), Skills.Barrage.CastTimeMS);
        }
        // LIGHTNING ARROW
        if (HasTargetInCursorRange(profileSettings.LigntningArrow_CheckForTarget) && Skills.LightningArrow.CanUse()) {
            return new RotationAction(Skills.LightningArrow, "", Skills.GetKey(Skills.LightningArrow), ActionBehavior.KeyHold, keyholdLockout);
        }
        // ICE SHOT
        if (HasTargetInCursorRange(profileSettings.IceShot_CheckForTarget) && Skills.IceShot.CanUse()) {
            return new RotationAction(Skills.IceShot, "", Skills.GetKey(Skills.IceShot), ActionBehavior.KeyHold, keyholdLockout);
        }
        // BOW SHOT
        if (HasTargetInCursorRange(profileSettings.BowShot_CheckForTarget) && Skills.BowShot.CanUse()) {
            return new RotationAction(Skills.BowShot, "", Skills.GetKey(Skills.BowShot), ActionBehavior.KeyHold, keyholdLockout);
        }



        return null;
    }

}

       
