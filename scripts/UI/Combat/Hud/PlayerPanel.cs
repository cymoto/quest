using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>Bottom left: the local player's hero in more detail (bigger HP bar, shield, faith or cannon).</summary>
/// Built once from boxes, labels and bars; Show only changes their values (see PartyFrame).
public partial class PlayerPanel : Control
{
    private NinePatchRect _box;
    private Label _name;
    private Label _status;
    private LabelledMeter _hp;
    private LabelledMeter _shield;
    private LabelledMeter _faith;
    private Label _cannon;

    public static PlayerPanel Make()
    {
        var rect = BottomBar.PlayerPanel;
        var panel = new PlayerPanel { Position = rect.Position, Size = rect.Size, MouseFilter = MouseFilterEnum.Ignore };
        panel.Build();
        return panel;
    }

    private void Build()
    {
        float inner = Size.X - 8;
        _box = Add(UiArt.Box("box_panel_lit", new Rect2(Vector2.Zero, Size)));
        _name = Add(Ui.Line(4, 8, inner, Ui.AccentBright));
        _status = Add(Ui.Line(4, 8, inner, Ui.Dim, HorizontalAlignment.Right));
        _hp = Add(LabelledMeter.Make(new Vector2(4, 11), new Vector2(90, 5), Ui.Good, Ui.Text));
        _shield = Add(LabelledMeter.Make(new Vector2(4, 21), new Vector2(40, 3), Ui.Shield, Ui.Shield));
        _faith = Add(LabelledMeter.Make(new Vector2(74, 21), new Vector2(30, 3), Ui.Gold, Ui.Gold));
        _cannon = Add(Ui.Line(74, 26, 60, Ui.Good));
    }

    private T Add<T>(T node) where T : Node
    {
        AddChild(node);
        return node;
    }

    public void Show(HeroState hero)
    {
        _box.Texture = UiArt.Texture(hero.Down ? "box_panel_bad" : "box_panel_lit");
        _name.Text = HudText.ClassName(hero);
        _status.Text = HudText.Status(hero);
        Ui.SetColour(_status, hero.Down ? Ui.Bad : Ui.Dim);
        _hp.ShowHp(hero.Hp, hero.MaxHp);
        ShowSecondLine(hero);
    }

    /// <summary>Shield if any, then faith for the Cleric or the cannon for the Pirate.</summary>
    private void ShowSecondLine(HeroState hero)
    {
        _shield.Visible = hero.Shield > 0;
        _shield.Show(hero.Shield / hero.MaxHp, $"+{hero.Shield:0}");
        _faith.Visible = hero.Faith != null;
        if (hero.Faith != null) _faith.Show(hero.Faith.Value / hero.FaithMax, $"{hero.Faith:0}");
        _cannon.Visible = hero.Faith == null && hero.Loaded != null;
        _cannon.Text = hero.Loaded == true ? "Loaded" : "Empty";
        Ui.SetColour(_cannon, hero.Loaded == true ? Ui.Good : Ui.Bad);
    }
}
