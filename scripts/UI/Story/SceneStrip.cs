using System.Collections.Generic;
using Godot;
using Quest.Core;

namespace Quest.UI.Story;

/// <summary>
/// The scene strip: the party walking a side-scrolling road over a placeholder background for the event's mood,
/// a small crown on the host's hero, and each player's vote bubble above their hero.
/// The heroes are AnimatedSprite2D child nodes; the sky, road, crown and bubbles are drawn in _Draw.
/// ClipContents (set by the Story screen) hides anything drawn outside the strip's rectangle.
/// </summary>
public partial class SceneStrip : Control
{
    private static readonly Dictionary<string, (Color Sky, Color Ground)> Moods = new()
    {
        ["day"] = (new Color(0.45f, 0.65f, 0.9f), new Color(0.35f, 0.5f, 0.25f)),
        ["dusk"] = (new Color(0.75f, 0.45f, 0.4f), new Color(0.3f, 0.25f, 0.25f)),
        ["night"] = (new Color(0.08f, 0.1f, 0.25f), new Color(0.12f, 0.14f, 0.18f)),
        ["forest"] = (new Color(0.2f, 0.4f, 0.25f), new Color(0.15f, 0.28f, 0.12f)),
        ["crypt"] = (new Color(0.2f, 0.15f, 0.25f), new Color(0.18f, 0.16f, 0.2f)),
    };
    private const float GroundY = 48;
    private const float HeroSpacing = 34;

    private string _mood = "day";
    private readonly List<(int PlayerId, AnimatedSprite2D Sprite)> _heroes = new();
    private Dictionary<int, string> _bubbles = new();
    private int _hostId;

    public void ShowParty(IEnumerable<PartyMember> party, int hostId, string mood)
    {
        _mood = Moods.ContainsKey(mood ?? "") ? mood : "day";
        _hostId = hostId;
        foreach (var (_, sprite) in _heroes) sprite.QueueFree();
        _heroes.Clear();
        int i = 0;
        foreach (var member in party) AddHero(member, i++);
        QueueRedraw();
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
        var (sky, ground) = Moods[_mood];
        DrawRect(new Rect2(Vector2.Zero, new Vector2(Size.X, GroundY)), sky);
        DrawRect(new Rect2(0, GroundY, Size.X, Size.Y - GroundY), ground);
        DrawRoadMarks();
        foreach (var (playerId, sprite) in _heroes) DrawHeroExtras(playerId, sprite.Position);
    }

    /// <summary>Dashes on the road scroll left so the party seems to walk.</summary>
    private void DrawRoadMarks()
    {
        float offset = (float)(Time.GetTicksMsec() / 40.0 % 24);
        for (float x = -offset; x < Size.X; x += 24) DrawLine(new Vector2(x, GroundY + 4), new Vector2(x + 10, GroundY + 4), new Color(1, 1, 1, 0.2f), 1);
    }

    private void DrawHeroExtras(int playerId, Vector2 feet)
    {
        if (playerId == _hostId) DrawCrown(feet + new Vector2(0, -32));
        if (_bubbles.TryGetValue(playerId, out var letter)) DrawBubble(feet + new Vector2(10, -38), letter);
    }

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
