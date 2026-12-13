using System.Text.Json.Nodes;
using Godot;

namespace Quest.UI;

/// <summary>
/// Builds a SheetInfo from a sheet's JSON: slices the 1x sheet left to right into frames and turns the
/// JSON's suggested animations into a SpriteFrames.
/// A "sheet" (sprite sheet) is one image holding every animation frame side by side, which is how pixel-art
/// animations are usually stored. A SpriteFrames is the Godot resource that an AnimatedSprite2D plays: named
/// animations, each a list of frames with a speed and whether it loops.
/// </summary>
public static class SheetLoader
{
    /// <summary>Time per frame when an animation's JSON gives none. Visual only.</summary>
    private const float DefaultMsPerFrame = 250;

    public static SheetInfo Load(string folderPath, string jsonPath)
    {
        // Godot's FileAccess reads files through Godot's paths ("res://..." for files in the project), which also
        // works inside an exported game where the files are packed into one archive.
        var json = JsonNode.Parse(FileAccess.GetFileAsString(jsonPath))!.AsObject();
        var info = ReadBasics(json);
        info.Feet = ReadPoint(json["feet_anchor"]);
        ReadAnchors(json, info);

        var files = json["files"]!.AsObject();
        // GD.Load loads a *resource* (an image, sound, scene...) that Godot imported into the project. Godot
        // caches it, so loading the same path twice returns the same object.
        var sheet1x = GD.Load<Texture2D>(folderPath + files["1x"]!.GetValue<string>());
        info.Sheet1x = sheet1x;
        info.Sheet3x = GD.Load<Texture2D>(folderPath + files["3x"]!.GetValue<string>());

        var frames = SliceFrames(sheet1x, info, json["frame_count"]!.GetValue<int>());
        info.Frames = BuildAnimations(json["animations"]!.AsObject(), frames, info);
        return info;
    }

    private static SheetInfo ReadBasics(JsonObject json) => new()
    {
        Name = json["name"]!.GetValue<string>(),
        FacesRight = json["facing"]?.GetValue<string>() != "left",
        FrameWidth = json["frame_width"]!.GetValue<int>(),
        FrameHeight = json["frame_height"]!.GetValue<int>(),
    };

    private static Vector2 ReadPoint(JsonNode node) =>
        new(node!["x"]!.GetValue<float>(), node["y"]!.GetValue<float>());

    private static void ReadAnchors(JsonObject json, SheetInfo info)
    {
        if (json["anchors"] is not JsonObject anchors) return;
        foreach (var (name, point) in anchors) info.Anchors[name] = ReadPoint(point);
    }

    private static AtlasTexture[] SliceFrames(Texture2D sheet, SheetInfo info, int count)
    {
        var frames = new AtlasTexture[count];
        for (int i = 0; i < count; i++)
            // An AtlasTexture shows only one rectangle (Region) of a bigger texture, so each frame is a cheap view onto
            // the one sheet image instead of a separate copy.
            frames[i] = new AtlasTexture
            {
                Atlas = sheet,
                Region = new Rect2(i * info.FrameWidth, 0, info.FrameWidth, info.FrameHeight),
            };
        return frames;
    }

    /// <summary>Speed is 1000 frames a second, so each frame's duration is its length in milliseconds.</summary>
    private static SpriteFrames BuildAnimations(JsonObject animations, AtlasTexture[] frames, SheetInfo info)
    {
        var sf = new SpriteFrames();
        if (sf.HasAnimation("default")) sf.RemoveAnimation("default");
        foreach (var (name, node) in animations)
        {
            AddAnimation(sf, name, node!.AsObject(), frames);
            info.AnimationNames.Add(name);
        }
        return sf;
    }

    private static void AddAnimation(SpriteFrames sf, string name, JsonObject anim, AtlasTexture[] frames)
    {
        sf.AddAnimation(name);
        sf.SetAnimationSpeed(name, 1000);
        bool loops = anim["loop"]?.GetValue<bool>() ?? false;
        sf.SetAnimationLoopMode(name, loops ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
        var indices = anim["frames"]!.AsArray();
        for (int i = 0; i < indices.Count; i++)
            sf.AddFrame(name, frames[indices[i]!.GetValue<int>()], FrameMs(anim["ms_per_frame"], i));
    }

    /// <summary>ms_per_frame may be one number for every frame, a list with one per frame, or absent.</summary>
    private static float FrameMs(JsonNode msPerFrame, int frame) => msPerFrame switch
    {
        JsonArray list when frame < list.Count => list[frame]!.GetValue<float>(),
        JsonValue single => single.GetValue<float>(),
        _ => DefaultMsPerFrame,
    };
}
