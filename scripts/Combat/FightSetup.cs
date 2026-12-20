using System.Collections.Generic;
using Quest.Core;

namespace Quest.Combat;

/// <summary>One hero going into a fight.</summary>
public sealed class HeroSetup
{
    public int PlayerId;
    public string ClassKey;
    public double Hp;
    public double MaxHp;
    public StatBlock Stats;
    /// <summary>The weapon in hand and its upgrades, copied so the shop can't change a fight under way.</summary>
    public Loadout Loadout;
    public bool PlayerControlled = true;
    /// <summary>Starting square, or null for the class's start square from tuning.json.</summary>
    public GridPos? Start;

    public static HeroSetup FromMember(PartyMember m) => new()
    {
        PlayerId = m.PlayerId, ClassKey = m.ClassKey, Hp = m.Hp, MaxHp = m.MaxHp, Stats = m.Stats.Clone(),
        Loadout = m.Loadout.Clone(),
    };

    /// <summary>A fresh hero at full HP with the class's base stats (for debug fights).</summary>
    public static HeroSetup Fresh(int playerId, string classKey, TuningData tuning) =>
        FromMember(new PartyMember(playerId, classKey, tuning));
}

/// <summary>Everything a fight receives from the story (PLAN.md section 6.5).</summary>
public sealed class FightSetup
{
    /// <summary>"fight1", "fight2" or "boss": the entry in tuning.json "fights".</summary>
    public string FightKey = "fight1";
    public List<HeroSetup> Heroes = new();
    public NextFightChanges Changes = new();
    public double BossHpPercent;
    public string BossName = "The boss";
    public string Seed = "debug";
    /// <summary>Mood and time of day of the last story event before the fight: picks the backdrop.</summary>
    public Scenery Scenery = Scenery.Default;
}

/// <summary>How one hero came out of a fight.</summary>
public sealed record HeroResult(int PlayerId, string ClassKey, double Hp, bool IsDown,
    double DamageDealt, double HealingDone, int TimesDowned, int Parries);

/// <summary>What a fight returns to the story map.</summary>
public sealed class FightResult
{
    public bool Won;
    public double Seconds;
    public int WavesCleared;
    public List<HeroResult> Heroes = new();
}
