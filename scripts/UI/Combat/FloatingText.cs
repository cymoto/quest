using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// A damage or heal number that pops up, drifts and fades. ZIndex decides drawing order among 2D nodes:
/// higher draws on top, whatever the node's place in the tree.
///
/// Numbers pop (start big, shrink to size) so a hit reads at a glance, drift a little sideways so several
/// numbers in a row don't stack into an unreadable blob, and big hits get a larger font.
/// </summary>
public partial class FloatingText : Label
{
    private const float Rise = 14;
    private const float MaxDrift = 6;
    private const double Seconds = 0.8;
    private const double PopSeconds = 0.12;
    private const float PopScale = 1.8f;

    private float _drift;
    private float _weight;

    /// <summary>
    /// How heavy a hit is, 0 to 1: the share of the target's max HP it took, where a quarter or more counts
    /// as fully heavy. Heavy numbers are drawn bigger.
    /// </summary>
    public static float Weight(double amount, double maxHp) =>
        maxHp <= 0 ? 0 : Mathf.Clamp((float)(amount / maxHp) * 4, 0, 1);

    /// <summary>weight 0 is a normal number; 1 is a heavy hit, drawn at the large size.</summary>
    public static FloatingText Make(string text, Vector2 at, Color colour, float weight = 0)
    {
        var label = new FloatingText { Text = text, ZIndex = CombatLayout.ZAboveAll, _weight = weight };
        label.AddThemeFontSizeOverride("font_size", weight >= 0.5f ? Ui.Normal : Ui.Small);
        label.AddThemeColorOverride("font_color", colour);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 2);
        // GD.RandRange is Godot's random number helper; the drift is only for looks, so any randomness will do.
        label._drift = (float)GD.RandRange(-MaxDrift, MaxDrift);
        label.Position = at;
        return label;
    }

    // _Ready runs once the label is in the scene tree, when its text has been measured, so it can be centred
    // on the point it was made at. PivotOffset is the point a Control scales and rotates around; putting it in
    // the middle makes the pop grow from the centre rather than the top-left corner.
    public override void _Ready()
    {
        Size = GetMinimumSize();
        Position -= new Vector2(Size.X / 2, 0);
        PivotOffset = Size / 2;
        Pop();
        RiseAndFade();
    }

    /// <summary>Starts large and snaps down to normal size; heavier hits start larger.</summary>
    private void Pop()
    {
        Scale = Vector2.One * Mathf.Lerp(1.3f, PopScale, _weight);
        // Each tween runs on its own, so the pop, rise and fade can overlap with different timings.
        CreateTween().TweenProperty(this, "scale", Vector2.One, PopSeconds)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
    }

    // A *tween* animates a property from its current value to a target value over time, so you don't have to
    // write the per-frame maths in _Process yourself. Here: move up (and a little sideways) and fade out at the
    // same time (SetParallel), then (Chain) call QueueFree to delete the label when both are done.
    // "modulate:a" is a property path: the alpha (opacity) part of the Modulate colour.
    private void RiseAndFade()
    {
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "position", Position + new Vector2(_drift, -Rise), Seconds)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(this, "modulate:a", 0.0, Seconds).SetDelay(Seconds / 2);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
