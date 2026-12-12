using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// A hero's face, cut from the first (idle) frame of their side-view sprite sheet: a 12 by 12 pixel square
/// around the head, shown at twice its size in a small framed box. Used by the HUD's party frames and the
/// class cards. Cutting from the sheet means a redrawn sprite gives a matching portrait for free.
/// </summary>
public static class HeroPortrait
{
    public const int CropSize = 12;
    public const int Scale = 2;
    /// <summary>Size of the framed box: the doubled face plus a 1 pixel border on each side.</summary>
    public const float BoxSize = CropSize * Scale + 2;

    // Top-left of the head square in the 1x idle frame, per class (read off the sprite sheets).
    private static readonly Dictionary<string, Vector2I> HeadCorner = new()
    {
        ["paladin"] = new(13, 7),
        ["cleric"] = new(14, 8),
        ["elf"] = new(14, 9),
        ["pirate"] = new(14, 3),
    };

    /// <summary>The face as a texture of its own, for a TextureRect in a container (the class cards).</summary>
    public static AtlasTexture Texture(string classKey)
    {
        var sheet = SpriteLibrary.Get(classKey);
        if (sheet?.Sheet1x == null) return null;
        // An AtlasTexture shows only a rectangle (Region) of a bigger texture (Atlas): no pixels are copied.
        return new AtlasTexture { Atlas = sheet.Sheet1x, Region = SourceRect(classKey) };
    }

    /// <summary>
    /// Draws the framed face with its top-left at `at`, from inside a _Draw call. A downed hero's face is
    /// greyed out. DrawTextureRectRegion draws one rectangle of a texture stretched into another rectangle,
    /// here exactly twice as big, so every art pixel stays a crisp 2 by 2 block.
    /// </summary>
    public static void Draw(CanvasItem canvas, string classKey, Vector2 at, Color frame, bool down)
    {
        var box = new Rect2(at, new Vector2(BoxSize, BoxSize));
        canvas.DrawRect(box, Ui.Background);
        var sheet = SpriteLibrary.Get(classKey);
        if (sheet?.Sheet1x != null)
        {
            var face = new Rect2(at + Vector2.One, new Vector2(CropSize * Scale, CropSize * Scale));
            var tint = down ? new Color(0.45f, 0.45f, 0.5f) : Colors.White;
            canvas.DrawTextureRectRegion(sheet.Sheet1x, face, SourceRect(classKey), tint);
        }
        canvas.DrawRect(box.Grow(-0.5f), frame, false, 1);
    }

    /// <summary>Just the face, stretched into `box` (a 12x12 box draws it at its real size), with a thin frame.</summary>
    public static void DrawFace(CanvasItem canvas, string classKey, Rect2 box, Color frame)
    {
        canvas.DrawRect(box.Grow(1), Ui.Background);
        var sheet = SpriteLibrary.Get(classKey);
        if (sheet?.Sheet1x != null) canvas.DrawTextureRectRegion(sheet.Sheet1x, box, SourceRect(classKey));
        canvas.DrawRect(box.Grow(0.5f), frame, false, 1);
    }

    private static Rect2 SourceRect(string classKey)
    {
        var corner = HeadCorner.TryGetValue(classKey ?? "", out var c) ? c : new Vector2I(14, 6);
        return new Rect2(corner, new Vector2(CropSize, CropSize));
    }
}
