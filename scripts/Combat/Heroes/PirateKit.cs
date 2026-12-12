using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>Pirate: Cannon (only when loaded), Reload, Fire. Reload and Fire come in M4.</summary>
public sealed class PirateKit : HeroKit
{
    public PirateKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    /// <summary>He starts every fight loaded; firing empties the cannon.</summary>
    public bool Loaded { get; private set; } = true;

    public override bool UseBasic()
    {
        if (!Loaded) return false;
        Loaded = false;
        Sim.ShootFromHero(Hero, ProjectileKind.Cannonball, Hero.Pos.Row, Num("ballSpeed"), Num("basicDmg"));
        return true;
    }

    /// <summary>Reload has no cooldown beyond the reload itself.</summary>
    public override double CooldownLength(AbilitySlot slot) => slot == AbilitySlot.Skill ? 0 : base.CooldownLength(slot);

    public override bool UseSkill() => false;
    public override bool UseUlt() => false;
}
