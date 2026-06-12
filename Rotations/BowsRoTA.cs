using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Helpers;
using ImGuiNET;
using Newtonsoft.Json.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using static DieselExileTools.ExileCore2.DXT.Tooltip;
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
    private void DrawSkillCheckbox(string id, ref bool value, string label, string description) {
        ImGui.Checkbox(id, ref value);
        ImGui.SameLine();
        ImGui.TextColored(DXTC.Colors.TextYellow.ToImguiVec4(), label);
        ImGui.SameLine();
        ImGui.TextColored(DXTC.Colors.Text.ToImguiVec4(), description);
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
                ImGui.Text("Draw a circle around the cursor showing the monster targeting radius.");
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

                DrawSkillTargetRow($"{prefix}_TornadoShot", profile.TornadoShot, "Tornado Shot:", "Use Tornado Shot when a selected target type is near the cursor.");

                DrawSkillTargetRow($"{prefix}_FreezingSalvo", profile.FreezingSalvo, "Freezing Salvo:", "Use Freezing Salvo when a selected target type is not frozen and salvo has more than 8 seals.");
                DrawSkillTargetRow($"{prefix}_LightningRod", profile.LightningRod, "Lightning Rod:", "Deploy Lightning Rods when a selected target type is range of cursor (uses Barrage to empower them when available)");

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
            Graphics.DrawCircleInWorld(cursorWorldPos, Settings.TargetCursorRadius * 11f, Color.Yellow);
        }
        if (Settings.RodCursorRadiusTest) {
            var cursorGridPos = GameController?.IngameState?.ServerData?.WorldMousePosition;
            if (cursorGridPos == null) return;

            var cursorWorldPos = new Vector3(cursorGridPos.Value.X, cursorGridPos.Value.Y, player.Pos.Z);
            Graphics.DrawCircleInWorld(cursorWorldPos, Settings.RodCursorRadius * 11f, Color.Blue);
        }
    }

    //~~~~~| ROTATION |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private class Skill {
        public string Name { get; set; } = "";
        public string ID { get; set; } = "";
        public int PreferredWeaponSet { get; set; } = 0;
        public bool CanBeUsed { get; set; } = false;
        public int CastTime { get; set; } = 0;
        public Skill(string name, string id, int preferredWeaponSet = 0) { Name = name; ID = id; PreferredWeaponSet = preferredWeaponSet; }
        public void Reset() {
            CanBeUsed = false;
            CastTime = 0;
        }
        public void Set(ActorSkill skill) {
            CanBeUsed = skill.CanBeUsed;
            CastTime = (int)skill.CastTime.TotalMilliseconds;
        }
    }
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
    }
    private struct Targets {
        private bool _targetExists;
        private MonsterRarity _targetRarity;


        // RANGE (Everything else)
        private int _normalCount;
        private int _magicCount;
        private int _rareCount;
        private int _uniqueCount;

        public void Reset() {
            _targetExists = false;
            _targetRarity = MonsterRarity.White;
            _normalCount = 0;
            _magicCount = 0;
            _rareCount = 0;
            _uniqueCount = 0;
        }

        public void UpdateTarget(MonsterRarity rarity) {
            _targetExists = true;
            _targetRarity = rarity;
        }

        public void UpdateNearby(MonsterRarity rarity) {
            switch (rarity) {
                case MonsterRarity.White: _normalCount++; break;
                case MonsterRarity.Magic: _magicCount++; break;
                case MonsterRarity.Rare: _rareCount++; break;
                case MonsterRarity.Unique: _uniqueCount++; break;
            }
        }

        public bool IsTargetAllowed(RaritySettings settings) {
            if (!_targetExists) return false;

            return _targetRarity switch {
                MonsterRarity.White => settings.Normal,
                MonsterRarity.Magic => settings.Magic,
                MonsterRarity.Rare => settings.Rare,
                MonsterRarity.Unique => settings.Unique,
                _ => false
            };
        }

        public bool IsNearbyAllowed(RaritySettings settings) {
            if (_normalCount > 0 && settings.Normal) return true;
            if (_magicCount > 0 && settings.Magic) return true;
            if (_rareCount > 0 && settings.Rare) return true;
            if (_uniqueCount > 0 && settings.Unique) return true;
            return false;
        }

        // Properties
        public bool TargetExists => _targetExists;
        public bool TargetIsRareOrHigher => _targetExists && _targetRarity >= MonsterRarity.Rare;
        public bool TargetIsRare => _targetExists && _targetRarity == MonsterRarity.Rare;
        public bool TargetIsUnique => _targetExists && _targetRarity == MonsterRarity.Unique;

        public int InRangeCount => _normalCount + _magicCount + _rareCount + _uniqueCount;
        public bool RareOrHigher_InRange => (_rareCount + _uniqueCount) > 0;
        public bool Unique_InRange => _uniqueCount > 0;

    }

    private class RotationSnapshot {
        private readonly Dictionary<FieldInfo, object> _defaults;
        private readonly Dictionary<string, Skill> _skillById;
        private readonly Dictionary<string, Buff> _buffById;
        private static readonly HashSet<string> _targetRadiusFixBossNames = new() {
            "Zalmarath, the Colossus",
        };

        public Buff Buff_Barrage = new("Barrage", "empower_barrage_visual");
        public Buff Buff_IceTip = new("Ice Tip", "shearing_bolts");
        public Buff Buff_FreezingMark = new("Freezing Mark", "freezing_mark_damage_buff");
        public Buff Buff_FreezingSalvo = new("Freezing Salvo", "skill_seals");

        public Buff Debuff_Frozen = new("Frozen", "frozen");
        public Buff Debuff_ElementalExposure = new("Elemental Exposure", "exposure_elemental");
        public Buff Debuff_FreezingMark = new("Freezing Mark", "freezing_mark");

        public Skill Skill_Barrage = new("Barrage", "BarragePlayer");
        public Skill Skill_Snipe = new("Snipe", "SnipePlayer");
        public Skill Skill_IceShot = new("Ice Shot", "IceShotPlayer");
        public Skill Skill_LightningRod = new("Lightning Rod", "LightningRodPlayer");
        public Skill Skill_FrostBomb = new("Frost Bomb", "FrostBombPlayer");
        public Skill Skill_IceTipArrow = new("Ice Tipped Arrows", "IceTippedArrowsPlayer");
        public Skill Skill_FreezingSalvo = new("Freezing Salvo", "FreezingSalvoPlayer");
        public Skill Skill_LightningArrow = new("Lightning Arrow", "LightningArrowPlayer");
        public Skill Skill_FreezingMark = new("Freezing Mark", "FreezingMarkPlayer", 1);
        public Skill Skill_TornadoShot = new("Tornado Shot", "TornadoShotPlayer");

        public int ActiveRodCount = 0;
        public bool ActiveTornado = false;

        public Targets Targets = new();

        public RotationSnapshot() {
            var fields = GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);

            _defaults = fields
                .Where(f => f.FieldType.IsPrimitive || f.FieldType == typeof(string))
                .ToDictionary(f => f, f => f.GetValue(this)!);

            _skillById = fields
                .Where(f => f.FieldType == typeof(Skill))
                .Select(f => f.GetValue(this) as Skill)
                .OfType<Skill>()
                .ToDictionary(s => s.ID);

            _buffById = fields
                .Where(f => f.FieldType == typeof(Buff))
                .Select(f => f.GetValue(this) as Buff)
                .OfType<Buff>()
                .ToDictionary(b => b.ID);
        }

        public void SnapshotSkills(Actor playerActor) {
            foreach (var skill in playerActor.ActorSkills) {
                if (!_skillById.TryGetValue(skill.Name, out var s)) continue;
                // preferred set and it can be used, always take it
                if (skill.WeaponSetBinding == s.PreferredWeaponSet && skill.CanBeUsed) s.Set(skill);
                // fallback - only write if no usable result
                else if (!s.CanBeUsed) s.Set(skill);
            }
        }
        public void snapshotPlayerBuffs(Entity player) {
            foreach (var buff in player.Buffs) {
                if (_buffById.TryGetValue(buff.Name, out var b)) b.Set(buff);
            }
        }

        public void SnapshotEntities(GameController gameController, DefaultSettings settings) {
            var entities = gameController.Entities;
            var cursorGridPos = gameController.IngameState.ServerData.WorldMousePosition.WorldToGrid();

            bool checkRods = Skill_LightningRod.CanBeUsed;
            bool checkTornados = Skill_TornadoShot.CanBeUsed;

            foreach (var entity in entities) {
                if (entity == null || !entity.IsValid) continue;

                if (entity.Type == EntityType.Monster) {
                    if (entity.IsDead || entity.IsHidden || !entity.IsHostile) continue;

                    float distance = Vector2.Distance(entity.GridPos, cursorGridPos);
                    float targetRadius = _targetRadiusFixBossNames.Contains(entity.RenderName) ? 40 : settings.TargetCursorRadius;

                    if (distance > targetRadius) continue;
                    Targets.UpdateNearby(entity.Rarity);

                    bool isTargetted = entity.GetComponent<Targetable>().isTargeted;

                    if (isTargetted) {
                        Targets.UpdateTarget(entity.Rarity);

                        if (Targets.TargetIsRareOrHigher) {
                            foreach (var buff in entity.Buffs) {
                                if (buff.Name == Debuff_FreezingMark.ID) {
                                    Debuff_FreezingMark.Set(buff);
                                    continue;
                                }
                                if (_buffById.TryGetValue(buff.Name, out var b)) b.Set(buff);
                            }
                        }
                    }
                    continue;
                }

                // Tornado/Rod logic remains separate
                if (!ActiveTornado && checkTornados && entity.Type == EntityType.MiscellaneousObjects &&
                    entity.Path == "Metadata/MiscellaneousObjects/TornadoShotTornado" &&
                    Vector2.Distance(entity.GridPos, cursorGridPos) <= settings.TornadoCursorRadius) {
                    ActiveTornado = true;
                }

                if (checkRods && entity.Type == EntityType.MiscellaneousObjects &&
                    entity.Path.Contains("LightningRod") &&
                    Vector2.Distance(entity.GridPos, cursorGridPos) <= settings.RodCursorRadius) {
                    ActiveRodCount++;
                }
            }
        }



        public void Monitor() {
            foreach (var skill in _skillById.Values) {
                DBug.Monitor("Skills", skill.Name, skill.CanBeUsed);
                DBug.Monitor("Skills", skill.Name + ", CastTime(ms):", skill.CastTime);
            }
            foreach (var buff in _buffById.Values) {
                DBug.Monitor("Buffs", buff.Name, buff.IsActive);
                DBug.Monitor("Buffs", buff.Name + ", Duration:", buff.Duration);
                DBug.Monitor("Buffs", buff.Name + ", Charges:", buff.Charges);
            }

            DBug.Monitor("Targets", ".TargetExists", Targets.TargetExists);
            DBug.Monitor("Targets", ".TargetIsRareOrHigher", Targets.TargetIsRareOrHigher);
            DBug.Monitor("Targets", ".TargetIsRare", Targets.TargetIsRare);
            DBug.Monitor("Targets", ".TargetIsUnique", Targets.TargetIsUnique);
            DBug.Monitor("Targets", ".InRangeCount", Targets.InRangeCount);
            DBug.Monitor("Targets", ".RareOrHigher_InRange", Targets.RareOrHigher_InRange);
            DBug.Monitor("Targets", ".Unique_InRange", Targets.Unique_InRange);

            DBug.Monitor("Deploments", "ActiveTornado", ActiveTornado);
            DBug.Monitor("Deploments", "ActiveRodCount", ActiveRodCount);

        }
        public void Reset() {
            foreach (var (field, val) in _defaults) field.SetValue(this, val);
            foreach (var skill in _skillById.Values) skill.Reset();
            foreach (var buff in _buffById.Values) buff.Reset();
            Targets.Reset();
        }

    }
    private RotationSnapshot SS = new RotationSnapshot();

    public bool IsTargetAllowed(MonsterRarity rarity, bool normal, bool magic, bool rare, bool unique) {
        return rarity switch {
            MonsterRarity.White => normal,
            MonsterRarity.Magic => magic,
            MonsterRarity.Rare => rare,
            MonsterRarity.Unique => unique,
            _ => false
        };
    }

    public override RotationAction GetNextAction() {
        if (GameController == null) return null;

        var player = GameController.Player;
        if (!player.TryGetComponent<Actor>(out var player_actor)) return null;

        // SNIPE CHECKING
        if (player_actor.Animation == AnimationE.SnipeChannel) {
            // SNIPE Release
            if (player_actor.AnimationController.CurrentAnimationStage > 20) return new RotationAction(SS.Skill_Snipe.Name, "Release Snipe", Settings.Snipe_Key, ActionBehavior.KeyRelease, 200);
            // Snipe Hold
            return new RotationAction(SS.Skill_Snipe.Name, "Holding Snipe", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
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
        SS.Reset();
        SS.SnapshotSkills(player_actor);
        SS.snapshotPlayerBuffs(player);
        SS.SnapshotEntities(GameController, Settings);
        if (PluginSettings.DXT.DBug.ShowMonitor) SS.Monitor();
        // SNIPE TEST
        if (Settings.SnipeTest) {
            // BARRAGE 
            if (!SS.Buff_Barrage.IsActive && SS.Skill_Snipe.CanBeUsed && SS.Skill_Barrage.CanBeUsed) {
                return new RotationAction(SS.Skill_Barrage.Name, "SnipeTest: [Barrage] !buff_barrage", Settings.Barrage_Key, SS.Skill_Barrage.CastTime);
            }
            // SNIPE
            if (SS.Buff_Barrage.IsActive && SS.Skill_Snipe.CanBeUsed) {
                return new RotationAction(SS.Skill_Snipe.Name, $"SnipeTest: [Snipe] buff_barrage, cast time: {SS.Skill_Snipe.CastTime}", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
            }
            if (!SS.Skill_Barrage.CanBeUsed && SS.Skill_Snipe.CanBeUsed) {
                return new RotationAction(SS.Skill_Snipe.Name, $"SnipeTest: [Snipe] cast time: {SS.Skill_Snipe.CastTime}", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
            }
            return null;
        }
        // ROTATION
        var profileSettings = Settings.Profiles[activeProfile];

        // BARRAGE+SNIPE
        if ( SS.Targets.IsTargetAllowed(profileSettings.BarrageSnipe) ) {
            if (SS.Debuff_Frozen.IsActive && !SS.Buff_Barrage.IsActive && SS.Skill_Snipe.CanBeUsed && SS.Skill_Barrage.CanBeUsed) {
                return new RotationAction(SS.Skill_Barrage.Name, "Debuff_Frozen && !Buff_Barrage", Settings.Barrage_Key, SS.Skill_Barrage.CastTime);
            }
            // SNIPE 
            if (SS.Debuff_Frozen.IsActive && SS.Buff_Barrage.IsActive && SS.Skill_Snipe.CanBeUsed) {
                return new RotationAction(SS.Skill_Snipe.Name, "Debuff_Frozen && Buff_Barrage", Settings.Snipe_Key, ActionBehavior.KeyHold, 50);
            }
        }
        // BARRAGE + ICE TIPPED + ICE SHOT
        if (SS.Targets.IsNearbyAllowed(profileSettings.BarrageIceTipped)) {
            // BARRAGE 
            if (!SS.Buff_Barrage.IsActive && SS.Buff_IceTip.IsActive && SS.Skill_IceShot.CanBeUsed && SS.Skill_Barrage.CanBeUsed) {
                return new RotationAction(SS.Skill_Barrage.Name, "!Buff_Barrage && Buff_IceTip", Settings.Barrage_Key, SS.Skill_Barrage.CastTime);
            }
            // ICE SHOT
            if (SS.Buff_Barrage.IsActive && SS.Buff_IceTip.IsActive && SS.Skill_IceShot.CanBeUsed) {
                return new RotationAction(SS.Skill_IceShot.Name, "Buff_Barrage && Buff_IceTip", Settings.Iceshot_Key, SS.Skill_IceShot.CastTime);
            }
        }
        // BARRAGE + ICE SHOT
        if (SS.Targets.IsNearbyAllowed(profileSettings.BarrageIceShot)) {
            // BARRAGE 
            if (!SS.Buff_Barrage.IsActive && SS.Skill_IceShot.CanBeUsed && SS.Skill_Barrage.CanBeUsed) {
                return new RotationAction(SS.Skill_Barrage.Name, "!Buff_Barrage && Buff_IceTip", Settings.Barrage_Key, SS.Skill_Barrage.CastTime);
            }
            // ICE SHOT
            if (SS.Buff_Barrage.IsActive && SS.Skill_IceShot.CanBeUsed) {
                return new RotationAction(SS.Skill_IceShot.Name, "Buff_Barrage && Buff_IceTip", Settings.Iceshot_Key, SS.Skill_IceShot.CastTime);
            }
        }
        // FROST BOMB
        if (SS.Targets.IsTargetAllowed(profileSettings.FrostBomb) && !SS.Debuff_ElementalExposure.IsActive && SS.Skill_FrostBomb.CanBeUsed) {
            return new RotationAction(SS.Skill_FrostBomb.Name, "!Debuff_ElementalExposure", Settings.FrostBomb_Key, SS.Skill_FrostBomb.CastTime);
        }
        // ICE TIPPED ARROWS
        if (SS.Targets.IsNearbyAllowed(profileSettings.IceTipped) && !SS.Buff_IceTip.IsActive && SS.Skill_IceTipArrow.CanBeUsed) {
            return new RotationAction(SS.Skill_IceTipArrow.Name, "!Buff_IceTip", Settings.IceTipArrow_Key, SS.Skill_IceTipArrow.CastTime);
        }
        // FREEZING MARK MONSTER DEBUFF
        if (SS.Targets.IsTargetAllowed(profileSettings.FreezingMark) && !SS.Debuff_FreezingMark.IsActive && SS.Skill_FreezingMark.CanBeUsed) {
            return new RotationAction(SS.Skill_FreezingMark.Name, "!Debuff_FreezingMark", Settings.FreezingMark_Key, SS.Skill_FreezingMark.CastTime);
        }
        // FREEZING MARK PLAYER BUFF
        if (SS.Targets.IsTargetAllowed(profileSettings.FreezingMarkBuff) && !SS.Debuff_FreezingMark.IsActive && !SS.Buff_FreezingMark.IsActive && SS.Skill_FreezingMark.CanBeUsed) {
            return new RotationAction(SS.Skill_FreezingMark.Name, "!Buff_FreezingMark", Settings.FreezingMark_Key, SS.Skill_FreezingMark.CastTime);
        }
        // TORNADO SHOT
        if (SS.Targets.IsNearbyAllowed(profileSettings.TornadoShot) && SS.Skill_TornadoShot.CanBeUsed && !SS.ActiveTornado) {
            return new RotationAction(SS.Skill_TornadoShot.Name, "!ActiveTornado", Settings.TornadoShot_Key, SS.Skill_TornadoShot.CastTime);
        }
        // FREEZING SALVO
        if (SS.Targets.IsTargetAllowed(profileSettings.FreezingSalvo) && !SS.Debuff_Frozen.IsActive && SS.Skill_FreezingSalvo.CanBeUsed && SS.Buff_FreezingSalvo.Charges > 8) {
            return new RotationAction(SS.Skill_FreezingSalvo.Name, "!Debuff_Frozen", Settings.FreezingSalvo_Key, SS.Skill_FreezingSalvo.CastTime);
        }
        // LIGHTNING RODS
        if (SS.Targets.IsNearbyAllowed(profileSettings.LightningRod) && SS.Skill_LightningRod.CanBeUsed) {
            // BARRAGE
            if (!SS.Buff_Barrage.IsActive && SS.Skill_Barrage.CanBeUsed) {
                return new RotationAction(SS.Skill_Barrage.Name, "!Buff_Barrage", Settings.Barrage_Key, SS.Skill_Barrage.CastTime);
            }
            // BARRAGED LIGHTNING ROD
            if (SS.Buff_Barrage.IsActive && SS.ActiveRodCount < profileSettings.BarragedRodRequiredCount) {
                return new RotationAction(SS.Skill_LightningRod.Name, "Deploy Barrage Rods", Settings.LightningRod_Key, SS.Skill_LightningRod.CastTime);
            }
            // LIGHTNING ROD
            if (SS.ActiveRodCount < profileSettings.RodRequiredCount) {
                return new RotationAction(SS.Skill_LightningRod.Name, "Deploy Normal Rods", Settings.LightningRod_Key, SS.Skill_LightningRod.CastTime);
            }
        }
        // LIGHTNING ARROW
        if (SS.Skill_LightningArrow.CanBeUsed) {
            return new RotationAction(SS.Skill_LightningArrow.Name, "filler", Settings.LightningArrow_Key, SS.Skill_LightningArrow.CastTime);
        }
        // ICE SHOT
        if (SS.Skill_IceShot.CanBeUsed) {
            return new RotationAction(SS.Skill_IceShot.Name, "filler", Settings.Iceshot_Key, SS.Skill_IceShot.CastTime);
        }

        return null;
    }

}