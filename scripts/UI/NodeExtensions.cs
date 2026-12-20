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

    /// <summary>
    /// Adds a control at a fixed rectangle (position and size in the parent's coordinates) and hands it back.
    /// Screens use this for the big blocks of their layout; inside a block, containers lay things out instead.
    /// </summary>
    public static T AttachAt<T>(this Node parent, T control, Rect2 rect) where T : Control
    {
        control.Position = rect.Position;
        control.Size = rect.Size;
        return parent.Attach(control);
    }

    /// <summary>
    /// Removes every child, for lists that are rebuilt from scratch. QueueFree deletes each one safely at the end
    /// of the frame (deleting a node in the middle of a frame could break code that still holds it).
    /// </summary>
    public static void ClearChildren(this Node parent)
    {
        foreach (var child in parent.GetChildren()) child.QueueFree();
    }
}
