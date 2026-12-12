using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Reusable pieces of enemy behaviour. Custom enemy types build their act step from these.
/// Each returns true when it used up the enemy's step.
/// </summary>
public static class EnemyMoves
{
    /// <summary>
    /// The shared melee step: seek a row with a standing hero, else strike within reach,
    /// else turn at the grid edge, else walk one square forward. With a hold column it stops walking
    /// forward once it reaches that column (the ice wizard).
    /// </summary>
    public static void MeleeStep(EnemyUnit enemy, CombatSim sim, int? holdColumn = null)
    {
        if (MoveTowardHeroRow(enemy, sim)) return;
        if (StrikeWithinReach(enemy, sim)) return;
        if (IsHolding(enemy, holdColumn)) return;
        if (TurnAtEdge(enemy, sim)) return;
        WalkForward(enemy, sim);
    }

    /// <summary>True when walking forward would take it past its hold column.</summary>
    public static bool IsHolding(EnemyUnit enemy, int? holdColumn)
    {
        if (holdColumn == null) return false;
        int next = enemy.Ahead().Col;
        return enemy.Facing < 0 ? next < holdColumn : next > holdColumn;
    }

    /// <summary>If its row has no standing hero, moves one row toward the nearest row that has one.</summary>
    public static bool MoveTowardHeroRow(EnemyUnit enemy, CombatSim sim)
    {
        if (sim.Grid.RowHasStandingHero(enemy.Pos.Row)) return false;
        int? target = sim.Grid.NearestRowWithStandingHero(enemy.Pos.Row);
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
