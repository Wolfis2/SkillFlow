using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;
using Newtonsoft.Json;
using SDColor = System.Drawing.Color;
using SVector4 = System.Numerics.Vector4;

namespace SkillFlow;

public class RotationRepo {
    public string Url { get; set; }
    public string Name { get; set; }
    public string CurrentHash { get; set; }
    public string LastCommitMessage { get; set; } 
    public bool NeedsUpdate { get; set; }
}
public sealed class Settings : ISettings {
    public ToggleNode Enable { get; set; } = new(true);

    public DXTSettings DXT { get; set; } = new();
    public bool Debug = false;
    public bool LogInBackground = false;
    public bool RunInHideout = true;

    public bool DrawSettingsOpen = true;
    public bool RotationUpdaterOpen = true;

    public bool WeaponTooltip = true;
    public bool WeaponTooltipDebug = false;


    public string SelectedRotationName { get; set; } = "";

    public List<RotationRepo> InstalledRotations { get; set; } = new List<RotationRepo>();

}
