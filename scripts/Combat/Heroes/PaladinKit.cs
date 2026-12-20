using System.Linq;
using Quest.Combat.Prompts;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Heroes;

/// <summary>
/// Paladin (PLAN.md section 5.2): Lance (hits the square in front), Holy lance (a beam that strikes every enemy
/// 1 to 3 squares ahead a moment later), Holy wave (a wall of light that carries every enemy to the far right).
/// When a player controls him, attacks aimed at him go into a parry queue (see ParryQueue).
/// With the war hammer from the shop his basic attack is a slow overhead swing (see HammerSwing) and his
/// parries block without hitting back. The lance's "sharper parry" upgrade adds to the parry's damage.
/// </summary>
public sealed class PaladinKit : HeroKit
{
    private readonly ParryQueue _parry;
    private readonly HammerSwing _hammer;
    /// <summary>A holy lance on its way: where it started, which way, and how long until it lands.</summary>
    private (GridPos From, int Facing, double Left)? _lance;

    public PaladinKit(HeroUnit hero, CombatSim sim) : base(hero, sim)
    {
        _parry = new ParryQueue(hero, sim, ParryCounterDamage());
        _hammer = new HammerSwing(hero, sim);
    }

    private bool HasHammer => Hero.Loadout.Holds(Weapons.Hammer);

    /// <summary>The lance hits back for parryDmg plus each sharper parry level; the hammer doesn't hit back.</summary>
    private double ParryCounterDamage() => HasHammer ? 0
        : Num("parryDmg") + Hero.Loadout.Level(Weapons.LanceParry) * Num("lance.parryDmgPerLevel");

    public override double CooldownLength(AbilitySlot slot) =>
        slot == AbilitySlot.Basic && HasHammer ? _hammer.Cooldown : base.CooldownLength(slot);

    /// <summary>He stands still while the hammer comes down.</summary>
    public override bool CanMove => !_hammer.IsSwinging;
    public override bool CanAct => !_hammer.IsSwinging;

    public override bool UseBasic()
    {
        if (!HasHammer) return HitSquareInFront(Num("basicDmg"));
        _hammer.Start();
        return true;
    }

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
        _hammer.Update(dt);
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

    /// <summary>Going down clears the parry queue and cancels a lance or hammer still on its way.</summary>
    public override void OnDown()
    {
        _parry.Clear();
        _hammer.Cancel();
        _lance = null;
    }

    public override void OnEnemyRemoved(EnemyUnit enemy) => _parry.DropAttacksFrom(enemy);
    public override void OnEnemyCarried(EnemyUnit enemy) => _parry.DropAttacksFrom(enemy);
}
