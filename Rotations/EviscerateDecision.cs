namespace SkillFlow;

internal enum EviscerateAction { None, Dash, Warcry, Sandblast, Engage, Eviscerate }

internal readonly record struct EviscerateState(
    bool Trigger, bool Safe, bool Target, bool SkillInUse,
    bool HasFrenzy, bool HasWarcry,
    bool CanDash, bool CanWarcry, bool CanSandblast, bool CanEngage, bool CanEviscerate);

internal static class EviscerateDecision {
    public static EviscerateAction Choose(EviscerateState s) {
        if (!s.Trigger || !s.Safe || s.SkillInUse) return EviscerateAction.None;
        if (s.CanSandblast) return EviscerateAction.Sandblast;
        if (!s.Target) return EviscerateAction.None;
        if (s.CanDash) return EviscerateAction.Dash;
        if (!s.HasWarcry && s.CanWarcry) return EviscerateAction.Warcry;
        if (s.HasFrenzy && s.CanEviscerate) return EviscerateAction.Eviscerate;
        if (!s.HasFrenzy && s.CanEngage) return EviscerateAction.Engage;
        return EviscerateAction.None;
    }

    public static int LockoutMs(EviscerateAction action, int castTimeMs, int extraProtectionMs) =>
        Math.Max(100, castTimeMs) +
        (action == EviscerateAction.Engage ? 100 : Math.Clamp(extraProtectionMs, 100, 1500));

    public static bool GloryIsFull(float glory, int maximum) =>
        maximum > 0 && glory >= maximum;
}
