using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>Draws a projectile: an arrow (tinted red for enemies, gold when parried) or a cannonball.</summary>
public partial class ShotView : Sprite2D
{
    public static ShotView Create(ShotState state)
    {
        var view = new ShotView();
        bool isBall = state.Kind == nameof(ProjectileKind.Cannonball);
        view.Texture = isBall ? EffectSprites.Cannonball : EffectSprites.Arrow;
        view.Modulate = TintFor(state.Kind);
        view.Sync(state);
        return view;
    }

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
        ZIndex = CombatLayout.ZIndex(state.Row, CombatLayout.LayerShot);
    }
}
