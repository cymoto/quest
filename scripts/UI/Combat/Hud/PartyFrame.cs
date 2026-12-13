using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>
/// One hero's box in the strip along the top of the combat screen: portrait, name, who plays them, HP and
/// shield bars, the Cleric's faith or the hero's status, and two pips showing whether skill and ult are ready.
///
/// The HUD is built from ordinary nodes (boxes, labels, bars) once, when the fight starts; each new snapshot
/// only changes their values in Show. Godot then draws them, so there is no drawing code here.
/// </summary>
public partial class PartyFrame : Control
{
    public const float Top = 1;
    public const float Height = 35;
    private const float Width = 117;
    private const float Gap = 2;
    private const float BarWidth = 48;
    // Everything but the portrait starts this far in from the frame's left edge.
    private const float TextLeft = HeroPortrait.BoxSize + 6;
    // The ready pips take this much of the name line's right end.
    private const float PipsWidth = 20;

    private NinePatchRect _box;
    private PortraitBox _portrait;
    private Label _name;
    private Label _player;
    private LabelledMeter _hp;
    private LabelledMeter _shield;
    private LabelledMeter _faith;
    private Label _status;
    private ReadyPip _skillPip;
    private ReadyPip _ultPip;

    /// <summary>The frame for the hero at this place in the party (0 is the leftmost).</summary>
    public static PartyFrame Make(int index)
    {
        var frame = new PartyFrame
        {
            Position = new Vector2(2 + index * (Width + Gap), Top),
            Size = new Vector2(Width, Height),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        frame.Build();
        return frame;
    }

    private void Build()
    {
        _box = UiArt.Box("box_panel", new Rect2(Vector2.Zero, Size));
        AddChild(_box);
        _portrait = PortraitBox.Make(new Vector2(3, (Height - HeroPortrait.BoxSize) / 2));
        AddChild(_portrait);
        float nameWidth = Width - TextLeft - 4 - PipsWidth;
        _name = Add(Ui.Line(TextLeft, 8, nameWidth, Ui.Text));
        _player = Add(Ui.Line(TextLeft, 8, nameWidth, Ui.Dim, HorizontalAlignment.Right));
        _hp = Add(LabelledMeter.Make(new Vector2(TextLeft, 11), new Vector2(BarWidth, 4), Ui.Good, Ui.Text));
        _shield = Add(LabelledMeter.Make(new Vector2(TextLeft, 17), new Vector2(BarWidth, 2), Ui.Shield, Ui.Shield));
        _faith = Add(LabelledMeter.Make(new Vector2(TextLeft, 23), new Vector2(BarWidth - 8, 3), Ui.Gold, Ui.Gold));
        _status = Add(Ui.Line(TextLeft, 29, Width - TextLeft, Ui.Text));
        _skillPip = Add(ReadyPip.Make(new Vector2(Width - 20, 3)));
        _ultPip = Add(ReadyPip.Make(new Vector2(Width - 11, 3)));
    }

    private T Add<T>(T node) where T : Node
    {
        AddChild(node);
        return node;
    }

    public void Show(HeroState hero, bool isLocal)
    {
        _box.Texture = UiArt.Texture(isLocal ? "box_panel_lit" : "box_panel");
        _portrait.Show(hero.ClassKey, isLocal, hero.Down);
        ShowNameLine(hero, isLocal);
        _hp.ShowHp(hero.Hp, hero.MaxHp);
        // Visible = false hides a node (and its children) without removing it.
        _shield.Visible = hero.Shield > 0;
        _shield.Show(hero.Shield / hero.MaxHp, $"+{hero.Shield:0}");
        ShowClassLine(hero);
        _skillPip.Show(AbilitySlot.ReadyShare(hero, 1));
        _ultPip.Show(AbilitySlot.ReadyShare(hero, 2));
    }

    private void ShowNameLine(HeroState hero, bool isLocal)
    {
        _name.Text = HudText.ClassName(hero);
        Ui.SetColour(_name, hero.Down ? Ui.Bad : isLocal ? Ui.AccentBright : Ui.Text);
        _player.Text = isLocal ? "YOU" : hero.PlayerControlled ? $"P{hero.PlayerId}" : "idle";
        Ui.SetColour(_player, isLocal ? Ui.Accent : Ui.Dim);
    }

    /// <summary>The Cleric's faith meter, else the hero's status word (down, reloading, slowed...).</summary>
    private void ShowClassLine(HeroState hero)
    {
        bool showFaith = hero.Faith != null && !hero.Down;
        _faith.Visible = showFaith;
        _status.Visible = !showFaith;
        if (showFaith) _faith.Show(hero.Faith.Value / hero.FaithMax, $"Faith {hero.Faith:0}");
        string status = HudText.Status(hero);
        _status.Text = hero.Loaded == true && status == "" ? "Cannon loaded" : status;
        Ui.SetColour(_status, StatusColour(hero));
    }

    private static Color StatusColour(HeroState hero) =>
        hero.Down || hero.Loaded == false ? Ui.Bad : hero.Slowed ? Ui.Shield : hero.Loaded == true ? Ui.Good : Ui.Text;
}
