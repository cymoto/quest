using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>
/// The Grave Admiral's tide: a wall of sea water as tall as the grid sweeps from the right edge to the left
/// edge, then deletes itself. The rules have already pushed the heroes; this only shows why they moved.
/// </summary>
public partial class TideSweep : Sprite2D
{
    private const double SweepSeconds = 0.6;
    private const double SecondsPerFrame = 0.1;
    /// <summary>The white front is 3 px in from the picture's left edge.</summary>
    private const float FrontX = 3;

    private double _age;

    private float _endX;

    /// <summary>gridLeft and gridRight are the grid's edges in the presenter's coordinates; top is its top edge.</summary>
    public static TideSweep Make(float gridLeft, float gridRight, float top) =>
        new()
        {
            Texture = EffectSprites.TideSheet,
            // Hframes tells the Sprite2D its texture is a row of this many frames; setting Frame (in _Process) picks one.
            Hframes = EffectSprites.TideFrames,
            // Centered = false puts the picture's top-left corner on Position, which makes edges easy to line up.
            Centered = false,
            Position = new Vector2(gridRight - FrontX, top),
            ZIndex = CombatLayout.ZAboveAll - 1,
            _endX = gridLeft - FrontX,
        };

    // _Ready runs once the node is in the scene tree (tweens need that). A tween changes a property smoothly
    // over time without writing the maths each frame: here it slides Position.X to the left edge, then a
    // callback deletes the node.
    public override void _Ready()
    {
        var tween = CreateTween();
        tween.TweenProperty(this, "position:x", _endX, SweepSeconds);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Process(double delta)
    {
        _age += delta;
        Frame = (int)(_age / SecondsPerFrame) % Hframes;
    }
}
