using System;

namespace Quest.Combat;

/// <summary>A square on the grid. Row 0 is the top, column 0 the left edge.</summary>
public readonly record struct GridPos(int Row, int Col)
{
    public GridPos Step(int dRow, int dCol) => new(Row + dRow, Col + dCol);

    /// <summary>The square next to this one in the facing direction (+1 right, -1 left).</summary>
    public GridPos Ahead(int facing, int squares = 1) => new(Row, Col + facing * squares);

    public int DistanceTo(GridPos other) => Math.Abs(Row - other.Row) + Math.Abs(Col - other.Col);

    public override string ToString() => $"({Row},{Col})";
}

/// <summary>Facing is +1 for right and -1 for left.</summary>
public static class Facing
{
    public const int Right = 1;
    public const int Left = -1;
}
