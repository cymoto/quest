using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// The Cleric's wings behind her when she fires: half open fading in over 70 ms, open for 420 ms,
/// then fading out over 380 ms (timings from effects.json). Frees itself.
/// </summary>
public partial class AngelWings : Sprite2D
{
    public static AngelWings Make(bool flipped)
    {
        var wings = new AngelWings { Texture = EffectSprites.WingsFrame(0), FlipH = flipped, ShowBehindParent = true };
        var offset = EffectSprites.WingsFeetOffset;
        wings.Offset = flipped ? new Vector2(-offset.X, offset.Y) : offset;
        wings.Modulate = new Color(1, 1, 1, 0);
        return wings;
    }

    public override void _Ready()
    {
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 1.0, 0.07);
        tween.TweenCallback(Callable.From(() => Texture = EffectSprites.WingsFrame(1)));
        tween.TweenInterval(0.42);
        tween.TweenProperty(this, "modulate:a", 0.0, 0.38);
        tween.TweenCallback(Callable.From(QueueFree));
    }
}
