using Godot;
using Quest.UI;

namespace Quest.Autoload;

/// <summary>
/// Autoload that gives the whole game its black and teal look by putting the shared Theme (QuestTheme) on the
/// root window.
///
/// An autoload is a node Godot creates when the game starts and keeps alive across scene changes (listed under
/// [autoload] in project.godot). Doing this in an autoload means it happens once, before the first screen
/// appears, and every scene loaded later sits under the same root window, so it inherits the theme without
/// each screen having to set it.
/// </summary>
public partial class Look : Node
{
    // _EnterTree runs when this node joins the scene tree, before any _Ready, so the theme is in place before
    // the first screen builds its buttons.
    // GetTree().Root is the root viewport: the window everything is drawn in, and the top of the scene tree.
    public override void _EnterTree() => GetTree().Root.Theme = QuestTheme.Build();
}
