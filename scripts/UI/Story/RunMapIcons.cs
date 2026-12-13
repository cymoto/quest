using Godot;

namespace Quest.UI.Story;

/// <summary>
/// The run map's tiny icons, each about 7 pixels across, drawn with Godot's drawing calls from inside a
/// _Draw method (the canvas is the node being drawn). Positions are the icon's centre.
/// </summary>
public static class RunMapIcons
{
    private static readonly Color Sun = new(0.97f, 0.84f, 0.35f);
    private static readonly Color Moon = new(0.85f, 0.88f, 0.98f);

    /// <summary>A sun for a stop met by day, a crescent moon for one met at night.</summary>
    // "CanvasItem c" is the node whose _Draw is running (the RunMap); every shape is drawn onto it.
    public static void TimeOfDay(CanvasItem c, Vector2 at, bool night)
    {
        if (!night) { c.DrawCircle(at, 2.5f, Sun); return; }
        c.DrawCircle(at, 3, Moon);
        // Cover part of the disc with the background colour, leaving a crescent.
        c.DrawCircle(at + new Vector2(1.5f, -1), 2.5f, Ui.Background);
    }

    /// <summary>A story stop not reached yet: a small hollow ring, since nobody knows what waits there.</summary>
    public static void Unknown(CanvasItem c, Vector2 at)
    {
        c.DrawCircle(at, 2.5f, Ui.Background);
        c.DrawArc(at, 2.5f, 0, Mathf.Tau, 12, Ui.Text, 1);
    }

    /// <summary>Two crossed swords for a fight.</summary>
    public static void Swords(CanvasItem c, Vector2 at, Color colour)
    {
        c.DrawLine(at + new Vector2(-3, -3), at + new Vector2(3, 3), colour, 1);
        c.DrawLine(at + new Vector2(3, -3), at + new Vector2(-3, 3), colour, 1);
        // Little cross-guards near the hilts.
        c.DrawLine(at + new Vector2(1, 3), at + new Vector2(3, 1), colour, 1);
        c.DrawLine(at + new Vector2(-1, 3), at + new Vector2(-3, 1), colour, 1);
    }

    /// <summary>A skull for the boss fight at the end of the road.</summary>
    public static void Skull(CanvasItem c, Vector2 at, Color colour)
    {
        c.DrawCircle(at + new Vector2(0, -1), 3.5f, colour);
        c.DrawRect(new Rect2(at + new Vector2(-2, 1), new Vector2(4, 3)), colour);
        c.DrawRect(new Rect2(at + new Vector2(-2, -1), new Vector2(1, 1)), Ui.Background);  // eyes
        c.DrawRect(new Rect2(at + new Vector2(1, -1), new Vector2(1, 1)), Ui.Background);
    }
}
