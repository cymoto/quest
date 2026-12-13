using Godot;

namespace Quest.UI.Combat.Hud;

/// <summary>
/// The big banner across the middle of the screen when a wave starts or the boss arrives: a framed box with the
/// text, shown for 1.6 seconds and fading out over the last one.
/// </summary>
public partial class WaveBanner : Control
{
    private const double HoldSeconds = 0.6;
    private const double FadeSeconds = 1.0;
    private const float Padding = 24;
    private const float BoxTop = 118;
    private const float BoxHeight = 30;
    private const float ScreenCentreX = 240;

    private NinePatchRect _box;
    private Label _text;
    private Tween _fade;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _box = UiArt.Box("box_panel_lit", new Rect2());
        AddChild(_box);
        _text = Ui.Line(0, BoxTop + 22, 480, Ui.AccentBright, HorizontalAlignment.Center, Ui.Title);
        AddChild(_text);
        Visible = false;
    }

    /// <summary>
    /// Shows the text and starts the fade. A tween animates a property over time: here it waits, then slides
    /// the alpha (see-throughness) of Modulate to 0, then hides the banner. Killing the old tween first means a
    /// new banner restarts the fade instead of two fades fighting.
    /// </summary>
    public void Show(string text)
    {
        _text.Text = text;
        float width = Ui.TextWidth(text, Ui.Title) + Padding;
        _box.Position = new Vector2(ScreenCentreX - width / 2, BoxTop);
        _box.Size = new Vector2(width, BoxHeight);
        _fade?.Kill();
        Modulate = Colors.White;
        Visible = true;
        _fade = CreateTween();
        _fade.TweenInterval(HoldSeconds);
        _fade.TweenProperty(this, "modulate:a", 0.0, FadeSeconds);
        _fade.TweenCallback(Callable.From(Hide));
    }
}
