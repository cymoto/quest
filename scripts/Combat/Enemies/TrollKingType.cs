using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>
/// The Mountain King (PLAN.md section 6.7). Walks and strikes with the shared melee step (the hammer uses the parry
/// queue). Every slamEvery seconds he winds up and slams the 3 by 3 squares in front of him; every boulderEvery
/// seconds he drops boulders on the squares of a few heroes, leaving rubble. Phase 2 at half HP: he calls in a club
/// troll and a rock troll, slams more often and moves faster.
/// </summary>
public sealed class TrollKingType : BigBossType
{
    public const string TypeId = "troll_king";
    private const string SlamTimer = "slam";
    private const string BoulderTimer = "boulder";

    public TrollKingType(TuningData tuning) : base(TypeId, tuning) { }

    protected override void Step(EnemyUnit enemy, CombatSim sim) => EnemyMoves.MeleeStep(enemy, sim);

    private const string SpeedMultTimer = "speedMult";

    public override double SpeedMult(EnemyUnit enemy) => InPhase2(enemy) ? enemy.Timer(SpeedMultTimer) : 1;

    protected override void UpdateAttacks(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        double slamEvery = Num(sim, InPhase2(enemy) ? "phase2SlamEvery" : "slamEvery");
        if (Every(enemy, SlamTimer, localDt, slamEvery)) { Slam(enemy, sim); return; }
        if (Every(enemy, BoulderTimer, localDt, Num(sim, "boulderEvery"))) TossBoulders(enemy, sim);
    }

    // ---- ground slam ----

    /// <summary>Winds up and marks the 3 by 3 squares in front of him; whoever is still there is hit. Not parryable.</summary>
    public void Slam(EnemyUnit enemy, CombatSim sim)
    {
        double warn = Num(sim, "slamWarn");
        BeginAction(enemy, "slam", warn);
        Warn(enemy, sim, SlamSquares(enemy), warn, "slam", (s, squares) =>
        {
            s.HitHeroesOn(squares, Num(s, "slamDmg"), enemy.Id);
            s.Emit(new CombatEvent(CombatEventKind.ScreenShake, enemy.Id, Amount: 1, Pos: enemy.Pos));
        });
    }

    /// <summary>The 3 by 3 squares in front of him: the three columns ahead, from the row above to the row below.</summary>
    private static IEnumerable<GridPos> SlamSquares(EnemyUnit enemy) =>
        from ahead in Enumerable.Range(1, 3)
        from dRow in new[] { -1, 0, 1 }
        select enemy.Ahead(ahead).Step(dRow, 0);

    // ---- boulders ----

    /// <summary>Marks the squares of a few random standing heroes; a boulder drops on each after the warning.</summary>
    public void TossBoulders(EnemyUnit enemy, CombatSim sim)
    {
        var squares = RandomStandingHeroes(sim, (int)Num(sim, "boulderTargets")).Select(h => h.Pos).ToList();
        if (squares.Count == 0) return;
        Warn(enemy, sim, squares, Num(sim, "boulderWarn"), "boulder", (s, landed) =>
        {
            foreach (var square in landed) DropBoulder(enemy, s, square);
        });
    }

    /// <summary>Hits a hero on the square and knocks them to a free square next to it, then leaves rubble there.</summary>
    private void DropBoulder(EnemyUnit enemy, CombatSim sim, GridPos square)
    {
        sim.Emit(new CombatEvent(CombatEventKind.BoulderLanded, enemy.Id, Pos: square));
        var hero = sim.Grid.StandingHeroAt(square);
        if (hero != null)
        {
            sim.DamageHero(hero, Num(sim, "boulderDmg"), enemy.Id);
            var free = SquaresBeside(square).Where(sim.Grid.IsFreeForHero).Cast<GridPos?>().FirstOrDefault();
            if (free != null) sim.PushHero(hero, free.Value);
        }
        sim.PlaceRubble(square, Num(sim, "rubbleTime"));
    }

    /// <summary>The squares next to a square, left first, then up, down and right.</summary>
    private static IEnumerable<GridPos> SquaresBeside(GridPos square) =>
        new[] { square.Step(0, -1), square.Step(-1, 0), square.Step(1, 0), square.Step(0, 1) };

    // ---- phase 2 ----

    protected override void OnPhase2(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[SpeedMultTimer] = Num(sim, "phase2SpeedMult");
        foreach (var typeId in sim.Tuning.Strs($"enemies.{Id}.phase2Calls")) CallIn(sim, typeId, 1);
    }
}
