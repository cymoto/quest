using Godot;
using Quest.Combat;
using Quest.UI.Combat.Effects;

namespace Quest.UI.Combat;

/// <summary>
/// Shows one hero: sprite, facing, downed pose, shield glow, frost ring, charge glow, HP bar and busy bar.
/// Every part is a child node (sprites and Meter bars) placed in this node's own coordinates, where (0, 0) is
/// the hero's feet; Sync only moves, shows, hides and fills them.
/// </summary>
public partial class HeroView : UnitView
{
    private static readonly Color DownTint = new(0.55f, 0.55f, 0.6f);
    private const float BarWidth = 24;

    private HeroState _state;
    private ChargeGlow _chargeGlow;
    private Sprite2D _shieldGlow;
    private Sprite2D _frostRing;
    private Meter _hpBar;
    private Meter _shieldBar;
    private Meter _busyBar;

    public string ClassKey => _state?.ClassKey;
    public override double MaxHp => _state?.MaxHp ?? 0;
    protected override float GlideSquaresPerSecond => 8;
    /// <summary>The Cleric keeps praying while she charges her holy arrow.</summary>
    protected override string RestingAnimation => _state?.ChargeSeconds >= 0 ? "pray" : "idle";

    public static HeroView Create(HeroState state)
    {
        var view = new HeroView();
        view.UseSheet(state.ClassKey);
        view.AddMarks();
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
        ShowMarks(state);
        PlayResting();
    }

    private void ShowDownPose(bool down)
    {
        // Rotation is in radians (Pi/2 is a quarter turn): a downed hero lies on their back.
        Sprite.Rotation = down ? -Mathf.Pi / 2 * (Sprite.FlipH ? -1 : 1) : 0;
        Sprite.Modulate = down ? DownTint : Colors.White;
    }

    /// <summary>
    /// Adds the glows and bars once, hidden; ShowMarks turns them on and fills them. The shield glow is a
    /// half-circle picture whose straight edge is at its left, so it sits in front of the hero facing right
    /// and is mirrored (Scale.X = -1) when she faces left. Centered = false puts the picture's top-left corner
    /// at the node's position, and Offset then moves it up by half its height.
    /// </summary>
    private void AddMarks()
    {
        _shieldGlow = UiArt.Sprite("shield_arc");
        _shieldGlow.Centered = false;
        _shieldGlow.Offset = new Vector2(0, -_shieldGlow.Texture.GetHeight() / 2f);
        _frostRing = UiArt.Sprite("frost_ring");
        AddChild(_shieldGlow);
        AddChild(_frostRing);
        _hpBar = AddBar(-34, 2, Ui.Good);
        _shieldBar = AddBar(-36, 1, Ui.Shield);
        _busyBar = AddBar(-31, 2, Ui.Gold);
    }

    private Meter AddBar(float top, float height, Color colour)
    {
        var bar = Meter.Make(new Vector2(-BarWidth / 2, top), new Vector2(BarWidth, height), colour);
        AddChild(bar);
        return bar;
    }

    private void ShowMarks(HeroState state)
    {
        bool up = !state.Down;
        _shieldGlow.Visible = up && state.Shield > 0;
        _shieldGlow.Position = new Vector2(4 * state.Facing, -12);
        _shieldGlow.Scale = new Vector2(state.Facing < 0 ? -1 : 1, 1);
        _frostRing.Visible = up && state.Slowed;
        _hpBar.Visible = up;
        _hpBar.ShowHp(state.Hp / state.MaxHp);
        _shieldBar.Visible = up && state.Shield > 0;
        _shieldBar.Share = state.Shield / state.MaxHp;
        _busyBar.Visible = up && state.BusyProgress >= 0;
        _busyBar.Share = state.BusyProgress;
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

    /// <summary>She stands and fires with the angel wings spread behind her.</summary>
    public void FireHolyArrow()
    {
        PlayOnce("shoot");
        // Adding the wings as a child makes them follow the hero; they delete themselves when their tween ends.
        AddChild(AngelWings.Make(Sprite.FlipH));
    }
}
