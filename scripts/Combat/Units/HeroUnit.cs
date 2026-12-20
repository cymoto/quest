using System;
using System.Collections.Generic;
using Quest.Combat.Heroes;
using Quest.Core;

namespace Quest.Combat.Units;

/// <summary>A hero's three abilities: basic attack (left click), skill (right click) and ultimate (Q).</summary>
public enum AbilitySlot { Basic, Skill, Ult }

/// <summary>Totals for the end screen.</summary>
public sealed class HeroTotals
{
    public double DamageDealt;
    public double HealingDone;
    public int TimesDowned;
    public int Parries;
}

/// <summary>A hero on the grid: stats, shield, cooldowns, down state and the class kit that holds the abilities.</summary>
public sealed class HeroUnit : CombatUnit
{
    private readonly Dictionary<AbilitySlot, double> _cooldownLeft = new()
    {
        [AbilitySlot.Basic] = 0, [AbilitySlot.Skill] = 0, [AbilitySlot.Ult] = 0,
    };

    public HeroUnit(int id, HeroSetup setup, GridPos start)
        : base(id, start, Combat.Facing.Right, setup.Hp, setup.MaxHp)
    {
        PlayerId = setup.PlayerId;
        ClassKey = setup.ClassKey;
        Stats = setup.Stats.Clone();
        PlayerControlled = setup.PlayerControlled;
        Loadout = setup.Loadout?.Clone() ?? Loadout.Empty();
        IsDown = setup.Hp <= 0;
    }

    public int PlayerId { get; }
    public string ClassKey { get; }
    public string DisplayName => HeroClasses.DisplayName(ClassKey);
    public StatBlock Stats { get; }
    /// <summary>The weapon in hand and its upgrade levels, bought in the shop. Fixed for the whole fight.</summary>
    public Loadout Loadout { get; }
    /// <summary>Player-controlled heroes get arrow prompts; debug idle heroes don't.</summary>
    public bool PlayerControlled { get; set; }
    /// <summary>Debug: HP never drops below 1.</summary>
    public bool Invulnerable { get; set; }
    /// <summary>How fast it moves and recharges: 1 normally, lower in an ice wizard's row. Set every frame.</summary>
    public double AuraRate { get; set; } = 1;

    /// <summary>A slow that wears off (the lich's frost lance): its rate while it lasts, else 1.</summary>
    public double TimedSlowRate => _timedSlowLeft > 0 ? _timedSlowRate : 1;
    private double _timedSlowLeft;
    private double _timedSlowRate = 1;

    /// <summary>Slows the hero to 'rate' for 'seconds'. A new slow replaces the old one.</summary>
    public void ApplyTimedSlow(double rate, double seconds)
    {
        _timedSlowRate = rate;
        _timedSlowLeft = seconds;
    }

    public void TickTimedSlow(double dt) => _timedSlowLeft = Math.Max(0, _timedSlowLeft - dt);

    public HeroKit Kit { get; set; }
    public HeroTotals Totals { get; } = new();

    public bool IsDown { get; private set; }
    public bool IsStanding => !IsDown;

    public double Shield { get; private set; }
    public double ShieldTimeLeft { get; private set; }
    public double MoveCooldownLeft { get; set; }

    public double CooldownLeft(AbilitySlot slot) => _cooldownLeft[slot];
    public bool IsReady(AbilitySlot slot) => _cooldownLeft[slot] <= 0;
    public void SetCooldown(AbilitySlot slot, double seconds) => _cooldownLeft[slot] = Math.Max(0, seconds);

    /// <summary>Counts cooldowns down at the hero's AGI rate.</summary>
    public void TickCooldowns(double dt, double agiRate)
    {
        foreach (var slot in Enum.GetValues<AbilitySlot>()) _cooldownLeft[slot] = Math.Max(0, _cooldownLeft[slot] - dt * agiRate);
    }

    /// <summary>A new shield keeps the larger of the old and new amounts and the longer time.</summary>
    public void AddShield(double amount, double seconds)
    {
        Shield = Math.Max(Shield, amount);
        ShieldTimeLeft = Math.Max(ShieldTimeLeft, seconds);
    }

    public void TickShield(double dt)
    {
        if (ShieldTimeLeft <= 0) return;
        ShieldTimeLeft = Math.Max(0, ShieldTimeLeft - dt);
        if (ShieldTimeLeft <= 0) Shield = 0;
    }

    /// <summary>Takes damage on the shield first; returns what is left for HP.</summary>
    public double AbsorbWithShield(double damage)
    {
        double absorbed = Math.Min(Shield, damage);
        Shield -= absorbed;
        if (Shield <= 0) ShieldTimeLeft = 0;
        return damage - absorbed;
    }

    public void GoDown()
    {
        Hp = 0;
        IsDown = true;
        Shield = 0;
        ShieldTimeLeft = 0;
        Totals.TimesDowned++;
    }

    public void Revive(double hp)
    {
        IsDown = false;
        Hp = Math.Min(hp, MaxHp);
    }
}
