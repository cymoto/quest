using System;

namespace Quest.Core;

/// <summary>
/// One player's hero across a run: class, stats with story boosts, current HP, gold and the weapons from the shop.
/// HP, stat, gold and weapon changes carry forward from node to node; nothing carries over between runs.
/// </summary>
public sealed class PartyMember
{
    public int PlayerId { get; }
    public string ClassKey { get; }
    public string DisplayName => HeroClasses.DisplayName(ClassKey);
    public StatBlock BaseStats { get; }
    public StatBlock Stats { get; }
    public double BaseHp { get; }
    public double Hp { get; private set; }
    /// <summary>Gold from won fights, spent in the weapon shop.</summary>
    public int Gold { get; private set; }
    public Loadout Loadout { get; }

    private readonly StatRules _rules;

    public PartyMember(int playerId, string classKey, TuningData tuning)
    {
        PlayerId = playerId;
        ClassKey = classKey;
        _rules = new StatRules(tuning);
        BaseStats = HeroClasses.BaseStats(tuning, classKey);
        Stats = BaseStats.Clone();
        BaseHp = HeroClasses.BaseHp(tuning, classKey);
        Hp = MaxHp;
        Loadout = Loadout.Starting(tuning, classKey);
    }

    public void AddGold(int amount) => Gold += amount;

    /// <summary>Takes gold for a purchase. False (and nothing spent) when there isn't enough.</summary>
    public bool SpendGold(int amount)
    {
        if (amount > Gold) return false;
        Gold -= amount;
        return true;
    }

    public double MaxHp => _rules.MaxHp(BaseHp, Stats.FAI);
    public double HpShare => MaxHp <= 0 ? 0 : Hp / MaxHp;

    /// <summary>Changes a stat. A FAI change moves current HP by the same amount as max HP (never below 1).</summary>
    public void ChangeStat(string stat, int delta)
    {
        int before = Stats[stat];
        Stats[stat] = before + delta;
        if (stat == "FAI") SetHp(Hp + _rules.HpForFaiChange(Stats.FAI - before));
    }

    public void Heal(double amount) => SetHp(Hp + amount);

    /// <summary>Story damage: never takes a hero below 1 HP.</summary>
    public void Hurt(double amount) => SetHp(Math.Max(1, Hp - amount));

    /// <summary>Sets HP after a fight; a downed hero (0 HP) stays at 0 until got up.</summary>
    public void SetHpAfterFight(double hp) => Hp = Math.Clamp(hp, 0, MaxHp);

    private void SetHp(double hp) => Hp = Math.Clamp(hp, 1, MaxHp);
}
