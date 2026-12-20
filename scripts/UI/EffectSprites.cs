using System.Collections.Generic;
using Godot;

namespace Quest.UI;

/// <summary>
/// The effect images in assets/sprites/effects: arrows, cannonball, smoke, the heroes' holy effects, and the
/// warnings, rubble, explosions, anchor, frost beam and tide of the M6.7 enemies and bosses.
/// Images become Texture2D resources when Godot imports them (the .import files next to each PNG).
/// </summary>
public static class EffectSprites
{
    private const string Folder = "res://assets/sprites/effects/";
    private const int SmokeFrameSize = 4;
    private const int SmokeFrameCount = 4;
    // GD.Load already shares one copy of each resource, but keeping our own dictionary skips the path lookup
    // for effects that are made many times a second (arrows, smoke).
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

    // ---- M6.7: warnings, rubble and the bosses' attacks (sizes and points from effects.json) ----

    /// <summary>Warning square: two frames side by side, each exactly one grid square.</summary>
    public static Texture2D DangerTileSheet => Load("danger_tile_1x.png");
    public const int DangerTileFrames = 2;

    /// <summary>Keg blast and broadside: five frames (flash, fireball, smoke), centred on a square.</summary>
    public static Texture2D ExplosionSheet => Load("explosion_1x.png");
    public const int ExplosionFrames = 5;
    /// <summary>Moves a centred explosion frame so the blast's centre (16,17 in a 32x32 frame) lands on the position.</summary>
    public static readonly Vector2 ExplosionCentreOffset = new(0, -1);

    /// <summary>The Mountain King's boulder pile; its feet point is (16,21) in the 32x22 picture.</summary>
    public static Texture2D Rubble => Load("rubble_1x.png");
    public static readonly Vector2 RubbleFeet = new(16, 21);

    /// <summary>The Grave Admiral's anchor (11x13); the chain ties on at rope_end (5,0).</summary>
    public static Texture2D Anchor => Load("anchor_1x.png");
    public static readonly Vector2 AnchorRopeEnd = new(5, 0);
    public static Texture2D ChainLink => Load("chain_link_1x.png");
    /// <summary>Pixels between chain links along the line.</summary>
    public const float ChainLinkSpacing = 4;

    /// <summary>The lich's frost lance: one 40x12 tile per square, three frames.</summary>
    public static Texture2D FrostBeamSheet => Load("frost_beam_1x.png");
    public const int FrostBeamFrames = 3;

    /// <summary>The admiral's tide: a 24x192 wall of water, three frames; its front is the left edge (x 3).</summary>
    public static Texture2D TideSheet => Load("tide_wave_1x.png");
    public const int TideFrames = 3;

    // ---- the shop weapons (drawn by tools/art/shop_weapons/make_shop_weapons.py) ----

    /// <summary>Where the war hammer lands: a flash, dust and cracks; four 40x32 frames, one grid square each.</summary>
    public static Texture2D HammerImpactSheet => Load("hammer_impact_1x.png");
    public const int HammerImpactFrames = 4;

    /// <summary>
    /// The grape shot spray: four 80x64 frames, drawn for a 2 by 2 block of squares in front of a Pirate facing right.
    /// It fans out from its left edge, at muzzle height in the top row, over both rows.
    /// </summary>
    public static Texture2D GrapeshotSheet => Load("grapeshot_1x.png");
    public const int GrapeshotFrames = 4;
    public static readonly Vector2 GrapeshotFrameSize = new(80, 64);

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
