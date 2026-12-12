using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Wraith: the shared melee step, but heroes don't block it (it passes through them). It is solid for solidTime,
/// then faded for fadedTime, over and over. While faded only holy damage touches it, shots fly through it and it
/// can't attack. Its hit also drains faithDrain from the Cleric's meter.
/// </summary>
public sealed class WraithType : MeleeType
{
    public const string TypeId = "wraith";
    /// <summary>Seconds into the current solid-then-faded cycle.</summary>
    private const string Cycle = "cycle";

    public WraithType() : base(TypeId, "wraith") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{TypeId}.{key}");

    /// <summary>1 while faded, 0 while solid.</summary>
    private const string FadedFlag = "faded";

    public static bool IsFaded(EnemyUnit enemy) => enemy.Timer(FadedFlag) > 0;

    public override void UpdateAlways(EnemyUnit enemy, double dt, CombatSim sim)
    {
        double length = Num(sim, "solidTime") + Num(sim, "fadedTime");
        double t = (enemy.Timer(Cycle) + dt) % length;
        enemy.Timers[Cycle] = t;
        enemy.Timers[FadedFlag] = t >= Num(sim, "solidTime") ? 1 : 0;
    }

    public override void Act(EnemyUnit enemy, CombatSim sim) =>
        EnemyMoves.MeleeStep(enemy, sim, passesHeroes: true, canStrike: !IsFaded(enemy));

    public override bool CanBeHit(EnemyUnit enemy, DamageKind kind) => !IsFaded(enemy) || kind == DamageKind.Holy;

    public override void OnHitHero(EnemyUnit enemy, HeroUnit hero, CombatSim sim) => hero.Kit.LoseFaith(Num(sim, "faithDrain"));

    public override string Pose(EnemyUnit enemy) => IsFaded(enemy) ? "faded" : null;
}
