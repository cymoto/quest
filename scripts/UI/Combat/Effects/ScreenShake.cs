using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>
/// Shakes a node (the combat arena: grid, units and effects) for a moment after a heavy blow: a slam, a
/// roar, an explosion. Each frame the node is nudged to a random spot near home, less and less as the
/// shake runs out, and put back exactly home at the end. The HUD lives on its own CanvasLayer, so it stays still.
/// It is a plain Node (no position, nothing drawn): a node used only for its _Process callback, which is a
/// common Godot way to give some code a per-frame update.
/// </summary>
public partial class ScreenShake : Node
{
    private const double ShakeSeconds = 0.35;
    /// <summary>Pixels of the biggest nudge at strength 1.</summary>
    private const float PixelsAtFullStrength = 3;

    private Node2D _target;
    private double _timeLeft;
    private float _strength;
    private readonly RandomNumberGenerator _random = new();

    public static ScreenShake For(Node2D target) => new() { _target = target };

    /// <summary>Starts a shake; a stronger one replaces a weaker one already running.</summary>
    public void Shake(float strength)
    {
        _strength = _timeLeft > 0 ? Mathf.Max(_strength, strength) : strength;
        _timeLeft = ShakeSeconds;
    }

    // Runs every frame. delta (seconds since the last frame) counts the shake down in real time.
    public override void _Process(double delta)
    {
        if (_timeLeft <= 0) return;
        _timeLeft -= delta;
        if (_timeLeft <= 0)
        {
            _target.Position = Vector2.Zero;
            return;
        }
        float size = PixelsAtFullStrength * _strength * (float)(_timeLeft / ShakeSeconds);
        // Whole pixels keep the pixel art crisp.
        _target.Position = new Vector2(Mathf.Round(_random.RandfRange(-size, size)), Mathf.Round(_random.RandfRange(-size, size)));
    }
}
