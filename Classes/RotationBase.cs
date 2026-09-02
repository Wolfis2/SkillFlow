using ExileCore2;
using System;
using System.Collections.Generic;
using System.Text;

namespace SkillFlow;

public abstract class RotationBase {
    public abstract string Name { get; }
    public abstract string Author { get; }
    public abstract string Description { get; }

    protected Plugin Plugin { get; private set; }
    protected Settings PluginSettings => Plugin.Settings;
    protected ExileCore2.GameController GameController => Plugin.GameController;
    protected ExileCore2.Graphics Graphics => Plugin.Graphics;
    protected RotationBase(Plugin plugin) {
        Plugin = plugin;
    }
    public object GetSettings() {
        var field = GetType().GetField("Settings");
        if (field != null) return field.GetValue(this);

        var prop = GetType().GetProperty("Settings");
        return prop?.GetValue(this);
    }
    protected bool IsSkillHeld(RotationSkillBase skill) => Plugin.Engine.IsSkillHeld(skill);
    protected bool IsKeyHeld(Keys key) => Plugin.Engine.IsKeyHeld(key);
    protected RotationSkillBase HeldSkill => Plugin.Engine.HeldSkill;
    protected Keys HeldKey => Plugin.Engine.HeldKey;

    public virtual void Tick() { }
    public abstract void Initialize();
    public abstract void DrawSettings();
    public abstract void Render();
    public abstract RotationAction GetNextAction();
}



