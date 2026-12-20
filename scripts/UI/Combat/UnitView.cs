using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// Base for drawn units: a sprite from a sheet whose origin is the feet, gliding toward its square.
/// One-off animations (attack, windup) play once and then hand back to the resting animation.
///
/// The rules put a unit on a whole square instantly; the view slides (glides) there over a few frames so
/// movement looks smooth. That smoothing is visual only and never changes the fight.
/// "abstract partial": subclasses (HeroView, EnemyView) fill in the glide speed and resting animation.
/// </summary>
public abstract partial class UnitView : Node2D
{
    protected AnimatedSprite2D Sprite { get; private set; }
    protected SheetInfo Sheet { get; private set; }
    protected Vector2 Target { get; set; }
    private bool _playingOneOff;
    private HitReaction _hit;

    /// <summary>Full HP of the unit, so a hit's size can be judged as a share of it.</summary>
    public abstract double MaxHp { get; }

    /// <summary>Squares per second the view glides at toward its target.</summary>
    protected abstract float GlideSquaresPerSecond { get; }

    /// <summary>The looping animation to show when nothing else is playing.</summary>
    protected abstract string RestingAnimation { get; }

    protected void UseSheet(string sheetName)
    {
        if (Sheet?.Name == sheetName) return;
        Sheet = SpriteLibrary.Get(sheetName);
        if (Sprite == null)
        {
            Sprite = new AnimatedSprite2D { Centered = true };
            // AnimationFinished is a signal the sprite sends when a non-looping animation reaches its last frame.
            Sprite.AnimationFinished += OnAnimationFinished;
            AddChild(Sprite);
            _hit = new HitReaction(Sprite);
        }
        if (Sheet == null) return;
        Sprite.SpriteFrames = Sheet.Frames;
        Sprite.Offset = Sheet.CentredOffset;
        PlayResting();
    }

    // Used when a view is first made, so a new unit appears on its square instead of gliding in from (0, 0).
    public void SnapToTarget() => Position = Target;

    // Every frame, move a little toward the target. speed is pixels per second, so multiplying by delta
    // (seconds since the last frame) gives this frame's step: the same glide speed at 30 or 144 FPS.
    public override void _Process(double delta)
    {
        float speed = GlideSquaresPerSecond * CombatLayout.SquareWidth;
        // MoveToward steps at most that distance and never overshoots, so the glide stops exactly on the square.
        Position = Position.MoveToward(Target, speed * (float)delta);
    }

    /// <summary>Flashes white and jolts away from the hit: direction +1 is right, -1 is left.</summary>
    public void ReactToHit(int direction, double damage)
    {
        double share = MaxHp > 0 ? damage / MaxHp : 0;
        _hit?.Play(direction, share);
    }

    /// <summary>The first of these animations the sheet has (sheets name the same idea differently), or the first name.</summary>
    public string FirstAnimation(params string[] names)
    {
        foreach (var name in names)
            if (Sheet != null && Sheet.HasAnimation(name)) return name;
        return names[0];
    }

    /// <summary>Plays an animation once, then goes back to resting. Does nothing if the sheet lacks it.</summary>
    public void PlayOnce(string anim)
    {
        if (Sheet == null || !Sheet.HasAnimation(anim)) return;
        _playingOneOff = true;
        Sprite.Play(anim);
    }

    /// <summary>Holds an animation (e.g. a frozen wind-up) until told otherwise.</summary>
    protected void Hold(string anim)
    {
        if (Sheet == null || !Sheet.HasAnimation(anim) || Sprite.Animation == anim || _playingOneOff) return;
        _playingOneOff = false;
        Sprite.Play(anim);
    }

    protected void PlayResting()
    {
        if (Sheet == null || _playingOneOff) return;
        var anim = RestingAnimation;
        if (Sheet.HasAnimation(anim) && Sprite.Animation != anim) Sprite.Play(anim);
    }

    private void OnAnimationFinished()
    {
        _playingOneOff = false;
        PlayResting();
    }
}
