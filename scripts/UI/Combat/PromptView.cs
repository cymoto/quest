using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// Draws arrow prompts above heroes: the arrows still to enter and a circular timer.
/// It redraws every frame (QueueRedraw in Show) because the timer ring changes constantly.
/// A Node2D is a node with a position in 2D space; it has no picture of its own, so this one paints with
/// the Draw* calls in _Draw (Godot's "custom drawing").
/// </summary>
public partial class PromptView : Node2D
{
    private const float ArrowSpacing = 9;
    private CombatSnapshot _snapshot;
    private CombatPresenter _presenter;

    // _Ready runs once, when the node and its children have entered the scene tree. ZIndex is the draw
    // order: a higher number is drawn later, on top, so the prompts sit above every unit.
    public override void _Ready() => ZIndex = CombatLayout.ZAboveAll;

    public bool IsUpFor(int playerId) => _snapshot?.Prompts.Any(p => p.PlayerId == playerId) == true;

    public void Show(CombatSnapshot snapshot, CombatPresenter presenter)
    {
        _snapshot = snapshot;
        _presenter = presenter;
        // Godot doesn't repaint custom drawing on its own: QueueRedraw asks for _Draw to run again this frame.
        QueueRedraw();
    }

    // _Draw runs when a redraw was queued. Everything drawn here is kept until the next _Draw, and positions
    // are relative to this node.
    public override void _Draw()
    {
        if (_snapshot == null) return;
        foreach (var prompt in _snapshot.Prompts) DrawPrompt(prompt);
    }

    private void DrawPrompt(PromptState prompt)
    {
        var centre = _presenter.HeroFeet(prompt.HeroId) - new Vector2(0, 46);
        float width = prompt.Arrows.Count * ArrowSpacing;
        DrawRect(new Rect2(centre - new Vector2(width / 2 + 3, 6), new Vector2(width + 6, 12)), new Color(0, 0, 0, 0.75f));
        for (int i = 0; i < prompt.Arrows.Count; i++)
        {
            var at = centre + new Vector2(-width / 2 + ArrowSpacing * (i + 0.5f), 0);
            var colour = i < prompt.Progress ? Ui.Good : i == prompt.Progress ? Ui.Gold : Ui.Text;
            DrawArrowIcon(at, prompt.Arrows[i], colour);
        }
        DrawTimerRing(centre + new Vector2(width / 2 + 10, 0), prompt);
        if (prompt.QueueLength > 1) Ui.DrawText(this, centre + new Vector2(-width / 2, -8), $"x{prompt.QueueLength}", Ui.Small, Ui.Bad);
    }

    private void DrawTimerRing(Vector2 centre, PromptState prompt)
    {
        float share = prompt.Duration > 0 ? (float)(prompt.TimeLeft / prompt.Duration) : 0;
        DrawCircle(centre, 5, new Color(0, 0, 0, 0.75f));
        // Angles are in radians and 0 points right, so the arc starts at the top (-Pi/2) and goes clockwise
        // around the share of the timer that is left (Tau is a full circle, 2 Pi).
        DrawArc(centre, 4, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * share, 20, share > 0.3f ? Ui.Gold : Ui.Bad, 2);
    }

    /// <summary>A small triangle pointing the arrow's way (placeholder art).</summary>
    private void DrawArrowIcon(Vector2 at, string arrow, Color colour)
    {
        Vector2 dir = arrow switch { "up" => Vector2.Up, "down" => Vector2.Down, "left" => Vector2.Left, _ => Vector2.Right };
        var side = new Vector2(-dir.Y, dir.X);
        DrawColoredPolygon(new[] { at + dir * 4, at - dir * 3 + side * 3, at - dir * 3 - side * 3 }, colour);
    }
}
