using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// Draws small HP and shield bars. Called from a node's _Draw (Godot's custom drawing hook), with that node
/// passed in as the CanvasItem to draw on.
/// </summary>
public static class Bars
{
    private static readonly Color Back = new(0, 0, 0, 0.75f);
    private static readonly Color Outline = new(0, 0, 0, 0.9f);

    /// <summary>A bar with a 1-pixel black outline so it reads clearly over sprites and tiles.</summary>
    public static void Draw(CanvasItem ci, Vector2 topLeft, float width, float height, double share, Color fill)
    {
        ci.DrawRect(new Rect2(topLeft - Vector2.One, new Vector2(width + 2, height + 2)), Outline);
        ci.DrawRect(new Rect2(topLeft, new Vector2(width, height)), Back);
        // Mathf is Godot's maths helper (like System.Math, with game extras); Clamp keeps the share between 0 and 1.
        float filled = (float)Mathf.Clamp(share, 0, 1) * width;
        if (filled > 0) ci.DrawRect(new Rect2(topLeft, new Vector2(filled, height)), fill);
    }

    /// <summary>A labelled bar: the bar, then "value/max" (or other text) just to its right.</summary>
    public static void DrawWithText(CanvasItem ci, Vector2 topLeft, float width, float height, double share, Color fill,
                                    string text, Color textColour)
    {
        Draw(ci, topLeft, width, height, share, fill);
        Ui.DrawText(ci, topLeft + new Vector2(width + 3, height + 1), text, Ui.Small, textColour);
    }

    public static Color HpColour(double share) =>
        share > 0.5 ? Ui.Good : share > 0.25 ? Ui.Gold : Ui.Bad;
}
