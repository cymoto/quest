using Godot;

namespace Quest.UI;

/// <summary>
/// A hero's face in a small framed box (HUD party frames). The face is HeroPortrait's 12 by 12 crop of the
/// hero's sprite sheet, shown at twice its size so each art pixel is a 2 by 2 block; a downed hero's face is
/// greyed out.
/// </summary>
public partial class PortraitBox : Control
{
    private static readonly Color DownTint = new(0.45f, 0.45f, 0.5f);

    private NinePatchRect _frame;
    private TextureRect _face;
    private string _classKey;

    public static PortraitBox Make(Vector2 topLeft)
    {
        var box = new PortraitBox { Position = topLeft, MouseFilter = MouseFilterEnum.Ignore };
        var size = new Vector2(HeroPortrait.BoxSize, HeroPortrait.BoxSize);
        box._frame = UiArt.Box("box_panel", new Rect2(Vector2.Zero, size));
        box.AddChild(box._frame);
        box._face = new TextureRect
        {
            Position = Vector2.One,
            Size = size - Vector2.One * 2,
            // IgnoreSize + Scale: stretch the 12-pixel face to fill the box instead of keeping its own size.
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        box.AddChild(box._face);
        return box;
    }

    /// <summary>lit: the bright frame for your own hero.</summary>
    public void Show(string classKey, bool lit, bool down)
    {
        if (classKey != _classKey) _face.Texture = HeroPortrait.Texture(classKey);
        _classKey = classKey;
        _frame.Texture = UiArt.Texture(lit ? "box_panel_lit" : "box_panel");
        // Modulate multiplies the picture's colours: grey makes the face look faded.
        _face.Modulate = down ? DownTint : Colors.White;
    }
}
