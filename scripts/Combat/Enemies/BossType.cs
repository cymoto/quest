using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// The boss: the crowned purple skeleton drawn large, using the shared melee step.
/// Every summonEvery seconds it calls in summonCount enemies of summonType at the last column.
/// </summary>
public sealed class BossType : MeleeType
{
    private readonly double _drawScale;

    public BossType(double drawScale) : base(StarterEnemies.Boss, "skeleton_boss") => _drawScale = drawScale;

    public override double DrawScale => _drawScale;

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.boss.{key}");

    public override void OnSpawn(EnemyUnit enemy, CombatSim sim) =>
        enemy.Timers[EnemyTimers.Summon] = Num(sim, "summonEvery");

    public override void Update(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Summon] = enemy.Timer(EnemyTimers.Summon) - localDt;
        if (enemy.Timer(EnemyTimers.Summon) > 0) return;
        enemy.Timers[EnemyTimers.Summon] = Num(sim, "summonEvery");
        Summon(sim);
    }

    private static void Summon(CombatSim sim)
    {
        var type = sim.Registry.Get(sim.Tuning.Str("enemies.boss.summonType"));
        for (int i = 0; i < (int)Num(sim, "summonCount"); i++)
        {
            var rows = sim.Grid.RowsWithNoHeroAt(sim.Grid.LastCol);
            if (rows.Count == 0) return;
            sim.SpawnEnemyAt(type, new GridPos(sim.Rng.Pick(rows), sim.Grid.LastCol));
        }
    }
}
