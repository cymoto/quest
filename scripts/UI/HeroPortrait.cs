using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// A hero's face, cut from the first (idle) frame of their side-view sprite sheet: a 12 by 12 pixel square
/// around the head. PortraitBox shows it framed in the HUD's party frames, and the run map and class cards
/// use it too. Cutting from the sheet means a redrawn sprite gives a matching portrait for free.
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

    private static Rect2 SourceRect(string classKey)
    {
        var corner = HeadCorner.TryGetValue(classKey ?? "", out var c) ? c : new Vector2I(14, 6);
        return new Rect2(corner, new Vector2(CropSize, CropSize));
    }
}
