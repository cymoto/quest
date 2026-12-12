using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// The shared ranged step (skeleton archer, rock troll): never walks forward. It holds its column and steps up
/// or down toward the nearest row with a standing hero in front of it (to its left). Once in such a row it winds
/// up, then shoots left down the row, every fireEvery seconds. Heroes behind it are ignored. Shots hit the first standing hero they reach (or stop on a parrying Paladin).
/// </summary>
public class RangedType : EnemyType
{
    private readonly string _windupKey;
    private readonly string _shotSpeedKey;
    private readonly ProjectileKind _shot;

    /// <param name="windupKey">tuning key under enemies.&lt;id&gt; for the wind-up seconds ("aimTime", "windup").</param>
    /// <param name="shotSpeedKey">tuning key for the shot's speed in squares a second.</param>
    public RangedType(string id, string sheet, string windupKey, string shotSpeedKey, ProjectileKind shot) : base(id, sheet)
    {
        _windupKey = windupKey;
        _shotSpeedKey = shotSpeedKey;
        _shot = shot;
    }

    protected double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{Id}.{key}");

    public override EnemyStats Stats(CombatSim sim) => EnemyStats.FromTuning(sim.Tuning, Id);

    /// <summary>Each step it only ever changes row; winding up and shooting run on timers in Update.</summary>
    public override void Act(EnemyUnit enemy, CombatSim sim) => EnemyMoves.MoveTowardRowWithHeroInFront(enemy, sim);

    public override void Update(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Reload] = enemy.Timer(EnemyTimers.Reload) - localDt;
        if (!HasTargetInFront(enemy, sim)) { StopWindup(enemy); return; }
        if (IsWindingUp(enemy)) ContinueWindup(enemy, localDt, sim);
        else if (enemy.Timer(EnemyTimers.Reload) <= 0) StartWindup(enemy, sim);
    }

    private static bool HasTargetInFront(EnemyUnit enemy, CombatSim sim) =>
        sim.Grid.RowHasStandingHeroLeftOf(enemy.Pos.Row, enemy.Pos.Col);

    private static bool IsWindingUp(EnemyUnit enemy) => enemy.Timer(EnemyTimers.Aim) > 0;

    private void StartWindup(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Aim] = Num(sim, _windupKey);
        sim.Emit(new CombatEvent(CombatEventKind.EnemyAiming, enemy.Id, Pos: enemy.Pos));
    }

    private static void StopWindup(EnemyUnit enemy) => enemy.Timers[EnemyTimers.Aim] = 0;

    private void ContinueWindup(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Aim] = enemy.Timer(EnemyTimers.Aim) - localDt;
        if (IsWindingUp(enemy)) return;
        Shoot(enemy, sim);
    }

    /// <summary>Shoots, then waits so that shots come every fireEvery seconds including the wind-up.</summary>
    private void Shoot(EnemyUnit enemy, CombatSim sim)
    {
        StopWindup(enemy);
        enemy.Timers[EnemyTimers.Reload] = Num(sim, "fireEvery") - Num(sim, _windupKey);
        enemy.Facing = Facing.Left;
        sim.Emit(new CombatEvent(CombatEventKind.EnemyShot, enemy.Id, Pos: enemy.Pos));
        sim.ShootFromEnemy(enemy, Num(sim, _shotSpeedKey), enemy.AttackDamage, _shot);
    }
}

/// <summary>Skeleton archer: arrows down its row. Counts toward the archer cap.</summary>
public sealed class ArcherType : RangedType
{
    public ArcherType() : base(StarterEnemies.Archer, "archer", "aimTime", "arrowSpeed", ProjectileKind.EnemyArrow) { }

    public override bool IsArcher => true;
}

/// <summary>Rock troll: a giant that lifts a boulder and throws it down its row. Rocks can be parried.</summary>
public sealed class RockTrollType : RangedType
{
    public RockTrollType() : base(StarterEnemies.RockTroll, "rock_troll", "windup", "rockSpeed", ProjectileKind.Rock) { }
}
