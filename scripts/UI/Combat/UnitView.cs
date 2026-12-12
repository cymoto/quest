using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// Base for drawn units: a sprite from a sheet whose origin is the feet, gliding toward its square.
/// One-off animations (attack, windup) play once and then hand back to the resting animation.
/// </summary>
public abstract partial class UnitView : Node2D
{
    protected AnimatedSprite2D Sprite { get; private set; }
    protected SheetInfo Sheet { get; private set; }
    protected Vector2 Target { get; set; }
    private bool _playingOneOff;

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
            Sprite.AnimationFinished += OnAnimationFinished;
            AddChild(Sprite);
        }
        if (Sheet == null) return;
        Sprite.SpriteFrames = Sheet.Frames;
        Sprite.Offset = Sheet.CentredOffset;
        PlayResting();
    }

    public void SnapToTarget() => Position = Target;

    public override void _Process(double delta)
    {
        float speed = GlideSquaresPerSecond * CombatLayout.SquareWidth;
        Position = Position.MoveToward(Target, speed * (float)delta);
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
