using SkillFlow;
using System.Drawing;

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
CheckLockout("Engage retry protection", EviscerateAction.Engage, 350, 300, 400);
CheckLockout("Eviscerate keeps configured protection", EviscerateAction.Eviscerate, 350, 300, 650);
CheckLockout("Engage minimum cast time", EviscerateAction.Engage, 0, 300, 150);
if (EviscerateDecision.GloryIsFull(99, 100) ||
    !EviscerateDecision.GloryIsFull(100, 100) ||
    EviscerateDecision.GloryIsFull(100, 200) ||
    !EviscerateDecision.GloryIsFull(200, 200) ||
    EviscerateDecision.GloryIsFull(100, 0) ||
    EviscerateDecision.GloryIsFull(float.NaN, 100))
    throw new Exception("Glory must reach a known, positive maximum.");
CheckIcon("full ring", true, true, true, true);
CheckIcon("missing top ring", false, true, true, false);
CheckIcon("missing bottom ring", true, false, true, false);
CheckIcon("missing left ring", true, true, false, false);
CheckIcon("partial ring without full glow", true, true, true, false, glow: false);
if (!SandblastIconDetector.IsFull(100, 100, (x, y) => {
    if (x >= 56 && x < 77 && y >= 32 && y < 59) return Color.White;
    bool ring = (x >= 30 && x < 37 && y >= 3 && y < 6) ||
        (x >= 12 && x < 22 && y >= 89 && y < 99) ||
        (x >= 3 && x < 5 && y >= 18 && y < 70);
    return ring ? Color.FromArgb(210, 190, 80) : Color.Black;
})) throw new Exception("A full icon with partially obscured gold highlights should be recognized.");
if (SandblastIconDetector.IsFull(100, 100, (x, y) => {
    bool ring = (x >= 30 && x < 46 && y >= 3 && y < 6) ||
        (x >= 12 && x < 45 && y >= 89 && y < 99) ||
        (x >= 3 && x < 12 && y >= 18 && y < 70);
    return ring ? Color.FromArgb(210, 190, 80) : Color.Black;
})) throw new Exception("A nearly full ring without its full-Glory glow must not be treated as full.");
if (SandblastIconDetector.IsFull(40, 40, (_, _) => Color.Gold))
    throw new Exception("A solid yellow obstruction must not be treated as a full icon.");
if (SandblastIconDetector.IsFull(12, 12, (_, _) => Color.Gold))
    throw new Exception("An icon too small to inspect must not be treated as full.");
var confirmation = new SandblastIconDetector();
if (!confirmation.Poll(1000, () => true)) throw new Exception("The first icon sample should be taken.");
if (!confirmation.Pending || confirmation.Confirmed) throw new Exception("One positive icon sample must wait for confirmation.");
if (confirmation.Poll(1099, () => true)) throw new Exception("A stale icon sample must not authorize Sandblast.");
if (!confirmation.Pending || confirmation.Confirmed) throw new Exception("Icon samples must be at least 100ms apart.");
confirmation.Poll(1100, () => false);
if (confirmation.Pending || confirmation.Confirmed) throw new Exception("A negative icon sample must reset confirmation.");
confirmation.Poll(1200, () => true);
confirmation.Poll(1300, () => true);
if (!confirmation.Confirmed) throw new Exception("Two positive icon samples should confirm a full icon.");
confirmation.Reset();
if (confirmation.Pending || confirmation.Confirmed) throw new Exception("Releasing the trigger must reset icon confirmation.");
Console.WriteLine("All Eviscerate decision tests passed.");

static void Check(string name, EviscerateState state, EviscerateAction expected) {
    var actual = EviscerateDecision.Choose(state);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}

static void CheckLockout(string name, EviscerateAction action, int castTime, int extra, int expected) {
    var actual = EviscerateDecision.LockoutMs(action, castTime, extra);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}

static void CheckIcon(string name, bool top, bool bottom, bool left, bool expected, bool glow = true) {
    var actual = SandblastIconDetector.IsFull(100, 100, (x, y) => {
        if (glow && x >= 56 && x < 77 && y >= 32 && y < 59) return Color.White;
        bool ring = (top && x >= 30 && x < 49 && y >= 3 && y < 6) ||
            (bottom && x >= 12 && x < 45 && y >= 89 && y < 99) ||
            (left && x >= 3 && x < 12 && y >= 18 && y < 70);
        return ring ? Color.FromArgb(210, 190, 80) : Color.Black;
    });
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}
