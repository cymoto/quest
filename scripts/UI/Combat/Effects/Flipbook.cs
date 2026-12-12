using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>
/// A short effect that steps through the frames of one picture (an explosion, a tile of frost beam), then
/// deletes itself. Placed in the presenter where it happened, so it stays put whatever the units do.
///
/// Sprite2D can treat one picture as a strip of frames: Hframes says how many frames sit side by side,
/// and Frame picks which one is shown. Changing Frame over time is all a flipbook animation is.
/// </summary>
public partial class Flipbook : Sprite2D
{
    private double _secondsPerFrame;
    private double _lifeSeconds;
    private double _age;

    /// <summary>
    /// Plays 'frames' frames, each for secondsPerFrame, for lifeSeconds in all. When the life is longer
    /// than one pass the frames start again (the frost beam's shimmer); otherwise it stops on the last frame.
    /// </summary>
    public static Flipbook Make(Texture2D sheet, int frames, double secondsPerFrame, double lifeSeconds, Vector2 position, int zIndex) =>
        new()
        {
            Texture = sheet,
            Hframes = frames,
            Position = position,
            ZIndex = zIndex,
            _secondsPerFrame = secondsPerFrame,
            _lifeSeconds = lifeSeconds,
        };

    // _Process runs every frame; delta is the seconds since the last one, so _age counts real time
    // whatever the frame rate is.
    public override void _Process(double delta)
    {
        _age += delta;
        if (_age >= _lifeSeconds)
        {
            // QueueFree deletes the node safely at the end of this frame.
            QueueFree();
            return;
        }
        Frame = (int)(_age / _secondsPerFrame) % Hframes;
    }
}
