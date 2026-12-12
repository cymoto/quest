using Godot;
using Quest.Combat;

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
        if (_state.ChargeSeconds >= 0) DrawChargeGlow();
        if (_state.Slowed) DrawFrostRing();
        DrawHpBar();
        if (_state.BusyProgress >= 0) Bars.Draw(this, new Vector2(-BarWidth / 2, -31), BarWidth, 2, _state.BusyProgress, Ui.Gold);
    }

    private void DrawShieldGlow()
    {
        float side = _state.Facing;
        DrawArc(new Vector2(4 * side, -12), 14, -Mathf.Pi / 2, Mathf.Pi / 2, 12, ShieldGlow, 3);
    }

    /// <summary>Placeholder charge glow: grows from radius 10 to 28 as the charge fills, at her charge_glow anchor.</summary>
    private void DrawChargeGlow()
    {
        float share = (float)(_state.ChargeSeconds / _state.ChargeMax);
        var centre = Sheet.AnchorFromFeet("charge_glow", Sprite.FlipH);
        float radius = Mathf.Lerp(10, 28, share);
        DrawCircle(centre, radius, new Color(1f, 0.94f, 0.63f, 0.10f + 0.20f * share));
        DrawArc(centre, radius, 0, Mathf.Tau, 24, new Color(1f, 0.94f, 0.63f, 0.5f * share), 1);
    }

    /// <summary>Where the Paladin's lance tip is now, in the presenter's coordinates (the holy lance starts there).</summary>
    public Vector2 LanceTip => Position + Sheet.AnchorFromFeet("lance_tip", Sprite.FlipH);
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
