using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// The Cleric's wings behind her when she fires: half open fading in over 70 ms, open for 420 ms,
/// then fading out over 380 ms (timings from effects.json). Frees itself.
/// It is added as a child of the Cleric's view, so it moves with her; ShowBehindParent draws it behind her.
/// </summary>
public partial class AngelWings : Sprite2D
{
    public static AngelWings Make(bool flipped)
    {
        // A Sprite2D is a node that draws one texture (image). FlipH mirrors it left to right, for a Cleric facing left.
        var wings = new AngelWings { Texture = EffectSprites.WingsFrame(0), FlipH = flipped, ShowBehindParent = true };
        var offset = EffectSprites.WingsFeetOffset;
        wings.Offset = flipped ? new Vector2(-offset.X, offset.Y) : offset;
        // Modulate tints the node and its children; alpha 0 starts the wings fully see-through, ready to fade in.
        wings.Modulate = new Color(1, 1, 1, 0);
        return wings;
    }

    // A tween runs a list of steps one after another (unless made parallel): fade in, swap to the open
    // frame, wait, fade out, then delete the node. Callable.From wraps a C# method so Godot can call it.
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
