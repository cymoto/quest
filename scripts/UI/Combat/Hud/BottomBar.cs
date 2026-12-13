using Godot;

namespace Quest.UI.Combat.Hud;

/// <summary>Where the panels of the bottom strip sit, below the grid (the grid ends at y 230).</summary>
/// These are plain numbers in screen pixels: the game draws at 480x270 and Godot scales that up to the window
/// (stretch mode canvas_items with whole-number scaling, set in project.godot), so the layout never needs to know the real window size.
public static class BottomBar
{
    public const float Top = 232;
    public const float Height = 29;
    public static readonly Rect2 PlayerPanel = new(2, Top, 146, Height);
    public static readonly Vector2 AbilitiesAt = new(151, Top);
    public static readonly Rect2 FightPanel = new(316, Top, 162, Height);
    /// <summary>Baseline of the one-line controls hint under the panels.</summary>
    public const float HintBaseline = 268;
}
