using System.Collections.Generic;
using Godot;
using Quest.Core;

namespace Quest.UI.Story;

/// <summary>
/// The scene strip: the party walking a side-scrolling road for the event's mood and time of day, a small
/// crown on the host's hero, and each player's vote bubble above their hero.
/// The road is two pictures (tools/art/story_scenes/make_road_strips.py): a back layer of sky and far hills and a
/// front layer of near hills and road. Scrolling the back one slower than the front one is "parallax": far
/// things seem to pass slowly and near things quickly, which reads as depth.
/// Everything is a child node: the two road layers are tiled TextureRects, the heroes AnimatedSprite2Ds, and the
/// crown and vote bubble small sprites on each hero (children move with their parent, so they bob along).
/// ClipContents (set by the Story screen) hides anything outside the strip's rectangle.
/// </summary>
public partial class SceneStrip : Control
{
    private const string RoadFolder = "res://assets/story/road/";
    private const float GroundY = 36;
    private const float HeroSpacing = 34;
    // Scroll speeds in pixels per second: the far hills crawl, the road moves at walking pace.
    private const float BackSpeed = 6;
    private const float FrontSpeed = 25;
    private static readonly Vector2 CrownAt = new(0, -32);
    private static readonly Vector2 BubbleAt = new(10, -38);

    private readonly TextureRect _back = RoadLayer();
    private readonly TextureRect _front = RoadLayer();
    private readonly List<(int PlayerId, AnimatedSprite2D Sprite, Sprite2D Bubble)> _heroes = new();

    public override void _Ready()
    {
        AddChild(_back);
        AddChild(_front);
    }

    /// <summary>A TextureRect with StretchMode Tile repeats its picture across its whole width.</summary>
    private static TextureRect RoadLayer() => new()
    {
        StretchMode = TextureRect.StretchModeEnum.Tile,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    public void ShowParty(IEnumerable<PartyMember> party, int hostId, Scenery scenery)
    {
        _back.Texture = LoadRoad(scenery, "back") ?? LoadRoad(Scenery.Default, "back");
        _front.Texture = LoadRoad(scenery, "front") ?? LoadRoad(Scenery.Default, "front");
        foreach (var hero in _heroes) hero.Sprite.QueueFree();
        _heroes.Clear();
        int i = 0;
        foreach (var member in party) AddHero(member, i++, member.PlayerId == hostId);
    }

    // ResourceLoader.Exists checks for the file without logging an error, so a missing picture just falls back.
    private static Texture2D LoadRoad(Scenery scenery, string layer)
    {
        var path = $"{RoadFolder}{scenery.Mood}_{scenery.TimeOfDay}_{layer}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private void AddHero(PartyMember member, int index, bool isHost)
    {
        var sprite = SpriteLibrary.MakeSprite(member.ClassKey, "idle");
        sprite.Position = new Vector2(40 + index * HeroSpacing, GroundY);
        if (isHost) sprite.AddChild(Crown());
        var bubble = Bubble();
        sprite.AddChild(bubble);
        AddChild(sprite);
        _heroes.Add((member.PlayerId, sprite, bubble));
    }

    private static Sprite2D Crown()
    {
        var crown = UiArt.Sprite("crown");
        crown.Position = CrownAt;
        return crown;
    }

    /// <summary>A white bubble with the player's vote letter in it, hidden until they vote.</summary>
    private static Sprite2D Bubble()
    {
        var bubble = UiArt.Sprite("bubble");
        bubble.Position = BubbleAt;
        bubble.Visible = false;
        var letter = Ui.Line(-5, 3, 10, Colors.Black, HorizontalAlignment.Center);
        letter.Name = "Letter";
        bubble.AddChild(letter);
        return bubble;
    }

    /// <summary>Vote letters by player id; shown as bubbles above their heroes.</summary>
    public void ShowVotes(Dictionary<int, string> bubbles)
    {
        foreach (var (playerId, _, bubble) in _heroes)
        {
            bubble.Visible = bubbles.TryGetValue(playerId, out var letter);
            bubble.GetNode<Label>("Letter").Text = letter ?? "";
        }
    }

    // Every frame: bob the heroes up and down a little and scroll the road, so the party seems to walk while
    // standing in place. Using the clock (not a counter) keeps it the same speed at any frame rate.
    public override void _Process(double delta)
    {
        float seconds = Time.GetTicksMsec() / 1000f;
        Scroll(_back, seconds * BackSpeed);
        Scroll(_front, seconds * FrontSpeed);
        float bob = Mathf.Abs(Mathf.Sin(seconds * 1000f / 140f));
        for (int i = 0; i < _heroes.Count; i++)
            _heroes[i].Sprite.Position = new Vector2(40 + i * HeroSpacing, GroundY - bob * (i % 2 == 0 ? 1 : 0.6f));
    }

    /// <summary>
    /// Moves a road layer left by `distance`, wrapping every picture-width. The layer is one picture wider than
    /// the strip, and the picture's left and right edges match, so the wrap shows no seam. Rounding to whole
    /// pixels keeps the pixel art sharp.
    /// </summary>
    private void Scroll(TextureRect layer, float distance)
    {
        if (layer.Texture == null) return;
        var picture = layer.Texture.GetSize();
        layer.Size = new Vector2(Size.X + picture.X, picture.Y);
        layer.Position = new Vector2(-Mathf.Floor(distance % picture.X), 0);
    }
}
