using Godot;

namespace Quest.UI;

/// <summary>
/// Small helpers for building screens in code at the 480 by 270 base resolution.
/// The game draws at 480x270 (pixel art) and Godot scales the whole picture up to the window by a whole
/// number (project.godot: stretch mode canvas_items, integer scale), so all sizes here are in those small
/// "game pixels" and font sizes look small in code.
/// </summary>
public static class Ui
{
    public const int Small = 6;
    public const int Normal = 8;
    public const int Large = 12;
    public const int Title = 20;

    public static readonly Color Background = new(0.07f, 0.07f, 0.1f);
    public static readonly Color Panel = new(0.12f, 0.12f, 0.17f);
    public static readonly Color Text = new(0.92f, 0.92f, 0.95f);
    public static readonly Color Dim = new(0.6f, 0.6f, 0.68f);
    public static readonly Color Gold = new(1f, 0.82f, 0.3f);
    public static readonly Color Good = new(0.45f, 0.9f, 0.45f);
    public static readonly Color Bad = new(0.95f, 0.35f, 0.35f);
    public static readonly Color Shield = new(0.55f, 0.8f, 1f);

    // A *theme* is Godot's styling system for UI (fonts, colours, box styles). ThemeDB.FallbackFont is the
    // default font used when no theme sets one.
    public static Font Font => ThemeDB.FallbackFont;

    public static Label Label(string text, int size = Normal, Color? color = null)
    {
        var l = new Label { Text = text };
        // Theme overrides change one style item on one control without making a whole theme.
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color ?? Text);
        return l;
    }

    public static Button Button(string text, int size = Normal)
    {
        // FocusMode.All: the button can take keyboard/controller focus, so it can be chosen with arrows and Enter.
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontSizeOverride("font_size", size);
        return b;
    }

    public static ColorRect Backdrop(Color? c = null) => new()
    {
        Color = c ?? Background,
        AnchorRight = 1, AnchorBottom = 1,
        // Ignore: clicks pass through this rectangle to the buttons under it instead of being swallowed.
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static float TextWidth(string text, int size) =>
        Font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

    // A CanvasItem is any node that can draw itself (Node2D and Control both are). Its Draw* methods only
    // work inside that node's _Draw, which Godot calls when the node needs repainting.
    public static void DrawText(CanvasItem ci, Vector2 baseline, string text, int size, Color color) =>
        ci.DrawString(Font, baseline, text, HorizontalAlignment.Left, -1, size, color);

    public static void DrawTextCentred(CanvasItem ci, Vector2 centreBaseline, string text, int size, Color color) =>
        DrawText(ci, centreBaseline - new Vector2(TextWidth(text, size) / 2, 0), text, size, color);
}
