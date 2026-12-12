using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// A damage or heal number that rises and fades. ZIndex decides drawing order among 2D nodes: higher
/// draws on top, whatever the node's place in the tree.
/// </summary>
public partial class FloatingText : Label
{
    private const float Rise = 14;
    private const double Seconds = 0.8;

    public static FloatingText Make(string text, Vector2 at, Color colour)
    {
        var label = new FloatingText { Text = text, Position = at - new Vector2(10, 0), ZIndex = CombatLayout.ZAboveAll };
        label.AddThemeFontSizeOverride("font_size", Ui.Small);
        label.AddThemeColorOverride("font_color", colour);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 2);
        return label;
    }

    // A *tween* animates a property from its current value to a target value over time, so you don't have to
    // write the per-frame maths in _Process yourself. Here: move up and fade out at the same time
    // (SetParallel), then (Chain) call QueueFree to delete the label when both are done.
    // "modulate:a" is a property path: the alpha (opacity) part of the Modulate colour.
    public override void _Ready()
    {
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "position", Position - new Vector2(0, Rise), Seconds);
        tween.TweenProperty(this, "modulate:a", 0.0, Seconds).SetDelay(Seconds / 2);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
