using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2;
using ExileCore2.Shared;
using Hexa.NET.ImGui;
using System.Numerics;
using System.Reflection;
using static DieselExileTools.ExileCore2.DXT;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace SkillFlow;

public class Plugin : BaseSettingsPlugin<Settings> {

    //--| Properties |-------------------------------------------------------------------------------------------------
    private UserInterface _userInterface;
    private UserInterface UserInterface => _userInterface ??= new UserInterface(this);

    private Engine _engine;
    public Engine Engine => _engine ??= new(this);

    public Dictionary<string, object> AllRotationSettings { get; set; } = new();

    public string RotationsBackupDirectory => Path.Combine(ConfigDirectory, "RotationsBackup");
    public string RotationsSourceDirectory ="";
    public string PluginSourceDirectory = "";
    public string RotationSettingsFile => Path.Combine(ConfigDirectory, "rotations.json");


    private System.Timers.Timer _saveTimer;
    public bool NeedsRestart { get; set; } = false;

    DXT.FloatingToolbar.Button _levelButton;

    private int _currentLevel = 0;
    public void SetButtonLevel(int level) {
        if (level == _currentLevel) return;
        _currentLevel = level;
        if (_levelButton == null || _currentLevel <= 0) return;
        _levelButton.Label = _currentLevel.ToString();
    }

    //--| Initialise |--------------------------------------------------------------------------------------------------
    public override bool Initialise() {
        CanUseMultiThreading = true;
        var myWrapper = PluginManager.Plugins.FirstOrDefault(p => p.Name == this.Name);
        if (myWrapper != null) {
            PluginSourceDirectory = Path.GetDirectoryName(myWrapper.SourceProjectPath);
            RotationsSourceDirectory = Path.Combine(PluginSourceDirectory, "Rotations");
        }

        Initialise_DXT();
        Engine.Initialise();

        Initialise_Rotations();
        return base.Initialise();
    }
    private void Initialise_DXT() {
        DBug.AdditionalTools.Add(new DXT.FloatingToolbar.Button {
            Label = "BGLog",
            Tooltip = DXT.Tooltip.BasicOptions("Toggle Background Action Logging"),
            SetChecked = (bool state) => { Settings.LogInBackground = state; },
            GetChecked = () => Settings.LogInBackground,
        });

        _levelButton = new DXT.FloatingToolbar.Button {
            Label = "0",
            Tooltip = DXT.Tooltip.BasicOptions("Player Level"),
        };
        DBug.AdditionalTools.Add(_levelButton);

        DXT.Initialise(new DXT.Config
        {
            PluginName = Name,
            PluginDirectory = DirectoryFullName,
            GameController = GameController,
            Graphics = Graphics,
            Settings = Settings.DXT,
        });
        DBug.LogHeader = (width, height) => {
            //DXT.Button.Draw($"{Name}Friendly", ref Settings.DebugFriendlyIcon, new DXT.Button.Options { Label = "Friendly", Width = 80, Height = 22 }); ImGui.SameLine();
            //DXT.Button.Draw($"{Name}Monster", ref Settings.DebugMonsterIcon, new DXT.Button.Options { Label = "Monster", Width = 80, Height = 22 }); ImGui.SameLine();
            //DXT.Button.Draw($"{Name}Chest", ref Settings.DebugChestIcon, new DXT.Button.Options { Label = "Chest", Width = 80, Height = 22 }); ImGui.SameLine();
            //DXT.Button.Draw($"{Name}Ingame", ref Settings.DebugMinimapIcon, new DXT.Button.Options { Label = "Ingame", Width = 80, Height = 22 }); ImGui.SameLine();
            //DXT.Button.Draw($"{Name}Misc", ref Settings.DebugMiscIcon, new DXT.Button.Options { Label = "Misc", Width = 80, Height = 22 }); ImGui.SameLine();
            //DXT.Button.Draw($"{Name}User", ref Settings.DebugUser, new DXT.Button.Options { Label = "User", Width = 80, Height = 22 }); ImGui.SameLine();


        };
    }

    public override void OnClose() {
        SaveRotationData();
    }

    //--| Draw Settings |-----------------------------------------------------------------------------------------------
    public override void DrawSettings() {
        ImGui.SetScrollY(0);
        UserInterface.DrawRotationSelector();
        ImGui.Separator();
        if (ImGui.BeginChild("SkillFlowSettings", new Vector2(0, 0), ImGuiChildFlags.None)) {
            UserInterface.Draw();
            if (LoadedRotations.TryGetValue(Settings.SelectedRotationName, out var activeRotation)) activeRotation.DrawSettings();
        }
        ImGui.EndChild();
    }
    //--| Tick |-------------------------------------------------------------------------------------------------------
    public override void Tick() {
        Engine.Tick();
        if (LoadedRotations.TryGetValue(Settings.SelectedRotationName, out var activeRotation)) activeRotation.Tick();
    }
    //--| Render |-----------------------------------------------------------------------------------------------------
    public override void Render() {
        Engine.Render();
        DBug.Render();
        
        if (LoadedRotations.TryGetValue(Settings.SelectedRotationName, out var activeRotation)) activeRotation.Render();
    }

    //--| Rotations |--------------------------------------------------------------------------------------------------------
    public Dictionary<string, RotationBase> LoadedRotations { get; } = new();
    private void Initialise_Rotations() {
        if (!Directory.Exists(ConfigDirectory)) {
            Directory.CreateDirectory(ConfigDirectory);
        }
        _saveTimer = new System.Timers.Timer(30000);
        _saveTimer.Elapsed += (s, e) => SaveRotationData();
        _saveTimer.AutoReset = true;
        _saveTimer.Enabled = true;

        LoadFromFile();
        CheckForMissingRepoFolders();
        LoadRotations();
    }
    public void SaveRotationData() {
        try {
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(AllRotationSettings, Newtonsoft.Json.Formatting.Indented);

            using (var fs = new FileStream(RotationSettingsFile, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            using (var sw = new StreamWriter(fs)) {
                sw.Write(json);
            }
        }
        catch (Exception) { /* Fail silently */ }
    }

    private void CheckForMissingRepoFolders() {
        // 1. Strictly using your property name: RotationBackupFolderPah
        if (!Directory.Exists(RotationsBackupDirectory)) return;

        foreach (string backupRepoFolder in Directory.GetDirectories(RotationsBackupDirectory)) {
            string folderName = Path.GetFileName(backupRepoFolder);

            // 2. Double safety: checking your Settings.InstalledRotations
            if (!Settings.InstalledRotations.Any(r => r.Name == folderName)) continue;

            string activeRepoPath = Path.Combine(RotationsSourceDirectory, folderName);

            if (!Directory.Exists(activeRepoPath)) {
                Directory.CreateDirectory(activeRepoPath);
                foreach (string file in Directory.GetFiles(backupRepoFolder, "*", SearchOption.AllDirectories)) {
                    string relativePath = file.Substring(backupRepoFolder.Length + 1);
                    string destPath = Path.Combine(activeRepoPath, relativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                    File.Copy(file, destPath, true);
                }

                // 3. Flagging the restart for the UI
                NeedsRestart = true;
                DBug.Log($"Restored active repo folder: {folderName}", true);
            }
        }
    }
    private void LoadFromFile() {
        if (File.Exists(RotationSettingsFile)) {
            try {
                string json = File.ReadAllText(RotationSettingsFile);
                AllRotationSettings = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(json)
                                     ?? new Dictionary<string, object>();
            }
            catch (Exception ex) {
                DBug.Log($"Failed to load settings file: {ex.Message}", false);
                AllRotationSettings = new Dictionary<string, object>();
            }
        }
    }
    private void LoadRotations() {

        LoadedRotations.Clear();
        var rotationTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsSubclassOf(typeof(RotationBase)) && !t.IsAbstract);

        foreach (var type in rotationTypes) {
            try {
                if (Activator.CreateInstance(type, new object[] { this }) is RotationBase rotation) {
                    object liveSettingsInstance = rotation.GetSettings();

                    if (liveSettingsInstance != null) {
                        if (AllRotationSettings.TryGetValue(rotation.Name, out var savedData)) {
                            if (savedData != null) {
                                var safeSettings = new Newtonsoft.Json.JsonSerializerSettings {
                                    Error = (sender, args) => {
                                        args.ErrorContext.Handled = true;
                                        DBug.Log($"Ignored stale setting: {args.ErrorContext.Error.Message}", true);
                                    }
                                };

                                string json = Newtonsoft.Json.JsonConvert.SerializeObject(savedData);
                                Newtonsoft.Json.JsonConvert.PopulateObject(json, liveSettingsInstance, safeSettings);
                            }
                        }
                        AllRotationSettings[rotation.Name] = liveSettingsInstance;
                    }

                    rotation.Initialize();
                    LoadedRotations[rotation.Name] = rotation;
                }
            }
            catch (Exception ex) {
                DBug.Log($"Failed to load rotation {type.Name}: {ex}", false);
            }
        }

        if (!string.IsNullOrEmpty(Settings.SelectedRotationName) &&
            !LoadedRotations.ContainsKey(Settings.SelectedRotationName)) {
            Settings.SelectedRotationName = LoadedRotations.Count > 0 ? LoadedRotations.Keys.First() : null;
        }

        if (string.IsNullOrEmpty(Settings.SelectedRotationName) && LoadedRotations.Count > 0) {
            Settings.SelectedRotationName = LoadedRotations.Keys.First();
        }
    }

    private void LoadRotation() {

        LoadedRotations.Clear();
        var rotationTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsSubclassOf(typeof(RotationBase)) && !t.IsAbstract);

        foreach (var type in rotationTypes) {
            try {
                if (Activator.CreateInstance(type, new object[] { this }) is RotationBase rotation) {
                    object liveSettingsInstance = rotation.GetSettings();                                     

                    if (AllRotationSettings.TryGetValue(rotation.Name, out var savedData)) {
                        // 1. Convert the saved data into a JObject
                        var savedJObject = Newtonsoft.Json.Linq.JObject.FromObject(savedData);

                        // 2. Map the data directly into your live instance
                        // This bypasses the Serializer settings that are breaking your save
                        foreach (var property in savedJObject.Properties()) {
                            var prop = liveSettingsInstance.GetType().GetProperty(property.Name);
                            if (prop != null && prop.CanWrite) {
                                // This manually sets the value on the live instance
                                // Json.NET will automatically convert the JToken to the correct type (List, int, bool)
                                prop.SetValue(liveSettingsInstance, property.Value.ToObject(prop.PropertyType));
                            }
                        }
                    }

                    // Always store the updated live instance back
                    AllRotationSettings[rotation.Name] = Newtonsoft.Json.Linq.JObject.FromObject(liveSettingsInstance);

                    rotation.Initialize();
                    LoadedRotations[rotation.Name] = rotation;
                }
            }
            catch (Exception ex) {
                DBug.Log($"Failed to load rotation {type.Name}: {ex}", false);
            }
        }

        if (!string.IsNullOrEmpty(Settings.SelectedRotationName) &&
            !LoadedRotations.ContainsKey(Settings.SelectedRotationName)) {
            Settings.SelectedRotationName = LoadedRotations.Count > 0 ? LoadedRotations.Keys.First() : null;
        }

        if (string.IsNullOrEmpty(Settings.SelectedRotationName) && LoadedRotations.Count > 0) {
            Settings.SelectedRotationName = LoadedRotations.Keys.First();
        }
    }



}
