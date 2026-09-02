using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.Shared;
using ExileCore2.Shared.Interfaces;
using ImGuiNET;
using Newtonsoft.Json.Linq;
using System.IO.Compression;
using System.Security.Cryptography;
using static System.Runtime.InteropServices.JavaScript.JSType;
using SDColor = System.Drawing.Color;
using SVector2 = System.Numerics.Vector2;

namespace SkillFlow;


public sealed class UserInterface : PluginModule {
    public UserInterface(Plugin plugin) : base(plugin) { }
    private string _repoInputBuffer = "";
    private bool _isCheckingAllUpdates = false;


    private async System.Threading.Tasks.Task CheckAllRepositoriesForUpdates() {
        _isCheckingAllUpdates = true;

        using (var client = new HttpClient()) {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("DieselExileTools-Updater");

            foreach (var repo in Settings.InstalledRotations) {
                try {
                    // Parse URL from repo.Url
                    var uri = new Uri(repo.Url);
                    string[] parts = uri.AbsolutePath.Trim('/').Split('/');
                    if (parts.Length < 2) continue;

                    string queryUrl = $"https://api.github.com/repos/{parts[0]}/{parts[1]}/commits/main";
                    var response = await client.GetAsync(queryUrl);

                    if (response.IsSuccessStatusCode) {
                        var commitData = JObject.Parse(await response.Content.ReadAsStringAsync());
                        string remoteSha = commitData["sha"]?.ToString();
                        // Update the property directly on the object in your list
                        repo.NeedsUpdate = (string.IsNullOrEmpty(repo.CurrentHash) || repo.CurrentHash != remoteSha);
                        // msg
                        string rawMessage = commitData["commit"]?["message"]?.ToString() ?? "No message";
                        string[] lines = rawMessage.Split(new[] { '\n' }, StringSplitOptions.None);
                        if (lines.Length > 2) {
                            repo.LastCommitMessage = string.Join(" ", lines.Skip(2)).Trim();
                        }
                        else {
                            repo.LastCommitMessage = lines[0].Trim();
                        }
                    }
                }
                catch (Exception ex) {
                    DBug.Log($"Failed checking hash for {repo.Url}: {ex.Message}", false);
                }
            }
        }
        _isCheckingAllUpdates = false;
    }
    private async System.Threading.Tasks.Task DownloadRotaitonRepo(RotationRepo repo) {
        try {
            var uri = new Uri(repo.Url);
            string[] parts = uri.AbsolutePath.Trim('/').Split('/');
            string owner = parts[0];
            string repoName = parts[1];
            string outputDirectory = Path.Combine(Plugin.RotationsSourceDirectory, repoName);

            using (var client = new HttpClient()) {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DieselExileTools-Updater");

                string commitQueryUrl = $"https://api.github.com/repos/{owner}/{repoName}/commits/main";
                var commitResponse = await client.GetAsync(commitQueryUrl);
                string latestRemoteSha = "";

                if (commitResponse.IsSuccessStatusCode) {
                    var json = await commitResponse.Content.ReadAsStringAsync();
                    latestRemoteSha = JObject.Parse(json)["sha"]?.ToString() ?? "";
                }

                string zipDownloadUrl = $"https://api.github.com/repos/{owner}/{repoName}/zipball/main";
                var response = await client.GetAsync(zipDownloadUrl);

                if (!response.IsSuccessStatusCode) return;
                byte[] archiveBytes = await response.Content.ReadAsByteArrayAsync();

                if (Directory.Exists(outputDirectory)) Directory.Delete(outputDirectory, true);
                Directory.CreateDirectory(outputDirectory);

                using (var memoryStream = new MemoryStream(archiveBytes)) {
                    using (var archive = new ZipArchive(memoryStream)) {
                        foreach (ZipArchiveEntry entry in archive.Entries) {
                            string[] pathSegments = entry.FullName.Split(new[] { '/' }, 2);
                            if (pathSegments.Length < 2 || string.IsNullOrEmpty(pathSegments[1])) continue;

                            string relativePath = pathSegments[1];
                            string destinationPath = Path.Combine(outputDirectory, relativePath);

                            if (entry.FullName.EndsWith("/")) {
                                Directory.CreateDirectory(destinationPath);
                            }
                            else {
                                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath));
                                entry.ExtractToFile(destinationPath, true);
                            }
                        }
                    }
                }
                Plugin.NeedsRestart = true;
                if (!string.IsNullOrEmpty(latestRemoteSha)) {
                    repo.CurrentHash = latestRemoteSha;
                }
                repo.NeedsUpdate = false;

                string backupDir = Path.Combine(Plugin.RotationsBackupDirectory, repoName);
                if (Directory.Exists(backupDir)) Directory.Delete(backupDir, true);
                Directory.CreateDirectory(backupDir);
                foreach (string file in Directory.GetFiles(outputDirectory, "*", SearchOption.AllDirectories)) {
                    string relativePath = file.Substring(outputDirectory.Length + 1);
                    string destPath = Path.Combine(backupDir, relativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                    File.Copy(file, destPath, true);
                }

                DBug.Log($"Updated {repoName} successfully!", false);
            }
        }
        catch (Exception ex) {
            DBug.Log($"Download processing failure: {ex.Message}", false);
        }
    }
    private async System.Threading.Tasks.Task AddAndInstallRepo(string repoUrl) {
        var newRepo = new RotationRepo {
            Url = repoUrl,
            Name = repoUrl.Split('/').Last(), 
            CurrentHash = "",                
            NeedsUpdate = false
        };

        Settings.InstalledRotations.Add(newRepo);

        await DownloadRotaitonRepo(newRepo);
    }
    private void RemoveRotation(RotationRepo repoToRemove) {
        if (repoToRemove == null) return;

        string activePath = Path.Combine(Plugin.RotationsSourceDirectory, repoToRemove.Name);
        if (Directory.Exists(activePath)) {
            Directory.Delete(activePath, true);
        }

        string backupPath = Path.Combine(Plugin.RotationsBackupDirectory, repoToRemove.Name);
        if (Directory.Exists(backupPath)) {
            Directory.Delete(backupPath, true);
        }

        if (Settings.InstalledRotations.Contains(repoToRemove)) {
            Settings.InstalledRotations.Remove(repoToRemove);
        }

        DBug.Log($"Rotation {repoToRemove.Name} removed.", true);
    }

    public void Draw() {
        DXT.Button.Draw("ShowDBug", ref Settings.DXT.DBug.ShowToolbar, new DXT.Button.Options {
            Label = "DBug",
            Width = 100,
            Height = 22,
        });
        if (Plugin.NeedsRestart) {
            ImGui.SameLine();
            ImGui.TextColored(SDColor.Red.ToVector4(), "Restart Required");
        }
        ImGui.Checkbox("Enable Rotation in hideout", ref Settings.RunInHideout);

        DXT.Slider.Draw("RotationAimLockout", ref Settings.RotationAimLockout, new DXT.Slider.Options { Min = 0, Max = 50, Step = 5, Width = 100 }); ImGui.SameLine(); ImGui.Text("Rotation Aim Lockout MS");


        var loadedRotations = Plugin.LoadedRotations;

        if (loadedRotations == null || loadedRotations.Count == 0) {
            ImGui.Text("No rotations found.");
        }
        else {
            List<string> rotationNames = loadedRotations.Keys.ToList();
            int currentIndex = rotationNames.IndexOf(Settings.SelectedRotationName);
            if (currentIndex == -1) currentIndex = 0;
            var dropdownOptions = new DXT.Select.Options {
                Items = rotationNames,
                Width = -10,
                Height = 0,
                Tooltip = DXT.Tooltip.BasicOptions("Select the active rotation"),
            };
            ImGui.Text("Select Rotation:");
            ImGui.SameLine();
            if (DXT.Select.Draw("sf_active_rotation_selector", ref currentIndex, dropdownOptions)) {
                // This fires ONLY when the user actively selects a new profile index
                Settings.SelectedRotationName = rotationNames[currentIndex];
            }
        }

        if (DXT.CollapsingHeader("Rotation Updater", ref Settings.RotationUpdaterOpen)) {
            ImGui.Indent();   

            ImGui.Text("Add Rotation Repo:");
            ImGui.SameLine();

            float inputTextWidth = ImGui.GetContentRegionAvail().X - 80f - ImGui.GetStyle().ItemSpacing.X;
            ImGui.SetNextItemWidth(inputTextWidth);
            ImGui.InputText("##NewRepoInput", ref _repoInputBuffer, 512);
            ImGui.SameLine();

            if (ImGui.Button("Add Repo", new SVector2(80, ImGui.GetFrameHeight()))) {
                string trimmedUrl = _repoInputBuffer.Trim();
                // Check valid 
                if (!string.IsNullOrWhiteSpace(trimmedUrl) && !Settings.InstalledRotations.Any(r => r.Url == trimmedUrl)) {
                    _ = AddAndInstallRepo(trimmedUrl);
                    _repoInputBuffer = "";
                }
            }

            
            if (Settings.InstalledRotations.Count > 0) {

                if (_isCheckingAllUpdates) {
                    ImGui.BeginDisabled();
                    ImGui.Button("Checking for updates...", new SVector2(200, ImGui.GetFrameHeight()));
                    ImGui.EndDisabled();
                }
                else {
                    if (ImGui.Button("Check for Updates", new SVector2(200, ImGui.GetFrameHeight()))) {
                        _ = System.Threading.Tasks.Task.Run(() => CheckAllRepositoriesForUpdates());
                    }
                }

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();

                DrawRepoList();
            }
            else {
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();

                ImGui.Text("No rotation repos installed.");

                ImGui.Spacing();
                ImGui.Separator();
            }

            ImGui.Unindent();
        }
        if (DXT.CollapsingHeader("Combat Log", ref Settings.CombatLog_Open)) {
            ImGui.Indent();

            DXT.Checkbox.Draw("Show Floating Combat Log", ref Settings.CombatLog_Show);
            DXT.Checkbox.Draw("Lock Floating Combat Log", ref Settings.CombatLog_Lock);

            DXT.Slider.Draw("CombatLog_EntryTTL", ref Settings.CombatLog_EntryTTL, new DXT.Slider.Options { Width= 100, Max=10, Step=.1f, Format= "%.1fs" } );
            ImGui.SameLine();
            ImGui.Text("Entry time to live");

            DXT.Slider.Draw("Max Entries", ref Settings.CombatLog_MaxEntries, new DXT.Slider.Options { Width = 100, Max = 10 });
            ImGui.SameLine();
            ImGui.Text("Max Entries");

            ImGui.Separator();

            DXT.ColorSelect.Draw("CombatLog_BGColor", "Combat Log BG Color", ref Settings.CombatLog_BGColor);
            ImGui.SameLine();
            ImGui.Text("Combat Log BG Color");

            DXT.ColorSelect.Draw("CombatLog_NameColor", "Entry Name Color", ref Settings.CombatLog_NameColor);
            ImGui.SameLine();
            ImGui.Text("Entry Name Color");

            DXT.ColorSelect.Draw("CombatLog_BehaviourColor", "Entry Behaviour Color", ref Settings.CombatLog_BehaviourColor);
            ImGui.SameLine();
            ImGui.Text("Entry Behaviour Color");

            DXT.ColorSelect.Draw("CombatLog_ReasonColor", "Entry Reason Color", ref Settings.CombatLog_ReasonColor);
            ImGui.SameLine();
            ImGui.Text("Entry Reason Color");



            ImGui.Unindent();
        }





    }

    public void DrawRepoList() {
        RotationRepo repoToRemove = null;

        foreach (var repo in Settings.InstalledRotations) {
            ImGui.PushID(repo.Url); 

            float totalWidth = ImGui.GetContentRegionAvail().X;
            float btnUpdateWidth = 70f;
            float btnRemoveWidth = 70f;
            float spacing = ImGui.GetStyle().ItemSpacing.X;
            float labelWidth = totalWidth - btnUpdateWidth - btnRemoveWidth - (spacing * 2);

            ImGui.BeginGroup();
            if (repo.NeedsUpdate && !string.IsNullOrEmpty(repo.LastCommitMessage)) {
                ImGui.TextUnformatted($"{repo.Name}: ");
                ImGui.SameLine();
                ImGui.TextColored(new System.Numerics.Vector4(0.984f, 0.753f, 0.180f, 1.0f), $"{repo.LastCommitMessage.Split('\n')[0]}");
            }
            else if (!repo.NeedsUpdate) {
                ImGui.TextUnformatted($"{repo.Name}: ");
                ImGui.SameLine();
                // Green text for "Up to Date"
                ImGui.TextColored(new System.Numerics.Vector4(0.2f, 0.8f, 0.2f, 1.0f), "Up to date");
            }
            else {
                ImGui.TextUnformatted(repo.Name);
            }
            ImGui.EndGroup();

            ImGui.SameLine(labelWidth);

            if (repo.NeedsUpdate) {
                ImGui.PushStyleColor(ImGuiCol.Button, new System.Numerics.Vector4(0.12f, 0.45f, 0.74f, 1.0f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new System.Numerics.Vector4(0.18f, 0.55f, 0.85f, 1.0f));

                if (ImGui.Button("Update", new SVector2(btnUpdateWidth, ImGui.GetFrameHeight()))) _ = Task.Run(() => DownloadRotaitonRepo(repo));
                ImGui.PopStyleColor(2);
            }
            else {
                ImGui.BeginDisabled();
                ImGui.Button("Current", new SVector2(btnUpdateWidth, ImGui.GetFrameHeight()));
                ImGui.EndDisabled();
            }

            ImGui.SameLine();

            // Remove Button
            ImGui.PushStyleColor(ImGuiCol.Button, new System.Numerics.Vector4(0.6f, 0.1f, 0.1f, 1f));
            if (ImGui.Button("Remove", new SVector2(btnRemoveWidth, ImGui.GetFrameHeight()))) {
                repoToRemove = repo; 
            }
            ImGui.PopStyleColor();

            ImGui.PopID();
            ImGui.Separator();
        }

        if (repoToRemove != null) RemoveRotation(repoToRemove);        
    }






}






