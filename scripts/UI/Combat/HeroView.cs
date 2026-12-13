using Godot;
using Quest.Combat;
using Quest.UI.Combat.Effects;

namespace Quest.UI.Combat;

/// <summary>
/// Draws one hero: sprite, facing, downed pose, shield glow, charge glow, HP bar and busy bar.
/// The sprite is a child node; the bars and glows are custom-drawn in _Draw, in this node's own
/// coordinates, where (0, 0) is the hero's feet.
/// </summary>
public partial class HeroView : UnitView
{
    private static readonly Color DownTint = new(0.55f, 0.55f, 0.6f);
    private static readonly Color ShieldGlow = new(0.55f, 0.8f, 1f, 0.35f);
    private const float BarWidth = 24;

    private HeroState _state;
    private ChargeGlow _chargeGlow;

    public string ClassKey => _state?.ClassKey;
    public override double MaxHp => _state?.MaxHp ?? 0;
    protected override float GlideSquaresPerSecond => 8;
    /// <summary>The Cleric keeps praying while she charges her holy arrow.</summary>
    protected override string RestingAnimation => _state?.ChargeSeconds >= 0 ? "pray" : "idle";

    public static HeroView Create(HeroState state)
    {
        var view = new HeroView();
        view.UseSheet(state.ClassKey);
        view.Sync(state);
        view.SnapToTarget();
        return view;
    }

    public void Sync(HeroState state)
    {
        _state = state;
        Target = CombatLayout.Feet(state.Row, state.Col);
        ZIndex = CombatLayout.ZIndex(state.Row, state.Down ? CombatLayout.LayerDowned : CombatLayout.LayerUnit);
        // Our sheets face right; FlipH mirrors the image to face left.
        Sprite.FlipH = state.Facing < 0;
        ShowDownPose(state.Down);
        ShowChargeGlow(state);
        PlayResting();
        QueueRedraw();
    }

    private void ShowDownPose(bool down)
    {
        // Rotation is in radians (Pi/2 is a quarter turn): a downed hero lies on their back.
        Sprite.Rotation = down ? -Mathf.Pi / 2 * (Sprite.FlipH ? -1 : 1) : 0;
        Sprite.Modulate = down ? DownTint : Colors.White;
    }

    public override void _Draw()
    {
        if (_state == null || _state.Down) return;
        if (_state.Shield > 0) DrawShieldGlow();
        if (_state.Slowed) DrawFrostRing();
        DrawHpBar();
        if (_state.BusyProgress >= 0) Bars.Draw(this, new Vector2(-BarWidth / 2, -31), BarWidth, 2, _state.BusyProgress, Ui.Gold);
    }

    // DrawArc draws part of a circle outline: centre, radius, start and end angle in radians, how many straight
    // segments to use, colour and line width. This one is the half-circle in front of the hero.
    private void DrawShieldGlow()
    {
        float side = _state.Facing;
        DrawArc(new Vector2(4 * side, -12), 14, -Mathf.Pi / 2, Mathf.Pi / 2, 12, ShieldGlow, 3);
    }

    /// <summary>
    /// While the Cleric charges, a ChargeGlow child shines behind her and grows with the charge; it is added
    /// when charging starts and removed (QueueFree) when she lets go or is downed.
    /// </summary>
    private void ShowChargeGlow(HeroState state)
    {
        bool charging = state.ChargeSeconds >= 0 && !state.Down && state.ChargeMax > 0;
        if (charging && _chargeGlow == null)
        {
            _chargeGlow = ChargeGlow.Make(Sheet.AnchorFromFeet("charge_glow", Sprite.FlipH), Sheet.AnchorFromFeet("prayer_hands", Sprite.FlipH));
            AddChild(_chargeGlow);
        }
        else if (!charging && _chargeGlow != null)
        {
            _chargeGlow.QueueFree();
            _chargeGlow = null;
        }
        if (_chargeGlow != null) _chargeGlow.Share = (float)(state.ChargeSeconds / state.ChargeMax);
    }

    /// <summary>Where the Paladin's lance tip is now, in the presenter's coordinates (the holy lance starts there).</summary>
    public Vector2 LanceTip => Anchor("lance_tip");

    /// <summary>A named point on the sheet (lance tip, cannon muzzle) in the presenter's coordinates.</summary>
    public Vector2 Anchor(string name) => Position + Sheet.AnchorFromFeet(name, Sprite.FlipH);

    /// <summary>The Pirate's cannon goes off: flash, sparks and smoke at the muzzle, left in the presenter.</summary>
    public MuzzleBlast MakeMuzzleBlast() =>
        MuzzleBlast.Make(Anchor("muzzle"), FacesLeft ? -1 : 1, ZIndex + 1);
    public bool FacesLeft => Sprite.FlipH;

    /// <summary>A pale blue ring at his feet while an ice wizard slows him (placeholder art).</summary>
    private void DrawFrostRing()
    {
        // DrawSetTransform squashes what follows vertically, turning the circle into a flat ellipse on the floor.
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.35f));
        DrawArc(Vector2.Zero, 12, 0, Mathf.Tau, 24, new Color(0.7f, 0.9f, 1f, 0.8f), 1.5f);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>She stands and fires with the angel wings spread behind her.</summary>
    public void FireHolyArrow()
    {
        PlayOnce("shoot");
        // Adding the wings as a child makes them follow the hero; they delete themselves when their tween ends.
        AddChild(AngelWings.Make(Sprite.FlipH));
    }

    private void DrawHpBar()
    {
        double share = _state.Hp / _state.MaxHp;
        Bars.Draw(this, new Vector2(-BarWidth / 2, -34), BarWidth, 2, share, Bars.HpColour(share));
        if (_state.Shield > 0) Bars.Draw(this, new Vector2(-BarWidth / 2, -36), BarWidth, 1, _state.Shield / _state.MaxHp, Ui.Shield);
    }
}
