using System.Collections.Generic;
using Godot;
using Quest.Campaign;
using Quest.Core;

namespace Quest.UI.Story;

/// <summary>
/// The run map across the top of the story and shop screens: the road through every stop, with a sun or moon on each
/// story stop already reached (its time of day), crossed swords for fights, a coin bag for shops, a skull for the boss, and the
/// party's leader (your hero's face) on the current stop. When the party moves on, the face walks along the
/// road from the stop it left. (The "nodes" are steps of the campaign, not Godot nodes.)
/// The icons and the face are small pictures (TextureRects) placed on the stops; only the road itself, a
/// line and a row of dots, is drawn in _Draw. Size is the rectangle the Story screen gave it.
/// </summary>
public partial class RunMap : Control
{
    private const float LineY = 6;
    private const float WalkSeconds = 0.9f;
    private const float FaceSize = 12;

    // Remembered between story screens (a new screen is made after every fight), so the face can walk from
    // the stop it was last shown on. "static" means one value shared by every RunMap, not one each.
    private static int _lastShownPosition = -1;

    private List<CampaignNode> _nodes = new();
    private Control _face;
    // Where the face stands, measured in stops (2.5 = halfway between the third and fourth stop).
    // A tween changes it smoothly while the face walks.
    private float _faceAt;

    public void Show(List<CampaignNode> nodes, int position, string leaderClass)
    {
        _nodes = nodes;
        var progress = new RunProgress(nodes, position);
        foreach (var child in GetChildren()) child.QueueFree();
        for (int i = 0; i < nodes.Count; i++) AddIcon(nodes[i], i, progress.StateOf(i));
        _face = Face(leaderClass);
        AddChild(_face);
        bool movedOn = _lastShownPosition >= 0 && _lastShownPosition < position;
        SetFaceAt(movedOn ? _lastShownPosition : position);
        _lastShownPosition = position;
        if (movedOn) WalkTo(position);
    }

    /// <summary>
    /// A Tween changes a value over time without us counting frames. TweenMethod calls SetFaceAt every frame
    /// with a number sliding from the old stop to the new one; Sine easing starts and stops gently.
    /// </summary>
    private void WalkTo(int position)
    {
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(SetFaceAt), _faceAt, (float)position, WalkSeconds)
             .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private void SetFaceAt(float stops)
    {
        _faceAt = stops;
        _face.Position = StopCentre(stops) - _face.Size / 2;
        // The road is drawn in _Draw, so ask Godot to run it again with the face in its new place.
        QueueRedraw();
    }

    // Size is this Control's width and height in pixels, given by its parent; the stops are spread evenly across it.
    private Vector2 StopCentre(float index) => new(Size.X / _nodes.Count * (index + 0.5f), LineY);

    /// <summary>A solid line over the road already travelled, dots over the road ahead.</summary>
    public override void _Draw()
    {
        if (_nodes.Count == 0) return;
        var start = StopCentre(0);
        var here = StopCentre(_faceAt);
        DrawLine(start, here, Ui.AccentDim, 1);
        for (float x = here.X + 3; x < StopCentre(_nodes.Count - 1).X; x += 4) DrawRect(new Rect2(x, LineY, 1, 1), Ui.Dim);
    }

    /// <summary>The stop's 7-pixel icon, centred on it; the white ones are tinted with Modulate.</summary>
    private void AddIcon(CampaignNode node, int index, StopState state)
    {
        if (state == StopState.Here) return;                 // the leader's face stands there instead
        var (picture, tint) = Icon(node, state == StopState.Visited);
        var icon = UiArt.Picture(picture, Vector2.Zero);
        icon.Position = StopCentre(index) - icon.Texture.GetSize() / 2;
        icon.Modulate = tint;
        AddChild(icon);
    }

    private static (string picture, Color tint) Icon(CampaignNode node, bool visited)
    {
        if (node.IsBoss) return ("map_skull", visited ? Ui.Dim : Ui.Bad);
        if (node.IsShop) return ("map_shop", visited ? Ui.Dim : Colors.White);
        if (node.IsFight) return ("map_swords", visited ? Ui.Dim : Ui.Text);
        if (visited) return (node.Event.Scenery.IsNight ? "map_moon" : "map_sun", Colors.White);
        return ("map_unknown", Ui.Text);
    }

    /// <summary>The leader's face in a small bright frame.</summary>
    private static Control Face(string classKey)
    {
        var frame = UiArt.Box("box_panel_bright", new Rect2(0, 0, FaceSize + 2, FaceSize + 2));
        frame.AddChild(new TextureRect
        {
            Texture = HeroPortrait.Texture(classKey),
            Position = Vector2.One,
            Size = Vector2.One * FaceSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        return frame;
    }
}
