using Godot;

namespace Quest.UI.Combat;

/// <summary>Where the grid sits on the 480 by 270 screen, and how squares map to pixels.</summary>
public static class CombatLayout
{
    // Sizes are in screen pixels of the 480x270 base screen (Godot scales the whole picture up to the window).
    public const float SquareWidth = 40;
    public const float SquareHeight = 32;
    public static readonly Vector2 Origin = new(40, 38);

    /// <summary>Feet point of a unit standing in a square; col may be a fraction for shots in flight.</summary>
    public static Vector2 Feet(int row, double col) =>
        Origin + new Vector2((float)(col * SquareWidth + SquareWidth / 2), row * SquareHeight + SquareHeight - 2);

    /// <summary>Centre of a square, for shots and effects.</summary>
    public static Vector2 Centre(int row, double col) => Feet(row, col) - new Vector2(0, 12);

    public static Rect2 SquareRect(int row, int col) =>
        new(Origin + new Vector2(col * SquareWidth, row * SquareHeight), new Vector2(SquareWidth, SquareHeight));

    /// <summary>
    /// Lower rows draw in front of higher rows; layer orders things within a row. ZIndex is Godot's draw
    /// order for 2D nodes (higher is drawn later, so on top). This gives a simple fake depth: a unit
    /// nearer the bottom of the screen is "closer" to the camera.
    /// </summary>
    public static int ZIndex(int row, int layer) => row * 10 + layer;

    public const int LayerDowned = 1;
    public const int LayerUnit = 3;
    public const int LayerShot = 6;
    public const int LayerOverlay = 8;
    public const int ZAboveAll = 200;
}
