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
    // Text sizes are whole multiples of the pixel font's size so its squares stay sharp (see PixelFont).
    // Small and Normal are the same size on screen; Small is kept as a name for dense HUD text.
    public const int Small = PixelFont.Size;
    public const int Normal = PixelFont.Size;
    public const int Large = PixelFont.Size * 2;
    public const int Title = PixelFont.Size * 3;

    // ---- the palette: black and teal ----
    // Every colour the UI uses lives here. QuestTheme turns these into the Godot Theme used by buttons, labels
    // and text boxes, and the custom-drawn HUD reads them directly, so changing one line here restyles both.
    public static readonly Color Background = new(0.02f, 0.035f, 0.04f);
    public static readonly Color Panel = new(0.04f, 0.075f, 0.08f);
    public static readonly Color PanelLight = new(0.07f, 0.13f, 0.135f);
    public static readonly Color Accent = new(0.16f, 0.82f, 0.74f);
    public static readonly Color AccentDim = new(0.09f, 0.4f, 0.38f);
    public static readonly Color AccentBright = new(0.6f, 1f, 0.94f);
    public static readonly Color Text = new(0.86f, 0.95f, 0.94f);
    public static readonly Color Dim = new(0.47f, 0.6f, 0.6f);
    public static readonly Color Gold = new(1f, 0.82f, 0.3f);
    public static readonly Color Good = new(0.4f, 0.88f, 0.5f);
    public static readonly Color Bad = new(0.95f, 0.35f, 0.35f);
    public static readonly Color Shield = new(0.55f, 0.8f, 1f);

    // A *theme* is Godot's styling system for UI (fonts, colours, box styles). QuestTheme makes this pixel
    // font the theme's default, and custom-drawn text (DrawText below) uses it directly.
    public static Font Font => PixelFont.Font;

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

    /// <summary>
    /// A themed Panel placed at a fixed rectangle, used as a framed background behind a group of controls.
    /// Add it before the controls so they draw on top of it (later children draw over earlier ones).
    /// </summary>
    public static Panel Frame(Rect2 rect) => new()
    {
        Position = rect.Position,
        Size = rect.Size,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static ColorRect Backdrop(Color? c = null) => new()
    {
        Color = c ?? Background,
        AnchorRight = 1, AnchorBottom = 1,
        // Ignore: clicks pass through this rectangle to the buttons under it instead of being swallowed.
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// A dark box with a one-pixel border, the look of every HUD panel. Called from a node's _Draw.
    /// Rectangles are snapped to whole pixels so the border stays one crisp game pixel wide.
    /// </summary>
    public static void DrawPanel(CanvasItem ci, Rect2 rect, Color? border = null, float fillAlpha = 0.92f)
    {
        var box = new Rect2(rect.Position.Floor(), rect.Size.Floor());
        ci.DrawRect(box, new Color(Panel, fillAlpha));
        ci.DrawRect(box.Grow(-0.5f), border ?? AccentDim, false, 1);
    }

    /// <summary>
    /// The first key bound to an input action, as short text ("J", "Space"), for control hints. Reading it
    /// from the InputMap means the hints follow any remapping.
    /// </summary>
    public static string KeyName(string action)
    {
        foreach (var ev in InputMap.ActionGetEvents(action))
            if (ev is InputEventKey key) return OS.GetKeycodeString(key.PhysicalKeycode != Godot.Key.None ? key.PhysicalKeycode : key.Keycode);
        return "?";
    }

    public static float TextWidth(string text, int size) =>
        Font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

    // A CanvasItem is any node that can draw itself (Node2D and Control both are). Its Draw* methods only
    // work inside that node's _Draw, which Godot calls when the node needs repainting.
    public static void DrawText(CanvasItem ci, Vector2 baseline, string text, int size, Color color) =>
        ci.DrawString(Font, baseline, text, HorizontalAlignment.Left, -1, size, color);

    public static void DrawTextCentred(CanvasItem ci, Vector2 centreBaseline, string text, int size, Color color) =>
        DrawText(ci, centreBaseline - new Vector2(TextWidth(text, size) / 2, 0), text, size, color);
}
