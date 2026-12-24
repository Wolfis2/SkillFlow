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
Check("Infernal Cry precedes other skills", ready with {
    CanInfernalCry = true, CanSandblast = true, CanDash = true, HasWarcry = false
}, EviscerateAction.InfernalCry);
Check("Infernal Cry does not interrupt skills", ready with {
    CanInfernalCry = true, SkillInUse = true
}, EviscerateAction.None);
Check("Infernal Cry requires a target", ready with {
    CanInfernalCry = true, Target = false
}, EviscerateAction.None);
Check("ready Sandblast without target", ready with {
    Target = false, CanSandblast = true
}, EviscerateAction.Sandblast);
Check("unavailable Sandblast does not block attacks", ready, EviscerateAction.Engage);
Check("warcry missing", ready with { HasWarcry = false }, EviscerateAction.Warcry);
if (!EviscerateDecision.WhispersTargetAllowed(true, false, false) ||
    EviscerateDecision.WhispersTargetAllowed(false, true, false) ||
    !EviscerateDecision.WhispersTargetAllowed(false, true, true) ||
    EviscerateDecision.WhispersTargetAllowed(false, false, true))
    throw new Exception("Whispers must default to rare/unique targets, with optional normal/magic targets.");
Check("trash skips Whispers", ready with {
    HasWarcry = false,
    CanWarcry = EviscerateDecision.WhispersTargetAllowed(false, true, false)
}, EviscerateAction.Engage);
Check("rare uses Whispers", ready with {
    HasWarcry = false,
    CanWarcry = EviscerateDecision.WhispersTargetAllowed(true, false, false)
}, EviscerateAction.Warcry);
Check("trash can optionally use Whispers", ready with {
    HasWarcry = false,
    CanWarcry = EviscerateDecision.WhispersTargetAllowed(false, true, true)
}, EviscerateAction.Warcry);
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
CheckLockout("low latency preserves protection", EviscerateAction.Engage, 350, 300, 400, latency: 30);
CheckLockout("high latency extends protection", EviscerateAction.Engage, 350, 300, 535, latency: 175, random: 10);
CheckLockout("existing protection covers latency", EviscerateAction.Eviscerate, 350, 300, 660, latency: 150, random: 10);
CheckLockout("random delay is bounded", EviscerateAction.Engage, 350, 300, 430, random: 500);
if (EviscerateDecision.EffectiveCastTimeMs(100000, true, 1000) != 1000 ||
    EviscerateDecision.EffectiveCastTimeMs(100000, false, 1000) != 100000 ||
    EviscerateDecision.EffectiveCastTimeMs(450, true, 1000) != 450 ||
    EviscerateDecision.EffectiveCastTimeMs(99999, true, 1000) != 99999 ||
    EviscerateDecision.EffectiveCastTimeMs(100000, true, 0) != 250)
    throw new Exception("Only the observed broken cast time should use the enabled, bounded fallback.");
if (EviscerateDecision.MaximumGlory(100, 200) != 100 ||
    EviscerateDecision.MaximumGlory(0, 0) != 0 ||
    EviscerateDecision.MaximumGlory(0, 100) != 100 ||
    EviscerateDecision.MaximumGlory(0, 999) != 500)
    throw new Exception("Glory must prefer the reported maximum, with a bounded opt-in fallback.");
Check("unavailable maximum does not cast Sandblast", ready with {
    CanSandblast = EviscerateDecision.GloryIsFull(100, EviscerateDecision.MaximumGlory(0, 0))
}, EviscerateAction.Engage);
Check("configured missing maximum permits full Sandblast", ready with {
    CanSandblast = EviscerateDecision.GloryIsFull(100, EviscerateDecision.MaximumGlory(0, 100))
}, EviscerateAction.Sandblast);
CheckInfernal("initial pack", true, 3, false, long.MaxValue, 0, true);
CheckInfernal("initial boss", true, 1, true, long.MaxValue, 0, true);
CheckInfernal("small trash group waits", true, 2, false, long.MaxValue, 0, false);
CheckInfernal("needs a target", false, 3, false, long.MaxValue, 0, false);
CheckInfernal("respects minimum interval", true, 3, false, 7999, 2, false);
CheckInfernal("recasts after estimated attacks", true, 3, false, 8000, 2, true);
CheckInfernal("does not refresh before attacks spent", true, 3, false, 8000, 1, false);
CheckInfernal("refreshes expired empowerment", true, 3, false, 15000, 0, true);
if (EviscerateDecision.InfernalCryReady(false, true, true, 3, false, long.MaxValue, 0, 2, 8) ||
    EviscerateDecision.InfernalCryReady(true, true, false, 3, false, long.MaxValue, 0, 2, 8))
    throw new Exception("Infernal Cry must be enabled and usable.");
var rotations = new[] { "Bow", "Eviscerate" };
if (RotationSelection.Select("", rotations) != "Eviscerate" ||
    RotationSelection.Select("Bow", rotations) != "Bow" ||
    RotationSelection.Select("missing", rotations) != "Bow" ||
    RotationSelection.Select("", new[] { "Bow" }) != "Bow" ||
    RotationSelection.Select("", Array.Empty<string>()) != "")
    throw new Exception("Rotation selection must prefer Eviscerate only for an empty selection.");
CheckStorage();
if (EviscerateDecision.GloryIsFull(99, 100) ||
    !EviscerateDecision.GloryIsFull(100, 100) ||
    EviscerateDecision.GloryIsFull(100, 200) ||
    !EviscerateDecision.GloryIsFull(200, 200) ||
    EviscerateDecision.GloryIsFull(100, 0) ||
    EviscerateDecision.GloryIsFull(float.NaN, 100))
    throw new Exception("Glory must reach a known, positive maximum.");
var gloryEntries = new Dictionary<long, (long SkillAddress, float Glory)> {
    [0x1000] = (0x2000, 100),
    [0x3000] = (0x4000, 50)
};
if (EviscerateDecision.FindGlory(0x2000, gloryEntries.Values) != 100 ||
    EviscerateDecision.FindGlory(0x1000, gloryEntries.Values) != null ||
    EviscerateDecision.FindGlory(0, gloryEntries.Values) != null)
    throw new Exception("Glory must match the entry's skill address, not its dictionary key.");
gloryEntries[0x5000] = (0x2000, 90);
if (EviscerateDecision.FindGlory(0x2000, gloryEntries.Values) != null ||
    EviscerateDecision.FindGlory(0x2000, new[] { (0x2000L, float.NaN) }) != null ||
    EviscerateDecision.FindGlory(0x2000, new[] { (0x2000L, -1f) }) != null)
    throw new Exception("Ambiguous or invalid Glory readings must be rejected.");
foreach (int size in new[] { 24, 48, 96 }) {
    bool IsFull(bool glow, bool blue) => SandblastIconDetector.IsFull(size, size, (x, y) => {
        double nx = (double)x / size, ny = (double)y / size;
        if (glow && nx >= 0.56 && nx < 0.77 && ny >= 0.32 && ny < 0.59) return Color.White;
        bool top = nx >= 0.30 && nx < 0.49 && ny >= 0.035 && ny < 0.08;
        bool left = nx >= 0.03 && nx < 0.12 && ny >= 0.18 && ny < 0.70;
        bool bottom = nx >= 0.12 && nx < 0.45 && ny >= 0.89 && ny < 0.99;
        return top || left || bottom
            ? blue && (top || left) ? Color.FromArgb(80, 190, 210) : Color.FromArgb(210, 190, 80)
            : Color.Black;
    });
    if (!IsFull(true, false) || !IsFull(true, true) || IsFull(false, true))
        throw new Exception($"Scaled icon classification failed at {size}px.");
}
if (SandblastIconDetector.IsFull(40, 40, (_, _) => Color.Gold) ||
    SandblastIconDetector.IsFull(12, 12, (_, _) => Color.Gold))
    throw new Exception("Obscured or undersized icons must not be treated as full.");
var detector = new SandblastIconDetector();
if (!detector.Poll(1000, () => true) || detector.Confirmed ||
    detector.Poll(1099, () => true) || !detector.Poll(1100, () => true) || !detector.Confirmed)
    throw new Exception("A full icon requires two samples at least 100ms apart.");
detector.MarkCast(1100);
detector.Poll(1200, () => true);
detector.Poll(1300, () => true);
if (detector.Confirmed || !detector.WaitingForConsumption)
    throw new Exception("A persistently full icon must not repeatedly trigger Sandblast.");
detector.ResetSamples();
detector.Poll(1400, () => false);
detector.Poll(1500, () => null);
detector.Poll(1600, () => false);
if (!detector.WaitingForConsumption)
    throw new Exception("A failed read must not confirm icon consumption.");
detector.Poll(1700, () => false);
detector.Poll(1800, () => true);
detector.Poll(1900, () => true);
if (detector.WaitingForConsumption || !detector.Confirmed)
    throw new Exception("Two non-full samples followed by two full samples must rearm Sandblast.");
detector.MarkCast(2000);
detector.Poll(4800, () => true);
detector.Poll(4900, () => true);
if (detector.Confirmed || !detector.WaitingForConsumption)
    throw new Exception("A full icon must not immediately retrigger after an attempted cast.");
detector.Poll(5000, () => true);
if (!detector.Confirmed || detector.WaitingForConsumption)
    throw new Exception("A still-full icon must allow a bounded retry after three seconds.");
detector.MarkCast(5000);
detector.Poll(8000, () => null);
detector.Poll(8100, () => true);
if (detector.Confirmed)
    throw new Exception("A failed read and one full sample must not authorize a retry.");
detector.Poll(8200, () => true);
if (!detector.Confirmed)
    throw new Exception("A retry requires two valid full samples after a failed read.");
Console.WriteLine("All Eviscerate decision tests passed.");

static void Check(string name, EviscerateState state, EviscerateAction expected) {
    var actual = EviscerateDecision.Choose(state);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}
static void CheckLockout(string name, EviscerateAction action, int castTime, int extra, int expected,
    int latency = 0, int random = 0) {
    var actual = EviscerateDecision.LockoutMs(action, castTime, extra, latency, random);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}

static void CheckInfernal(string name, bool target, int nearby, bool rareOrUnique,
    long elapsed, int attacks, bool expected) {
    bool actual = EviscerateDecision.InfernalCryReady(true, target, true, nearby, rareOrUnique,
        elapsed, attacks, 2, 8);
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
}

static void CheckStorage() {
    string root = Path.Combine(AppContext.BaseDirectory, $"migration-test-{Guid.NewGuid():N}");
    string legacy = Path.Combine(root, "legacy"), local = Path.Combine(root, "local");
    string oldBackup = Path.Combine(legacy, "RotationsBackup", "Build");
    string newBackup = Path.Combine(local, "RotationsBackup", "Build");
    try {
        Directory.CreateDirectory(oldBackup);
        File.WriteAllText(Path.Combine(legacy, "rotations.json"), "legacy settings");
        File.WriteAllText(Path.Combine(oldBackup, "existing.txt"), "legacy backup");
        File.WriteAllText(Path.Combine(oldBackup, "missing.txt"), "missing backup");
        Directory.CreateDirectory(newBackup);
        File.WriteAllText(Path.Combine(newBackup, "existing.txt"), "local backup");
        PluginData.Prepare(local, legacy);
        if (File.ReadAllText(Path.Combine(local, "rotations.json")) != "legacy settings" ||
            File.ReadAllText(Path.Combine(newBackup, "existing.txt")) != "local backup" ||
            File.ReadAllText(Path.Combine(newBackup, "missing.txt")) != "missing backup")
            throw new Exception("Migration must copy missing files without overwriting local backups.");
        File.WriteAllText(Path.Combine(local, "rotations.json"), "local settings");
        File.Delete(Path.Combine(newBackup, "missing.txt"));
        PluginData.Prepare(local, legacy);
        if (File.ReadAllText(Path.Combine(local, "rotations.json")) != "local settings" ||
            File.ReadAllText(Path.Combine(legacy, "rotations.json")) != "legacy settings" ||
            File.Exists(Path.Combine(newBackup, "missing.txt")))
            throw new Exception("Migration must preserve both local and legacy settings.");
        PluginData.Prepare(local, local);
    } finally {
        foreach (string file in new[] {
            Path.Combine(legacy, "rotations.json"), Path.Combine(local, "rotations.json"),
            Path.Combine(local, ".legacy-migrated"),
            Path.Combine(oldBackup, "existing.txt"), Path.Combine(oldBackup, "missing.txt"),
            Path.Combine(newBackup, "existing.txt"), Path.Combine(newBackup, "missing.txt")
        }) if (File.Exists(file)) File.Delete(file);
        foreach (string dir in new[] {
            oldBackup, Path.Combine(legacy, "RotationsBackup"), legacy,
            newBackup, Path.Combine(local, "RotationsBackup"), local, root
        }) if (Directory.Exists(dir)) Directory.Delete(dir);
    }
}
