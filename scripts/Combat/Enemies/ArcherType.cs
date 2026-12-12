using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Skeleton archer: never walks forward. It stays on its column and steps up or down toward the nearest row
/// with a standing hero. Once in such a row it aims, then shoots left down the row, every fireEvery seconds.
/// Its arrows hit the first standing hero they reach (or stop on a parrying Paladin).
/// </summary>
public sealed class ArcherType : EnemyType
{
    public ArcherType() : base(StarterEnemies.Archer, "archer") { }

    public override bool IsArcher => true;

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.skeleton_archer.{key}");

    public override EnemyStats Stats(CombatSim sim) => EnemyStats.FromTuning(sim.Tuning, Id);

    /// <summary>Each step it only ever changes row; aiming and shooting run on timers in Update.</summary>
    public override void Act(EnemyUnit enemy, CombatSim sim) => EnemyMoves.MoveTowardHeroRow(enemy, sim);

    public override void Update(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Reload] = enemy.Timer(EnemyTimers.Reload) - localDt;
        if (!sim.Grid.RowHasStandingHero(enemy.Pos.Row)) { StopAiming(enemy); return; }
        if (IsAiming(enemy)) ContinueAiming(enemy, localDt, sim);
        else if (enemy.Timer(EnemyTimers.Reload) <= 0) StartAiming(enemy, sim);
    }

    private static bool IsAiming(EnemyUnit enemy) => enemy.Timer(EnemyTimers.Aim) > 0;

    private static void StartAiming(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Aim] = Num(sim, "aimTime");
        sim.Emit(new CombatEvent(CombatEventKind.EnemyAiming, enemy.Id, Pos: enemy.Pos));
    }

    private static void StopAiming(EnemyUnit enemy) => enemy.Timers[EnemyTimers.Aim] = 0;

    private static void ContinueAiming(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        enemy.Timers[EnemyTimers.Aim] = enemy.Timer(EnemyTimers.Aim) - localDt;
        if (IsAiming(enemy)) return;
        Shoot(enemy, sim);
    }

    /// <summary>Shoots, then waits so that shots come every fireEvery seconds including the aim.</summary>
    private static void Shoot(EnemyUnit enemy, CombatSim sim)
    {
        StopAiming(enemy);
        enemy.Timers[EnemyTimers.Reload] = Num(sim, "fireEvery") - Num(sim, "aimTime");
        enemy.Facing = Facing.Left;
        sim.Emit(new CombatEvent(CombatEventKind.EnemyShot, enemy.Id, Pos: enemy.Pos));
        sim.ShootFromEnemy(enemy, Num(sim, "arrowSpeed"), enemy.Damage);
    }
}
