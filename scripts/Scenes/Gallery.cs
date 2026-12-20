using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.UI;

namespace Quest.Scenes;

/// <summary>
/// M1 gallery: every hero and enemy sheet animating at game scale on a dark background, with names.
/// Each sprite steps through its animations; the current one is written under it.
/// A handy page for artists: drop a new sheet in assets/sprites and it appears here.
/// It's a Node2D: the basic 2D node with a position, rotation and scale, used for game-world things like
/// sprites (a Control is the other kind, for UI that lays itself out). Classes that extend a Godot node are
/// "partial" because Godot's C# tooling generates the other half of the class (glue so the engine can call
/// _Ready, _Process and so on).
/// </summary>
public partial class Gallery : Node2D
{
    private const int CellsPerRow = 5;
    private static readonly Vector2 FirstFeet = new(50, 90);
    private static readonly Vector2 CellSize = new(92, 78);
    private const double SecondsPerAnimation = 1.6;

    private readonly List<GalleryCell> _cells = new();
    private double _timer;
    private int _step;

    // _Ready runs once, when this node and all its children have entered the scene tree (Godot's tree of every
    // live node). It's the place to build things, like a constructor that can safely touch other nodes.
    public override void _Ready()
    {
        AddBackdrop();
        AddHeader();
        var sheets = SheetsHeroesFirst();
        for (int i = 0; i < sheets.Count; i++) AddCell(sheets[i], CellFeet(i));
        AddEffectsRow(CellFeet(RoundUpToRow(sheets.Count)).Y - 16);
        ShowStep();
    }

    // _Process runs every frame; delta is seconds since the last frame. Adding delta up gives a simple
    // timer that runs at the same speed whatever the frame rate.
    public override void _Process(double delta)
    {
        _timer += delta;
        if (_timer < SecondsPerAnimation) return;
        _timer = 0;
        _step++;
        ShowStep();
    }

    // _UnhandledInput gets key and mouse events that no UI control used first. "ui_cancel" is one of Godot's
    // built-in input actions (Escape by default). ChangeSceneToFile swaps the whole screen for another scene file.
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel") && ResourceLoader.Exists(Screens.MainMenu))
            GetTree().ChangeSceneToFile(Screens.MainMenu);
    }

    private void AddBackdrop()
    {
        // A CanvasLayer draws its children on its own layer, in front of or behind the rest. Layer -1 puts the dark
        // backdrop behind everything else, and AddChild puts a node into the tree under this one so it appears.
        var layer = new CanvasLayer { Layer = -1 };
        AddChild(layer);
        layer.AddChild(Ui.Backdrop());
    }

    private void AddHeader()
    {
        AddLabel("Sprite gallery (M1)", new Vector2(8, 4), Ui.Large, Ui.Accent);
        if (Tuning.Data == null)
            AddLabel("tuning.json FAILED to load (see the Output panel)", new Vector2(8, 22), Ui.Small, Ui.Bad);
        else
            AddLabel($"tuning.json loaded: Paladin base HP {Tuning.Data.Num("paladin.hp")}, " +
                     $"fight 2 waves {string.Join(", ", Tuning.Data.Ints("fights.fight2.waves"))}",
                     new Vector2(8, 22), Ui.Small, Ui.Dim);
    }

    private static List<SheetInfo> SheetsHeroesFirst() =>
        SpriteLibrary.AllSheetNames()
            .Select(SpriteLibrary.Get)
            .Where(info => info != null)
            .OrderBy(info => info.FacesRight ? 0 : 1)
            .ThenBy(info => info.Name)
            .ToList();

    private static Vector2 CellFeet(int index) =>
        FirstFeet + new Vector2(index % CellsPerRow * CellSize.X, index / CellsPerRow * CellSize.Y);

    private static int RoundUpToRow(int count) => (count + CellsPerRow - 1) / CellsPerRow * CellsPerRow;

    private void AddCell(SheetInfo info, Vector2 feet)
    {
        AddFloorLine(feet);
        var sprite = SpriteLibrary.MakeSprite(info.Name);
        sprite.Position = feet;
        AddChild(sprite);
        var facing = info.FacesRight ? "faces right" : "faces left";
        AddLabel($"{info.Name}  ({facing})", feet + new Vector2(-22, 3), Ui.Small, Ui.Text);
        var animLabel = AddLabel("", feet + new Vector2(-22, 12), Ui.Small, Ui.Dim);
        _cells.Add(new GalleryCell(sprite, info, animLabel));
    }

    private void AddFloorLine(Vector2 feet)
    {
        // Line2D is a node that draws a line through its points.
        var floor = new Line2D { Width = 1, DefaultColor = new Color(1, 1, 1, 0.15f) };
        floor.AddPoint(feet + new Vector2(-22, 0));
        floor.AddPoint(feet + new Vector2(22, 0));
        AddChild(floor);
    }

    private void AddEffectsRow(float y)
    {
        float x = FirstFeet.X - 20;
        AddEffect(EffectSprites.Arrow, new Vector2(x + 10, y));
        AddEffect(EffectSprites.Arrow, new Vector2(x + 40, y), EffectSprites.EnemyArrowTint, flip: true);
        AddEffect(EffectSprites.Arrow, new Vector2(x + 70, y), EffectSprites.ParriedArrowTint);
        AddEffect(EffectSprites.Cannonball, new Vector2(x + 100, y));
        for (int i = 0; i < 4; i++) AddEffect(EffectSprites.SmokeFrame(i), new Vector2(x + 125 + i * 10, y));
        AddEffect(EffectSprites.Rock, new Vector2(x + 175, y));
        AddEffect(EffectSprites.HolyLanceFrame(2), new Vector2(x + 250, y));
        AddEffect(EffectSprites.HolyArrowFrame(10), new Vector2(x + 350, y));
        AddLabel("effects: arrow, enemy arrow, parried arrow, cannonball, smoke 1-4, rock, holy lance, holy arrow",
                 new Vector2(x, y + 8), Ui.Small, Ui.Dim);
        AddBossEffectsRow(x, y + 40);
    }

    /// <summary>The M6.7 effects: warning square, explosion, rubble, anchor and chain, frost beam, tide (shrunk).</summary>
    private void AddBossEffectsRow(float x, float y)
    {
        AddEffect(Frame(EffectSprites.DangerTileSheet, EffectSprites.DangerTileFrames, 0), new Vector2(x + 20, y));
        AddEffect(Frame(EffectSprites.ExplosionSheet, EffectSprites.ExplosionFrames, 1), new Vector2(x + 60, y));
        AddEffect(EffectSprites.Rubble, new Vector2(x + 100, y));
        AddEffect(EffectSprites.Anchor, new Vector2(x + 135, y));
        for (int i = 0; i < 4; i++) AddEffect(EffectSprites.ChainLink, new Vector2(x + 150 + i * 4, y - 6));
        AddEffect(Frame(EffectSprites.FrostBeamSheet, EffectSprites.FrostBeamFrames, 0), new Vector2(x + 195, y));
        AddChild(new Sprite2D { Texture = Frame(EffectSprites.TideSheet, EffectSprites.TideFrames, 0), Position = new Vector2(x + 235, y), Scale = Vector2.One * 0.2f });
        AddChild(new Sprite2D { Texture = Frame(EffectSprites.HammerImpactSheet, EffectSprites.HammerImpactFrames, 1), Position = new Vector2(x + 290, y) });
        AddChild(new Sprite2D { Texture = Frame(EffectSprites.GrapeshotSheet, EffectSprites.GrapeshotFrames, 1), Position = new Vector2(x + 350, y), Scale = Vector2.One * 0.5f });
        AddLabel("warning, explosion, rubble, anchor and chain, frost beam, tide (shrunk), hammer impact, grape shot (shrunk)",
                 new Vector2(x, y + 20), Ui.Small, Ui.Dim);
    }

    /// <summary>
    /// One frame of a strip of frames. An AtlasTexture shows just a region (here one frame) of a bigger
    /// texture, so it can be used anywhere a normal texture can.
    /// </summary>
    private static AtlasTexture Frame(Texture2D sheet, int frames, int index)
    {
        var size = new Vector2(sheet.GetWidth() / frames, sheet.GetHeight());
        return new AtlasTexture { Atlas = sheet, Region = new Rect2(index * size.X, 0, size.X, size.Y) };
    }

    // Sprite2D shows one image (a texture). Modulate multiplies its colours: a tint. FlipH mirrors it.
    private void AddEffect(Texture2D texture, Vector2 at, Color? tint = null, bool flip = false) =>
        AddChild(new Sprite2D { Texture = texture, Position = at, FlipH = flip, Modulate = tint ?? Colors.White });

    private Label AddLabel(string text, Vector2 at, int size, Color color)
    {
        var label = Ui.Label(text, size, color);
        label.Position = at;
        AddChild(label);
        return label;
    }

    private void ShowStep()
    {
        foreach (var cell in _cells) cell.ShowAnimation(_step);
    }

    /// <summary>One sheet in the gallery: its sprite and the label naming the animation playing.</summary>
    private sealed class GalleryCell
    {
        private readonly AnimatedSprite2D _sprite;
        private readonly SheetInfo _info;
        private readonly Label _animLabel;

        public GalleryCell(AnimatedSprite2D sprite, SheetInfo info, Label animLabel)
        {
            _sprite = sprite;
            _info = info;
            _animLabel = animLabel;
        }

        public void ShowAnimation(int step)
        {
            var anim = _info.AnimationNames[step % _info.AnimationNames.Count];
            // AnimatedSprite2D plays named animations (lists of frames) from its SpriteFrames resource.
            _sprite.Play(anim);
            _animLabel.Text = $"anim: {anim}";
        }
    }
}
