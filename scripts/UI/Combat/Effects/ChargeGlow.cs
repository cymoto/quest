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
    // The glow texture is 64 px wide, so radius r needs a scale of r / 32.
    private const float TextureRadius = 32;

    private Sprite2D _glow;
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
        _glow = new Sprite2D { Texture = SoftCircle(), Material = Additive() };
        AddChild(_glow);
        _motes = MakeMotes();
        AddChild(_motes);
        ApplyShare();
    }

    /// <summary>
    /// A GradientTexture2D is a texture Godot paints from a gradient instead of loading an image. Radial fill
    /// from the middle to the edge gives a soft disc: bright gold in the centre fading to nothing at the rim.
    /// </summary>
    private static GradientTexture2D SoftCircle() => new()
    {
        Width = 64,
        Height = 64,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1f, 0.5f),
        Gradient = ColourRamp.Of(new Color(Gold, 0.9f), new Color(Gold, 0.35f), new Color(Gold, 0)),
    };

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
        _glow.Scale = Vector2.One * radius / TextureRadius;
        _glow.Modulate = new Color(1, 1, 1, 0.35f + 0.45f * _share);
        _motes.EmissionSphereRadius = radius;
    }

    // The orb and the pulse ring change every frame, so redraw every frame while the glow exists.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        DrawCircle(_hands, 1 + 2 * _share, new Color(1, 1, 1, 0.6f + 0.4f * _share));
        if (_share >= 1) DrawPulseRing();
    }

    /// <summary>Once full, a ring grows out from the glow's edge and fades, starting again every 0.4 s.</summary>
    private void DrawPulseRing()
    {
        double seconds = Time.GetTicksMsec() / 1000.0;
        float t = (float)(seconds % RingSeconds / RingSeconds);
        DrawArc(Vector2.Zero, FullRadius + 8 * t, 0, Mathf.Tau, 32, new Color(Gold, 1 - t), 1);
    }
}
