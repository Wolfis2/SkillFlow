using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SkillFlow;


public abstract class RotationSkillBase {
    // Logic members
    protected bool _skill_CanBeUsed = false;
    protected bool _canUse = false;
    protected TimeSpan _lastSend = TimeSpan.Zero;

    // Shared properties
    public string Name { get; set; } = "";
    public string ID { get; set; } = "";
    public int WardCost { get; protected set; }
    public int ManaCost { get; protected set; }
    public int CastTimeMS { get; protected set; }
    public long LastSendMS {
        get {
            if (_lastSend == TimeSpan.Zero) return long.MaxValue;
            var elapsed = DateTimeOffset.UtcNow.TimeOfDay - _lastSend;
            return elapsed.TotalMilliseconds < 0
                ? (long)(elapsed.TotalMilliseconds + TimeSpan.FromDays(1).TotalMilliseconds)
                : (long)elapsed.TotalMilliseconds;
        }
    }

    public RotationSkillBase(string name, string id) { Name = name; ID = id; }

    public virtual bool CanUse() {
        return _canUse; 
    }

    public virtual void Reset() {
        ManaCost = 0;
        WardCost = 0;
        CastTimeMS = 0;
        _skill_CanBeUsed = false;
        _canUse = false;
    }
    public virtual void SnapShot(ActorSkill skill, Life player_life) {
        if (skill.Stats.TryGetValue(GameStat.ManaCost, out var manaCost)) ManaCost = manaCost;
        if (skill.Stats.TryGetValue(GameStat.WardCost2, out var wardCost)) WardCost = wardCost;

        _skill_CanBeUsed = skill.CanBeUsed;

        _canUse = _skill_CanBeUsed;
        if (_canUse && ManaCost > 0 && player_life.Mana.Current < ManaCost) _canUse = false;
        if (_canUse && WardCost > 0 && player_life.Ward.Current < WardCost) _canUse = false;

        CastTimeMS = (int)skill.CastTime.TotalMilliseconds;
    }

    // used by engine 
    public void Send() => _lastSend = DateTimeOffset.UtcNow.TimeOfDay;


}