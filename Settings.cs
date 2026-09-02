using DieselExileTools.Common;
using DieselExileTools.ExileCore2;
using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;
using Newtonsoft.Json;
using SColor = System.Drawing.Color;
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

    public int RotationAimLockout = 35;


    public string SelectedRotationName { get; set; } = "";
    public List<RotationRepo> InstalledRotations { get; set; } = new List<RotationRepo>();


    public bool CombatLog_Open = true;
    public bool CombatLog_Show = true;
    public bool CombatLog_Lock = true;
    public float CombatLog_EntryTTL = 10.0f;
    public int CombatLog_MaxEntries = 5;

    public SColor CombatLog_BGColor = SColor.FromArgb(200,0,0,0);
    public SColor CombatLog_NameColor = SColor.FromArgb(0, 176, 255);
    public SColor CombatLog_BehaviourColor = SColor.FromArgb(255, 214, 0);
    public SColor CombatLog_ReasonColor = SColor.FromArgb(207, 216, 220);



}
