using Godot;

namespace Quest.UI.Menu;

/// <summary>
/// The menu's cloud layer, slid slowly to the left forever. The cloud picture's left and right edges match,
/// so drawing two copies side by side and moving them together never shows a seam.
/// </summary>
public partial class DriftingClouds : Control
{
    private const float PixelsPerSecond = 3f;    // slow, so the menu feels calm
    private readonly Texture2D _clouds;

    // Godot needs a constructor with no parameters for every node class it may create itself (for example when
    // reloading scripts in the editor), even if the game only ever uses the other one.
    public DriftingClouds() { }

    public DriftingClouds(Texture2D clouds)
    {
        _clouds = clouds;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready() => SetAnchorsPreset(LayoutPreset.FullRect);

    // _Process runs every frame. Asking for a redraw (QueueRedraw) makes Godot call _Draw again this frame,
    // which is how a Control that draws itself gets animated.
    public override void _Process(double delta) => QueueRedraw();

    // _Draw is where a Control paints itself, with calls such as DrawTexture. The offset comes from the clock
    // rather than adding delta each frame, so it never drifts out of step. Flooring it to whole pixels keeps
    // the pixel art sharp instead of blurring between pixels.
    public override void _Draw()
    {
        if (_clouds == null) return;
        float width = _clouds.GetWidth();
        float distance = Time.GetTicksMsec() / 1000f * PixelsPerSecond;
        float start = -Mathf.Floor(distance % width);
        for (float x = start; x < Size.X; x += width) DrawTexture(_clouds, new Vector2(x, 0));
    }
}
