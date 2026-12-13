using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>Shows one enemy: sprite (swapping sheets when a shield breaks), tint, size, HP and shield bars, buff motes.</summary>
/// It inherits the sprite, gliding and one-off animations from UnitView and adds what only enemies have. Like
/// all views it only ever reads an EnemyState from the snapshot, never the enemy object in the simulation.
public partial class EnemyView : UnitView
{
    private static readonly Color SlowTint = new(1f, 0.92f, 0.55f);
    private const float BarWidth = 20;

    private static readonly Color BuffMoteColour = new(0.5f, 1f, 0.5f);

    private EnemyState _state;
    private Vector2 _fanOffset;
    private Meter _hpBar;
    private Meter _shieldBar;
    private Label _bossName;
    private CpuParticles2D _buffMotes;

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
        view.AddMarks();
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
        ShowMarks(state);
    }

    private static Color Tint(EnemyState state)
    {
        var tint = string.IsNullOrEmpty(state.Tint) ? Colors.White : Color.FromHtml(state.Tint);
        if (state.Slowed) tint *= SlowTint;
        // Colour * Colour multiplies each channel, so this keeps the tint and only lowers the alpha.
        if (System.Array.IndexOf(SeeThroughPoses, state.Pose) >= 0) tint *= new Color(1, 1, 1, SeeThroughAlpha);
        return tint;
    }

    /// <summary>
    /// Adds the bars, the boss's name and the buff motes once; ShowMarks places, fills and shows them.
    /// The motes are a CpuParticles2D: a Godot node that keeps spawning small copies of a texture ("particles")
    /// and moves them by itself, so there is no per-frame code here. Each mote lives one second, floats up
    /// (negative gravity) and fades out along the colour ramp.
    /// </summary>
    private void AddMarks()
    {
        _hpBar = Meter.Make(Vector2.Zero, new Vector2(BarWidth, 2), Ui.Bad);
        _shieldBar = Meter.Make(Vector2.Zero, new Vector2(BarWidth, 2), Ui.Shield);
        _bossName = Ui.Line(-60, 0, 120, Ui.Gold, HorizontalAlignment.Center);
        _buffMotes = BuffMotes();
        AddChild(_buffMotes);
        AddChild(_hpBar);
        AddChild(_shieldBar);
        AddChild(_bossName);
    }

    private static CpuParticles2D BuffMotes()
    {
        return new CpuParticles2D
        {
            Texture = UiArt.Texture("dot"),
            Amount = 3,
            Lifetime = 1,
            Position = new Vector2(0, -4),
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(6, 0),
            Direction = Vector2.Up,
            Spread = 0,
            Gravity = new Vector2(0, -26),
            ScaleAmountMin = 0.35f,
            ScaleAmountMax = 0.35f,
            ColorRamp = Effects.ColourRamp.Of(BuffMoteColour, new Color(BuffMoteColour, 0)),
            Emitting = false,
        };
    }

    /// <summary>
    /// Every enemy always shows its HP bar (red), with its shield bar (blue) just above while it has one; a boss
    /// also shows its name. Bigger enemies (DrawScale) carry their bars higher.
    /// </summary>
    private void ShowMarks(EnemyState state)
    {
        float top = -34 * (float)state.DrawScale;
        _hpBar.Position = new Vector2(-BarWidth / 2 - 1, top - 1);
        _hpBar.Share = state.Hp / state.MaxHp;
        _shieldBar.Position = new Vector2(-BarWidth / 2 - 1, top - 5);
        _shieldBar.Visible = state.Shield > 0;
        _shieldBar.Share = state.MaxShield > 0 ? state.Shield / state.MaxShield : 0;
        _bossName.Visible = state.IsBoss && !string.IsNullOrEmpty(state.Name);
        _bossName.Text = state.Name ?? "";
        _bossName.Position = new Vector2(_bossName.Position.X, top - 3 - Ui.Font.GetAscent(Ui.Small));
        _buffMotes.Emitting = state.Buffed;
    }

    /// <summary>Plays the death frame, fades out and frees itself.</summary>
    public void Die()
    {
        IsDying = true;
        _state.Hp = 0;
        foreach (var mark in new CanvasItem[] { _hpBar, _shieldBar, _bossName, _buffMotes }) mark.Visible = false;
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
}
