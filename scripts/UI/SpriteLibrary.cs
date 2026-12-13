using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// Finds sprite sheets in assets/sprites by name (e.g. "paladin", "archer"), loads each once,
/// and makes sprite nodes whose origin sits on the sheet's feet anchor.
/// "res://" is Godot's path for the project folder: res://assets/sprites is assets/sprites in the repo, and in
/// an exported game it points inside the packed game files instead. The cache makes each sheet load only once.
/// </summary>
public static class SpriteLibrary
{
    private const string Root = "res://assets/sprites/";
    private const string SheetSuffix = "_sheet.json";
    private static readonly string[] Folders = { "heroes", "enemies" };
    private static readonly Dictionary<string, SheetInfo> Cache = new();

    public static IEnumerable<string> AllSheetNames()
    {
        foreach (var folder in Folders)
            // DirAccess is Godot's folder browser; GetFilesAt lists the file names in one folder.
            foreach (var file in DirAccess.GetFilesAt(Root + folder))
                if (file.EndsWith(SheetSuffix)) yield return file[..^SheetSuffix.Length];
    }

    /// <summary>The sheet with that name, or null (with a warning) when there is none.</summary>
    public static SheetInfo Get(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (!Cache.TryGetValue(name, out var info))
        {
            info = Find(name);
            Cache[name] = info;
        }
        return info;
    }

    private static SheetInfo Find(string name)
    {
        foreach (var folder in Folders)
        {
            var folderPath = $"{Root}{folder}/";
            var jsonPath = folderPath + name + SheetSuffix;
            if (FileAccess.FileExists(jsonPath)) return SheetLoader.Load(folderPath, jsonPath);
        }
        // PushWarning prints a yellow warning to Godot's Output and Debugger panels without stopping the game.
        GD.PushWarning($"SpriteLibrary: no sheet named '{name}' in assets/sprites.");
        return null;
    }

    /// <summary>A sprite showing the sheet, playing startAnim (or idle, or its first animation).</summary>
    public static AnimatedSprite2D MakeSprite(string sheetName, string startAnim = null)
    {
        // AnimatedSprite2D is the node that plays frame animations. Its origin (Position) is placed on the
        // feet anchor with Offset, so setting Position puts the character's feet exactly there.
        var sprite = new AnimatedSprite2D { Centered = true };
        var info = Get(sheetName);
        if (info == null) return sprite;
        sprite.SpriteFrames = info.Frames;
        sprite.Offset = info.CentredOffset;
        sprite.Play(startAnim ?? DefaultAnimation(info));
        return sprite;
    }

    private static string DefaultAnimation(SheetInfo info) =>
        info.HasAnimation("idle") ? "idle" : info.AnimationNames[0];
}
