using DieselExileTools.Common;
using DieselExileTools.Common.Structs;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using ExileCore2.Shared.Helpers;
using Hexa.NET.ImGui;
using Microsoft.CodeAnalysis;
using MoreLinq.Extensions;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Keys = System.Windows.Forms.Keys;
using SColor = System.Drawing.Color;
using SVector2 = System.Numerics.Vector2;
using SVector4 = System.Numerics.Vector4;

namespace SkillFlow;

public class TwistRoTA_Rotation : RotationBase {
    public TwistRoTA_Rotation(Plugin plugin) : base(plugin) { }

    public static TwistRoTA_Rotation Instance { get; private set; }
    public override string Name => "Twister RoTA";
    public override string Author => "Diesel";
    public override string Description => "Gemling Twister, Caapign > End Game.";

    //~~~~~| INIT |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    public override void Initialize() {
        Instance = this;
        Settings.InitializeDefaults();    
    }

    //~~~~~| SETTINGS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    public class SkillSettings {
        public string ID;
        public Keys Key;
        public int WeaponSet = 0;
    }
    public class RaritySettings {
        public bool Normal;
        public bool Magic;
        public bool Rare;
        public bool Unique;
    }
    public class ProfileSettings {
        public bool SettingsOpen = true;

        public bool TwisterAutoAim = true;
        public RaritySettings FrostBomb = new() { Rare = true, Unique = true };
        public RaritySettings IceTipped = new() { Normal = true, Magic = true, Rare = true, Unique = true };
        public RaritySettings Barrage = new() { Magic = true, Rare = true, Unique = true };
        public RaritySettings FreezingMark = new() { Rare = true, Unique = true };
        public RaritySettings FreezingMarkBuff = new( ) { Magic = true, Rare = true, Unique = true };
        public RaritySettings FangsOfFrost = new() { Normal = true, Magic = true, Rare = true, Unique = true };
        public RaritySettings CullTheWeak = new() { Rare = true, Unique = true };
        public RaritySettings CullTheWeakThrill = new() {  };        

        public int SlashStacks = 3;

        public bool Crossbow_CheckForTarget = true;
    }
    public class RotationSettings {
        public bool RotationSettingsOpen = true;
        public bool SkillSettingsOpen = true;
        public bool BindMouseButtons = false;
        public bool LockBindings = false;        

        public int EnemyRadius = 90;
        public bool EnemyRadiusTest = false;
        public int ParryRadius = 25;
        public bool ParryRadiusTest = false;
        public int ClusterRadius = 25;
        public bool ClusterRadiusTest = false;

        public int TwisterClusterDensity = 5;        

        public Keys Profile1_Key = Keys.F13;
        public Keys Profile2_Key = Keys.F14;
        public Keys Profile3_Key = Keys.F15;
        public Keys DodgeRoll_Key = Keys.F16;

        public Keys Game_DodgeRoll_Key = Keys.Space;
        public Keys Game_WeaponSwap_Key = Keys.X;

        public Keys Parry_Key = Keys.RButton;

        public bool BannerBar_Move = true;
        public Vector2 BannerBar_Pos = new(200, 200);
        public int BannerBar_Width = 200;
        public int BannerBar_Height = 20;
        public int BannerBarText_padding = 5;
        public SColor BannerBar_BG_Color = SColor.FromArgb(0, 0, 0);
        public SColor BannerBar_FG_Color = SColor.FromArgb(100, 100, 100);

        public List<SkillSettings> Skills { get; set; } = new();
        public List<ProfileSettings> Profiles { get; set; } = new();

        public void InitializeDefaults() {
            // SKILLS
            foreach (var skill in TwistRoTA_Rotation.PlayerSkills.ByID.Values) {
                var setting = Skills.FirstOrDefault(s => s.ID == skill.ID);

                if (setting == null) {
                    setting = new SkillSettings { ID = skill.ID, Key = skill.DefaultKey, WeaponSet = skill.DefaultWeaponSet };
                    Skills.Add(setting);
                    DBug.Log($"Added missing skill setting for '{skill.ID}' (default key {skill.DefaultKey}).", false);
                }
                skill.BindSettings(setting);
            }
            // PROFILES
            Profiles ??= new List<ProfileSettings>();
            for (int i = Profiles.Count; i < 3; i++) {
                Profiles.Add(new ProfileSettings());
            }           
        }   
    }
    
    public RotationSettings Settings = new();

    //~~~~~| USER INTERFACE |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private SColor _labelColor = DXTC.Colors.Text;
    private static SColor _labelYellowColor = DXTC.Colors.TextYellow;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private void _DrawHotkey(string name, ref Keys key) {
        DXT.Button.Draw("##" + name, new DXT.Button.Options {
            Label = $"{key.ToString()} ",
            Width = 100,
            Height = 22,
        });
        if (ImGui.IsItemHovered()) {
            if (!Settings.LockBindings) {
                ImGui.SetTooltip("Hover and press ANY key to bind it instantly!");
                var io = ImGui.GetIO();
                for (int i = 1; i < 255; i++) {
                    if ((GetAsyncKeyState(i) & 0x8000) != 0) {
                        if ((i == 1 || i == 2) && !Settings.BindMouseButtons) continue;
                        key = (Keys)i;
                        break;
                    }
                }
            }
            else {
                ImGui.SetTooltip("Key bindings are locked. Uncheck 'Lock Bindings' to change them.");
            }
        }
    }
    private void DrawSkillHotkey(string name, ref Keys key, bool onSkillbar) {

        _DrawHotkey(name, ref key);

        ImGui.SameLine();

        if (onSkillbar) {
            ImGui.TextColored(_labelYellowColor.ToVector4(), name);
        }
        else {
            ImGui.TextColored(_labelColor.ToVector4(), name);
        }
    }
    private void DrawSkilllHotkey(string name, ref Keys key, ref int weaponSet, bool onSkillbar) {

        _DrawHotkey(name, ref key);

        ImGui.SameLine();

        DXT.Select.Draw($"{name}WeaponSet", ref weaponSet, new DXT.Select.Options { Width = 100, Height = 22, Items = ["Weapon 1", "Weapon 2"] });

        ImGui.SameLine();

        if (onSkillbar) {
            ImGui.TextColored(_labelYellowColor.ToVector4(), name);
        }
        else {
            ImGui.TextColored(_labelColor.ToVector4(), name);
        }
    }
    private void DrawHotkey(string name, string desc, ref Keys key) {

        _DrawHotkey(name, ref key);
   
        ImGui.SameLine();

        if (!string.IsNullOrEmpty(desc)) {
            ImGui.TextColored(_labelColor.ToVector4(), $"{name}: {desc}");
        }
        else {
            ImGui.TextColored(_labelColor.ToVector4(), name);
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


            DXT.Slider.Draw("EnemyRadius", ref Settings.EnemyRadius, new DXT.Slider.Options { Min = 10, Max = 200, Width = 100 });
            ImGui.SameLine();
            DXT.Checkbox.Draw("EnemyRadiusTest", ref Settings.EnemyRadiusTest, new DXT.Checkbox.Options { Tooltip = DXT.Tooltip.BasicOptions("Draw Circle"), Label = "Enemies Nearby Radius" });

            DXT.Slider.Draw("ParryRadius", ref Settings.ParryRadius, new DXT.Slider.Options { Min = 10, Max = 50, Width = 100 });
            ImGui.SameLine();
            DXT.Checkbox.Draw("ParryRadiusTest", ref Settings.ParryRadiusTest, new DXT.Checkbox.Options { Tooltip = DXT.Tooltip.BasicOptions("Draw Circle"), Label = "Parry Radius" });

            DXT.Slider.Draw("ClusterRadius", ref Settings.ClusterRadius, new DXT.Slider.Options { Min = 10, Max = 50, Width = 100 });
            ImGui.SameLine();
            DXT.Checkbox.Draw("ClusterRadiusTest", ref Settings.ClusterRadiusTest, new DXT.Checkbox.Options { Tooltip = DXT.Tooltip.BasicOptions("Draw Circle"), Label = "Cluster Radius" });

            DXT.Slider.Draw("TwisterClusterDensity", ref Settings.TwisterClusterDensity, new DXT.Slider.Options { Min = 1, Max = 10, Width = 100 });
            ImGui.SameLine();
            ImGui.Text("Twister Minimum Target Cluster Count");

            ImGui.Unindent();
        }

        if (DXT.CollapsingHeader("Skill Settings", ref Settings.SkillSettingsOpen)) {
            ImGui.Indent();

            ImGui.Checkbox("Allow Mouse Button Binding", ref Settings.BindMouseButtons);
            ImGui.Checkbox("Lock Bindings", ref Settings.LockBindings);

            ImGui.Separator();
            DrawHotkey("Profile 1", "", ref Settings.Profile1_Key);
            DrawHotkey("Profile 2", "", ref Settings.Profile2_Key);
            DrawHotkey("Profile 3", "", ref Settings.Profile3_Key);
            
            ImGui.Separator();
            DrawHotkey("Parry Override", "Hold while running a profile to parry", ref Settings.Parry_Key);

            ImGui.Separator();
            DrawHotkey("Talisman DodgeRoll", "Doubleclick for wherewolf then hold down to dodgeroll without going into a sprint.", ref Settings.DodgeRoll_Key);

            ImGui.Separator();
            ImGui.TextColored(_labelColor.ToVector4(), "These binds must match your PoE2 skill bar binds. Yellow skills are on the skillbar.");
            ImGui.TextColored(_labelColor.ToVector4(), "**Make sure your skills are set to the correct weapon set in game or they will not work!");

            PlayerSkills.Snapshot(false);
            foreach (var skillSetting in Settings.Skills) {
                var skill = PlayerSkills.GetSkill(skillSetting.ID);
                if (skill == null) continue;

                if (skill.WeaponSet > -1) {
                    if (skillSetting.WeaponSet > 1) skillSetting.WeaponSet = 1;
                    DrawSkilllHotkey(skill.Name, ref skillSetting.Key, ref skillSetting.WeaponSet, skill.IsOnSkillBar);
                }
                else {
                    DrawSkillHotkey(skill.Name, ref skillSetting.Key, skill.IsOnSkillBar);
                }
            }

            ImGui.Separator();
            DrawSkillHotkey("Dodge Roll", ref Settings.Game_DodgeRoll_Key, false);
            DrawSkillHotkey("Weapon Swap", ref Settings.Game_WeaponSwap_Key, false);

            ImGui.Unindent();
        }

        for (int i = 0; i < Settings.Profiles.Count; i++) {
         
            var profile = Settings.Profiles[i];

            string prefix = $"##Profile{i + 1}";
            if (DXT.CollapsingHeader($"Profile {i + 1} Settings", ref profile.SettingsOpen)) {
                ImGui.Indent();

                ImGui.Checkbox("Auto Aim Twister", ref profile.TwisterAutoAim);

                DrawSkillTargetRow($"{prefix}FangsOfFrost", profile.FangsOfFrost, "Fangs Of Frost:", "Auto aim Fangs of Frost after a succesful parry.");
                //DrawSkillTargetRow($"{prefix}CullTheWeakThrill", profile.CullTheWeakThrill, "Cull The Weak:", "Auto aim Cull The Weak if missing thrill of the kill buff!. dont use this if your not using thrill of the kill support!");
                DrawSkillTargetRow($"{prefix}CullTheWeak", profile.CullTheWeak, "Cull The Weak:", "Auto aim Cull The Weak");
                DrawSkillTargetRow($"{prefix}FrostBomb", profile.FrostBomb, "Frost Bomb:", "Auto Aim Frost bomb");
                DrawSkillTargetRow($"{prefix}IceTipped", profile.IceTipped, "Ice Tipped Arrows:", "Use Ice Tipped Arrows if the buff is not active.");
                DrawSkillTargetRow($"{prefix}Barrage", profile.Barrage, "Barrage:", "Use Barrage if the buff is not active.");
                DrawSkillTargetRow($"{prefix}FreezingMark", profile.FreezingMark, "Freezing Mark:", "Auto Aim Freezing Mark");
                DrawSkillTargetRow($"{prefix}FreezingMarkBuff", profile.FreezingMarkBuff, "Freezing Mark Buff:", "Auto Aim Freezing Mark if player buff is not active.");

                DXT.Slider.Draw($"{prefix}SlashStacks", ref profile.SlashStacks, new DXT.Slider.Options { Min = 1, Max = 3, Width = 100}); ImGui.SameLine(); ImGui.Text("minimum Whirling Slash Stacks to use twister");

                ImGui.Unindent();
            }
        }

    }

    //~~~~~| RENDER |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    public override void Render() {
        var player = GameController?.Player;
        if (player == null) return;

        if (Settings.ClusterRadiusTest) {
            var cursorGridPos = GameController?.IngameState?.ServerData?.WorldMousePosition;
            if (cursorGridPos == null) return;        
            var cursorWorldPos = new Vector3(cursorGridPos.Value.X, cursorGridPos.Value.Y, player.Pos.Z);
            Graphics.DrawCircleInWorld(cursorWorldPos, Settings.ClusterRadius * 11f, Color.Yellow, 1, 32);
        }
        if (Settings.EnemyRadiusTest) {
            Graphics.DrawCircleInWorld(player.Pos, Settings.EnemyRadius * 11f, Color.Yellow, 1, 32);
        }
        if (Settings.ParryRadiusTest) {
            Graphics.DrawCircleInWorld(player.Pos, Settings.ParryRadius * 11f, Color.Red, 1, 32);
        }

    }

    private bool _BannerBar_active = false;
    public void Reset_BannerBar() {
        _BannerBar_active = false;
    }
    public void Update_BannerBar() {
        var player = GameController?.Player;
        if (player == null || !player.TryGetComponent<Actor>(out var player_actor)) {
            Reset_BannerBar();
            return;
        }
        var skill = player_actor.ActorSkills.Find(s => s.Name == "WinterOrb");

    }
    public void Render_BannerBar() {
        Update_BannerBar();
        //DBug.Monitor("WinterOrb_bar", "_winterorb_channelStart", _winterorb_channelStart);
        //DBug.Monitor("WinterOrb_bar", "_winterorb_maxFocus", _winterorb_maxFocus);
        //DBug.Monitor("WinterOrb_bar", "_winterorb_timeLeftPCT", _winterorb_timeLeftPCT);
        //DBug.Monitor("WinterOrb_bar", "_winterorb_displayText", _winterorb_displayText);

        var barRect = new Rect(Settings.BannerBar_Pos, Settings.BannerBar_Width, Settings.BannerBar_Height);


        //if (_winterorb_timeLeftPCT > 0) {
        //    var textWidth = Graphics.MeasureText(_winterorb_displayText).X;
        //    var textPos = new Vector2(
        //        barRect.Center.X - (textWidth / 2f),
        //        barRect.TopLeft.Y + Settings.WinterOrbBarText_padding
        //    );
        //
        //    var barFillRect = new Rect(barRect.Left, barRect.Top, barRect.Left + (int)((barRect.Width) * _winterorb_timeLeftPCT), barRect.Bottom);
        //    Graphics.DrawBox(barRect.TopLeft, barRect.BottomRight, Settings.WinterOrbBar_BG_Color.ToSharpDx());
        //    var fillColor = _winterorb_maxFocus ? Settings.WinterOrbBar_FGFocus_Color.ToSharpDx() : Settings.WinterOrbBar_FG_Color.ToSharpDx();
        //    Graphics.DrawBox(barFillRect.TopLeft, barFillRect.BottomRight, fillColor);
        //    Graphics.DrawText(_winterorb_displayText, textPos, SColor.White.ToSharpDx());
        //
        //}
        //if (Settings.BannerBar_Move) {
        //    if (_winterorb_timeLeftPCT <= 0) {
        //        Graphics.DrawBox(barRect.TopLeft, barRect.BottomRight, Settings.BannerBar_BG_Color.ToSharpDx());
        //        var text = "Winter Orb Bar Mover";
        //        var textWidth = Graphics.MeasureText(text).X;
        //        var textPos = new Vector2(
        //            barRect.Center.X - (textWidth / 2f),
        //            barRect.TopLeft.Y + Settings.WinterOrbBarText_padding
        //        );
        //        Graphics.DrawText(text, textPos, SColor.White.ToSharpDx());
        //    }
        //    var mousePos = new SVector2(GameController.IngameState.MousePosX, GameController.IngameState.MousePosY);
        //    bool isHovering = barRect.Contains(mousePos);
        //    if (isHovering && DXT.Mouse.IsLeftButtonDown() && !_winterorb_isDragging) {
        //        _winterorb_isDragging = true;
        //        _winterorb_dragOffset = new SVector2(
        //            mousePos.X - Settings.WinterOrbBar_Pos.X,
        //            mousePos.Y - Settings.WinterOrbBar_Pos.Y
        //        );
        //    }
        //    if (_winterorb_isDragging) {
        //        if (DXT.Mouse.IsLeftButtonDown()) {
        //            Settings.WinterOrbBar_Pos.X = (int)(mousePos.X - _winterorb_dragOffset.X);
        //            Settings.WinterOrbBar_Pos.Y = (int)(mousePos.Y - _winterorb_dragOffset.Y);
        //        }
        //        else {
        //            _winterorb_isDragging = false;
        //        }
        //    }
        //}
    }

    //~~~~~| SNAPSHOT BUFFS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private class Buff {
        public string Name { get; set; } = "";
        public string ID { get; set; } = "";
        public bool IsActive { get; set; } = false;
        public float Duration { get; set; } = 0;
        public int Charges { get; set; } = 0;
        public int FlaskSlot { get; set; } = 0;
        public Buff(string name, string id) { Name = name; ID = id; }
        public void Reset() {
            IsActive = false;
            Charges = 0;
            FlaskSlot = 0;
            Duration = 0;
        }
        public void Set(ExileCore2.PoEMemory.Components.Buff buff) {
            IsActive = true;
            Charges = buff.BuffCharges;
            FlaskSlot = buff.FlaskSlot;
            Duration = buff.Timer;
        }
        public void Monitor(string type) {
            DBug.Monitor(type, Name + " .IsActive:", IsActive);
            DBug.Monitor("PlayerBuffs", Name + " .Duration:", Duration);
            DBug.Monitor("PlayerBuffs", Name + " .Charges:", Charges);
            DBug.Monitor("PlayerBuffs", Name + " .FlaskSlot?:", FlaskSlot);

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
    private static class CursorDebuffs {
        private static readonly IReadOnlyDictionary<string, Buff> _byId;

        public static readonly Buff FreezingMark = new("Freezing Mark", "freezing_mark");

        static CursorDebuffs() {
            _byId = typeof(CursorDebuffs)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Buff))
                .Select(f => (Buff)f.GetValue(null)!)
                .ToDictionary(s => s.ID);
        }

        public static void Reset() {
            foreach (var buff in _byId.Values) buff.Reset();
        }

        public static void Monitor() {
            foreach (var buff in _byId.Values) buff.Monitor("CursorDebuffs");
        }

        public static void SnapshotDebuff(ExileCore2.PoEMemory.Components.Buff debuff) {
            if (_byId.TryGetValue(debuff.Name, out var b)) b.Set(debuff);
        }
    }

    //~~~~~| SNAPSHOT SKILLS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private class Skill : RotationSkillBase {
        private SkillSettings _settings;
        internal void BindSettings(SkillSettings settings) => _settings = settings;

        public Keys DefaultKey { get; } = Keys.None;
        public override Keys Key => _settings?.Key ?? DefaultKey;

        public readonly int DefaultWeaponSet = -1;
        public int WeaponSet => DefaultWeaponSet == -1 ? -1 : _settings.WeaponSet;

        public Skill(string name, string id, Keys key, int weaponSet) : base(name, id) {
            DefaultKey = key;
            DefaultWeaponSet = weaponSet;
        }

        public Skill(string name, string id, Keys key) : base(name, id) {
            DefaultKey = key;
        }

    }
    private static class PlayerSkills {
        public static readonly IReadOnlyDictionary<string, Skill> ByID;

        // MY SKILLBAR ROW 1
        public static readonly Skill FangsOfFrost = new("Fangs Of Frost", "FangsOfFrostPlayer", Keys.Q);
        // Keys.E
        public static readonly Skill FrostBomb = new("Frost Bomb", "FrostBombPlayer", Keys.R);
        public static readonly Skill Parry = new("Parry", "ParryPlayer", Keys.T);
        public static readonly Skill Twister = new("Twister", "TwisterPlayer", Keys.F);

        // MY SKILLBAR ROW 2
        public static readonly Skill WhirlingSlash = new("Whirling Slash", "WhirlingSlashPlayer", Keys.V);
        public static readonly Skill IceTipArrow = new("Ice Tipped Arrows", "IceTippedArrowsPlayer", Keys.B);
        public static readonly Skill Barrage = new("Barrage", "BarragePlayer", Keys.N);
        public static readonly Skill FreezingMark = new("Freezing Mark", "FreezingMarkPlayer", Keys.M);
        public static readonly Skill CullTheWeak = new("Cull The Weak", "CullTheWeakPlayer", Keys.Oemcomma);

        //public static readonly Skill MeleeSpearOffHand = new("Melee Spear", "MeleeSpearOffHandPlayer", Keys.V, 0);
        //public static readonly Skill MeleeSpear = new("Melee Spear", "MeleeSpearPlayer", Keys.V, 0);
        //public static readonly Skill WolfShred = new("Wolf Shred", "WolfShredPlayer", Keys.None, 1);    

        static PlayerSkills() {
            ByID = typeof(PlayerSkills)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(Skill))
                .Select(f => (Skill)f.GetValue(null)!)
                .ToDictionary(s => s.ID);
        }
        public static Skill? GetSkill(string id) {
            ByID.TryGetValue(id, out var skill);
            return skill;
        }

        public static void Snapshot(bool monitor) {
            var player = Instance.GameController.Player;
            if (!player.TryGetComponent<Actor>(out var playerActor)) return;
            if (!player.TryGetComponent<Life>(out var playerLife)) return;

            Snapshot(playerActor, playerLife, monitor);
        }

        public static void Snapshot(Actor playerActor, Life playerLife, bool monitor) {
            foreach (var skill in ByID.Values) skill.Reset();

            foreach (var playerSkill in playerActor.ActorSkills) {
                if (!ByID.TryGetValue(playerSkill.Name, out var skill)) continue;

                if (skill.WeaponSet > -1) {
                    if (playerSkill.WeaponSetBinding == skill.WeaponSet) skill.SnapShot(playerSkill, playerLife);
                }
                else // handled by the game if a weaponset has been set in game there will only be one skill with that name in the actor skills list, care with reservation skils as they dont respect this but we should never be binding them 
                    skill.SnapShot(playerSkill, playerLife);
            }

            if (monitor) {
                foreach (var skill in ByID.Values) {
                    DBug.Monitor($"Skill: {skill.Name}", ".CanUse():", skill.CanUse());
                    DBug.Monitor($"Skill: {skill.Name}", ".LastCastMS:", skill.LastSendMS);
                    DBug.Monitor($"Skill: {skill.Name}", ".CastTimeMS):", skill.CastTimeMS);
                    DBug.Monitor($"Skill: {skill.Name}", ".WardCost:", skill.WardCost);
                    DBug.Monitor($"Skill: {skill.Name}", ".ManaCost:", skill.ManaCost);
                }
            }
        }
    }

    //~~~~~| SNAPSHOT ENEMIES |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private struct Enemy {
        public Entity Entity;
        public SVector2 GridPos;
        public float DistanceSq;
        public MonsterRarity Rarity;
    }
    private static class Enemies {
        //public static readonly HashSet<string> RadiusFixUnitNames = new() { "Zalmarath, the Colossus", };
        private static int _normalCount;
        private static int _magicCount;
        private static int _rareCount;
        private static int _uniqueCount;

        public static List<Enemy> Nearby = new();
        public static int NearbyCount => _normalCount + _magicCount + _rareCount + _uniqueCount;
        public static bool UniqueNearby => _uniqueCount > 0;

        // Freezin Mark Active
        public static readonly Buff FreezingMark = new("Freezing Mark", "freezing_mark");



        public static void Reset() {
            _normalCount = 0;
            _magicCount = 0;
            _rareCount = 0;
            _uniqueCount = 0;

            Nearby.Clear();
            FreezingMark.Reset();
        }  

        public static void UpdateNarbyCounts(MonsterRarity rarity) {
            switch (rarity) {
                case MonsterRarity.White: _normalCount++; break;
                case MonsterRarity.Magic: _magicCount++; break;
                case MonsterRarity.Rare: _rareCount++; break;
                case MonsterRarity.Unique: _uniqueCount++; break;
            }
        }
        public static bool IsNearby(RaritySettings settings) {
            if (_normalCount > 0 && settings.Normal) return true;
            if (_magicCount > 0 && settings.Magic) return true;
            if (_rareCount > 0 && settings.Rare) return true;
            if (_uniqueCount > 0 && settings.Unique) return true;
            return false;
        }
        public static void Monitor() {
            DBug.Monitor("Enemies", ".NearbyCount", NearbyCount);
            DBug.Monitor("Enemies", ".UniqueNearby", UniqueNearby);
        }
    }

    //~~~~~| SNAPSHOT TARGET |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private abstract class NearbyQuery {
        public abstract void Reset();
    }
    private class NearbyRarityQuery : NearbyQuery {
        private readonly float[] _bestDists = new float[4]; 
        private readonly Entity[] _bestByRarity = new Entity[4];
        private bool _isEvaluatedThisFrame;

        private readonly Func<Enemy, bool> _enemyQuery;
        private readonly Func<float> _rangeProvider;

        public NearbyRarityQuery(Func<float> rangeProvider, Func<Enemy, bool> enemyQuery) {
            _rangeProvider = rangeProvider;
            _enemyQuery = enemyQuery;
        }
        public NearbyRarityQuery(Func<Enemy, bool> enemyQuery) {
            _rangeProvider = null;
            _enemyQuery = enemyQuery;
        }
        public NearbyRarityQuery(Func<float> rangeProvider) {
            _rangeProvider = rangeProvider;
            _enemyQuery = null;
        }
        public NearbyRarityQuery() {
            _rangeProvider = null;
            _enemyQuery = null;
        }


        public override void Reset() {
            Array.Clear(_bestByRarity, 0, _bestByRarity.Length);
            Array.Fill(_bestDists, float.MaxValue); // Reset distances
            _isEvaluatedThisFrame = false;
        }

        /// <summary>
        /// Attempts to find the closest valid on-screen enemy position based on user-configured rarity toggles.
        /// Evaluates from highest priority tier (Unique) down to lowest (Normal).
        /// </summary>
        public bool TryGetClosestByRarity(RaritySettings allowedRarities, out SVector2 position) {
            if (!_isEvaluatedThisFrame) Evaluate();

            position = default;
            SVector2? tempPos = null;

            if (allowedRarities.Unique && (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Unique])) != null) { position = tempPos.Value; return true; }
            if (allowedRarities.Rare && (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Rare])) != null) { position = tempPos.Value; return true; }
            if (allowedRarities.Magic && (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Magic])) != null) { position = tempPos.Value; return true; }
            if (allowedRarities.Normal && (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.White])) != null) { position = tempPos.Value; return true; }

            return false;
        }

        /// <summary>
        /// Attempts to find the closest valid on-screen elite enemy, strictly checking Unique and Rare tiers.
        /// </summary>
        public bool TryGetClosestElite( out SVector2 position) {
            if (!_isEvaluatedThisFrame) Evaluate();

            position = default;
            SVector2? tempPos = null;

            if ((tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Unique])) != null) { position = tempPos.Value; return true; }
            if ((tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Rare])) != null) { position = tempPos.Value; return true; }

            return false;
        }

        /// <summary>
        /// Attempts to find the closest valid on-screen enemy across all rarity tiers (Unique down to Normal) 
        /// Evaluates from highest priority tier (Unique) down to lowest (Normal).
        /// </summary>
        public bool TryGetClosestByRarity( out SVector2 position) {
            if (!_isEvaluatedThisFrame) Evaluate();

            position = default;
            SVector2? tempPos = null;

            if ( (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Unique])) != null) { position = tempPos.Value; return true; }
            if ( (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Rare])) != null) { position = tempPos.Value; return true; }
            if ( (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.Magic])) != null) { position = tempPos.Value; return true; }
            if ( (tempPos = Instance.SafeScreenPos(_bestByRarity[(int)MonsterRarity.White])) != null) { position = tempPos.Value; return true; }

            return false;
        }

        // <summary>
        /// Attempts to find the closest valid on-screen enemy regardless of rarity tier, 
        /// returning the absolute closest matching entity's screen position.
        /// </summary>
        public bool TryGetClosest(out SVector2 position) {
            if (!_isEvaluatedThisFrame) Evaluate();

            position = default;
            float d0 = _bestDists[0], d1 = _bestDists[1], d2 = _bestDists[2], d3 = _bestDists[3];

            // Quick manual sorting network for 4 items
            int i0 = 0, i1 = 1, i2 = 2, i3 = 3;
            if (d1 < d0) { (d0, d1) = (d1, d0); (i0, i1) = (i1, i0); }
            if (d3 < d2) { (d2, d3) = (d3, d2); (i2, i3) = (i3, i2); }
            if (d2 < d0) { (d0, d2) = (d2, d0); (i0, i2) = (i2, i0); }
            if (d3 < d1) { (d1, d3) = (d3, d1); (i1, i3) = (i3, i1); }
            if (d2 < d1) { (d1, d2) = (d2, d1); (i1, i2) = (i2, i1); }

            int[] sortedIndices = { i0, i1, i2, i3 };

            foreach (var idx in sortedIndices) {
                if (_bestByRarity[idx] == null || _bestDists[idx] == float.MaxValue) continue;

                var tempPos = Instance.SafeScreenPos(_bestByRarity[idx]);
                if (tempPos != null) {
                    position = tempPos.Value;
                    return true;
                }
            }

            return false;
        }


        private void Evaluate() {
            _isEvaluatedThisFrame = true;

            float rangeSq = _rangeProvider != null ? MathF.Pow(_rangeProvider(), 2) : float.MaxValue;

            for (int i = 0; i < Enemies.Nearby.Count; i++) {
                var enemy = Enemies.Nearby[i];
                if (enemy.DistanceSq > rangeSq) continue;

                if (_enemyQuery != null && !_enemyQuery(enemy)) continue;

                int rIdx = (int)enemy.Rarity;
                if (enemy.DistanceSq < _bestDists[rIdx]) {
                    _bestDists[rIdx] = enemy.DistanceSq;
                    _bestByRarity[rIdx] = enemy.Entity;
                }
            }
        }
    }
    private class NearbyClusterQuery : NearbyQuery {
        private Entity _clusterCenter;
        private int _clusterDensity;
        private bool _isEvaluatedThisFrame;

        public NearbyClusterQuery( ) {}

        public override void Reset() {
            _clusterCenter = null;
            _clusterDensity = 0;
            _isEvaluatedThisFrame = false;
        }

        public bool TryGet(out SVector2 position, out int density) {
            if (!_isEvaluatedThisFrame) Evaluate();

            position = default;
            density = _clusterDensity;

            if (_clusterCenter == null) return false;

            var tempPos = Instance.SafeScreenPos(_clusterCenter);
            if (tempPos != null) {
                position = tempPos.Value;
                return true;
            }

            return false;
        }

        private void Evaluate() {
            _isEvaluatedThisFrame = true;
            int bestScore = -1;
            Entity bestCenter = null;

            var clusterRadius = Instance.Settings.ClusterRadius;
            var clusterRadiusSq = clusterRadius * clusterRadius;

            for (int i = 0; i < Enemies.Nearby.Count; i++) {
                var enemy1 = Enemies.Nearby[i];

                int score = 0;
                for (int j = 0; j < Enemies.Nearby.Count; j++) {
                    if (i == j) continue;
                    var enemy2 = Enemies.Nearby[j];

                    // Check distance between enemy 1 and enemy 2 using squared distance for speed
                    if (SVector2.DistanceSquared(enemy1.Entity.GridPos, enemy2.Entity.GridPos) <= clusterRadiusSq)
                        score++;
                }

                if (score > bestScore) {
                    bestScore = score;
                    bestCenter = enemy1.Entity;
                }
            }

            _clusterCenter = bestCenter;
            _clusterDensity = bestScore < 0 ? 0 : bestScore + 1;
        }
    }

    private static class Target {
        private static bool _targetExists;
        private static bool _targetIsCullable;
        private static MonsterRarity _targetRarity;

        private static readonly List<NearbyQuery> _nearbyQueries;
        public static readonly NearbyRarityQuery Any = new();
        
        public static readonly NearbyRarityQuery Parried = new(
            () => Instance.Settings.ParryRadius ,
            enemy => {
                var buffs = enemy.Entity.Buffs;
                for (int i = 0; i < buffs.Count; i++) {
                    if (buffs[i].Name == "parried") return true;
                }
                return false;
            }
        );
        public static readonly NearbyRarityQuery FrostBomb = new(
            enemy => {
                var buffs = enemy.Entity.Buffs;
                for (int i = 0; i < buffs.Count; i++) {
                    if (buffs[i].Name == "exposure_elemental") return false;
                }
                return true;
            }
        );
        public static readonly NearbyRarityQuery Cull = new(
            enemy => {
                if (enemy.Entity.TryGetComponent<Life>(out var lifeComp)) {
                    if (lifeComp.Ward.Current > 0) return false;
                    int threshold = CullRange.Get(enemy.Rarity);
                    if (threshold > 0) {
                        return lifeComp.HPPercentage < (threshold / 100.0);
                    }
                }
                return false;
            }
        );

        public static readonly NearbyClusterQuery Cluster = new();

        public static bool IsCullable => _targetIsCullable;
        public static bool Exists => _targetExists;

        static Target() {
            _nearbyQueries = typeof(Target)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => typeof(NearbyQuery).IsAssignableFrom(f.FieldType)) //.Where(f => f.FieldType == typeof(NearbyQuery))
                .Select(f => (NearbyQuery)f.GetValue(null)!)
                .ToList();
        }
        public static void Reset() {
            _targetExists = false;
            _targetRarity = MonsterRarity.White;
            _targetIsCullable = false;

            foreach (var query in _nearbyQueries) query.Reset();
        }
        public static void Monitor() {
            DBug.Monitor("Target", ".IsCullable", IsCullable);
            DBug.Monitor("Target", ".Exists", Exists);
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

    //~~~~~| SNAPSHOT ENTITIES |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private void SnapshotEntities(GameController gameController, bool monitor) {
        // RESET SNAPSHOT VALUES
        Enemies.Reset();
        Target.Reset();
        // Cull Ranges
        CullRange.Snapshot(gameController.Player);
        // ITERATE
        var cursorGridPos = gameController.IngameState.ServerData.WorldMousePosition.WorldToGrid();
        var playerGridPos = gameController.Player.GridPos;
        var nearbyRadiusSq = Settings.EnemyRadius * Settings.EnemyRadius;
        // Cache Enemies
        foreach (var entity in GameController.Entities) {
            if (entity == null || !entity.IsValid || entity.Type != EntityType.Monster) continue;
            if (entity.IsDead || entity.IsHidden || !entity.IsHostile) continue;
            if (entity.Rarity == MonsterRarity.Error) continue;

            var entityGridPos = entity.GridPos;
            float distSq = SVector2.DistanceSquared(entityGridPos, playerGridPos); // avoid expensive Square Root operations
            if (distSq > nearbyRadiusSq) continue;

            Enemies.UpdateNarbyCounts(entity.Rarity);

            var targetable = entity.GetComponent<Targetable>();
            if (targetable != null && targetable.isTargeted)
                Target.UpdateTarget(entity);

            // global debuffs
            foreach (var buff in entity.Buffs) {
                if (buff.Name == Enemies.FreezingMark.ID) {
                    Enemies.FreezingMark.Set(buff);
                    break;
                }
            }

            Enemies.Nearby.Add(new Enemy { Entity = entity, GridPos = entityGridPos, DistanceSq = distSq, Rarity = entity.Rarity });
        } 

        // MONITOR
        if (monitor) {
            CullRange.Monitor();
            Enemies.Monitor();
        }
    }

    //~~~~~| DodgeRollHandler  |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private static class DodgeRollHandler {
        private static bool _wasKeyDown;
        private static bool _transformRequested;
        private static long _lastTransformPressTime;
        private static long _lastDodgeRollPressTime;
        private static bool _cachedWolfExists;
        private static int _cachedWolfSetIndex;
        private static long _lastSkillCheckTime;
        private static DateTime _lastClickTime = DateTime.MinValue;

        public static void Reset() {
            _wasKeyDown = false;
            _transformRequested = false;
            _lastTransformPressTime = 0;
            _lastDodgeRollPressTime = 0;
            _lastClickTime = DateTime.MinValue;
        }

        private static bool HasWolf(Actor playerActor) {
            long currentTime = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
            if (currentTime - _lastSkillCheckTime >= 3000) {
                _cachedWolfExists = false;
                foreach (var playerSkill in playerActor.ActorSkills) {
                    if (playerSkill.Name == "WolfShredPlayer") {
                        _cachedWolfExists = true;
                        _cachedWolfSetIndex = playerSkill.WeaponSetBinding ?? -1;
                        break;
                    }
                }
                _lastSkillCheckTime = currentTime;
            }
            return _cachedWolfExists;
        }

        public static void Tick(GameController gameController) {
            var player = gameController.Player;
            if (player == null || !player.IsValid) return;
            if (!player.TryGetComponent<Actor>(out var playerActor)) return;
            if (!player.TryGetComponent<Stats>(out var playerStats)) return;

            bool isKeyDown = Input.IsKeyDown(Instance.Settings.DodgeRoll_Key);

            if (isKeyDown && !_wasKeyDown) {
                DateTime now = DateTime.UtcNow;

                if (_lastClickTime != DateTime.MinValue && (now - _lastClickTime).TotalMilliseconds <= 400) {
                    _transformRequested = true;
                    _lastClickTime = DateTime.MinValue;
                }
                else {
                    _lastClickTime = now;
                }
            }
            _wasKeyDown = isKeyDown;

            if (_lastClickTime != DateTime.MinValue && (DateTime.UtcNow - _lastClickTime).TotalMilliseconds > 400) {
                _lastClickTime = DateTime.MinValue;
            }

            WolfTransform(playerActor, playerStats);

            if (!_transformRequested && isKeyDown) DodgeRoll(playerActor);
        }

        private static void WolfTransform(Actor playerActor, Stats playerStats) {
            if (_transformRequested) {

                if (!HasWolf(playerActor)) {
                    _transformRequested = false;
                    return;
                }
                if (playerStats.ActiveWeaponSetIndex == _cachedWolfSetIndex) {
                    _transformRequested = false;
                    return;
                }

                if (playerActor.Animation == AnimationE.FixedRun || playerActor.Animation == AnimationE.Sprint) {
                    long currentTime = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
                    if (currentTime - _lastTransformPressTime >= 500) {
                        var weaponSetKey = Instance.Settings.Game_WeaponSwap_Key;
                        Input.KeyDown(weaponSetKey);
                        Input.KeyUp(weaponSetKey);
                        _lastTransformPressTime = currentTime;
                    }
                }
            }

            if (Instance.PluginSettings.DXT.DBug.ShowMonitor) {
                DBug.Monitor("DodgeRoll", "_transformRequested", _transformRequested);
                DBug.Monitor("DodgeRoll", "_lastTransformPressTime", _lastTransformPressTime);
            }
        }

        private static void DodgeRoll(Actor playerActor) {
            if (playerActor.Animation != AnimationE.DodgeRoll && playerActor.Animation != AnimationE.DodgeRollBack) {
                long currentTime = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
                if (currentTime - _lastDodgeRollPressTime >= 500) {
                    var dodgeRollKey = Instance.Settings.Game_DodgeRoll_Key;
                    Input.KeyDown(dodgeRollKey);
                    Input.KeyUp(dodgeRollKey);
                    _lastDodgeRollPressTime = currentTime;
                }
            }
        }
    }

    //~~~~~| HELPERS |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private static readonly Skill RotationStop = new("Rotation Stop", "RotationStop", Keys.None, 0);

    private SVector2? SafeScreenPos(Entity target) {
        if (target == null || !target.IsValid) return null;

        var camera = GameController.IngameState.Camera;
        var targetScreenPos = camera.WorldToScreen(target.Pos);
        if (targetScreenPos == SVector2.Zero) return null;

        var windowRect = GameController.Window.GetWindowRectangleTimeCache;
        float mx = windowRect.Width * 0.05f;
        float my = windowRect.Height * 0.05f;

        if (targetScreenPos.X < mx || targetScreenPos.X > windowRect.Width - mx ||
            targetScreenPos.Y < my || targetScreenPos.Y > windowRect.Height - my)
            return null;

        return targetScreenPos + windowRect.TopLeft;
    }

    //~~~~~| Tick |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

    public override void Tick() {
        DodgeRollHandler.Tick(GameController);
    }

    //~~~~~| ROTATION |~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    private int keyholdLockout = 100;
    private int keyReleaseLockout = 50;

    public override RotationAction GetNextAction() {
        if (GameController == null) return null;

        var player = GameController.Player;
        if (!player.TryGetComponent<Actor>(out var player_actor)) return null;
        if (!player.TryGetComponent<Life>(out var player_life)) return null;
        if (!player.TryGetComponent<Stats>(out var player_stats)) return null;

        // RUNNING
        bool profile_1 = Input.IsKeyDown(Settings.Profile1_Key);
        bool profile_2 = Input.IsKeyDown(Settings.Profile2_Key);
        bool profile_3 = Input.IsKeyDown(Settings.Profile3_Key);
        bool parry_down = Input.IsKeyDown(Settings.Parry_Key);
        int activeProfile = profile_1 ? 0 : profile_2 ? 1 : profile_3 ? 2 : -1;
        if (activeProfile == -1) {
            if (HeldKey != Keys.None) {
                return new RotationAction(RotationStop, "no profile active", ActionBehavior.KeyRelease, keyReleaseLockout);
            }
            return null;
        }
        
        // SNAPSHOTTING
        bool monitor = PluginSettings.DXT.DBug.ShowMonitor;
        PlayerBuffs.Snapshot(player, monitor);
        PlayerSkills.Snapshot(player_actor, player_life, monitor);
        SnapshotEntities(GameController, monitor);

        var slashStacks = player_stats.StatDictionary.GetValueOrDefault(GameStat.IsWithinAnAlliedWhirlingSlashSandstorm);

        // Monitor locals
        if (monitor) {
            DBug.Monitor("Player", "Ward", player_life.Ward.Current);
            DBug.Monitor("Player", "Mana", player_life.Mana.Current);
            DBug.Monitor("Player", "slashStacks", slashStacks);
        }

        // ROTATION
        var profileSettings = Settings.Profiles[activeProfile];
        SVector2 EnemyPosition;


        // WHIRLING SLASH - RELEASE
        //if (IsSkillHeld(PlayerSkills.WhirlingSlash)) {
        //    if (slashStacks >= 3) return new RotationAction(PlayerSkills.WhirlingSlash, "3 Stacks", ActionBehavior.KeyRelease, keyReleaseLockout);
        //}

        // PARRY - RELEASE
        if (IsSkillHeld(PlayerSkills.Parry)) {
            if (!parry_down) 
                return new RotationAction(PlayerSkills.Parry, "realesed", ActionBehavior.KeyRelease, keyReleaseLockout);
            if (PlayerSkills.FangsOfFrost.CanUse() && Target.Parried.TryGetClosestByRarity(profileSettings.FangsOfFrost, out EnemyPosition))
                return new RotationAction(PlayerSkills.Parry, "Fangs Of Frost", ActionBehavior.KeyRelease, keyReleaseLockout);
        }
        // FANGS OF FROST
        if (PlayerSkills.FangsOfFrost.CanUse() && Target.Parried.TryGetClosestByRarity(profileSettings.FangsOfFrost, out EnemyPosition) ) {
            return new RotationAction(PlayerSkills.FangsOfFrost, "", EnemyPosition, PlayerSkills.FangsOfFrost.CastTimeMS);
        }
        // PARRY
        if (parry_down && PlayerSkills.Parry.CanUse()) {
            return new RotationAction(PlayerSkills.Parry, "", ActionBehavior.KeyHold, keyholdLockout);
        }
        // CULL THE WEAK - THRILL OF THE KILL
        //if (!PlayerBuffs.ThrillKill.IsActive && PlayerSkills.CullTheWeak.CanUse() && Target.Cull.TryGetClosestByRarity(profileSettings.CullTheWeakThrill, out EnemyPosition)) {
        //    return new RotationAction(PlayerSkills.CullTheWeak, "!thrill_of_the_kill", EnemyPosition, PlayerSkills.CullTheWeak.CastTimeMS);
        //}
        // CULL THE WEAK
        if (!PlayerBuffs.Barrage.IsActive && PlayerSkills.CullTheWeak.CanUse() && Target.Cull.TryGetClosestByRarity(profileSettings.CullTheWeak, out EnemyPosition)) {
            return new RotationAction(PlayerSkills.CullTheWeak, "Cull", EnemyPosition, PlayerSkills.CullTheWeak.CastTimeMS);
        }
        // FROST BOMB
        if (PlayerSkills.FrostBomb.CanUse() && Target.FrostBomb.TryGetClosestByRarity(profileSettings.FrostBomb, out EnemyPosition) ) {
            return new RotationAction(PlayerSkills.FrostBomb, "!Debuff_ElementalExposure", EnemyPosition, PlayerSkills.FrostBomb.CastTimeMS);
        }
        // FREEZING MARK MONSTER DEBUFF  (profileSettings.FreezingMark)
        if (!Enemies.FreezingMark.IsActive && PlayerSkills.FreezingMark.CanUse() && PlayerSkills.FreezingMark.LastSendMS > 1000 ) {
            if (Target.Any.TryGetClosestByRarity(profileSettings.FreezingMark, out EnemyPosition))
                return new RotationAction(PlayerSkills.FreezingMark, "!Debuff_FreezingMark", EnemyPosition, PlayerSkills.FreezingMark.CastTimeMS);
        }
        // FREEZING MARK PLAYER BUFF
        if (!Enemies.FreezingMark.IsActive && !PlayerBuffs.FreezingMark.IsActive && PlayerSkills.FreezingMark.CanUse() && PlayerSkills.FreezingMark.LastSendMS > 1000) {
            if (Target.Any.TryGetClosestByRarity(profileSettings.FreezingMarkBuff, out EnemyPosition))
                return new RotationAction(PlayerSkills.FreezingMark, "!Buff_FreezingMark", EnemyPosition, PlayerSkills.FreezingMark.CastTimeMS);
        }
        // ICE TIPPED ARROWS
        if (Enemies.IsNearby(profileSettings.IceTipped) && !PlayerBuffs.IceTip.IsActive && PlayerSkills.IceTipArrow.CanUse()) {
            return new RotationAction(PlayerSkills.IceTipArrow, "!Buff_IceTip", PlayerSkills.IceTipArrow.CastTimeMS);
        }
        // WHIRLING SLASH
        if (slashStacks < profileSettings.SlashStacks && PlayerSkills.WhirlingSlash.CanUse()) {
            return new RotationAction(PlayerSkills.WhirlingSlash, $"< {profileSettings.SlashStacks} Stacks", PlayerSkills.WhirlingSlash.CastTimeMS);
        }
        //if (slashStacks < profileSettings.SlashStacks && PlayerSkills.WhirlingSlash.CanUse()) {
        //    return new RotationAction(PlayerSkills.WhirlingSlash, $"< {profileSettings.SlashStacks} Stacks", ActionBehavior.KeyHold, keyholdLockout);
        //}



        // BARRAGE
        if (Enemies.IsNearby(profileSettings.Barrage) && !PlayerBuffs.Barrage.IsActive && PlayerSkills.Twister.CanUse() && PlayerSkills.Barrage.CanUse()) {
            return new RotationAction(PlayerSkills.Barrage, "!Buff_Barrage && Buff_IceTip", PlayerSkills.Barrage.CastTimeMS);
        }
        // TWISTER
        if (slashStacks >= profileSettings.SlashStacks && PlayerSkills.Twister.CanUse()) {
            SVector2 twisterPos = default;
            if (profileSettings.TwisterAutoAim) { 
                if (Target.Any.TryGetClosestElite(out twisterPos))
                    return new RotationAction(PlayerSkills.Twister, $">={profileSettings.SlashStacks} Stacks[{slashStacks}] @ Nearest Elite", twisterPos, PlayerSkills.Twister.CastTimeMS);
                if (Target.Cluster.TryGet(out twisterPos, out var clusterDensity) && clusterDensity >= Settings.TwisterClusterDensity)
                    return new RotationAction(PlayerSkills.Twister, $">={profileSettings.SlashStacks} Stacks[{slashStacks}] @ Cluster[{clusterDensity}]", twisterPos, PlayerSkills.Twister.CastTimeMS);
                if (Target.Any.TryGetClosestByRarity(out twisterPos))
                    return new RotationAction(PlayerSkills.Twister, $">={profileSettings.SlashStacks} Stacks[{slashStacks}] @ Nearest Enemy", twisterPos, PlayerSkills.Twister.CastTimeMS);
            }
            else {                
                return new RotationAction(PlayerSkills.Twister, $">={slashStacks} Stacks @Cluster", PlayerSkills.Twister.CastTimeMS);
            }
        }
        // WHIRLING SLASH
        if (slashStacks < 3 && PlayerSkills.WhirlingSlash.CanUse()) {
            return new RotationAction(PlayerSkills.WhirlingSlash, $"< 3 Stacks, idle...", PlayerSkills.WhirlingSlash.CastTimeMS);
        }
        //if (slashStacks < 3 && PlayerSkills.WhirlingSlash.CanUse()) {
        //    return new RotationAction(PlayerSkills.WhirlingSlash, $"< 3 Stacks, idle...", ActionBehavior.KeyHold, keyholdLockout);
        //}

        // ICE TIPPED ARROWS
        if (!PlayerBuffs.IceTip.IsActive && PlayerSkills.IceTipArrow.CanUse()) {
            return new RotationAction(PlayerSkills.IceTipArrow, "!Buff_IceTip", PlayerSkills.IceTipArrow.CastTimeMS);
        }


        return null;
    }

}

       
