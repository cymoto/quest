using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>Draws one enemy: sprite (swapping sheets when a shield breaks), tint, size, HP and shield bars.</summary>
/// It inherits the sprite, gliding and one-off animations from UnitView and adds what only enemies have. Like
/// all views it only ever reads an EnemyState from the snapshot, never the enemy object in the simulation.
public partial class EnemyView : UnitView
{
    private static readonly Color SlowTint = new(1f, 0.92f, 0.55f);
    private const float BarWidth = 20;

    private EnemyState _state;
    private Vector2 _fanOffset;

    public bool IsDying { get; private set; }

    public override double MaxHp => _state?.MaxHp ?? 0;
    protected override float GlideSquaresPerSecond => 4;
    /// <summary>Poses that show the enemy half there (a wraith or the admiral faded out, a worm underground).</summary>
    private static readonly string[] SeeThroughPoses = { "faded", "burrowed" };
    private const float SeeThroughAlpha = 0.35f;

    /// <summary>
    /// What it does while nothing one-off plays: a pose its type asks for when the sheet has it (a boss's
    /// slam or roar, a lit keg's fuse, a hound's leap); archers aim and trolls lift their boulder ("windup");
    /// everyone else walks.
    /// </summary>
    protected override string RestingAnimation
    {
        get
        {
            if (_state?.Pose != null && Sheet != null && Sheet.HasAnimation(_state.Pose)) return _state.Pose;
            return _state?.Aiming == true ? FirstAnimation("aim", "windup") : "walk";
        }
    }

    /// <summary>A named point on its sheet (the admiral's anchor_hand) in the presenter's coordinates, sized with it.</summary>
    public Vector2 Anchor(string name) =>
        Sheet == null ? Position : Position + Sheet.AnchorFromFeet(name, Sprite.FlipH) * Sprite.Scale;

    /// <summary>The first of these animations the sheet has (sheets name the same idea differently), or the first name.</summary>
    public string FirstAnimation(params string[] names)
    {
        foreach (var name in names)
            if (Sheet != null && Sheet.HasAnimation(name)) return name;
        return names[0];
    }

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
        // Modulate multiplies the sprite's colours by this colour: white leaves it unchanged, other colours tint it,
        // and a lower alpha makes it see-through.
        Sprite.Modulate = Tint(state);
        if (state.Frozen) Hold("windup");
        else PlayResting();
        QueueRedraw();
    }

    private static Color Tint(EnemyState state)
    {
        var tint = string.IsNullOrEmpty(state.Tint) ? Colors.White : Color.FromHtml(state.Tint);
        if (state.Slowed) tint *= SlowTint;
        // Colour * Colour multiplies each channel, so this keeps the tint and only lowers the alpha.
        if (System.Array.IndexOf(SeeThroughPoses, state.Pose) >= 0) tint *= new Color(1, 1, 1, SeeThroughAlpha);
        return tint;
    }

    /// <summary>Green motes rising from an enemy a necromancer buffs (placeholder art).</summary>
    private void DrawBuffMotes()
    {
        float t = (float)(Time.GetTicksMsec() % 1000) / 1000f;
        for (int i = 0; i < 3; i++)
        {
            float rise = (t + i / 3f) % 1f;
            DrawCircle(new Vector2(-6 + i * 6, -4 - rise * 26), 1.2f, new Color(0.5f, 1f, 0.5f, 1 - rise));
        }
    }

    /// <summary>Plays the death frame, fades out and frees itself.</summary>
    public void Die()
    {
        IsDying = true;
        _state.Hp = 0;
        QueueRedraw();
        if (Sheet != null && Sheet.HasAnimation("death")) Sprite.Play("death");
        // A tween: wait half a second, fade the alpha to 0 over 0.4 s, then delete the node.
        // A *tween* animates a property from its current value to a target over time, so you don't have to write
        // per-frame code. Its steps run one after another; "modulate:a" means the alpha part of the Modulate colour.
        // Callable.From wraps a C# method so Godot can call it when the tween reaches that step.
        var tween = CreateTween();
        tween.TweenInterval(0.5);
        tween.TweenProperty(this, "modulate:a", 0.0, 0.4);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        // The buff motes move every frame, so ask for a redraw while buffed.
        if (_state?.Buffed == true) QueueRedraw();
    }

    public override void _Draw()
    {
        if (_state == null || IsDying) return;
        if (_state.Buffed) DrawBuffMotes();
        float top = -34 * (float)_state.DrawScale;
        if (_state.IsBoss && !string.IsNullOrEmpty(_state.Name))
            Ui.DrawTextCentred(this, new Vector2(0, top - 3), _state.Name, Ui.Small, Ui.Gold);
        // Every enemy always shows its HP bar (red), with its shield bar (blue) just above while it has one.
        Bars.Draw(this, new Vector2(-BarWidth / 2, top), BarWidth, 2, _state.Hp / _state.MaxHp, Ui.Bad);
        if (_state.Shield > 0)
            Bars.Draw(this, new Vector2(-BarWidth / 2, top - 4), BarWidth, 2, _state.Shield / _state.MaxShield, Ui.Shield);
    }
}
