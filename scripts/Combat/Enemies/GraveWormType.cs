using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Grave worm. It starts burrowed: it can't be hit, takes up no room and a holy wave passes over it. Each step it
/// moves one row toward the nearest row with a standing hero (heroes don't block it). In that row it shakes the
/// ground (a warning) on the free square in front of the frontmost standing hero, then bursts out there and hits
/// the hero in front of it for eruptDmg (this burst can be parried). From then on it never moves: every
/// biteEvery seconds it bites the hero in front, or turns to face a hero right behind it.
/// </summary>
public sealed class GraveWormType : MeleeType
{
    public const string TypeId = "grave_worm";
    private const string Surfaced = "surfaced";
    private const string Erupting = "erupting";
    private const string Bite = "bite";

    public GraveWormType() : base(TypeId, "grave_worm") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{TypeId}.{key}");

    private static bool IsSurfaced(EnemyUnit enemy) => enemy.Timer(Surfaced) > 0;
    private static bool IsErupting(EnemyUnit enemy) => enemy.Timer(Erupting) > 0;

    public override bool CanBeHit(EnemyUnit enemy, DamageKind kind) => IsSurfaced(enemy);
    public override bool BlocksSquare(EnemyUnit enemy) => IsSurfaced(enemy);
    public override bool CanBeCarried(EnemyUnit enemy) => IsSurfaced(enemy);
    public override string Pose(EnemyUnit enemy) => IsSurfaced(enemy) ? "idle" : "burrowed";

    /// <summary>Underground it travels between rows and picks where to come up; once up, its bites run in Update.</summary>
    public override void Act(EnemyUnit enemy, CombatSim sim)
    {
        if (IsSurfaced(enemy) || IsErupting(enemy)) return;
        int? row = sim.Grid.NearestRowWithStandingHero(enemy.Pos.Row);
        if (row == null) return;
        if (row != enemy.Pos.Row) sim.MoveEnemy(enemy, enemy.Pos.Step(row.Value > enemy.Pos.Row ? 1 : -1, 0));
        else ShakeGroundInFrontOfFrontmostHero(enemy, sim);
    }

    /// <summary>Marks the free square just right of the frontmost standing hero in its row; it bursts out there.</summary>
    private static void ShakeGroundInFrontOfFrontmostHero(EnemyUnit enemy, CombatSim sim)
    {
        var front = sim.Heroes.Where(h => h.IsStanding && h.Pos.Row == enemy.Pos.Row).OrderByDescending(h => h.Pos.Col).First();
        var square = front.Pos.Step(0, 1);
        if (!sim.Grid.IsFreeForHero(square)) return;
        enemy.Timers[Erupting] = 1;
        sim.Mark(new[] { square }, Num(sim, "eruptWarn"), "erupt", (s, _) => Surface(enemy, square, s));
    }

    private static void Surface(EnemyUnit enemy, GridPos square, CombatSim sim)
    {
        enemy.Timers[Erupting] = 0;
        if (enemy.IsDead || !sim.Grid.IsFreeForHero(square)) return; // someone stepped onto it: it tries again later
        enemy.Timers[Surfaced] = 1;
        enemy.Timers[Bite] = Num(sim, "biteEvery");
        sim.MoveEnemy(enemy, square);
        enemy.Facing = Facing.Left;
        sim.Emit(new CombatEvent(CombatEventKind.EnemySurfaced, enemy.Id, Pos: square, Amount: enemy.Facing));
        var hero = EnemyMoves.HeroWithinReach(enemy, sim);
        if (hero != null) sim.AttackHero(hero, new IncomingAttack(enemy, null, Num(sim, "eruptDmg")));
    }

    public override void Update(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        if (!IsSurfaced(enemy)) return;
        enemy.Timers[Bite] = enemy.Timer(Bite) - localDt;
        if (enemy.Timer(Bite) > 0) return;
        enemy.Timers[Bite] = Num(sim, "biteEvery");
        if (!EnemyMoves.StrikeWithinReach(enemy, sim)) TurnToHeroRightBehind(enemy, sim);
    }

    private static void TurnToHeroRightBehind(EnemyUnit enemy, CombatSim sim)
    {
        if (sim.Grid.StandingHeroAt(enemy.Pos.Ahead(-enemy.Facing)) != null) sim.TurnEnemy(enemy);
    }
}
