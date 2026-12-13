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
/// The heroes are AnimatedSprite2D child nodes; the road, crown and bubbles are drawn in _Draw.
/// ClipContents (set by the Story screen) hides anything drawn outside the strip's rectangle.
/// </summary>
public partial class SceneStrip : Control
{
    private const string RoadFolder = "res://assets/story/road/";
    private const float GroundY = 36;
    private const float HeroSpacing = 34;
    // Scroll speeds in pixels per second: the far hills crawl, the road moves at walking pace.
    private const float BackSpeed = 6;
    private const float FrontSpeed = 25;

    private Texture2D _back;
    private Texture2D _front;
    private readonly List<(int PlayerId, AnimatedSprite2D Sprite)> _heroes = new();
    private Dictionary<int, string> _bubbles = new();
    private int _hostId;

    public void ShowParty(IEnumerable<PartyMember> party, int hostId, Scenery scenery)
    {
        _back = LoadRoad(scenery, "back") ?? LoadRoad(Scenery.Default, "back");
        _front = LoadRoad(scenery, "front") ?? LoadRoad(Scenery.Default, "front");
        _hostId = hostId;
        foreach (var (_, sprite) in _heroes) sprite.QueueFree();
        _heroes.Clear();
        int i = 0;
        foreach (var member in party) AddHero(member, i++);
        QueueRedraw();
    }

    // ResourceLoader.Exists checks for the file without logging an error, so a missing picture just falls back.
    private static Texture2D LoadRoad(Scenery scenery, string layer)
    {
        var path = $"{RoadFolder}{scenery.Mood}_{scenery.TimeOfDay}_{layer}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private void AddHero(PartyMember member, int index)
    {
        var sprite = SpriteLibrary.MakeSprite(member.ClassKey, "idle");
        sprite.Position = new Vector2(40 + index * HeroSpacing, GroundY);
        AddChild(sprite);
        _heroes.Add((member.PlayerId, sprite));
    }

    /// <summary>Vote letters by player id; shown as bubbles above their heroes.</summary>
    public void ShowVotes(Dictionary<int, string> bubbles)
    {
        _bubbles = bubbles;
        QueueRedraw();
    }

    // Every frame: bob the heroes up and down a little and redraw the scrolling road, so the party seems to
    // walk while standing in place. Using the clock (not a counter) keeps it the same speed at any frame rate.
    public override void _Process(double delta)
    {
        float bob = Mathf.Sin((float)Time.GetTicksMsec() / 140f);
        for (int i = 0; i < _heroes.Count; i++)
            _heroes[i].Sprite.Position = new Vector2(40 + i * HeroSpacing, GroundY - Mathf.Abs(bob) * (i % 2 == 0 ? 1 : 0.6f));
        QueueRedraw();
    }

    public override void _Draw()
    {
        float seconds = Time.GetTicksMsec() / 1000f;
        DrawScrolling(_back, seconds * BackSpeed);
        DrawScrolling(_front, seconds * FrontSpeed);
        foreach (var (playerId, sprite) in _heroes) DrawHeroExtras(playerId, sprite.Position);
    }

    /// <summary>
    /// Draws a repeating picture across the strip, moved left by `distance` so it seems to scroll. The picture's
    /// left and right edges match, so copies placed side by side show no seam. Rounding the offset to whole
    /// pixels keeps the pixel art sharp.
    /// </summary>
    private void DrawScrolling(Texture2D texture, float distance)
    {
        if (texture == null) return;
        float width = texture.GetWidth();
        float start = -Mathf.Floor(distance % width);
        for (float x = start; x < Size.X; x += width) DrawTexture(texture, new Vector2(x, 0));
    }

    private void DrawHeroExtras(int playerId, Vector2 feet)
    {
        if (playerId == _hostId) DrawCrown(feet + new Vector2(0, -32));
        if (_bubbles.TryGetValue(playerId, out var letter)) DrawBubble(feet + new Vector2(10, -38), letter);
    }

    // DrawColoredPolygon fills the shape made by joining these points in order: a little five-point crown.
    private void DrawCrown(Vector2 at) => DrawColoredPolygon(new[]
    {
        at + new Vector2(-4, 2), at + new Vector2(-4, -2), at + new Vector2(-2, 0), at + new Vector2(0, -3),
        at + new Vector2(2, 0), at + new Vector2(4, -2), at + new Vector2(4, 2),
    }, Ui.Gold);

    private void DrawBubble(Vector2 at, string letter)
    {
        DrawCircle(at, 5, Colors.White);
        Ui.DrawTextCentred(this, at + new Vector2(0, 3), letter, Ui.Small, Colors.Black);
    }
}
