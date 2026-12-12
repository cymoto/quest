using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// Placeholder grid tiles: a checkerboard floor with the spawn column marked.
/// Drawn with Godot's immediate-style drawing: _Draw runs once (and again after QueueRedraw), and the
/// rectangles it draws stay on screen until the next redraw. Cheap for things that rarely change.
/// </summary>
public partial class GridView : Node2D
{
    private static readonly Color TileA = new(0.17f, 0.19f, 0.16f);
    private static readonly Color TileB = new(0.20f, 0.22f, 0.18f);
    private static readonly Color SpawnTint = new(0.5f, 0.1f, 0.1f, 0.18f);
    private static readonly Color Line = new(0, 0, 0, 0.25f);

    public int Rows { get; set; } = 6;
    public int Cols { get; set; } = 10;
    public int SpawnCol { get; set; } = 9;

    public override void _Draw()
    {
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++) DrawTile(r, c);
    }

    private void DrawTile(int row, int col)
    {
        var rect = CombatLayout.SquareRect(row, col);
        DrawRect(rect, (row + col) % 2 == 0 ? TileA : TileB);
        if (col == SpawnCol) DrawRect(rect, SpawnTint);
        DrawRect(rect, Line, false, 1);
    }
}
