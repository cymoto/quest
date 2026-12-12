using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>Questions about who stands where on the 6 by 10 grid.</summary>
public sealed class CombatGrid
{
    private readonly List<HeroUnit> _heroes;
    private readonly List<EnemyUnit> _enemies;

    public CombatGrid(int rows, int cols, List<HeroUnit> heroes, List<EnemyUnit> enemies)
    {
        Rows = rows;
        Cols = cols;
        _heroes = heroes;
        _enemies = enemies;
    }

    public int Rows { get; }
    public int Cols { get; }
    public int LastCol => Cols - 1;

    public bool Contains(GridPos p) => p.Row >= 0 && p.Row < Rows && p.Col >= 0 && p.Col < Cols;

    /// <summary>Any hero in the square, standing or down.</summary>
    public HeroUnit HeroAt(GridPos p) => _heroes.FirstOrDefault(h => h.Pos == p);

    public HeroUnit StandingHeroAt(GridPos p) => _heroes.FirstOrDefault(h => h.IsStanding && h.Pos == p);

    public IEnumerable<EnemyUnit> EnemiesAt(GridPos p) => _enemies.Where(e => !e.IsDead && e.Pos == p);

    public IEnumerable<EnemyUnit> EnemiesInRow(int row) => _enemies.Where(e => !e.IsDead && e.Pos.Row == row);

    /// <summary>Living enemies in the row strictly ahead of a square in the facing direction.</summary>
    public IEnumerable<EnemyUnit> EnemiesAhead(GridPos from, int facing) =>
        EnemiesInRow(from.Row).Where(e => (e.Pos.Col - from.Col) * facing > 0);

    /// <summary>The squares within 'radius' of 'centre' (a 3 by 3 for radius 1) that are on the grid.</summary>
    public IEnumerable<GridPos> SquaresAround(GridPos centre, int radius)
    {
        for (int r = centre.Row - radius; r <= centre.Row + radius; r++)
            for (int c = centre.Col - radius; c <= centre.Col + radius; c++)
                if (Contains(new GridPos(r, c))) yield return new GridPos(r, c);
    }

    /// <summary>
    /// A hero can enter a square on the grid that holds no hero (standing or down), no enemy that blocks it
    /// (a burrowed grave worm doesn't) and no rubble.
    /// </summary>
    public bool IsFreeForHero(GridPos p) => Contains(p) && HeroAt(p) == null && !BlockingEnemiesAt(p).Any() && !HasRubble(p);

    /// <summary>
    /// Rubble from the Mountain King's boulders: square to seconds left. It blocks walking for heroes and enemies
    /// but shots fly over it.
    /// </summary>
    public Dictionary<GridPos, double> Rubble { get; } = new();

    public bool HasRubble(GridPos p) => Rubble.ContainsKey(p);

    /// <summary>An enemy can walk onto a square on the grid with no rubble (heroes are checked by the step itself).</summary>
    public bool IsWalkableForEnemy(GridPos p) => Contains(p) && !HasRubble(p);

    /// <summary>Living enemies on the square that take up room (not a burrowed worm).</summary>
    public IEnumerable<EnemyUnit> BlockingEnemiesAt(GridPos p) => EnemiesAt(p).Where(e => e.Type.BlocksSquare(e));

    /// <summary>True when a standing hero is in 'from''s row, ahead of it in the direction 'facing'.</summary>
    public bool RowHasStandingHeroAhead(GridPos from, int facing) =>
        _heroes.Any(h => h.IsStanding && h.Pos.Row == from.Row && Math.Sign(h.Pos.Col - from.Col) == facing);

    /// <summary>True when a standing hero is anywhere in the row.</summary>
    public bool RowHasStandingHero(int row) => _heroes.Any(h => h.IsStanding && h.Pos.Row == row);

    /// <summary>The nearest row with a standing hero; ties go to the upper row. Null when nobody is standing.</summary>
    public int? NearestRowWithStandingHero(int fromRow) => NearestRowOf(_heroes.Where(h => h.IsStanding), fromRow);

    private static int? NearestRowOf(IEnumerable<HeroUnit> heroes, int fromRow)
    {
        var rows = heroes.Select(h => h.Pos.Row).Distinct().ToList();
        if (rows.Count == 0) return null;
        return rows.OrderBy(r => Math.Abs(r - fromRow)).ThenBy(r => r).First();
    }

    /// <summary>
    /// The standing hero an enemy at 'from' goes after: the fewest squares away (rows plus columns),
    /// ties to the hero in the nearer row, then the lower id. Null when nobody is standing.
    /// </summary>
    public HeroUnit NearestStandingHero(GridPos from) => _heroes
        .Where(h => h.IsStanding)
        .OrderBy(h => Math.Abs(h.Pos.Row - from.Row) + Math.Abs(h.Pos.Col - from.Col))
        .ThenBy(h => Math.Abs(h.Pos.Row - from.Row))
        .ThenBy(h => h.Id)
        .FirstOrDefault();

    /// <summary>Rows whose square in this column holds no hero, standing or down.</summary>
    public List<int> RowsWithNoHeroAt(int col) =>
        Enumerable.Range(0, Rows).Where(r => HeroAt(new GridPos(r, col)) == null).ToList();
}
