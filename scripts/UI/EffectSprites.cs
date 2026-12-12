using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>The effect images in assets/sprites/effects: arrow, cannonball and smoke puff.</summary>
public static class EffectSprites
{
    private const string Folder = "res://assets/sprites/effects/";
    private const int SmokeFrameSize = 4;
    private const int SmokeFrameCount = 4;
    private static readonly Dictionary<string, Texture2D> Cache = new();

    public static readonly Color EnemyArrowTint = new(1f, 0.35f, 0.35f);
    public static readonly Color ParriedArrowTint = new(1f, 0.82f, 0.3f);

    public static Texture2D Arrow => Load("arrow_1x.png");
    public static Texture2D Cannonball => Load("cannonball_1x.png");

    /// <summary>Smoke puff frame 0 (small and dense) to 3 (large and faint).</summary>
    public static AtlasTexture SmokeFrame(int index) => new()
    {
        Atlas = Load("smoke_puff_1x.png"),
        Region = new Rect2(Mathf.Clamp(index, 0, SmokeFrameCount - 1) * SmokeFrameSize, 0, SmokeFrameSize, SmokeFrameSize),
    };

    private static Texture2D Load(string file)
    {
        if (!Cache.TryGetValue(file, out var texture))
        {
            texture = GD.Load<Texture2D>(Folder + file);
            Cache[file] = texture;
        }
        return texture;
    }
}
