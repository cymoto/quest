using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// The Paladin's parry queue. Every attack aimed at him waits here: melee attackers freeze in their wind-up
/// and enemy shots stop on him. He answers one arrow prompt per attack, in order, each with fresh arrows and
/// a fresh timer. Passing blocks the attack and hits back for counterDamage (with the lance; the war hammer's
/// counterDamage is 0, so its parries only block); missing one lands every queued attack at once.
/// </summary>
public sealed class ParryQueue
{
    private readonly HeroUnit _hero;
    private readonly CombatSim _sim;
    private readonly List<IncomingAttack> _attacks = new();
    private readonly double _counterDamage;

    public ParryQueue(HeroUnit hero, CombatSim sim, double counterDamage)
    {
        _hero = hero;
        _sim = sim;
        _counterDamage = counterDamage;
    }

    public ArrowPrompt Prompt { get; private set; }
    public int Count => _attacks.Count;

    private double Num(string key) => _sim.Tuning.Num($"paladin.{key}");

    /// <summary>Queues an attack. Always true while he is standing.</summary>
    public bool Add(IncomingAttack attack)
    {
        if (_hero.IsDown) return false;
        _attacks.Add(attack);
        HoldAttack(attack);
        if (Prompt == null) StartNextPrompt();
        return true;
    }

    private void HoldAttack(IncomingAttack attack)
    {
        if (attack.IsMelee) attack.Attacker.Frozen = true;
        else _sim.StickProjectile(attack.Projectile, _hero);
    }

    private void ReleaseAttack(IncomingAttack attack)
    {
        if (attack.IsMelee) attack.Attacker.Frozen = false;
        else _sim.EndProjectile(attack.Projectile);
    }

    private void StartNextPrompt()
    {
        Prompt = _attacks.Count == 0 ? null : NewPrompt();
        if (Prompt != null)
            _sim.Emit(new CombatEvent(CombatEventKind.PromptStarted, _hero.Id, Pos: _hero.Pos, Text: "parry"));
    }

    private ArrowPrompt NewPrompt() =>
        ArrowPrompt.Random("parry", (int)Num("parryArrows"), Num("parryWindow"), _sim.Rng)
            .WithAllowance(_hero, _sim);

    public void Update(double dt)
    {
        if (Prompt == null) return;
        Prompt.QueueLength = _attacks.Count;
        Prompt.Tick(dt);
        if (Prompt.IsExpired) Fail();
    }

    public void Press(Arrow arrow)
    {
        if (Prompt == null) return;
        var result = Prompt.Press(arrow);
        if (result == PromptPress.Completed) Pass();
        else if (result != PromptPress.Ignored)
            _sim.Emit(new CombatEvent(CombatEventKind.PromptProgress, _hero.Id, Amount: Prompt.Progress, Pos: _hero.Pos));
    }

    public void Resolve(bool passed)
    {
        if (Prompt == null) return;
        if (passed) Pass();
        else Fail();
    }

    /// <summary>The first attack is blocked and answered: melee damages the attacker, a shot flies back (an anchor just drops).
    /// With no counter damage (the war hammer) it is only blocked.</summary>
    private void Pass()
    {
        var attack = _attacks[0];
        _attacks.RemoveAt(0);
        ReleaseAttack(attack);
        CounterAttack(attack);
        _hero.Totals.Parries++;
        _sim.Emit(new CombatEvent(CombatEventKind.PromptPassed, _hero.Id, attack.SourceId, Pos: _hero.Pos, Text: "Parried!"));
        StartNextPrompt();
    }

    private void CounterAttack(IncomingAttack attack)
    {
        if (_counterDamage <= 0) return;
        if (attack.IsMelee) _sim.DamageEnemy(attack.Attacker, _counterDamage, _hero);
        else if (!attack.Projectile.DropsWhenParried) ReturnShot(attack.Projectile);
    }

    /// <summary>A parried shot flies back down his row the way it came and hits the first enemy in the way.</summary>
    private void ReturnShot(Projectile shot)
    {
        _sim.Launch(new Projectile
        {
            Kind = shot.Kind == ProjectileKind.Rock ? ProjectileKind.ParriedRock : ProjectileKind.ParriedArrow, Row = _hero.Pos.Row, Dir = -shot.Dir, X = _hero.Pos.Col,
            Speed = _sim.Tuning.Num("general.parriedArrowSpeed"), BaseDamage = _counterDamage, Owner = _hero,
        });
    }

    /// <summary>A missed prompt: every attack still queued hits him at once.</summary>
    private void Fail()
    {
        var landing = _attacks.ToList();
        _attacks.Clear();
        Prompt = null;
        _sim.Emit(new CombatEvent(CombatEventKind.PromptFailed, _hero.Id, Amount: landing.Count, Pos: _hero.Pos, Text: "Missed!"));
        foreach (var attack in landing)
        {
            ReleaseAttack(attack);
            _sim.LandAttack(_hero, attack);
        }
    }

    /// <summary>
    /// A queued melee attacker died or was carried off by a holy wave: its attack leaves the queue with no
    /// penalty and the attacker is free to act again.
    /// </summary>
    public void DropAttacksFrom(EnemyUnit enemy)
    {
        int index = _attacks.FindIndex(a => a.IsMelee && a.Attacker == enemy);
        if (index < 0) return;
        ReleaseAttack(_attacks[index]);
        _attacks.RemoveAt(index);
        if (index == 0) StartNextPrompt();
    }

    /// <summary>He went down: the queue clears and held attacks are let go without landing.</summary>
    public void Clear()
    {
        foreach (var attack in _attacks) ReleaseAttack(attack);
        _attacks.Clear();
        Prompt = null;
    }
}
