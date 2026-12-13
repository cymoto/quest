using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// The grid laid over the fight's ground picture (FightBackdrop): a faint checkerboard shade with thin teal
/// lines, and the spawn column tinted red. Both are see-through pictures from assets/ui, so the ground shows
/// through and the squares stay easy to read on any background.
/// The checkerboard is one picture of two by two squares repeated across the grid (a TextureRect with
/// StretchMode Tile repeats its texture instead of stretching it).
/// </summary>
public partial class GridView : Node2D
{
    private TextureRect _squares;
    private TextureRect _spawn;

    public override void _Ready()
    {
        _squares = Tiled("grid_tile");
        _spawn = Tiled("spawn_column");
        AddChild(_squares);
        AddChild(_spawn);
    }

    private static TextureRect Tiled(string picture) => new()
    {
        Texture = UiArt.Texture(picture),
        StretchMode = TextureRect.StretchModeEnum.Tile,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>Sizes the grid to rows by cols squares and marks the column enemies walk in from.</summary>
    public void Show(int rows, int cols, int spawnCol)
    {
        var all = CombatLayout.SquareRect(0, 0).Merge(CombatLayout.SquareRect(rows - 1, cols - 1));
        _squares.Position = all.Position;
        // One extra pixel each way so the last column and row get their closing line from the next repeat.
        _squares.Size = all.Size + Vector2.One;
        var column = CombatLayout.SquareRect(0, spawnCol).Merge(CombatLayout.SquareRect(rows - 1, spawnCol));
        _spawn.Position = column.Position;
        _spawn.Size = column.Size;
    }
}
