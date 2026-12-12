using Godot;

namespace Quest.UI;

/// <summary>
/// Builds the game's one shared Godot Theme from the palette in Ui: black panels, teal borders and highlights.
///
/// A Theme is a resource (a data object Godot can share or save) holding styles for each kind of Control:
/// colours, font sizes and "StyleBoxes", which are the boxes drawn behind a button or panel. A Control with no
/// theme of its own looks up its parents until it finds one, so putting this theme on the root window (see the
/// Look autoload) styles every screen. Lookups also follow the class tree: an OptionButton with no styles of
/// its own uses Button's. To restyle the game, change the palette in Ui or the boxes below.
/// </summary>
public static class QuestTheme
{
    public static Theme Build()
    {
        var theme = new Theme { DefaultFont = PixelFont.Font, DefaultFontSize = Ui.Normal };
        StyleButtons(theme);
        StyleLabels(theme);
        StyleTextBoxes(theme);
        StylePanels(theme);
        StyleScrollBars(theme);
        StylePopups(theme);
        return theme;
    }

    /// <summary>
    /// A flat box with square corners and a 1-pixel border. Anti-aliasing is off so edges stay pixel-sharp
    /// when the 480x270 picture is scaled up. Content margins are the padding between the border and the text.
    /// </summary>
    public static StyleBoxFlat Box(Color fill, Color border, int borderWidth = 1, int padX = 5, int padY = 2) => new()
    {
        BgColor = fill,
        BorderColor = border,
        BorderWidthLeft = borderWidth, BorderWidthTop = borderWidth,
        BorderWidthRight = borderWidth, BorderWidthBottom = borderWidth,
        AntiAliasing = false,
        ContentMarginLeft = padX, ContentMarginRight = padX,
        ContentMarginTop = padY, ContentMarginBottom = padY,
    };

    private static void StyleButtons(Theme theme)
    {
        // Each button state has its own box: normal, hover (mouse over), pressed, disabled and focus.
        // Focus is drawn on top of the others when the button has keyboard/controller focus, so it is just
        // a bright border with no fill.
        theme.SetStylebox("normal", "Button", Box(Ui.Panel, Ui.AccentDim));
        theme.SetStylebox("hover", "Button", Box(Ui.PanelLight, Ui.Accent));
        theme.SetStylebox("pressed", "Button", Box(Ui.AccentDim, Ui.AccentBright));
        theme.SetStylebox("hover_pressed", "Button", Box(Ui.AccentDim, Ui.AccentBright));
        theme.SetStylebox("disabled", "Button", Box(Ui.Background, new Color(Ui.AccentDim, 0.4f)));
        var focus = Box(Colors.Transparent, Ui.AccentBright);
        focus.DrawCenter = false;
        theme.SetStylebox("focus", "Button", focus);
        theme.SetColor("font_color", "Button", Ui.Text);
        theme.SetColor("font_hover_color", "Button", Ui.AccentBright);
        theme.SetColor("font_focus_color", "Button", Ui.AccentBright);
        theme.SetColor("font_pressed_color", "Button", Colors.White);
        theme.SetColor("font_hover_pressed_color", "Button", Colors.White);
        theme.SetColor("font_disabled_color", "Button", Ui.Dim);
    }

    /// <summary>Label text colour, and 1 px between wrapped lines (Godot's default 3 is roomy for a 5 px font).</summary>
    private static void StyleLabels(Theme theme)
    {
        theme.SetColor("font_color", "Label", Ui.Text);
        theme.SetConstant("line_spacing", "Label", 1);
    }

    private static void StyleTextBoxes(Theme theme)
    {
        theme.SetStylebox("normal", "LineEdit", Box(Ui.Background, Ui.AccentDim));
        theme.SetStylebox("focus", "LineEdit", Box(Colors.Transparent, Ui.Accent));
        theme.SetStylebox("read_only", "LineEdit", Box(Ui.Background, new Color(Ui.AccentDim, 0.4f)));
        theme.SetColor("font_color", "LineEdit", Ui.Text);
        theme.SetColor("font_placeholder_color", "LineEdit", Ui.Dim);
        theme.SetColor("caret_color", "LineEdit", Ui.AccentBright);
        theme.SetColor("selection_color", "LineEdit", Ui.AccentDim);
    }

    private static void StylePanels(Theme theme)
    {
        theme.SetStylebox("panel", "PanelContainer", Box(Ui.Panel, Ui.AccentDim, padX: 6, padY: 4));
        theme.SetStylebox("panel", "Panel", Box(Ui.Panel, Ui.AccentDim));
        // StyleBoxEmpty draws nothing: the scroll area itself stays see-through.
        theme.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());
    }

    private static void StyleScrollBars(Theme theme)
    {
        foreach (var bar in new[] { "VScrollBar", "HScrollBar" })
        {
            theme.SetStylebox("scroll", bar, Box(Ui.Background, Ui.Background, 0, 1, 1));
            theme.SetStylebox("grabber", bar, Box(Ui.AccentDim, Ui.AccentDim, 0, 1, 1));
            theme.SetStylebox("grabber_highlight", bar, Box(Ui.Accent, Ui.Accent, 0, 1, 1));
            theme.SetStylebox("grabber_pressed", bar, Box(Ui.AccentBright, Ui.AccentBright, 0, 1, 1));
        }
    }

    /// <summary>The list that drops down from an OptionButton is a PopupMenu, and tooltips are TooltipPanels.</summary>
    private static void StylePopups(Theme theme)
    {
        theme.SetStylebox("panel", "PopupMenu", Box(Ui.Panel, Ui.Accent, padX: 2, padY: 2));
        theme.SetStylebox("hover", "PopupMenu", Box(Ui.AccentDim, Ui.AccentDim, 0));
        theme.SetColor("font_color", "PopupMenu", Ui.Text);
        theme.SetColor("font_hover_color", "PopupMenu", Colors.White);
        theme.SetFontSize("font_size", "PopupMenu", Ui.Normal);
        theme.SetStylebox("panel", "TooltipPanel", Box(Ui.Background, Ui.Accent));
        theme.SetColor("font_color", "TooltipLabel", Ui.Text);
    }
}
