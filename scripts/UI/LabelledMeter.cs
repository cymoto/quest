using Godot;

namespace Quest.UI;

/// <summary>
/// A Meter with a short text just to its right ("90/90", "+30", "Faith 12"), the pair the HUD uses for HP,
/// shield and faith. A plain Control used only as a holder: its children are placed relative to it.
/// </summary>
public partial class LabelledMeter : Control
{
    private const float TextGap = 3;
    private const float TextWidth = 60;

    public Meter Bar { get; private set; }
    private Label _text;

    /// <summary>A bar barSize big at topLeft (the coloured part), with its text in textColour.</summary>
    public static LabelledMeter Make(Vector2 topLeft, Vector2 barSize, Color barColour, Color textColour)
    {
        var meter = new LabelledMeter { Position = topLeft, MouseFilter = MouseFilterEnum.Ignore };
        meter.Bar = Meter.Make(Vector2.Zero, barSize, barColour);
        meter.AddChild(meter.Bar);
        meter._text = Ui.Line(barSize.X + TextGap, barSize.Y + 1, TextWidth, textColour);
        meter.AddChild(meter._text);
        return meter;
    }

    public void Show(double share, string text)
    {
        Bar.Share = share;
        _text.Text = text;
    }

    /// <summary>An HP bar: coloured green, gold or red by how full it is, with "hp/max" beside it.</summary>
    public void ShowHp(double hp, double max)
    {
        Bar.ShowHp(hp / max);
        _text.Text = $"{hp:0}/{max:0}";
    }
}
