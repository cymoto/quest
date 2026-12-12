using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>Draws one hero: sprite, facing, downed pose, shield glow, HP bar and busy bar.</summary>
public partial class HeroView : UnitView
{
    private static readonly Color DownTint = new(0.55f, 0.55f, 0.6f);
    private static readonly Color ShieldGlow = new(0.55f, 0.8f, 1f, 0.35f);
    private const float BarWidth = 24;

    private HeroState _state;

    protected override float GlideSquaresPerSecond => 8;
    protected override string RestingAnimation => "idle";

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
        Sprite.FlipH = state.Facing < 0;
        ShowDownPose(state.Down);
        QueueRedraw();
    }

    private void ShowDownPose(bool down)
    {
        Sprite.Rotation = down ? -Mathf.Pi / 2 * (Sprite.FlipH ? -1 : 1) : 0;
        Sprite.Modulate = down ? DownTint : Colors.White;
    }

    public override void _Draw()
    {
        if (_state == null || _state.Down) return;
        if (_state.Shield > 0) DrawShieldGlow();
        DrawHpBar();
        if (_state.BusyProgress >= 0) Bars.Draw(this, new Vector2(-BarWidth / 2, -31), BarWidth, 2, _state.BusyProgress, Ui.Gold);
    }

    private void DrawShieldGlow()
    {
        float side = _state.Facing;
        DrawArc(new Vector2(4 * side, -12), 14, -Mathf.Pi / 2, Mathf.Pi / 2, 12, ShieldGlow, 3);
    }

    private void DrawHpBar()
    {
        double share = _state.Hp / _state.MaxHp;
        Bars.Draw(this, new Vector2(-BarWidth / 2, -34), BarWidth, 2, share, Bars.HpColour(share));
        if (_state.Shield > 0) Bars.Draw(this, new Vector2(-BarWidth / 2, -36), BarWidth, 1, _state.Shield / _state.MaxHp, Ui.Shield);
    }
}
