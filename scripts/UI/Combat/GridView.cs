using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// The grid drawn over the fight's ground picture (FightBackdrop): a faint checkerboard shade, thin teal
/// lines and the spawn column marked. Everything is partly see-through, so the ground shows through and the
/// squares stay easy to read on any background.
/// Drawn with Godot's immediate-style drawing: _Draw runs once (and again after QueueRedraw), and the
/// rectangles it draws stay on screen until the next redraw. Cheap for things that rarely change.
/// </summary>
public partial class GridView : Node2D
{
    // The alpha (fourth number) is how opaque a colour is: 0 invisible, 1 solid. Every other square gets a
    // light black shade for a checkerboard, and the whole grid a slight darkening so the ground stays calm
    // behind the sprites. The lines are teal to match the black and teal HUD.
    private static readonly Color Shade = new(0, 0, 0, 0.18f);
    private static readonly Color CheckerShade = new(0, 0, 0, 0.12f);
    private static readonly Color SpawnTint = new(0.6f, 0.1f, 0.1f, 0.2f);
    private static readonly Color Line = new(Ui.AccentDim, 0.4f);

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
        DrawRect(rect, Shade);
        if ((row + col) % 2 == 1) DrawRect(rect, CheckerShade);
        if (col == SpawnCol) DrawRect(rect, SpawnTint);
        DrawRect(rect, Line, false, 1);
    }
}
