using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>One sprite sheet after reading its JSON: frames, animations and anchor points.</summary>
public sealed class SheetInfo
{
    public string Name;
    public bool FacesRight;
    public int FrameWidth;
    public int FrameHeight;
    /// <summary>Feet anchor in 1x pixels from the frame's top-left.</summary>
    public Vector2 Feet;
    public SpriteFrames Frames;
    public Texture2D Sheet3x;
    public readonly Dictionary<string, Vector2> Anchors = new();
    public readonly List<string> AnimationNames = new();

    /// <summary>Sprite offset (for a centred AnimatedSprite2D) that puts the feet anchor on the node's origin.</summary>
    public Vector2 CentredOffset => new(FrameWidth / 2f - Feet.X, FrameHeight / 2f - Feet.Y);

    public bool HasAnimation(string anim) => AnimationNames.Contains(anim);

    /// <summary>An anchor point relative to the feet, mirrored when the sprite is flipped.</summary>
    public Vector2 AnchorFromFeet(string anchor, bool flipped)
    {
        if (!Anchors.TryGetValue(anchor, out var point)) return Vector2.Zero;
        var fromFeet = point - Feet;
        if (flipped) fromFeet.X = -fromFeet.X;
        return fromFeet;
    }

    /// <summary>A 3x crop of one frame, for portraits and class cards.</summary>
    public AtlasTexture Portrait(int frameIndex = 0) => new()
    {
        Atlas = Sheet3x,
        Region = new Rect2(frameIndex * FrameWidth * 3, 0, FrameWidth * 3, FrameHeight * 3),
    };
}
