using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>Elf: Arrow (stops at the first enemy), Pierce (hits every enemy ahead), Volley (one arrow per row).</summary>
public sealed class ElfKit : HeroKit
{
    public ElfKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    private double ArrowSpeed => Num("arrowSpeed");

    public override bool UseBasic()
    {
        Sim.ShootFromHero(Hero, ProjectileKind.Arrow, Hero.Pos.Row, ArrowSpeed, Num("basicDmg"));
        return true;
    }

    public override bool UseSkill()
    {
        Sim.ShootFromHero(Hero, ProjectileKind.PierceArrow, Hero.Pos.Row, ArrowSpeed, Num("skillDmg"), pierces: true);
        return true;
    }

    /// <summary>Every row at once, starting from her column, each arrow stopping at its first enemy.</summary>
    public override bool UseUlt()
    {
        for (int row = 0; row < Sim.Grid.Rows; row++)
            Sim.ShootFromHero(Hero, ProjectileKind.Arrow, row, ArrowSpeed, Num("ultDmg"));
        return true;
    }
}
