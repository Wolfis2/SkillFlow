using System.Numerics;

namespace SkillFlow;

internal enum EviscerateAction { None, Dash, Warcry, InfernalCry, Sandblast, Engage, Eviscerate }

internal readonly record struct EviscerateState(
    bool Trigger, bool Safe, bool Target, bool SkillInUse,
    bool HasFrenzy, bool HasWarcry,
    bool CanDash, bool CanWarcry, bool CanSandblast, bool CanEngage, bool CanEviscerate,
    bool CanInfernalCry = false);

internal static class EviscerateDecision {
    public static bool SkillOnBar(bool reportedOnBar, long skillAddress, IReadOnlySet<long> barAddresses) =>
        reportedOnBar || (skillAddress != 0 && barAddresses.Contains(skillAddress));

    public static bool ScreenTargetNearCursor(Vector2 cursor, Vector2 target, float width, float height, int radius) {
        if (!float.IsFinite(width) || !float.IsFinite(height) || width <= 0 || height <= 0 ||
            !float.IsFinite(cursor.X) || !float.IsFinite(cursor.Y) ||
            !float.IsFinite(target.X) || !float.IsFinite(target.Y) ||
            cursor.X < 0 || cursor.Y < 0 || cursor.X >= width || cursor.Y >= height ||
            target == Vector2.Zero || target.X < 0 || target.Y < 0 || target.X >= width || target.Y >= height)
            return false;
        float maxDistance = height * 0.08f * Math.Clamp(radius, 5, 50) / 20f;
        return Vector2.DistanceSquared(cursor, target) <= maxDistance * maxDistance;
    }

    public static EviscerateAction Choose(EviscerateState s) {
        if (!s.Trigger || !s.Safe || s.SkillInUse)
            return EviscerateAction.None;
        if (s.Target && s.CanInfernalCry) return EviscerateAction.InfernalCry;
        if (s.CanSandblast) return EviscerateAction.Sandblast;
        if (!s.Target) return EviscerateAction.None;
        if (s.CanDash) return EviscerateAction.Dash;
        if (!s.HasWarcry && s.CanWarcry) return EviscerateAction.Warcry;
        if (s.HasFrenzy && s.CanEviscerate) return EviscerateAction.Eviscerate;
        if (!s.HasFrenzy && s.CanEngage) return EviscerateAction.Engage;
        return EviscerateAction.None;
    }

    public static int LockoutMs(EviscerateAction action, int castTimeMs, int extraProtectionMs,
        int latencyMs = 0, int randomDelayMs = 0) =>
        Math.Max(100, castTimeMs) +
        Math.Max(action == EviscerateAction.Engage ? 50 : Math.Clamp(extraProtectionMs, 100, 1500),
            Math.Clamp(latencyMs, 0, 5000)) + Math.Clamp(randomDelayMs, 0, 30);

    public static int EffectiveCastTimeMs(int reportedMs, bool fallbackEnabled, int fallbackMs) =>
        fallbackEnabled && reportedMs == 100000 ? Math.Clamp(fallbackMs, 250, 3000) : reportedMs;

    public static int MaximumGlory(int reportedMaximum, int fallbackMaximum) =>
        reportedMaximum > 0 ? reportedMaximum : Math.Clamp(fallbackMaximum, 0, 500);

    public static bool GloryIsFull(float glory, int maximum) =>
        maximum > 0 && glory >= maximum;

    public static float? FindGlory(long skillAddress, IEnumerable<(long SkillAddress, float Glory)> entries) {
        if (skillAddress == 0) return null;
        float? result = null;
        bool matched = false;
        foreach (var entry in entries) {
            if (entry.SkillAddress != skillAddress) continue;
            if (matched || !float.IsFinite(entry.Glory) || entry.Glory < 0) return null;
            matched = true;
            result = entry.Glory;
        }
        return result;
    }

    public static bool WhispersTargetAllowed(bool rareOrUnique, bool normalOrMagic, bool allowNormalMagic) =>
        rareOrUnique || (allowNormalMagic && normalOrMagic);

    public static bool InfernalCryReady(bool enabled, bool target, bool skillReady, int nearby,
        bool rareOrUniqueNearby, long elapsedMs, int attacksSinceCry, int estimatedAttacks, int intervalSeconds) =>
        enabled && target && skillReady && (rareOrUniqueNearby || nearby >= 3) &&
        (elapsedMs == long.MaxValue ||
            (elapsedMs >= Math.Clamp(intervalSeconds, 1, 30) * 1000L &&
                (attacksSinceCry >= Math.Clamp(estimatedAttacks, 1, 20) || elapsedMs >= 15000)));
}
