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
    /// An enemy that passes through heroes (the wraith) changes row into a hero's square instead of going around,
    /// and one that can't strike right now (a faded wraith) walks on instead.
    /// </summary>
    public static void MeleeStep(EnemyUnit enemy, CombatSim sim, int? holdColumn = null, bool passesHeroes = false,
        bool canStrike = true)
    {
        var target = sim.Grid.NearestStandingHero(enemy.Pos);
        if (target == null) { Wander(enemy, sim, holdColumn); return; }
        if (MoveTowardRowOf(enemy, target, sim, passesHeroes)) return;
        if (TurnToward(enemy, target, sim)) return;
        if (canStrike && StrikeWithinReach(enemy, sim)) return;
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
    /// Moves one row toward the target's row. If a standing hero or rubble fills that square, it steps one square along
    /// its row instead (toward the target's column, or forward), so it can come around the hero.
    /// </summary>
    public static bool MoveTowardRowOf(EnemyUnit enemy, HeroUnit target, CombatSim sim, bool passesHeroes = false)
    {
        if (enemy.Pos.Row == target.Pos.Row) return false;
        var next = enemy.Pos.Step(target.Pos.Row > enemy.Pos.Row ? 1 : -1, 0);
        bool open = sim.Grid.IsWalkableForEnemy(next) && (passesHeroes || sim.Grid.StandingHeroAt(next) == null);
        if (open) { sim.MoveEnemy(enemy, next); return true; }
        SidestepAround(enemy, sim);
        return true;
    }

    private static void SidestepAround(EnemyUnit enemy, CombatSim sim)
    {
        foreach (int dir in new[] { enemy.Facing, -enemy.Facing })
        {
            var side = enemy.Pos.Step(0, dir);
            if (!sim.Grid.IsWalkableForEnemy(side) || sim.Grid.StandingHeroAt(side) != null) continue;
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

    /// <summary>
    /// True when walking forward would take it further left than its hold column. A hold column only stops it
    /// coming toward the heroes' side; it can still turn and walk right to chase a hero behind it.
    /// </summary>
    public static bool IsHolding(EnemyUnit enemy, int? holdColumn) =>
        holdColumn != null && enemy.Facing == Facing.Left && enemy.Ahead().Col < holdColumn;

    /// <summary>
    /// The shared ranged step (enemies that never walk forward): with a standing hero ahead in its row it does
    /// nothing (it is shooting); with one behind it in its row it turns around; otherwise it moves one row toward
    /// the nearest row with a standing hero. Returns true when it used up the step.
    /// </summary>
    public static bool SeekRowToShoot(EnemyUnit enemy, CombatSim sim)
    {
        if (sim.Grid.RowHasStandingHeroAhead(enemy.Pos, enemy.Facing)) return false;
        if (sim.Grid.RowHasStandingHero(enemy.Pos.Row)) { sim.TurnEnemy(enemy); return true; }
        int? target = sim.Grid.NearestRowWithStandingHero(enemy.Pos.Row);
        if (target == null) return false;
        var next = enemy.Pos.Step(target.Value > enemy.Pos.Row ? 1 : -1, 0);
        if (sim.Grid.StandingHeroAt(next) == null) sim.MoveEnemy(enemy, next);
        return true;
    }

    /// <summary>Strikes the first standing hero up to its reach ahead.</summary>
    public static bool StrikeWithinReach(EnemyUnit enemy, CombatSim sim)
    {
        var hero = HeroWithinReach(enemy, sim);
        if (hero == null) return false;
        sim.EnemyStrikes(enemy, hero);
        return true;
    }

    /// <summary>The first standing hero up to its reach ahead, or null.</summary>
    public static HeroUnit HeroWithinReach(EnemyUnit enemy, CombatSim sim)
    {
        for (int i = 1; i <= enemy.Reach; i++)
        {
            var square = enemy.Ahead(i);
            if (!sim.Grid.Contains(square)) return null;
            var hero = sim.Grid.StandingHeroAt(square);
            if (hero != null) return hero;
        }
        return null;
    }

    /// <summary>Turns around when the next square ahead is off the grid.</summary>
    public static bool TurnAtEdge(EnemyUnit enemy, CombatSim sim)
    {
        if (sim.Grid.Contains(enemy.Ahead())) return false;
        sim.TurnEnemy(enemy);
        return true;
    }

    /// <summary>Walks one square ahead, unless rubble is in the way (then it waits).</summary>
    public static void WalkForward(EnemyUnit enemy, CombatSim sim)
    {
        if (!sim.Grid.HasRubble(enemy.Ahead())) sim.MoveEnemy(enemy, enemy.Ahead());
    }
}
