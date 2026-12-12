using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>Paladin: Lance (melee), Shield (self), Shield all (party). Parry comes in M4.</summary>
public sealed class PaladinKit : HeroKit
{
    public PaladinKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    public override bool UseBasic() => HitSquareInFront(Num("basicDmg"));
    public override bool UseSkill() => false;
    public override bool UseUlt() => false;
}
