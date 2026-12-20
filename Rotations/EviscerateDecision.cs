namespace SkillFlow;

internal enum EviscerateAction { None, Dash, Warcry, Sandblast, Engage, Eviscerate }

internal readonly record struct EviscerateState(
    bool Trigger, bool Safe, bool Target, bool HardTarget, bool SkillInUse,
    bool HasFrenzy, bool HasWarcry, bool HasSandblast,
    bool CanDash, bool CanWarcry, bool CanSandblast, bool CanEngage, bool CanEviscerate);

internal static class EviscerateDecision {
    public static EviscerateAction Choose(EviscerateState s) {
        if (!s.Trigger || !s.Safe || !s.Target || s.SkillInUse) return EviscerateAction.None;
        if (s.CanDash) return EviscerateAction.Dash;
        if (!s.HasWarcry && s.CanWarcry) return EviscerateAction.Warcry;
        if (s.HardTarget && !s.HasSandblast && s.CanSandblast) return EviscerateAction.Sandblast;
        if (s.HasFrenzy && s.CanEviscerate) return EviscerateAction.Eviscerate;
        if (!s.HasFrenzy && s.CanEngage) return EviscerateAction.Engage;
        return EviscerateAction.None;
    }
}
