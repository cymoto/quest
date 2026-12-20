using Godot;

namespace Quest.UI;

/// <summary>
/// A small bar (HP, shield, faith, charge) made of two pictures: a black frame (bar_back) and a white fill
/// (bar_fill) that is tinted to the bar's colour. Set Fill from 0 (empty) to 1 (full).
///
/// It is a TextureProgressBar: Godot's progress bar that is drawn from textures. "Under" is drawn first, then
/// "Progress" cut to how full the bar is. NinePatchStretch lets both stretch to any size while their 1-pixel
/// edges stay sharp, so one pair of tiny pictures serves every bar in the game.
/// </summary>
public partial class Meter : TextureProgressBar
{
    private const int Edge = 1;

    /// <summary>
    /// A bar whose coloured part is innerSize, with its black frame one pixel round it. topLeft is where the
    /// coloured part starts, so the frame sits one pixel up and left of it.
    /// </summary>
    public static Meter Make(Vector2 topLeft, Vector2 innerSize, Color colour) => new()
    {
        TextureUnder = UiArt.Texture("bar_back"),
        TextureProgress = UiArt.Texture("bar_fill"),
        NinePatchStretch = true,
        StretchMarginLeft = Edge, StretchMarginTop = Edge, StretchMarginRight = Edge, StretchMarginBottom = Edge,
        // TintProgress multiplies the white fill by this colour.
        TintProgress = colour,
        MinValue = 0,
        MaxValue = 1,
        // Step 0 lets the value be any fraction (the default step of 1 would only allow empty or full).
        Step = 0,
        Position = topLeft - Vector2.One * Edge,
        Size = innerSize + Vector2.One * Edge * 2,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// A see-through fill that rises from the bottom of a box (an ability recharging), with no frame of its own.
    /// The fill picture's clear edge leaves a 1-pixel gap so the box's border still shows.
    /// </summary>
    public static Meter Rising(Rect2 box, Color colour)
    {
        var meter = Make(box.Position + Vector2.One * Edge, box.Size - Vector2.One * Edge * 2, colour);
        meter.TextureUnder = null;
        meter.FillMode = (int)FillModeEnum.BottomToTop;
        return meter;
    }

    /// <summary>
    /// How full the bar is, 0 to 1 (it sets the progress bar's Value). Named Fill because Godot's Range, which every
    /// progress bar extends, already has a method called Share (it links two ranges together).
    /// </summary>
    public double Fill
    {
        get => Value;
        set => Value = Mathf.Clamp(value, 0, 1);
    }

    /// <summary>Green above half, gold above a quarter, red below: the colour of an HP bar at this share.</summary>
    private static Color HpColour(double share) =>
        share > 0.5 ? Ui.Good : share > 0.25 ? Ui.Gold : Ui.Bad;

    /// <summary>Shows an HP share, colouring the bar to match.</summary>
    public void ShowHp(double share)
    {
        Fill = share;
        TintProgress = HpColour(share);
    }
}
