using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Heroes;

/// <summary>
/// Pirate: Cannon (only when loaded; firing empties it), Reload (locks him in place for a while),
/// Fire (burns the whole row ahead; he can't move or act while it burns).
/// His long cannon's ball flies pirate.cannon.range squares (more with the shop's "longer barrel").
/// With the grape shot cannon from the shop, a shot instead blasts every enemy in a small block right in front
/// of him (pirate.grapeshot); it still needs loading.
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

    private bool HasGrapeshot => Hero.Loadout.Holds(Weapons.Grapeshot);

    /// <summary>Reload has no cooldown beyond the reload itself.</summary>
    public override double CooldownLength(AbilitySlot slot) => slot == AbilitySlot.Skill ? 0 : base.CooldownLength(slot);

    public override bool UseBasic()
    {
        if (!Loaded) return false;
        Loaded = false;
        if (HasGrapeshot) FireGrapeshot();
        else FireCannonball();
        return true;
    }

    /// <summary>A heavy ball down his row; it stops at the first enemy or drops at the end of its range.</summary>
    private void FireCannonball()
    {
        var ball = Sim.ShootFromHero(Hero, ProjectileKind.Cannonball, Hero.Pos.Row, Num("ballSpeed"), Num("basicDmg"));
        ball.LastCol = Hero.Pos.Col + Hero.Facing * CannonRange();
    }

    private int CannonRange() =>
        (int)(Num("cannon.range") + Hero.Loadout.Level(Weapons.CannonRange) * Num("cannon.rangePerLevel"));

    /// <summary>Every enemy in the block in front takes the hit at once; the screen shows the spray.</summary>
    private void FireGrapeshot()
    {
        double damage = Num("grapeshot.dmg") + Hero.Loadout.Level(Weapons.GrapeshotDamage) * Num("grapeshot.dmgPerLevel");
        foreach (var square in GrapeshotBlock())
            foreach (var enemy in Sim.Grid.EnemiesAt(square).ToList()) Sim.DamageEnemy(enemy, damage, Hero);
        Sim.Emit(new CombatEvent(CombatEventKind.GrapeShot, Hero.Id, Amount: Hero.Facing, Pos: Hero.Pos));
    }

    /// <summary>
    /// The squares grape shot covers: `depth` columns ahead of him, `rows` rows tall. The block starts at his row
    /// and grows downward, and moves up when it would hang off the bottom of the grid.
    /// </summary>
    public IEnumerable<GridPos> GrapeshotBlock()
    {
        int rows = (int)Num("grapeshot.rows");
        int top = Math.Clamp(Hero.Pos.Row, 0, Math.Max(0, Sim.Grid.Rows - rows));
        for (int row = top; row < top + rows; row++)
            for (int step = 1; step <= (int)Num("grapeshot.depth"); step++)
            {
                var square = new GridPos(row, Hero.Pos.Col + Hero.Facing * step);
                if (Sim.Grid.Contains(square)) yield return square;
            }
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
