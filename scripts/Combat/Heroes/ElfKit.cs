using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>Elf: Arrow, Pierce, Volley. Pierce and Volley come in M4.</summary>
public sealed class ElfKit : HeroKit
{
    public ElfKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    public override bool UseBasic()
    {
        Sim.ShootFromHero(Hero, ProjectileKind.Arrow, Hero.Pos.Row, Num("arrowSpeed"), Num("basicDmg"));
        return true;
    }

    public override bool UseSkill() => false;
    public override bool UseUlt() => false;
}
