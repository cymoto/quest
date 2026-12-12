using Godot;
using Quest.UI.Story;

namespace Quest.UI.Menu;

/// <summary>
/// The main menu's background: a castle on a hill at dusk (drawn by
/// tools/art/menu_background/make_menu_background.py). It is three stacked pictures, back to front:
/// the sky, a layer of clouds that drifts slowly to the left, and the hills with the castle.
/// The castle's lit windows flicker and the stars twinkle, using the same shader as the story scenes.
///
/// It is a Control (a UI node with a rectangle) that fills the screen. Children draw in the order they were
/// added, so adding sky, then clouds, then the front stacks them correctly. MouseFilter Ignore on every layer
/// lets clicks pass through to the menu buttons on top.
/// </summary>
public partial class MenuBackdrop : Control
{
    private const string Folder = "res://assets/menu/castle_dusk_";

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(Picture("sky", WithMotion(flicker: 0f)));      // stars twinkle; the sun stays steady
        AddChild(new DriftingClouds(GD.Load<Texture2D>(Folder + "clouds.png")));
        AddChild(Picture("front", WithMotion(flicker: 0.18f))); // the castle's windows flicker
    }

    /// <summary>
    /// A TextureRect shows one texture inside its rectangle. FullRect anchors stretch it over the whole
    /// 480x270 screen, the same size the pictures were drawn at, so each picture pixel is one game pixel.
    /// </summary>
    private static TextureRect Picture(string layer, Material material)
    {
        var picture = new TextureRect
        {
            Texture = GD.Load<Texture2D>(Folder + layer + ".png"),
            Material = material,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        picture.SetAnchorsPreset(LayoutPreset.FullRect);
        return picture;
    }

    /// <summary>The story scene shader with no fog or lightning, only flicker (and twinkling stars).</summary>
    private static ShaderMaterial WithMotion(float flicker)
    {
        var material = StorySceneMotion.MakeMaterial();
        material.SetShaderParameter("flicker_strength", flicker);
        return material;
    }
}
