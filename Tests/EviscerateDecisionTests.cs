using SkillFlow;

var ready = new EviscerateState(
    Trigger: true, Safe: true, Target: true, HardTarget: false, SkillInUse: false,
    HasFrenzy: false, HasWarcry: true, HasSandblast: false,
    CanDash: false, CanWarcry: true, CanSandblast: true, CanEngage: true, CanEviscerate: true);

Check("generate charge", ready, EviscerateAction.Engage);
Check("spend charge", ready with { HasFrenzy = true }, EviscerateAction.Eviscerate);
Check("do not engage with a charge if Eviscerate is unavailable",
    ready with { HasFrenzy = true, CanEviscerate = false }, EviscerateAction.None);
Check("hard target armour break", ready with { HardTarget = true }, EviscerateAction.Sandblast);
Check("unavailable Sandblast does not block attacks",
    ready with { HardTarget = true, CanSandblast = false }, EviscerateAction.Engage);
Check("active Sandblast is not recast",
    ready with { HardTarget = true, HasSandblast = true }, EviscerateAction.Engage);
Check("ordinary target skips Sandblast", ready, EviscerateAction.Engage);
Check("warcry missing", ready with { HasWarcry = false }, EviscerateAction.Warcry);
Check("approach", ready with { CanDash = true }, EviscerateAction.Dash);
Check("do not interrupt skills", ready with { SkillInUse = true, CanDash = true }, EviscerateAction.None);
Check("trigger released", ready with { Trigger = false }, EviscerateAction.None);
Check("unsafe", ready with { Safe = false }, EviscerateAction.None);
Check("no target", ready with { Target = false }, EviscerateAction.None);
Console.WriteLine("All Eviscerate decision tests passed.");

static void Check(string name, EviscerateState state, EviscerateAction expected) {
    var actual = EviscerateDecision.Choose(state);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}
