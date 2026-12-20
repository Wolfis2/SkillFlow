using DieselExileTools.ExileCore2;
using Hexa.NET.ImGui;
using SColor = System.Drawing.Color;
using SVector2 = System.Numerics.Vector2;

namespace SkillFlow;

public class Template_Rotation : RotationBase {
    public Template_Rotation(Plugin plugin) : base(plugin) { }

    public override string Name => "Template";
    public override string Author => "Your Nick";
    public override string Description => "Profile Description";

    public DefaultSettings Settings = new DefaultSettings();
    public class DefaultSettings {
        public bool Enable = true;
        public bool RotationSettingsOpen = true;
    }
    public override void Initialize() { }
    public override void DrawSettings() {
        if (DXT.CollapsingHeader("Rotation Settings", ref Settings.RotationSettingsOpen)) {
            ImGui.Indent();//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

            ImGui.Checkbox("Enable", ref Settings.Enable);

            ImGui.Unindent();//~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
        }
    }

    public override void Render() {

    }

    public override RotationAction GetNextAction() {
        if (!Settings.Enable) return null;

        return null;
    }

}