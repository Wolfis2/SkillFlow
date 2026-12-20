using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.PoEMemory;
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
        public SkillSetting Sandblast = new() { Key = Keys.F };
        public SkillSetting Dash = new() { Key = Keys.Y };
        public bool UseDash = true;
        public int DashMinDistance = 35;
        public int DashCooldownSeconds = 5;
        public int TargetRadius = 20;
        public int ExtraCastLockoutMs = 300;
        public bool ShowDiagnostics = false;
    }

    public RotationSettings Settings = new();
    private readonly Dictionary<SkillSetting, Skill> _skills = new();
    private string _lastDecision = "Waiting for trigger";

    private sealed class Skill : RotationSkillBase {
        private readonly SkillSetting _settings;
        public override Keys Key => _settings.Key;
        public Skill(string name, SkillSetting settings) : base(name, settings.Id) => _settings = settings;
    }

    public override void Initialize() {
        _skills[Settings.Engage] = new Skill("Engage", Settings.Engage);
        _skills[Settings.Eviscerate] = new Skill("Eviscerate", Settings.Eviscerate);
        _skills[Settings.Warcry] = new Skill("Whispers", Settings.Warcry);
        _skills[Settings.Sandblast] = new Skill("Sandblast", Settings.Sandblast);
        _skills[Settings.Dash] = new Skill("Rending Dash", Settings.Dash);
    }

    public override void DrawSettings() {
        ImGui.TextWrapped("Select the live skill IDs and match the in-game keys. Hold the trigger over an enemy.");
        DrawKey("Trigger", ref Settings.Trigger);
        DrawSkill("Engage", Settings.Engage);
        DrawSkill("Eviscerate", Settings.Eviscerate);
        DrawSkill("Whispers of the Damned", Settings.Warcry);
        DrawSkill("Sandblast", Settings.Sandblast);
        DrawSkill("Rending Dash", Settings.Dash);
        ImGui.Checkbox("Use Rending Dash to approach", ref Settings.UseDash);
        ImGui.Checkbox("Show Eviscerate diagnostics", ref Settings.ShowDiagnostics);
        ImGui.SliderInt("Dash minimum distance", ref Settings.DashMinDistance, 10, 100);
        ImGui.SliderInt("Dash minimum interval (seconds)", ref Settings.DashCooldownSeconds, 1, 30);
        ImGui.SliderInt("Enemy search radius at cursor", ref Settings.TargetRadius, 5, 50);
        ImGui.SliderInt("Extra cast protection (ms)", ref Settings.ExtraCastLockoutMs, 100, 1500);
        var player = GameController?.Player;
        if (player != null && player.IsValid) {
            var buffs = player.Buffs;
            ImGui.Text($"Frenzy: {buffs.Any(b => b.Name == "frenzy_charge")}  Whispers: {buffs.Any(b => b.Name == "warcry_physical_dark_whispers")}  Sandblast: {buffs.Any(b => b.Name == "sand_vortex")}");
        }
    }

    private void DrawSkill(string label, SkillSetting setting) {
        DrawKey(label, ref setting.Key);
        var actor = GameController?.Player?.GetComponent<Actor>();
        var ids = actor?.ActorSkills.Where(s => s.IsOnSkillBar)
            .Select(s => s.Name).Where(s => !string.IsNullOrEmpty(s))
            .Distinct().OrderBy(s => s).ToArray() ?? Array.Empty<string>();
        ImGui.SameLine();
        if (ImGui.BeginCombo($"Skill ID##{label}", string.IsNullOrEmpty(setting.Id) ? "(select)" : setting.Id)) {
            if (ImGui.Selectable($"(none)##{label}", string.IsNullOrEmpty(setting.Id))) setting.Id = "";
            foreach (var id in ids) {
                if (ImGui.Selectable($"{id}##{label}", setting.Id == id)) setting.Id = id;
            }
            ImGui.EndCombo();
        }
        if (!string.IsNullOrEmpty(setting.Id) && !ids.Contains(setting.Id)) {
            ImGui.SameLine();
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

    public override void Render() {
        if (!Settings.ShowDiagnostics) return;
        var game = GameController;
        var player = game?.Player;
        if (player == null || !player.IsValid || !player.TryGetComponent<Actor>(out var actor)) return;

        if (ImGui.Begin("Eviscerate diagnostics", ref Settings.ShowDiagnostics, ImGuiWindowFlags.AlwaysAutoResize)) {
            var trigger = (GetAsyncKeyState((int)Settings.Trigger) & 0x8000) != 0;
            ImGui.TextUnformatted($"Trigger: {trigger}   Game focused: {game.Window?.IsForeground() == true}");
            ImGui.TextUnformatted($"Last decision: {_lastDecision}");
            var target = FindTarget();
            ImGui.TextUnformatted($"Target near cursor: {target?.Rarity.ToString() ?? "none"}");
            var buffs = player.Buffs
                .Where(b => b.Name.Contains("charge", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("whisper", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("warcry", StringComparison.OrdinalIgnoreCase) ||
                    b.Name.Contains("sand_vortex", StringComparison.OrdinalIgnoreCase))
                .Select(b => $"{b.Name} ({b.BuffCharges})").ToArray();
            ImGui.TextUnformatted("Relevant buffs: " + (buffs.Length == 0 ? "(none)" : string.Join(", ", buffs)));
            var skills = actor.ActorSkills.ToList();
            ImGui.TextUnformatted($"Player action: {actor.Action}; current skill: {actor.CurrentAction?.Skill?.Name ?? "none"}");
            ImGui.TextUnformatted("Skills in use: " + string.Join(", ", skills.Where(s => s.IsUsing).Select(s => s.Name)));
            foreach (var setting in new[] { Settings.Engage, Settings.Eviscerate, Settings.Warcry, Settings.Sandblast }) {
                var matching = skills.Where(s => s.Name == setting.Id).ToList();
                if (matching.Count == 0) {
                    ImGui.TextUnformatted($"{setting.Id}: not found");
                    continue;
                }
                foreach (var skill in matching) {
                    ImGui.TextUnformatted($"{setting.Id}: bar={skill.IsOnSkillBar}, usable={skill.CanBeUsed}, weapon={skill.CanBeUsedWithWeapon}, using={skill.IsUsing}, mana={skill.Cost}, life={skill.LifeCost}, ES={skill.EsCost}");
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
            if (ImGui.TreeNode("Sandblast icon elements")) {
                var icon = game.IngameState?.IngameUi?.SkillBar?.Skills
                    .FirstOrDefault(s => s?.Skill?.Name == Settings.Sandblast.Id && s.IsVisible);
                if (icon == null) {
                    ImGui.TextUnformatted("Visible Sandblast icon not found");
                } else {
                    if (ImGui.BeginChild("##sandblast-icon-tree", new Vector2(1100, 400), ImGuiChildFlags.None)) {
                        int remaining = 40;
                        DrawIconElement(icon, "icon", 0, ref remaining);
                        if (remaining == 0) ImGui.TextUnformatted("Additional elements omitted");
                    }
                    ImGui.EndChild();
                }
                ImGui.TreePop();
            }
        }
        ImGui.End();
    }

    private static void DrawIconElement(Element element, string path, int depth, ref int remaining) {
        if (remaining <= 0) return;
        remaining--;
        var rect = element.GetClientRect();
        ImGui.TextUnformatted($"{path}: visible={element.IsVisibleLocal}, active={element.IsActive}, saturated={element.IsSaturated}, highlight={element.isHighlighted}/{element.HasShinyHighlight}, size={rect.Width:F0}x{rect.Height:F0}");
        ImGui.TextUnformatted($"  texture={element.TextureName ?? "(none)"}, text={element.Text ?? "(none)"}");
        if (depth >= 2) return;
        var children = element.Children;
        for (int i = 0; i < children.Count && remaining > 0; i++) {
            if (children[i] != null) DrawIconElement(children[i], $"{path}.{i}", depth + 1, ref remaining);
        }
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

    public override RotationAction GetNextAction() {
        if ((GetAsyncKeyState((int)Settings.Trigger) & 0x8000) == 0) return null;
        var game = GameController;
        var ui = game?.IngameState?.IngameUi;
        var player = game?.Player;
        if (game?.Window?.IsForeground() != true || ui == null ||
            ui.ChatTitlePanel.IsVisible || ui.OpenLeftPanel.IsVisible || ui.OpenRightPanel.IsVisible ||
            ui.LargePanels.Any(p => p.IsVisible) || ui.FullscreenPanels.Any(p => p.IsVisible) ||
            player == null || !player.IsValid ||
            !player.TryGetComponent<Actor>(out var actor) || !player.TryGetComponent<Life>(out var life)) {
            _lastDecision = "Game not focused, a panel is open, or player data unavailable";
            return null;
        }

        var actorSkills = actor.ActorSkills.ToList();
        var gloryBySkill = player.TryGetHashComponent<GloryComponent>(out var gloryComponent)
            ? gloryComponent.GloryBySkillAddress : null;
        bool sandblastGloryFull = false;
        foreach (var pair in _skills) {
            pair.Value.Reset();
            if (string.IsNullOrWhiteSpace(pair.Key.Id) || pair.Key.Key == Keys.None || pair.Key.Key == Settings.Trigger)
                continue;
            var live = actorSkills.FirstOrDefault(s => s.Name == pair.Key.Id && s.IsOnSkillBar &&
                s.CanBeUsed && s.CanBeUsedWithWeapon && s.Cost <= life.CurMana &&
                (s.LifeCost <= 0 || s.LifeCost < life.CurHP) && s.EsCost <= life.CurES);
            if (live != null) {
                pair.Value.SnapShot(live, life);
                if (pair.Key == Settings.Sandblast && gloryBySkill != null &&
                    gloryBySkill.TryGetValue(live.Address, out var gloryInfo) &&
                    live.Stats.TryGetValue(GameStat.VirtualMaximumAmountOfGlory, out var maximumGlory)) {
                    sandblastGloryFull = EviscerateDecision.GloryIsFull(gloryInfo.Glory, maximumGlory);
                }
            }
        }

        var target = FindTarget();
        var buffs = player.Buffs;
        bool hasFrenzy = buffs.Any(b => b.Name == "frenzy_charge");
        bool hasWarcry = buffs.Any(b => b.Name == "warcry_physical_dark_whispers");
        var dash = _skills[Settings.Dash];
        var warcry = _skills[Settings.Warcry];
        var sandblast = _skills[Settings.Sandblast];
        var engage = _skills[Settings.Engage];
        var eviscerate = _skills[Settings.Eviscerate];

        var state = new EviscerateState(
            true, true, target != null,
            actor.Action == ActionFlags.UsingAbility, hasFrenzy, hasWarcry,
            Settings.UseDash && target != null && Vector2.Distance(target.GridPos, player.GridPos) >= Settings.DashMinDistance &&
                dash.CanUse() && dash.LastSendMS >= Math.Max(1, Settings.DashCooldownSeconds) * 1000L,
            warcry.CanUse() && warcry.LastSendMS > 1500,
            sandblastGloryFull && sandblast.CanUse() && sandblast.LastSendMS > 500,
            engage.CanUse() && engage.LastSendMS > 250,
            eviscerate.CanUse() && eviscerate.LastSendMS > 500);

        var action = EviscerateDecision.Choose(state);
        _lastDecision = $"{action}; frenzy={hasFrenzy}, inUse={state.SkillInUse}, engage={state.CanEngage}, eviscerate={state.CanEviscerate}, warcry={state.CanWarcry}, sandblast={state.CanSandblast}, gloryFull={sandblastGloryFull}";
        var skill = action switch {
            EviscerateAction.Dash => dash,
            EviscerateAction.Warcry => warcry,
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
        return skill == null ? null : new RotationAction(skill, action.ToString(),
            EviscerateDecision.LockoutMs(action, skill.CastTimeMS, Settings.ExtraCastLockoutMs));
    }
}
