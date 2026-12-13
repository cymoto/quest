using Godot;

namespace Quest.UI;

/// <summary>Small helpers for building screens out of nodes.</summary>
public static class NodeExtensions
{
    /// <summary>
    /// Adds child under parent and hands it back, so a screen can keep a field and add the node in one line:
    /// <c>_name = this.Attach(Ui.Line(...));</c>. AddChild is what puts a node in the scene tree: from then on
    /// it is drawn, moves with its parent and gets _Ready and _Process calls.
    /// </summary>
    public static T Attach<T>(this Node parent, T child) where T : Node
    {
        parent.AddChild(child);
        return child;
    }
}
