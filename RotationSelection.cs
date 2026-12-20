#nullable enable
namespace SkillFlow;

internal static class RotationSelection {
    public static string Select(string? saved, IEnumerable<string> available) {
        var names = available.ToArray();
        if (!string.IsNullOrEmpty(saved) && names.Contains(saved)) return saved;
        if (string.IsNullOrEmpty(saved) && names.Contains("Eviscerate")) return "Eviscerate";
        return names.FirstOrDefault() ?? "";
    }
}
