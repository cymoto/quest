using Godot;
using Quest.Core;

namespace Quest.UI.Combat;

/// <summary>
/// The picture under the fight: ground seen from above with trees, graves or pillars in the margins, one per
/// story mood and time of day (drawn by tools/art/fight_backgrounds/make_fight_backgrounds.py).
/// It is a Sprite2D, a node that draws one texture. Centered = false puts the picture's top-left corner at
/// the node's position, so a 480x270 picture at (0, 0) covers the whole 480x270 screen exactly.
/// </summary>
public partial class FightBackdrop : Sprite2D
{
    private const string Folder = "res://assets/fight/backgrounds/";

    public FightBackdrop() => Centered = false;

    /// <summary>Shows the picture for this scenery, or the plain day field if that picture is missing.</summary>
    public void Show(Scenery scenery)
    {
        Texture = Load(scenery) ?? Load(Scenery.Default);
    }

    // ResourceLoader.Exists checks the project's files without logging an error for a missing one;
    // GD.Load then gives the imported texture (Godot imports every .png in the project into a texture).
    private static Texture2D Load(Scenery scenery)
    {
        var path = $"{Folder}{scenery.Mood}_{scenery.TimeOfDay}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
