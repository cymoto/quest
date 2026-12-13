using System.Collections.Generic;
using Godot;
using Quest.Campaign;
using Quest.Core;

namespace Quest.UI.Story;

/// <summary>
/// The run map across the top of the story screen: the road through all 13 stops, with a sun or moon on each
/// story stop already reached (its time of day), crossed swords for fights, a skull for the boss, and the
/// party's leader (your hero's face) on the current stop. When the party moves on, the face walks along the
/// road from the stop it left. (The "nodes" are steps of the campaign, not Godot nodes.)
/// A Control that draws itself in _Draw; Size is the rectangle the Story screen gave it.
/// </summary>
public partial class RunMap : Control
{
    private const float LineY = 6;
    private const float WalkSeconds = 0.9f;

    // Remembered between story screens (a new screen is made after every fight), so the face can walk from
    // the stop it was last shown on. "static" means one value shared by every RunMap, not one each.
    private static int _lastShownPosition = -1;

    private List<CampaignNode> _nodes = new();
    private RunProgress _progress;
    private string _leaderClass;
    // Where the face is drawn, measured in stops (2.5 = halfway between the third and fourth stop).
    // A tween changes it smoothly while the face walks.
    private float _faceAt;

    public void Show(List<CampaignNode> nodes, int position, string leaderClass)
    {
        _nodes = nodes;
        _progress = new RunProgress(nodes, position);
        _leaderClass = leaderClass;
        bool movedOn = _lastShownPosition >= 0 && _lastShownPosition < position;
        _faceAt = movedOn ? _lastShownPosition : position;
        _lastShownPosition = position;
        if (movedOn) WalkTo(position);
        QueueRedraw();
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
        QueueRedraw();
    }

    // Size is this Control's width and height in pixels, given by its parent; the stops are spread evenly across it.
    private float StopX(float index) => Size.X / _nodes.Count * (index + 0.5f);

    public override void _Draw()
    {
        if (_nodes.Count == 0) return;
        DrawRoad();
        for (int i = 0; i < _nodes.Count; i++) DrawStop(_nodes[i], new Vector2(StopX(i), LineY), _progress.StateOf(i));
        DrawLeader();
    }

    /// <summary>A solid line over the road already travelled, dots over the road ahead.</summary>
    private void DrawRoad()
    {
        float here = StopX(_faceAt);
        DrawLine(new Vector2(StopX(0), LineY), new Vector2(here, LineY), Ui.AccentDim, 1);
        for (float x = here + 3; x < StopX(_nodes.Count - 1); x += 4) DrawRect(new Rect2(x, LineY, 1, 1), Ui.Dim);
    }

    private void DrawStop(CampaignNode node, Vector2 at, StopState state)
    {
        if (state == StopState.Here) return;                 // the leader's face stands there instead
        bool visited = state == StopState.Visited;
        if (node.IsBoss) RunMapIcons.Skull(this, at, visited ? Ui.Dim : Ui.Bad);
        else if (node.IsFight) RunMapIcons.Swords(this, at, visited ? Ui.Dim : Ui.Text);
        else if (visited) RunMapIcons.TimeOfDay(this, at, node.Event.Scenery.IsNight);
        else RunMapIcons.Unknown(this, at);
    }

    private void DrawLeader()
    {
        var at = new Vector2(StopX(_faceAt), LineY);
        HeroPortrait.DrawFace(this, _leaderClass, new Rect2(at - new Vector2(6, 6), new Vector2(12, 12)), Ui.AccentBright);
    }
}
