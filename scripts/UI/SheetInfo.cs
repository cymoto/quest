using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// One sprite sheet after reading its JSON: frames, animations and anchor points.
/// A sprite sheet is one image holding every animation frame of a character side by side; the game cuts
/// it into frames. Anchors are named points on the frame (the feet, where an arrow leaves the bow) so
/// effects line up with the art.
/// </summary>
public sealed class SheetInfo
{
    public string Name;
    public bool FacesRight;
    public int FrameWidth;
    public int FrameHeight;
    /// <summary>Feet anchor in 1x pixels from the frame's top-left.</summary>
    public Vector2 Feet;
    /// <summary>Godot's container of named animations (each a list of frames with timings) for an AnimatedSprite2D.</summary>
    public SpriteFrames Frames;
    public Texture2D Sheet1x;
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
}
