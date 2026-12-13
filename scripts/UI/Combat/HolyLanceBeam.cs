using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// The Paladin's holy lance: a beam three squares long from his lance tip. Frames 0, 1, 2 show for 50, 50 and
/// 200 ms (the damage lands as frame 2 shows, in the rules), then it fades out over 150 ms and frees itself.
/// Timings come from effects.json and are visual only.
/// It is a Sprite2D (a node that shows one texture) that deletes itself when its tween ends, so the presenter
/// can add one and forget it.
/// </summary>
public partial class HolyLanceBeam : Sprite2D
{
    public static HolyLanceBeam Make(Vector2 lanceTip, bool facingLeft)
    {
        var beam = new HolyLanceBeam
        {
            Texture = EffectSprites.HolyLanceFrame(0),
            // Centered = false draws the image from its top-left corner, which makes the start point easy to place.
            Centered = false,
            FlipH = facingLeft,
            ZIndex = CombatLayout.ZAboveAll - 1,
        };
        float width = beam.Texture.GetWidth();
        var start = EffectSprites.LanceStart;
        beam.Position = lanceTip - new Vector2(facingLeft ? width - start.X : start.X, start.Y);
        return beam;
    }

    // A tween runs these steps in order: swap frames on a timer, then fade the alpha out and delete the node.
    public override void _Ready()
    {
        var tween = CreateTween();
        tween.TweenInterval(0.05);
        tween.TweenCallback(Callable.From(() => Texture = EffectSprites.HolyLanceFrame(1)));
        tween.TweenInterval(0.05);
        tween.TweenCallback(Callable.From(() => Texture = EffectSprites.HolyLanceFrame(2)));
        tween.TweenInterval(0.2);
        tween.TweenProperty(this, "modulate:a", 0.0, 0.15);
        tween.TweenCallback(Callable.From(QueueFree));
    }
}
