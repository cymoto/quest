namespace Quest.Scenes;

/// <summary>
/// Scene paths for every screen, in one place. A scene (.tscn file) is a saved tree of nodes that Godot can
/// load as a whole. Each screen of the game is one scene; GetTree().ChangeSceneToFile(path) frees the current
/// screen and loads the next one. Our scene files are tiny: one root node with a C# script that builds the
/// rest of the screen in code.
/// </summary>
public static class Screens
{
    public const string Gallery = "res://scenes/Gallery.tscn";
    public const string MainMenu = "res://scenes/MainMenu.tscn";
    public const string Lobby = "res://scenes/Lobby.tscn";
    public const string ClassSelect = "res://scenes/ClassSelect.tscn";
    public const string Story = "res://scenes/Story.tscn";
    public const string Combat = "res://scenes/Combat.tscn";
    public const string Shop = "res://scenes/Shop.tscn";
    public const string RunEnd = "res://scenes/RunEnd.tscn";
    public const string Settings = "res://scenes/Settings.tscn";
}
