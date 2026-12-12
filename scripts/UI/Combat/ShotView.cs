using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// Draws a projectile: an arrow (tinted red for enemies, gold when parried), a cannonball, or the Cleric's
/// holy arrow sized by its charge. A Sprite2D shows a single texture at its Position.
/// The view doesn't move the shot itself: each frame Sync copies the position from the latest snapshot.
/// </summary>
public partial class ShotView : Sprite2D
{
    public static ShotView Create(ShotState state)
    {
        var view = new ShotView();
        view.Texture = TextureFor(state);
        view.Modulate = TintFor(state.Kind);
        if (state.Kind == nameof(ProjectileKind.HolyArrow)) view.Offset = EffectSprites.HolyArrowTipOffset;
        view.Sync(state);
        return view;
    }

    private static Texture2D TextureFor(ShotState state) => state.Kind switch
    {
        nameof(ProjectileKind.Cannonball) => EffectSprites.Cannonball,
        nameof(ProjectileKind.HolyArrow) => EffectSprites.HolyArrowFrame(state.SizeStep),
        _ => EffectSprites.Arrow,
    };

    private static Color TintFor(string kind) => kind switch
    {
        nameof(ProjectileKind.EnemyArrow) => EffectSprites.EnemyArrowTint,
        nameof(ProjectileKind.ParriedArrow) => EffectSprites.ParriedArrowTint,
        nameof(ProjectileKind.PierceArrow) => new Color(0.7f, 1f, 0.7f),
        _ => Colors.White,
    };

    public void Sync(ShotState state)
    {
        Position = CombatLayout.Centre(state.Row, state.X);
        FlipH = state.Dir < 0;
        if (Offset != Vector2.Zero) Offset = new Vector2(FlipH ? -EffectSprites.HolyArrowTipOffset.X : EffectSprites.HolyArrowTipOffset.X, Offset.Y);
        ZIndex = CombatLayout.ZIndex(state.Row, CombatLayout.LayerShot);
    }
}
