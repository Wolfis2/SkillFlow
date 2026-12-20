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
CheckIcon("full ring", true, true, true, true);
CheckIcon("missing top ring", false, true, true, false);
CheckIcon("missing bottom ring", true, false, true, false);
CheckIcon("missing left ring", true, true, false, false);
CheckIcon("partial ring without full glow", true, true, true, false, glow: false);
foreach (int size in new[] { 24, 32, 48, 96, 128 }) {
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
Check("attacks continue during icon confirmation", ready with {
    IconConfirmationPending = confirmation.Pending
}, EviscerateAction.Engage);
Check("icon confirmation can optionally pause attacks", ready with {
    IconConfirmationPending = confirmation.Pending, PauseForIcon = true
}, EviscerateAction.None);
confirmation.Poll(1300, () => true);
if (!confirmation.Confirmed) throw new Exception("Two positive icon samples should confirm a full icon.");
Check("confirmed icon waits for a fresh safe sample", ready with {
    IconConfirmationPending = true, PauseForIcon = confirmation.Confirmed
}, EviscerateAction.None);
Check("confirmed Sandblast still takes priority", ready with {
    CanSandblast = confirmation.Confirmed
}, EviscerateAction.Sandblast);
confirmation.Reset();
if (confirmation.Pending || confirmation.Confirmed) throw new Exception("Releasing the trigger must reset icon confirmation.");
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
