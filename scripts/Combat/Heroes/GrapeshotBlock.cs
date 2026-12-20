using System;
using System.Collections.Generic;

namespace Quest.Combat.Heroes;

/// <summary>
/// The squares the Pirate's grape shot covers: `depth` columns ahead of him and `rows` rows tall
/// (pirate.grapeshot in tuning.json). The block starts at his row and grows downward, and moves up when it
/// would hang off the bottom of the grid. Shared by the rules (PirateKit) and the screen that draws the spray.
/// </summary>
public static class GrapeshotBlock
{
    /// <summary>The block's top row.</summary>
    public static int TopRow(int heroRow, int rows, int gridRows) => Math.Clamp(heroRow, 0, Math.Max(0, gridRows - rows));

    /// <summary>Every square of the block that is on the grid.</summary>
    public static IEnumerable<GridPos> Squares(GridPos hero, int facing, int depth, int rows, CombatGrid grid)
    {
        int top = TopRow(hero.Row, rows, grid.Rows);
        for (int row = top; row < top + rows; row++)
            for (int step = 1; step <= depth; step++)
            {
                var square = new GridPos(row, hero.Col + facing * step);
                if (grid.Contains(square)) yield return square;
            }
    }
}
