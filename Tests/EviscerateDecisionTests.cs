using SkillFlow;
using System.Numerics;

var ready = new EviscerateState(
    Trigger: true, Safe: true, Target: true, SkillInUse: false,
    HasFrenzy: false, HasWarcry: true,
    CanDash: false, CanWarcry: true, CanSandblast: false, CanEngage: true, CanEviscerate: true);

var barAddresses = new HashSet<long> { 0x2000 };
if (!EviscerateDecision.SkillOnBar(true, 0x1000, barAddresses) ||
    !EviscerateDecision.SkillOnBar(false, 0x2000, barAddresses) ||
    EviscerateDecision.SkillOnBar(false, 0x1000, barAddresses) ||
    EviscerateDecision.SkillOnBar(false, 0, new HashSet<long> { 0 }))
    throw new Exception("A false skill-bar flag may only be overridden by a matching, nonzero skill address.");
if (!EviscerateDecision.ScreenTargetNearCursor(new Vector2(500, 500), new Vector2(500, 580), 1920, 1080, 20) ||
    EviscerateDecision.ScreenTargetNearCursor(new Vector2(500, 500), new Vector2(500, 590), 1920, 1080, 20) ||
    !EviscerateDecision.ScreenTargetNearCursor(new Vector2(1000, 1000), new Vector2(1000, 1160), 3840, 2160, 20) ||
    EviscerateDecision.ScreenTargetNearCursor(new Vector2(100, 100), Vector2.Zero, 1920, 1080, 20) ||
    EviscerateDecision.ScreenTargetNearCursor(new Vector2(float.NaN, 100), new Vector2(100, 100), 1920, 1080, 20) ||
    EviscerateDecision.ScreenTargetNearCursor(new Vector2(500, 500), new Vector2(500, 580), 1920, 1080, 5))
    throw new Exception("Screen targeting must be resolution-scaled, bounded, and reject invalid positions.");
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
int configuredFallback = EviscerateDecision.EffectiveCastTimeMs(100000, true, 400);
CheckLockout("400 ms Engage fallback with jitter", EviscerateAction.Engage, configuredFallback, 300, 460, random: 10);
CheckLockout("400 ms Eviscerate fallback with jitter", EviscerateAction.Eviscerate, configuredFallback, 300, 710, random: 10);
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
float? nativeGlory = EviscerateDecision.FindGlory(0x2000, gloryEntries.Values);
Check("full native Glory triggers Sandblast", ready with {
    CanSandblast = nativeGlory.HasValue && EviscerateDecision.GloryIsFull(nativeGlory.Value, 100)
}, EviscerateAction.Sandblast);
Check("native Glory below maximum does not block attacks", ready with {
    CanSandblast = nativeGlory.HasValue && EviscerateDecision.GloryIsFull(nativeGlory.Value, 200)
}, EviscerateAction.Engage);
gloryEntries[0x5000] = (0x2000, 90);
if (EviscerateDecision.FindGlory(0x2000, gloryEntries.Values) != null ||
    EviscerateDecision.FindGlory(0x2000, new[] { (0x2000L, float.NaN) }) != null ||
    EviscerateDecision.FindGlory(0x2000, new[] { (0x2000L, -1f) }) != null)
    throw new Exception("Ambiguous or invalid Glory readings must be rejected.");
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
