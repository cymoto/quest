using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// The small interface pictures in assets/ui (drawn by tools/art/ui/make_ui_art.py): boxes, bars, rings and icons.
/// Using pictures instead of drawing shapes in code means the look is in the image files, and the code only
/// says where each picture goes.
/// </summary>
public static class UiArt
{
    private const string Folder = "res://assets/ui/";
    // The boxes are 3 by 3 pixel pictures: a 1-pixel border round a 1-pixel middle.
    private const int BoxBorder = 1;
    private static readonly Dictionary<string, Texture2D> Cache = new();

    /// <summary>One picture from assets/ui by name ("bar_back"), loaded once and shared.</summary>
    public static Texture2D Texture(string name)
    {
        if (!Cache.TryGetValue(name, out var texture))
        {
            // GD.Load returns the imported texture for a .png (Godot imports every picture in the project).
            texture = GD.Load<Texture2D>($"{Folder}{name}.png");
            Cache[name] = texture;
        }
        return texture;
    }

    /// <summary>
    /// A framed box at a fixed rectangle. A NinePatchRect stretches a picture to any size while keeping its
    /// border the same: the picture is cut into nine parts by the patch margins, the corners stay as they are,
    /// the edges stretch one way and the middle stretches both ways. So a tiny 3-pixel box can fill any panel.
    /// </summary>
    public static NinePatchRect Box(string name, Rect2 rect) => new()
    {
        Texture = Texture(name),
        PatchMarginLeft = BoxBorder, PatchMarginTop = BoxBorder, PatchMarginRight = BoxBorder, PatchMarginBottom = BoxBorder,
        Position = rect.Position,
        Size = rect.Size,
        // Ignore: clicks pass through the box to whatever is under it.
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// A picture shown at a fixed spot inside a Control. A TextureRect is a Control that shows one texture; it
    /// takes the picture's own size unless told otherwise.
    /// </summary>
    public static TextureRect Picture(string name, Vector2 position) => new()
    {
        Texture = Texture(name),
        Position = position,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>A picture as a Sprite2D, for 2D nodes in the fight. Centred on the node's position.</summary>
    public static Sprite2D Sprite(string name) => new() { Texture = Texture(name) };
}
