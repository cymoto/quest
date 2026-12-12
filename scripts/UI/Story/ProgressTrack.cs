using System.Collections.Generic;
using Godot;
using Quest.Campaign;

namespace Quest.UI.Story;

/// <summary>
/// The run's 13 nodes across the top: story dots, fight squares, the boss, with the current one highlighted.
/// A Control that draws itself in _Draw; Size is the rectangle the Story screen gave it.
/// (The "nodes" here are steps of the campaign, not Godot nodes.)
/// </summary>
public partial class ProgressTrack : Control
{
    private List<CampaignNode> _nodes = new();
    private int _position;

    public void Show(List<CampaignNode> nodes, int position)
    {
        _nodes = nodes;
        _position = position;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_nodes.Count == 0) return;
        float step = Size.X / _nodes.Count;
        DrawLine(new Vector2(step / 2, 6), new Vector2(Size.X - step / 2, 6), Ui.Dim, 1);
        for (int i = 0; i < _nodes.Count; i++) DrawNode(_nodes[i], new Vector2(step * (i + 0.5f), 6), i);
    }

    private void DrawNode(CampaignNode node, Vector2 at, int index)
    {
        var colour = index < _position ? Ui.Dim : index == _position ? Ui.AccentBright : Ui.Text;
        float size = index == _position ? 5 : 3.5f;
        if (node.IsStory) DrawCircle(at, size, colour);
        else DrawRect(new Rect2(at - Vector2.One * size, Vector2.One * size * 2), node.IsBoss ? Ui.Bad : colour);
    }
}
