using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// The effect images in assets/sprites/effects: arrow, cannonball, smoke puff, holy arrow and angel wings.
/// Images become Texture2D resources when Godot imports them (the .import files next to each PNG).
/// </summary>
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

    // ---- the Cleric's holy arrow and angel wings (frame sizes from effects.json) ----

    private static readonly Vector2 HolyArrowFrameSize = new(56, 21);
    private static readonly Vector2 HolyArrowTip = new(53, 10);
    private static readonly Vector2 WingsFrameSize = new(60, 46);
    private static readonly Vector2 WingsFeet = new(38, 45);

    /// <summary>
    /// Offset for a centred Sprite2D so the arrow's tip sits on the node's position. A centred sprite draws
    /// its image around its Position; Offset shifts the image so a chosen point lands there instead.
    /// </summary>
    public static Vector2 HolyArrowTipOffset => HolyArrowFrameSize / 2 - HolyArrowTip;

    /// <summary>The holy arrow at a size step: 0 is a quick tap, 10 a full charge.</summary>
    public static AtlasTexture HolyArrowFrame(int step) => new()
    {
        Atlas = Load("holy_arrow_1x.png"),
        Region = new Rect2(Mathf.Clamp(step, 0, 10) * HolyArrowFrameSize.X, 0, HolyArrowFrameSize.X, HolyArrowFrameSize.Y),
    };

    /// <summary>Wings frame 0 (half open) or 1 (open).</summary>
    public static AtlasTexture WingsFrame(int index) => new()
    {
        Atlas = Load("angel_wings_1x.png"),
        Region = new Rect2(Mathf.Clamp(index, 0, 1) * WingsFrameSize.X, 0, WingsFrameSize.X, WingsFrameSize.Y),
    };

    /// <summary>Offset for a centred Sprite2D so the wings' feet anchor sits on the node's position.</summary>
    public static Vector2 WingsFeetOffset => WingsFrameSize / 2 - WingsFeet;

    // ---- the rock troll's rock, the Paladin's holy lance and holy wave ----

    public static Texture2D Rock => Load("rock_1x.png");

    private static readonly Vector2 LanceFrameSize = new(120, 12);
    /// <summary>The beam's start point (on his lance tip) within a frame.</summary>
    public static readonly Vector2 LanceStart = new(0, 5);
    public const int LanceFrames = 3;

    public static AtlasTexture HolyLanceFrame(int index) => Frame("holy_lance_1x.png", LanceFrameSize, index, LanceFrames);

    public static readonly Vector2 WaveFrameSize = new(24, 192);
    public const int WaveFrames = 3;

    public static AtlasTexture HolyWaveFrame(int index) => Frame("holy_wave_1x.png", WaveFrameSize, index, WaveFrames);

    /// <summary>One frame of a sheet whose frames sit side by side.</summary>
    private static AtlasTexture Frame(string file, Vector2 size, int index, int count) => new()
    {
        Atlas = Load(file),
        Region = new Rect2(Mathf.Clamp(index, 0, count - 1) * size.X, 0, size.X, size.Y),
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
