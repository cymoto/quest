using System;
using System.Linq;
using Quest.Combat;
using Quest.Combat.Heroes;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Tests;

/// <summary>
/// A simple scripted player for balance runs in tests only (the game has no bots). It lines up with the
/// nearest enemy's row, holds a column (melee further forward, ranged at the back), attacks whatever is in
/// reach, uses skills and ults when they'd do something, and passes parry prompts some of the time.
/// </summary>
public sealed class AutoPlayer
{
    private readonly CombatSim _sim;
    private readonly HeroUnit _hero;
    private readonly SeededRandom _rng;
    private readonly double _parrySkill;
    private double _promptAge;

    public AutoPlayer(CombatSim sim, HeroUnit hero, double parrySkill, string seed)
    {
        _sim = sim;
        _hero = hero;
        _parrySkill = parrySkill;
        _rng = new SeededRandom(seed);
    }

    private bool IsMelee => _hero.ClassKey is HeroClasses.Paladin or HeroClasses.Cleric;
    private const int RangedColumn = 1;
    private const int MeleeHomeColumn = 4;

    /// <summary>Ranged heroes hold the back; melee heroes step up to stand right in front of their target.</summary>
    private int WantedColumn(EnemyUnit target) =>
        !IsMelee ? RangedColumn : target == null ? MeleeHomeColumn : Math.Max(0, target.Pos.Col - 1);

    public void Act(double dt)
    {
        if (_hero.IsDown) return;
        if (AnswerPrompt(dt)) return;
        MoveIntoPosition();
        Attack();
    }

    /// <summary>Answers a prompt after a human-ish delay, passing with the given skill.</summary>
    private bool AnswerPrompt(double dt)
    {
        var prompt = _hero.Kit.ActivePrompt;
        if (prompt == null) { _promptAge = 0; return false; }
        _promptAge += dt;
        if (_promptAge < prompt.Duration * 0.5) return true;
        _promptAge = 0;
        _hero.Kit.ResolvePrompt(_rng.Chance(_parrySkill));
        return true;
    }

    private void MoveIntoPosition()
    {
        var target = _sim.Enemies.Where(e => !e.IsDead).OrderBy(e => e.Pos.Col).ThenBy(e => Math.Abs(e.Pos.Row - _hero.Pos.Row)).FirstOrDefault();
        int wantRow = target?.Pos.Row ?? _hero.Pos.Row;
        int dRow = Math.Sign(wantRow - _hero.Pos.Row);
        int dCol = Math.Sign(WantedColumn(target) - _hero.Pos.Col);
        if (dRow != 0) _sim.TryMove(_hero.Id, dRow, 0);
        else if (dCol != 0) _sim.TryMove(_hero.Id, 0, dCol);
        else if (_hero.Facing < 0) _sim.TryMove(_hero.Id, 0, 1);
    }

    private int EnemiesAhead => _sim.Grid.EnemiesAhead(_hero.Pos, _hero.Facing).Count();
    private bool EnemyInFront => _sim.Grid.EnemiesAt(_hero.Ahead()).Any();

    private void Attack()
    {
        switch (_hero.Kit)
        {
            case PaladinKit: Melee(skillWhen: EnemyInFront, ultWhen: _hero.Hp < _hero.MaxHp * 0.6); break;
            case ClericKit cleric: Cleric(cleric); break;
            case ElfKit: Ranged(skillWhen: EnemiesAhead >= 2, ultWhen: _sim.Enemies.Count >= 3); break;
            case PirateKit pirate: Pirate(pirate); break;
        }
    }

    private void Melee(bool skillWhen, bool ultWhen)
    {
        if (EnemyInFront) _sim.UseAbility(_hero.Id, AbilitySlot.Basic);
        if (skillWhen) _sim.UseAbility(_hero.Id, AbilitySlot.Skill);
        if (ultWhen) _sim.UseAbility(_hero.Id, AbilitySlot.Ult);
    }

    /// <summary>Censers whatever is in front; otherwise kneels to charge a holy arrow and lets go at about 3 s.</summary>
    private void Cleric(ClericKit cleric)
    {
        if (cleric.IsCharging)
        {
            if (cleric.ChargeSeconds >= 3 || EnemyInFront) _sim.ReleaseAbility(_hero.Id, AbilitySlot.Skill);
            return;
        }
        if (EnemyInFront) _sim.UseAbility(_hero.Id, AbilitySlot.Basic);
        else if (EnemiesAhead > 0) _sim.UseAbility(_hero.Id, AbilitySlot.Skill);
        _sim.UseAbility(_hero.Id, AbilitySlot.Ult);
    }

    private void Ranged(bool skillWhen, bool ultWhen)
    {
        if (EnemiesAhead > 0) _sim.UseAbility(_hero.Id, AbilitySlot.Basic);
        if (skillWhen) _sim.UseAbility(_hero.Id, AbilitySlot.Skill);
        if (ultWhen) _sim.UseAbility(_hero.Id, AbilitySlot.Ult);
    }

    private void Pirate(PirateKit pirate)
    {
        if (EnemiesAhead >= 3) _sim.UseAbility(_hero.Id, AbilitySlot.Ult);
        if (pirate.Loaded && EnemiesAhead > 0) _sim.UseAbility(_hero.Id, AbilitySlot.Basic);
        if (!pirate.Loaded && !EnemyInFront) _sim.UseAbility(_hero.Id, AbilitySlot.Skill);
    }
}
