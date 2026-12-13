using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>
/// The Pirate's cannon going off: a bright flash at the muzzle, a cone of sparks and a few grey smoke puffs
/// that drift up and fade (colours and counts from the pirate sheet's effects notes). Placed in the
/// presenter at the muzzle, so it stays where the shot was fired even if he walks away. Frees itself.
/// </summary>
public partial class MuzzleBlast : Node2D
{
    private static readonly Color SparkYellow = Color.FromHtml("#ffe08a");
    private static readonly Color SmokeGrey = Color.FromHtml("#8d8aa8");
    private const int SparkCount = 14;
    private const int PuffCount = 6;
    private const double FlashSeconds = 0.06;
    private const double LifeSeconds = 1.0;

    private int _direction;
    private bool _flashing = true;

    /// <summary>direction: +1 when the cannon points right, -1 when it points left.</summary>
    public static MuzzleBlast Make(Vector2 muzzle, int direction, int zIndex) =>
        new() { Position = muzzle, _direction = direction, ZIndex = zIndex };

    public override void _Ready()
    {
        AddChild(MakeSparks());
        for (int i = 0; i < PuffCount; i++) AddChild(MakePuff(i));
        // One tween for the node's whole life: end the flash after a moment, then delete everything.
        var tween = CreateTween();
        tween.TweenCallback(Callable.From(EndFlash)).SetDelay(FlashSeconds);
        tween.TweenCallback(Callable.From(QueueFree)).SetDelay(LifeSeconds);
    }

    private void EndFlash()
    {
        _flashing = false;
        // QueueRedraw asks Godot to call _Draw again; without it the old drawing would stay on screen.
        QueueRedraw();
    }

    // _Draw runs when the node is first shown and after each QueueRedraw. The flash is two circles:
    // a white core inside a yellow halo, just in front of the muzzle.
    public override void _Draw()
    {
        if (!_flashing) return;
        var centre = new Vector2(3 * _direction, 0);
        DrawCircle(centre, 5, new Color(SparkYellow, 0.8f));
        DrawCircle(centre, 2.5f, Colors.White);
    }

    /// <summary>
    /// A *particle system* draws lots of tiny short-lived dots ("particles") from one node, each moving by
    /// the rules set here (direction, spread, speed, how long it lives). CPUParticles2D works it out on the
    /// processor, which suits the Compatibility renderer this project uses. OneShot + Explosiveness 1 means
    /// every particle bursts out at once, a single time, instead of a steady stream.
    /// </summary>
    private CpuParticles2D MakeSparks() => new()
    {
        Amount = SparkCount,
        OneShot = true,
        Explosiveness = 1,
        Lifetime = 0.25,
        Direction = new Vector2(_direction, 0),
        Spread = 25,
        Gravity = Vector2.Zero,
        InitialVelocityMin = 40,
        InitialVelocityMax = 95,
        DampingMin = 80,
        DampingMax = 120,
        ScaleAmountMin = 1,
        ScaleAmountMax = 2,
        // A colour ramp: each particle's colour slides from white to yellow to see-through over its life.
        ColorRamp = ColourRamp.Of(Colors.White, SparkYellow, new Color(SparkYellow, 0)),
        Emitting = true,
    };

    /// <summary>One smoke puff: a sprite stepping through the smoke frames while it drifts up and fades.</summary>
    private Sprite2D MakePuff(int index)
    {
        var puff = new Sprite2D { Texture = EffectSprites.SmokeFrame(0), Modulate = SmokeGrey };
        float forward = 3 + index * 2;
        // GD.RandRange gives a random number in a range, so no two puffs drift exactly alike (looks only; the fight
        // itself uses its own seeded random numbers so every machine agrees).
        var drift = new Vector2((forward + (float)GD.RandRange(0, 4)) * _direction, -6 - (float)GD.RandRange(0, 6));
        // SetParallel makes this tween's steps run at the same time instead of one after another, so the puff drifts,
        // fades and swells all at once. SetDelay starts a step later.
        var tween = puff.CreateTween().SetParallel();
        tween.TweenProperty(puff, "position", drift, 0.7).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(puff, "modulate:a", 0.0, 0.7).SetDelay(0.15);
        // The puff swells: swap to bigger, fainter smoke frames as it rises.
        for (int frame = 1; frame < 4; frame++)
        {
            int f = frame;
            tween.TweenCallback(Callable.From(() => puff.Texture = EffectSprites.SmokeFrame(f))).SetDelay(0.12 * frame + index * 0.02);
        }
        return puff;
    }
}
