using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// Draws small HP and shield bars. Called from a node's _Draw (Godot's custom drawing hook), with that node
/// passed in as the CanvasItem to draw on.
/// </summary>
public static class Bars
{
    private static readonly Color Back = new(0, 0, 0, 0.7f);

    public static void Draw(CanvasItem ci, Vector2 topLeft, float width, float height, double share, Color fill)
    {
        ci.DrawRect(new Rect2(topLeft, new Vector2(width, height)), Back);
        float filled = (float)Mathf.Clamp(share, 0, 1) * width;
        if (filled > 0) ci.DrawRect(new Rect2(topLeft, new Vector2(filled, height)), fill);
    }

    public static Color HpColour(double share) =>
        share > 0.5 ? Ui.Good : share > 0.25 ? Ui.Gold : Ui.Bad;
}
