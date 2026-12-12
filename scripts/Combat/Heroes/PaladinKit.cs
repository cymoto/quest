using System.Linq;
using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// Paladin (PLAN.md section 5.2): Lance (hits the square in front), Holy lance (a beam that strikes every enemy
/// 1 to 3 squares ahead a moment later), Holy wave (a wall of light that carries every enemy to the far right).
/// When a player controls him, attacks aimed at him go into a parry queue (see ParryQueue).
/// </summary>
public sealed class PaladinKit : HeroKit
{
    private readonly ParryQueue _parry;
    /// <summary>A holy lance on its way: where it started, which way, and how long until it lands.</summary>
    private (GridPos From, int Facing, double Left)? _lance;

    public PaladinKit(HeroUnit hero, CombatSim sim) : base(hero, sim) => _parry = new ParryQueue(hero, sim);

    public override bool UseBasic() => HitSquareInFront(Num("basicDmg"));

    /// <summary>The beam goes out now; its damage lands hitDelay seconds later, as it reaches full length.</summary>
    public override bool UseSkill()
    {
        _lance = (Hero.Pos, Hero.Facing, Num("holyLance.hitDelay"));
        Sim.Emit(new CombatEvent(CombatEventKind.HolyLance, Hero.Id, Amount: Hero.Facing, Pos: Hero.Pos));
        return true;
    }

    /// <summary>Every enemy in the next `reach` squares of his row, stacked ones too; heroes in the way don't block it.</summary>
    private void LandLance(GridPos from, int facing)
    {
        for (int i = 1; i <= (int)Num("holyLance.reach"); i++)
        {
            var square = from.Ahead(facing, i);
            if (!Sim.Grid.Contains(square)) break;
            foreach (var enemy in Sim.Grid.EnemiesAt(square).ToList()) Sim.DamageEnemy(enemy, Num("holyLance.dmg"), Hero, DamageKind.Holy);
        }
    }

    public override bool UseUlt()
    {
        Sim.StartHolyWave(Hero);
        return true;
    }

    public override void Update(double dt)
    {
        UpdateLance(dt);
        _parry.Update(dt);
    }

    private void UpdateLance(double dt)
    {
        if (_lance is not var (from, facing, left)) return;
        left -= dt;
        if (left > 0) { _lance = (from, facing, left); return; }
        _lance = null;
        LandLance(from, facing);
    }

    public override bool TryIntercept(IncomingAttack attack) => Hero.PlayerControlled && _parry.Add(attack);

    public override ArrowPrompt ActivePrompt => _parry.Prompt;
    public override void PressArrow(Arrow arrow) => _parry.Press(arrow);
    public override void ResolvePrompt(bool passed) => _parry.Resolve(passed);

    /// <summary>Going down clears the parry queue and cancels a lance still on its way.</summary>
    public override void OnDown()
    {
        _parry.Clear();
        _lance = null;
    }

    public override void OnEnemyRemoved(EnemyUnit enemy) => _parry.DropAttacksFrom(enemy);
    public override void OnEnemyCarried(EnemyUnit enemy) => _parry.DropAttacksFrom(enemy);
}
