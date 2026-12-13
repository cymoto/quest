using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>
/// The light around the Cleric while she kneels and charges her holy arrow: a soft golden glow that grows
/// from radius 10 to 28 px as the charge fills, motes of light drawn in toward her, a small orb in her
/// clasped hands, and once fully charged a ring that pulses out every 0.4 s (sizes and timings from the
/// cleric sheet's notes). A child of her HeroView; HeroView sets Share from each snapshot.
/// </summary>
public partial class ChargeGlow : Node2D
{
    private static readonly Color Gold = new(1f, 0.94f, 0.63f);
    private const float StartRadius = 10;
    private const float FullRadius = 28;
    private const double RingSeconds = 0.4;
    private const float RingGrowth = 8;
    // The glow picture is 64 px wide, so radius r needs a scale of r / 32; the pulse ring's radius is 36 px.
    private const float GlowTextureRadius = 32;
    private const float RingTextureRadius = 36;

    private Sprite2D _glow;
    private Sprite2D _orb;
    private Sprite2D _ring;
    private Tween _pulse;
    private CpuParticles2D _motes;
    private Vector2 _hands;
    private float _share;

    /// <summary>centre: her charge_glow anchor; hands: her prayer_hands anchor (both from her feet).</summary>
    public static ChargeGlow Make(Vector2 centre, Vector2 hands) => new() { Position = centre, _hands = hands - centre };

    /// <summary>How full the charge is, 0 to 1.</summary>
    public float Share
    {
        get => _share;
        set { _share = Mathf.Clamp(value, 0, 1); ApplyShare(); }
    }

    public override void _Ready()
    {
        // ZIndex -1 with the default "relative" z puts the glow one step behind its parent's other children,
        // so it shines from behind her sprite.
        ZIndex = -1;
        _glow = UiArt.Sprite("soft_glow");
        _glow.Material = Additive();
        _orb = UiArt.Sprite("dot");
        _orb.Position = _hands;
        _ring = UiArt.Sprite("pulse_ring");
        _ring.Modulate = Gold;
        _motes = MakeMotes();
        foreach (var child in new Node2D[] { _glow, _motes, _orb, _ring }) AddChild(child);
        ApplyShare();
    }

    /// <summary>
    /// A CanvasItemMaterial changes how a node's pixels mix with what is already on screen. "Add" blending adds
    /// the colours together, so overlapping light gets brighter, which is how glows and fire usually look.
    /// </summary>
    private static CanvasItemMaterial Additive() => new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    /// <summary>Particles born on a circle around her and pulled inward (negative radial acceleration).</summary>
    private static CpuParticles2D MakeMotes() => new()
    {
        Amount = 12,
        Lifetime = 0.6,
        EmissionShape = CpuParticles2D.EmissionShapeEnum.SphereSurface,
        Gravity = Vector2.Zero,
        RadialAccelMin = -60,
        RadialAccelMax = -40,
        ColorRamp = ColourRamp.Of(new Color(Gold, 0), Gold, new Color(1, 1, 1, 0)),
        Material = Additive(),
        Emitting = true,
    };

    private void ApplyShare()
    {
        if (_glow == null) return;
        float radius = Mathf.Lerp(StartRadius, FullRadius, _share);
        _glow.Scale = Vector2.One * radius / GlowTextureRadius;
        _glow.Modulate = new Color(1, 1, 1, 0.35f + 0.45f * _share);
        _motes.EmissionSphereRadius = radius;
        // The orb in her hands: the 7 px dot grows from about 2 px to 6 px across as she charges.
        _orb.Scale = Vector2.One * (1 + 2 * _share) / 3;
        _orb.Modulate = new Color(1, 1, 1, 0.6f + 0.4f * _share);
        ShowPulse(_share >= 1);
    }

    /// <summary>
    /// Once full, a ring grows out from the glow's edge and fades, starting again every 0.4 s. A tween with
    /// SetLoops() repeats forever; SetParallel runs its two steps (grow and fade) at the same time.
    /// </summary>
    private void ShowPulse(bool full)
    {
        _ring.Visible = full;
        if (!full)
        {
            _pulse?.Kill();
            _pulse = null;
            return;
        }
        if (_pulse != null) return;
        _pulse = CreateTween().SetLoops().SetParallel();
        _pulse.TweenProperty(_ring, "scale", Vector2.One * (FullRadius + RingGrowth) / RingTextureRadius, RingSeconds)
            .From(Vector2.One * FullRadius / RingTextureRadius);
        _pulse.TweenProperty(_ring, "modulate:a", 0.0, RingSeconds).From(1.0);
    }
}
