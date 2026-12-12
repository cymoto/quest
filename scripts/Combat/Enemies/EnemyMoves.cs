using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Reusable pieces of enemy behaviour. Custom enemy types build their act step from these.
/// Each returns true when it used up the enemy's step.
/// </summary>
public static class EnemyMoves
{
    /// <summary>
    /// The shared melee step. It goes after the nearest standing hero: first to that hero's row, then it turns to
    /// face them, strikes when they are within reach, or walks one square toward them. With nobody standing it
    /// walks forward and turns at the edge. With a hold column it never walks past that column (the ice wizard).
    /// </summary>
    public static void MeleeStep(EnemyUnit enemy, CombatSim sim, int? holdColumn = null)
    {
        var target = sim.Grid.NearestStandingHero(enemy.Pos);
        if (target == null) { Wander(enemy, sim, holdColumn); return; }
        if (MoveTowardRowOf(enemy, target, sim)) return;
        if (TurnToward(enemy, target, sim)) return;
        if (StrikeWithinReach(enemy, sim)) return;
        if (IsHolding(enemy, holdColumn)) return;
        WalkForward(enemy, sim);
    }

    /// <summary>No hero standing: keep walking forward, turning at the grid edge.</summary>
    private static void Wander(EnemyUnit enemy, CombatSim sim, int? holdColumn)
    {
        if (IsHolding(enemy, holdColumn)) return;
        if (TurnAtEdge(enemy, sim)) return;
        WalkForward(enemy, sim);
    }

    /// <summary>
    /// Moves one row toward the target's row. If a standing hero fills that square, it steps one square along
    /// its row instead (toward the target's column, or forward), so it can come around the hero.
    /// </summary>
    public static bool MoveTowardRowOf(EnemyUnit enemy, HeroUnit target, CombatSim sim)
    {
        if (enemy.Pos.Row == target.Pos.Row) return false;
        var next = enemy.Pos.Step(target.Pos.Row > enemy.Pos.Row ? 1 : -1, 0);
        if (sim.Grid.StandingHeroAt(next) == null) { sim.MoveEnemy(enemy, next); return true; }
        SidestepAround(enemy, sim);
        return true;
    }

    private static void SidestepAround(EnemyUnit enemy, CombatSim sim)
    {
        foreach (int dir in new[] { enemy.Facing, -enemy.Facing })
        {
            var side = enemy.Pos.Step(0, dir);
            if (!sim.Grid.Contains(side) || sim.Grid.StandingHeroAt(side) != null) continue;
            if (dir != enemy.Facing) sim.TurnEnemy(enemy);
            sim.MoveEnemy(enemy, side);
            return;
        }
    }

    /// <summary>Turns around when the target is behind it in its row (uses up the step).</summary>
    public static bool TurnToward(EnemyUnit enemy, HeroUnit target, CombatSim sim)
    {
        int towards = System.Math.Sign(target.Pos.Col - enemy.Pos.Col);
        if (towards == 0 || towards == enemy.Facing) return false;
        sim.TurnEnemy(enemy);
        return true;
    }

    /// <summary>True when walking forward would take it past its hold column.</summary>
    public static bool IsHolding(EnemyUnit enemy, int? holdColumn)
    {
        if (holdColumn == null) return false;
        int next = enemy.Ahead().Col;
        return enemy.Facing < 0 ? next < holdColumn : next > holdColumn;
    }

    /// <summary>
    /// For enemies that shoot left: if no standing hero is left of it in its row, moves one row toward the
    /// nearest row that has one. Heroes behind it (to its right) don't count.
    /// </summary>
    public static bool MoveTowardRowWithHeroInFront(EnemyUnit enemy, CombatSim sim)
    {
        if (sim.Grid.RowHasStandingHeroLeftOf(enemy.Pos.Row, enemy.Pos.Col)) return false;
        int? target = sim.Grid.NearestRowWithStandingHeroLeftOf(enemy.Pos.Row, enemy.Pos.Col);
        if (target == null) return false;
        var next = enemy.Pos.Step(target.Value > enemy.Pos.Row ? 1 : -1, 0);
        if (sim.Grid.StandingHeroAt(next) == null) sim.MoveEnemy(enemy, next);
        return true;
    }

    /// <summary>Strikes the first standing hero up to its reach ahead.</summary>
    public static bool StrikeWithinReach(EnemyUnit enemy, CombatSim sim)
    {
        for (int i = 1; i <= enemy.Reach; i++)
        {
            var square = enemy.Ahead(i);
            if (!sim.Grid.Contains(square)) return false;
            var hero = sim.Grid.StandingHeroAt(square);
            if (hero == null) continue;
            sim.EnemyStrikes(enemy, hero);
            return true;
        }
        return false;
    }

    /// <summary>Turns around when the next square ahead is off the grid.</summary>
    public static bool TurnAtEdge(EnemyUnit enemy, CombatSim sim)
    {
        if (sim.Grid.Contains(enemy.Ahead())) return false;
        sim.TurnEnemy(enemy);
        return true;
    }

    public static void WalkForward(EnemyUnit enemy, CombatSim sim) => sim.MoveEnemy(enemy, enemy.Ahead());
}
