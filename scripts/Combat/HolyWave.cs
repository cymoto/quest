using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>
/// The Paladin's holy wave (PLAN.md section 5.2): a wall of light that sweeps the grid from the left edge to the
/// right. Each enemy whose square the front passes is picked up and carried along with it, to the far-right column,
/// or to the farthest square left of a standing hero in its row. Heroes aren't moved. A carried enemy drops any
/// attack waiting in a parry queue and, once set down, waits a moment before its next step.
/// </summary>
public sealed class HolyWave
{
    private readonly CombatSim _sim;
    private readonly HeroUnit _caster;
    private readonly HashSet<int> _touched = new();
    private readonly List<(EnemyUnit Enemy, int Destination)> _carried = new();

    public HolyWave(CombatSim sim, HeroUnit caster)
    {
        _sim = sim;
        _caster = caster;
        Front = -0.5;
    }

    /// <summary>Where the front is, in columns (-0.5 is the grid's left edge).</summary>
    public double Front { get; private set; }
    public bool IsDone => Front > _sim.Grid.LastCol + 0.5 && _carried.Count == 0;

    private double Num(string key) => _sim.Tuning.Num($"paladin.holyWave.{key}");

    public void Update(double dt)
    {
        Front += Num("speed") * dt;
        PickUpPassedEnemies();
        MoveCarriedEnemies();
    }

    private void PickUpPassedEnemies()
    {
        foreach (var enemy in _sim.Enemies.Where(e => !e.IsDead && e.Type.CanBeCarried(e) && e.Pos.Col <= Front && _touched.Add(e.Id)).ToList())
            PickUp(enemy);
    }

    private void PickUp(EnemyUnit enemy)
    {
        enemy.Carried = true;
        _carried.Add((enemy, Destination(enemy)));
        foreach (var hero in _sim.Heroes) hero.Kit.OnEnemyCarried(enemy);
        if (Num("dmg") > 0) _sim.DamageEnemy(enemy, Num("dmg"), _caster, DamageKind.Holy);
        _sim.Emit(new CombatEvent(CombatEventKind.EnemyCarried, enemy.Id, Pos: enemy.Pos));
    }

    /// <summary>The far-right column, or the square just left of the first standing hero to its right.</summary>
    private int Destination(EnemyUnit enemy)
    {
        var blocker = _sim.Heroes
            .Where(h => h.IsStanding && h.Pos.Row == enemy.Pos.Row && h.Pos.Col > enemy.Pos.Col)
            .OrderBy(h => h.Pos.Col).FirstOrDefault();
        return blocker == null ? _sim.Grid.LastCol : blocker.Pos.Col - 1;
    }

    /// <summary>Carried enemies ride the front square by square until they reach their destination.</summary>
    private void MoveCarriedEnemies()
    {
        foreach (var (enemy, destination) in _carried.ToList())
        {
            int col = Math.Min(destination, (int)Math.Floor(Front));
            if (col > enemy.Pos.Col && !enemy.IsDead) _sim.MoveEnemy(enemy, new GridPos(enemy.Pos.Row, col));
            if (enemy.IsDead || Front >= destination) SetDown(enemy);
        }
    }

    private void SetDown(EnemyUnit enemy)
    {
        _carried.RemoveAll(c => c.Enemy == enemy);
        enemy.Carried = false;
        enemy.StepTimer = enemy.StepInterval - Num("pushedPause");
    }

    public HolyWaveState ToState() => new() { Front = Front };
}
