using Godot;

namespace Quest.UI;

/// <summary>
/// The game's pixel font: Micro 5 by the Soft Type Project, under the SIL Open Font License 1.1
/// (assets/fonts/OFL.txt, which must ship with the font).
///
/// A pixel font only looks sharp when each of its little squares lands on exactly one screen pixel. Micro 5 is
/// drawn on a grid where one square is 1/11 of the font size, so it is crisp at size 11 (capitals 5 px tall),
/// 22, 33 and so on: Ui's text sizes are whole multiples of Size for that reason. Godot normally smooths
/// (anti-aliases) font edges and nudges letters to fractions of a pixel; both are turned off here, since they
/// would blur the squares.
/// </summary>
public static class PixelFont
{
    private const string FontPath = "res://assets/fonts/Micro5-Regular.ttf";

    /// <summary>The font size at which one square of the font is one game pixel.</summary>
    public const int Size = 11;

    // Micro 5's lines are 11 px tall (8 above the baseline, 3 below), but its letters only use 6 of them, so
    // wrapped text looked double-spaced. These trim the empty space above and below each line (in pixels).
    private const int TrimTop = -2;
    private const int TrimBottom = -1;

    private static Font _font;

    /// <summary>
    /// The font, loaded once. A FontVariation wraps a font and changes how it is used (here: tighter line
    /// spacing) without editing the font file itself.
    /// </summary>
    public static Font Font => _font ??= new FontVariation
    {
        BaseFont = LoadFile(),
        SpacingTop = TrimTop,
        SpacingBottom = TrimBottom,
    };

    /// <summary>
    /// GD.Load returns the imported resource (Godot imports .ttf files as FontFile). The settings below are
    /// applied in code so they hold whatever the import settings on a machine say.
    /// </summary>
    private static FontFile LoadFile()
    {
        var font = GD.Load<FontFile>(FontPath);
        font.Antialiasing = TextServer.FontAntialiasing.None;
        font.Hinting = TextServer.Hinting.None;
        font.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
        font.GenerateMipmaps = false;
        return font;
    }
}
