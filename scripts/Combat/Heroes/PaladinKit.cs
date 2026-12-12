using System.Linq;
using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// Paladin: Lance (hits the square in front), Shield (on himself), Shield all (every standing hero).
/// When a player controls him, attacks aimed at him go into a parry queue (see ParryQueue).
/// </summary>
public sealed class PaladinKit : HeroKit
{
    private readonly ParryQueue _parry;

    public PaladinKit(HeroUnit hero, CombatSim sim) : base(hero, sim) => _parry = new ParryQueue(hero, sim);

    public override bool UseBasic() => HitSquareInFront(Num("basicDmg"));

    public override bool UseSkill()
    {
        Sim.GiveShield(Hero, Num("skillShield"), Num("skillDuration"));
        return true;
    }

    public override bool UseUlt()
    {
        foreach (var hero in Sim.Heroes.Where(h => h.IsStanding)) Sim.GiveShield(hero, Num("ultShield"), Num("ultDuration"));
        return true;
    }

    public override bool TryIntercept(IncomingAttack attack) => Hero.PlayerControlled && _parry.Add(attack);

    public override void Update(double dt) => _parry.Update(dt);
    public override ArrowPrompt ActivePrompt => _parry.Prompt;
    public override void PressArrow(Arrow arrow) => _parry.Press(arrow);
    public override void ResolvePrompt(bool passed) => _parry.Resolve(passed);
    public override void OnDown() => _parry.Clear();
    public override void OnEnemyRemoved(EnemyUnit enemy) => _parry.DropAttacksFrom(enemy);
}
