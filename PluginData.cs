namespace SkillFlow;

internal static class PluginData {
    public static void Prepare(string directory, string legacyDirectory) {
        Directory.CreateDirectory(directory);
        if (string.Equals(Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(legacyDirectory).TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase)) return;
        string marker = Path.Combine(directory, ".legacy-migrated");
        if (File.Exists(marker) || !Directory.Exists(legacyDirectory)) return;

        string oldBackups = Path.Combine(legacyDirectory, "RotationsBackup");
        string newBackups = Path.Combine(directory, "RotationsBackup");
        if (Directory.Exists(oldBackups)) {
            foreach (string source in Directory.EnumerateFiles(oldBackups, "*", SearchOption.AllDirectories)) {
                string destination = Path.Combine(newBackups, Path.GetRelativePath(oldBackups, source));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                if (!File.Exists(destination)) File.Copy(source, destination);
            }
        }

        string oldSettings = Path.Combine(legacyDirectory, "rotations.json");
        string newSettings = Path.Combine(directory, "rotations.json");
        if (File.Exists(oldSettings) && !File.Exists(newSettings)) File.Copy(oldSettings, newSettings);
        File.WriteAllText(marker, "");
    }
}
