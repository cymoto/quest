using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>Cleric: Censer (melee), Drain, Heal. Drain and Heal come in M4.</summary>
public sealed class ClericKit : HeroKit
{
    public ClericKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    public override bool UseBasic() => HitSquareInFront(Num("basicDmg"));
    public override bool UseSkill() => false;
    public override bool UseUlt() => false;
}
