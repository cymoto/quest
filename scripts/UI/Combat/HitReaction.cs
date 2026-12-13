using Godot;

namespace Quest.UI.Combat;

/// <summary>
/// Makes a unit's sprite react to a hit: it flashes white and jolts a few pixels away from the attacker,
/// then springs back. Purely visual; the fight's rules never see it.
///
/// The jolt moves the *sprite* (a child node), not the unit view itself. The view keeps gliding toward its
/// square as usual, and the sprite's small offset from the view rides on top of that, so the two never fight.
/// </summary>
public sealed class HitReaction
{
    // A *shader* is a small program the graphics card runs for every pixel of the sprite; hit_flash.gdshader
    // mixes the sprite's colours toward white by its "flash" value (0 = normal, 1 = pure white).
    // This class is plain C# (not a node): it only drives the sprite it is given.
    // The same shader file is shared by every unit; each unit gets its own ShaderMaterial so their flashes
    // are independent (a material holds the shader's uniform values).
    private static readonly Shader FlashShader = GD.Load<Shader>("res://assets/shaders/hit_flash.gdshader");

    private const double FlashSeconds = 0.14;
    private const double KnockOutSeconds = 0.05;
    private const double KnockBackSeconds = 0.16;
    private const float MinKnockPixels = 1.5f;
    private const float MaxKnockPixels = 5f;

    private readonly AnimatedSprite2D _sprite;
    private readonly ShaderMaterial _material;
    private Tween _flashTween;
    private Tween _knockTween;

    public HitReaction(AnimatedSprite2D sprite)
    {
        _sprite = sprite;
        _material = new ShaderMaterial { Shader = FlashShader };
        // Material is the CanvasItem property that says "draw me with this shader".
        _sprite.Material = _material;
    }

    /// <summary>
    /// Flash and jolt. direction is +1 to jolt right, -1 to jolt left; share is how much of the unit's
    /// max HP the hit took (0 to 1), so a big hit jolts further than fire's small ticks.
    /// </summary>
    public void Play(int direction, double share)
    {
        Flash();
        Knock(direction * KnockDistance(share));
    }

    private static float KnockDistance(double share) =>
        Mathf.Lerp(MinKnockPixels, MaxKnockPixels, Mathf.Clamp((float)share * 4, 0, 1));

    /// <summary>
    /// Sets the shader's flash to full and tweens it back to 0. A *tween* animates a property from its
    /// current value to a target over time, so no per-frame maths is needed. Killing the old tween first
    /// means a second hit restarts the flash instead of two tweens fighting over the same value.
    /// </summary>
    private void Flash()
    {
        _flashTween?.Kill();
        _material.SetShaderParameter("flash", 1.0);
        // The tween is created on the sprite, so it stops by itself if the sprite is deleted.
        _flashTween = _sprite.CreateTween();
        // TweenMethod calls our lambda with each in-between value (shader uniforms aren't node properties).
        _flashTween.TweenMethod(Callable.From<double>(SetFlash), 1.0, 0.0, FlashSeconds);
    }

    private void SetFlash(double amount) => _material.SetShaderParameter("flash", amount);

    /// <summary>A quick shove out (ease out: fast then slow), then a slower settle back to rest.</summary>
    private void Knock(float pixels)
    {
        _knockTween?.Kill();
        _sprite.Position = Vector2.Zero;
        _knockTween = _sprite.CreateTween();
        _knockTween.TweenProperty(_sprite, "position", new Vector2(pixels, 0), KnockOutSeconds)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        _knockTween.TweenProperty(_sprite, "position", Vector2.Zero, KnockBackSeconds)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
    }
}
