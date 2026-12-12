using System;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// Pirate: Cannon (only when loaded; firing empties it), Reload (locks him in place for a while),
/// Fire (burns the whole row ahead; he can't move or act while it burns).
/// </summary>
public sealed class PirateKit : HeroKit
{
    private double _reloadLeft;
    private double _reloadLength;
    private double _fireLeft;

    public PirateKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    /// <summary>He starts every fight loaded.</summary>
    public bool Loaded { get; private set; } = true;
    public bool IsReloading => _reloadLeft > 0;
    public bool IsBurning => _fireLeft > 0;

    public override bool CanMove => !IsReloading && !IsBurning;
    public override bool CanAct => !IsReloading && !IsBurning;

    /// <summary>Reload has no cooldown beyond the reload itself.</summary>
    public override double CooldownLength(AbilitySlot slot) => slot == AbilitySlot.Skill ? 0 : base.CooldownLength(slot);

    public override bool UseBasic()
    {
        if (!Loaded) return false;
        Loaded = false;
        Sim.ShootFromHero(Hero, ProjectileKind.Cannonball, Hero.Pos.Row, Num("ballSpeed"), Num("basicDmg"));
        return true;
    }

    /// <summary>Takes reloadTime divided by his AGI rate. Fails if he's already loaded.</summary>
    public override bool UseSkill()
    {
        if (Loaded) return false;
        _reloadLength = Num("reloadTime") / Sim.CooldownRate(Hero);
        _reloadLeft = _reloadLength;
        Sim.Emit(new CombatEvent(CombatEventKind.ReloadStarted, Hero.Id, Amount: _reloadLength, Pos: Hero.Pos));
        return true;
    }

    /// <summary>Fire covers every square of the row ahead of him. Fails when he faces the edge.</summary>
    public override bool UseUlt()
    {
        int first = Hero.Pos.Col + Hero.Facing;
        if (!Sim.Grid.Contains(new GridPos(Hero.Pos.Row, first))) return false;
        int last = Hero.Facing > 0 ? Sim.Grid.LastCol : 0;
        double ticks = Num("fireTicksPerSecond");
        _fireLeft = Num("fireDuration");
        Sim.StartFire(new FireZone
        {
            Row = Hero.Pos.Row, FromCol = Math.Min(first, last), ToCol = Math.Max(first, last),
            TimeLeft = _fireLeft, TickEvery = 1 / ticks, TickTimer = 1 / ticks,
            TicksLeft = (int)Math.Round(_fireLeft * ticks),
            DamagePerTick = Num("fireDps") / ticks, Owner = Hero,
        });
        return true;
    }

    public override void Update(double dt)
    {
        _fireLeft = Math.Max(0, _fireLeft - dt);
        if (!IsReloading) return;
        _reloadLeft -= dt;
        if (_reloadLeft > 0) return;
        _reloadLeft = 0;
        Loaded = true;
        Sim.Emit(new CombatEvent(CombatEventKind.ReloadDone, Hero.Id, Pos: Hero.Pos));
    }

    public override void OnDown()
    {
        _reloadLeft = 0;
        _fireLeft = 0;
    }

    public override void FillState(HeroState state)
    {
        state.Loaded = Loaded;
        if (IsReloading) (state.BusyProgress, state.BusyLabel) = (1 - _reloadLeft / _reloadLength, "Reloading");
        else if (IsBurning) (state.BusyProgress, state.BusyLabel) = (_fireLeft / Num("fireDuration"), "Fire");
    }
}
