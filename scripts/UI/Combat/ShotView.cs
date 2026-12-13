using Godot;
using Quest.Combat;
using Quest.UI.Combat.Effects;

namespace Quest.UI.Combat;

/// <summary>
/// Draws a projectile: an arrow (tinted red for enemies, gold when parried), a cannonball, a rock, the Cleric's
/// holy arrow sized by its charge, or the Grave Admiral's anchor with its chain back to his hand. A Sprite2D shows a single texture at its Position.
/// The view doesn't move the shot itself: each frame Sync copies the position from the latest snapshot.
/// </summary>
public partial class ShotView : Sprite2D
{
    /// <summary>Longest a shot keeps flying on its own when no new snapshot arrives (a lost packet or two).</summary>
    private const double MaxCoastSeconds = 0.15;

    private const double RockSpinRadiansPerSecond = 3 * Mathf.Pi;

    private Vector2 _target;
    private Vector2? _chainFrom;
    // Pixels per second, worked out from the last two snapshots, so the shot can keep moving between them.
    private Vector2 _velocity;
    private double _sinceSync;

    public static ShotView Create(ShotState state)
    {
        var view = new ShotView();
        view.Texture = TextureFor(state);
        view.Modulate = TintFor(state.Kind);
        if (state.Kind == nameof(ProjectileKind.HolyArrow)) view.Offset = EffectSprites.HolyArrowTipOffset;
        if (IsElfArrow(state.Kind)) view.AddChild(ArrowTrail.Make(strong: state.Kind == nameof(ProjectileKind.PierceArrow)));
        view.Sync(state);
        return view;
    }

    private static Texture2D TextureFor(ShotState state) => state.Kind switch
    {
        nameof(ProjectileKind.Cannonball) => EffectSprites.Cannonball,
        nameof(ProjectileKind.Rock) or nameof(ProjectileKind.ParriedRock) => EffectSprites.Rock,
        nameof(ProjectileKind.HolyArrow) => EffectSprites.HolyArrowFrame(state.SizeStep),
        nameof(ProjectileKind.Anchor) => EffectSprites.Anchor,
        _ => EffectSprites.Arrow,
    };

    /// <summary>The Elf shoots plain arrows (basic and ult) and piercing arrows (skill); those get a trail.</summary>
    private static bool IsElfArrow(string kind) =>
        kind == nameof(ProjectileKind.Arrow) || kind == nameof(ProjectileKind.PierceArrow);

    private static Color TintFor(string kind) => kind switch
    {
        nameof(ProjectileKind.EnemyArrow) => EffectSprites.EnemyArrowTint,
        nameof(ProjectileKind.ParriedArrow) or nameof(ProjectileKind.ParriedRock) => EffectSprites.ParriedArrowTint,
        nameof(ProjectileKind.PierceArrow) => new Color(0.7f, 1f, 0.7f),
        _ => Colors.White,
    };

    /// <summary>
    /// Takes the shot's place from a new snapshot. Online, snapshots come about 20 times a second, so the
    /// shot also remembers how fast it moved since the last one and keeps going at that speed in between
    /// (see _Process). Offline a snapshot comes every frame and this is exact.
    /// </summary>
    public void Sync(ShotState state)
    {
        var target = CombatLayout.Centre(state.Row, state.X);
        if (_sinceSync > 0) _velocity = (target - _target) / (float)_sinceSync;
        _target = target;
        _sinceSync = 0;
        Position = target;
        FlipH = state.Dir < 0;
        if (Offset != Vector2.Zero) Offset = new Vector2(FlipH ? -EffectSprites.HolyArrowTipOffset.X : EffectSprites.HolyArrowTipOffset.X, Offset.Y);
        ZIndex = CombatLayout.ZIndex(state.Row, CombatLayout.LayerShot);
    }

    /// <summary>
    /// Where the chain starts (the thrower's hand, in the presenter's coordinates), or null for no chain.
    /// The presenter sets it each frame because the hand belongs to another view.
    /// </summary>
    public void ChainFrom(Vector2? hand)
    {
        _chainFrom = hand;
        QueueRedraw();
    }

    // _Draw adds custom drawing to this node, in its own coordinates (0,0 is the node's Position).
    // FlipH flips only the texture, so the rope end's side is flipped by hand here.
    public override void _Draw()
    {
        if (_chainFrom is not Vector2 hand) return;
        var size = EffectSprites.Anchor.GetSize();
        var ropeEnd = EffectSprites.AnchorRopeEnd - size / 2;
        if (FlipH) ropeEnd.X = -ropeEnd.X;
        DrawChain(hand - Position, ropeEnd);
    }

    /// <summary>A chain link every few pixels along the line from one point to the other.</summary>
    private void DrawChain(Vector2 from, Vector2 to)
    {
        var link = EffectSprites.ChainLink;
        var half = link.GetSize() / 2;
        int count = Mathf.Max(1, (int)(from.DistanceTo(to) / EffectSprites.ChainLinkSpacing));
        for (int i = 0; i <= count; i++) DrawTexture(link, (from.Lerp(to, i / (float)count) - half).Round());
    }

    // _Process runs every frame with delta = seconds since the last frame: move on by velocity * time.
    public override void _Process(double delta)
    {
        _sinceSync += delta;
        // Rocks tumble as they fly: Rotation is in radians, so about 3 turns every 2 seconds.
        if (Texture == EffectSprites.Rock) Rotation += (float)(RockSpinRadiansPerSecond * delta);
        if (_sinceSync <= MaxCoastSeconds) Position = _target + _velocity * (float)_sinceSync;
    }
}
