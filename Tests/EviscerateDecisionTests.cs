using SkillFlow;

var ready = new EviscerateState(
    Trigger: true, Safe: true, Target: true, SkillInUse: false,
    HasFrenzy: false, HasWarcry: true,
    CanDash: false, CanWarcry: true, CanSandblast: false, CanEngage: true, CanEviscerate: true);

Check("generate charge", ready, EviscerateAction.Engage);
Check("spend charge", ready with { HasFrenzy = true }, EviscerateAction.Eviscerate);
Check("do not engage with a charge if Eviscerate is unavailable",
    ready with { HasFrenzy = true, CanEviscerate = false }, EviscerateAction.None);
Check("ready Sandblast takes priority", ready with {
    CanSandblast = true, CanDash = true, HasWarcry = false, HasFrenzy = true
}, EviscerateAction.Sandblast);
Check("ready Sandblast without target", ready with {
    Target = false, CanSandblast = true
}, EviscerateAction.Sandblast);
Check("unavailable Sandblast does not block attacks", ready, EviscerateAction.Engage);
Check("warcry missing", ready with { HasWarcry = false }, EviscerateAction.Warcry);
Check("approach", ready with { CanDash = true }, EviscerateAction.Dash);
Check("do not interrupt skills", ready with { SkillInUse = true, CanDash = true }, EviscerateAction.None);
Check("trigger released", ready with { Trigger = false }, EviscerateAction.None);
Check("unsafe", ready with { Safe = false }, EviscerateAction.None);
Check("no target", ready with { Target = false }, EviscerateAction.None);
Check("do not interrupt skills for Sandblast", ready with {
    SkillInUse = true, CanSandblast = true
}, EviscerateAction.None);
Check("do not cast Sandblast after release", ready with {
    Trigger = false, CanSandblast = true
}, EviscerateAction.None);
CheckLockout("Engage retry protection", EviscerateAction.Engage, 350, 300, 450);
CheckLockout("Eviscerate keeps configured protection", EviscerateAction.Eviscerate, 350, 300, 650);
CheckLockout("Engage minimum cast time", EviscerateAction.Engage, 0, 300, 200);
if (EviscerateDecision.GloryIsFull(99, 100) ||
    !EviscerateDecision.GloryIsFull(100, 100) ||
    EviscerateDecision.GloryIsFull(100, 200) ||
    !EviscerateDecision.GloryIsFull(200, 200) ||
    EviscerateDecision.GloryIsFull(100, 0) ||
    EviscerateDecision.GloryIsFull(float.NaN, 100))
    throw new Exception("Glory must reach a known, positive maximum.");
Console.WriteLine("All Eviscerate decision tests passed.");

static void Check(string name, EviscerateState state, EviscerateAction expected) {
    var actual = EviscerateDecision.Choose(state);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}

static void CheckLockout(string name, EviscerateAction action, int castTime, int extra, int expected) {
    var actual = EviscerateDecision.LockoutMs(action, castTime, extra);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}
