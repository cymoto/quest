using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Bone hound: the shared melee step, plus a leap. Up to leapsPerLife times, when a standing hero is in the square
/// ahead and the square behind that hero is free, it jumps over the hero and lands facing back (it bites on its
/// next step). It is in the air for airTime seconds and can't be hit.
/// </summary>
public sealed class HoundType : MeleeType
{
    public const string TypeId = "bone_hound";
    private const string LeapsUsed = "leapsUsed";

    public HoundType() : base(TypeId, "bone_hound") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{TypeId}.{key}");

    public override void Act(EnemyUnit enemy, CombatSim sim)
    {
        if (CanLeap(enemy, sim)) Leap(enemy, sim);
        else EnemyMoves.MeleeStep(enemy, sim);
    }

    private static bool CanLeap(EnemyUnit enemy, CombatSim sim) =>
        enemy.Timer(LeapsUsed) < Num(sim, "leapsPerLife")
        && sim.Grid.StandingHeroAt(enemy.Ahead()) != null
        && sim.Grid.IsFreeForHero(enemy.Ahead(2));

    private static void Leap(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[LeapsUsed] = enemy.Timer(LeapsUsed) + 1;
        enemy.Timers[EnemyTimers.Air] = Num(sim, "airTime");
        sim.Emit(new CombatEvent(CombatEventKind.EnemyLeapt, enemy.Id, Pos: enemy.Pos));
        sim.MoveEnemy(enemy, enemy.Ahead(2));
        sim.TurnEnemy(enemy);
    }

    public override void Update(EnemyUnit enemy, double localDt, CombatSim sim) =>
        enemy.Timers[EnemyTimers.Air] = enemy.Timer(EnemyTimers.Air) - localDt;

    private static bool InTheAir(EnemyUnit enemy) => enemy.Timer(EnemyTimers.Air) > 0;

    public override bool CanBeHit(EnemyUnit enemy, DamageKind kind) => !InTheAir(enemy);

    public override string Pose(EnemyUnit enemy) => InTheAir(enemy) ? "leap" : null;
}
