using Godot;
using Quest.UI.Combat;

namespace Quest.UI;

/// <summary>
/// A thin HP bar for menus and panels; set Share from 0 to 1.
/// It draws itself: Godot calls _Draw when the control first appears (or after QueueRedraw), and the Draw*
/// calls made there are remembered and shown every frame until the next redraw.
/// </summary>
public partial class HpBar : Control
{
    public double Share { get; set; }

    public override void _Draw() => Bars.Draw(this, Vector2.Zero, Size.X, Size.Y, Share, Bars.HpColour(Share));
}
