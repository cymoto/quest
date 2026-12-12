using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>Draws one enemy: sprite (swapping sheets when a shield breaks), tint, size, HP and shield bars.</summary>
public partial class EnemyView : UnitView
{
    private static readonly Color SlowTint = new(1f, 0.92f, 0.55f);
    private const float BarWidth = 20;

    private EnemyState _state;
    private Vector2 _fanOffset;

    public bool IsDying { get; private set; }

    protected override float GlideSquaresPerSecond => 4;
    protected override string RestingAnimation => _state?.Aiming == true ? "aim" : "walk";

    public static EnemyView Create(EnemyState state)
    {
        var view = new EnemyView();
        view._state = state;
        view.UseSheet(state.Sheet);
        view.Sync(state, Vector2.Zero);
        view.SnapToTarget();
        return view;
    }

    /// <summary>Updates from the snapshot; fanOffset spreads enemies that share a square.</summary>
    public void Sync(EnemyState state, Vector2 fanOffset)
    {
        _state = state;
        _fanOffset = fanOffset;
        UseSheet(state.Sheet);
        Target = CombatLayout.Feet(state.Row, state.Col) + fanOffset;
        ZIndex = CombatLayout.ZIndex(state.Row, CombatLayout.LayerUnit);
        Sprite.FlipH = state.Facing > 0;
        // Scale grows the drawing (the boss is drawn bigger); it doesn't change which square it stands on.
        Sprite.Scale = Vector2.One * (float)state.DrawScale;
        Sprite.Modulate = Tint(state);
        if (state.Frozen) Hold("windup");
        else PlayResting();
        QueueRedraw();
    }

    private static Color Tint(EnemyState state)
    {
        var tint = string.IsNullOrEmpty(state.Tint) ? Colors.White : Color.FromHtml(state.Tint);
        return state.Slowed ? tint * SlowTint : tint;
    }

    /// <summary>Plays the death frame, fades out and frees itself.</summary>
    public void Die()
    {
        IsDying = true;
        _state.Hp = 0;
        QueueRedraw();
        if (Sheet != null && Sheet.HasAnimation("death")) Sprite.Play("death");
        // A tween: wait half a second, fade the alpha to 0 over 0.4 s, then delete the node.
        var tween = CreateTween();
        tween.TweenInterval(0.5);
        tween.TweenProperty(this, "modulate:a", 0.0, 0.4);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        if (_state == null || IsDying) return;
        float top = -34 * (float)_state.DrawScale;
        if (_state.IsBoss && !string.IsNullOrEmpty(_state.Name))
            Ui.DrawTextCentred(this, new Vector2(0, top - 3), _state.Name, Ui.Small, Ui.Gold);
        if (_state.Hp < _state.MaxHp || _state.IsBoss)
            Bars.Draw(this, new Vector2(-BarWidth / 2, top), BarWidth, 2, _state.Hp / _state.MaxHp, Ui.Bad);
        if (_state.Shield > 0)
            Bars.Draw(this, new Vector2(-BarWidth / 2, top - 3), BarWidth, 2, _state.Shield / _state.MaxShield, Ui.Shield);
    }
}
