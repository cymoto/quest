using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>
/// One of the local player's three ability boxes along the bottom: key, ability name, and either "READY" with a
/// bright teal border or the seconds left with the box filling up from the bottom as it recharges. The skill box
/// also shows the Cleric's charge as a gold line along its top.
/// Built once from a box, labels and bars; Show only changes their values (see PartyFrame).
/// </summary>
public partial class AbilitySlot : Control
{
    // The input action names (set up in Project Settings > Input Map) for the three slots, so the key labels
    // follow whatever keys the player has bound.
    private static readonly string[] Actions = { "basic", "skill", "ult" };
    private static readonly Vector2 SlotSize = new(52, BottomBar.Height);
    private const float Gap = 2;
    private static readonly Color RechargeColour = new(Ui.AccentDim, 0.45f);

    private int _slot;
    private NinePatchRect _box;
    private Meter _recharge;
    private Meter _charge;
    private Label _key;
    private Label _name;
    private Label _state;

    /// <summary>slot 0 is the basic attack, 1 the skill, 2 the ult.</summary>
    public static AbilitySlot Make(int slot)
    {
        var box = new AbilitySlot
        {
            _slot = slot,
            Position = BottomBar.AbilitiesAt + new Vector2(slot * (SlotSize.X + Gap), 0),
            Size = SlotSize,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        box.Build();
        return box;
    }

    private void Build()
    {
        _box = Add(UiArt.Box("box_panel", new Rect2(Vector2.Zero, Size)));
        _recharge = Add(Meter.Rising(new Rect2(Vector2.Zero, Size), RechargeColour));
        _charge = Add(Meter.Make(new Vector2(2, 2), new Vector2(Size.X - 4, 2), Ui.Gold));
        _key = Add(Ui.Line(3, 8, Size.X - 6, Ui.Dim));
        _key.Text = Ui.KeyName(Actions[_slot]);
        _name = Add(Ui.Line(0, 17, Size.X, Ui.Text, HorizontalAlignment.Center));
        _state = Add(Ui.Line(0, 26, Size.X, Ui.Dim, HorizontalAlignment.Center));
    }

    private T Add<T>(T node) where T : Node
    {
        AddChild(node);
        return node;
    }

    /// <summary>0 just used, 1 ready. Down heroes have nothing ready; a Pirate's empty cannon isn't ready.</summary>
    public static double ReadyShare(HeroState hero, int slot)
    {
        if (hero.Down) return 0;
        if (slot == 0 && hero.Loaded == false) return 0;
        // Clamp to 0.99 so a nearly-recharged ability never looks READY a frame early.
        double left = hero.CooldownLeft[slot], length = hero.CooldownLength[slot];
        if (left <= 0 || length <= 0) return 1;
        return Mathf.Clamp(1 - left / length, 0, 0.99);
    }

    public void Show(HeroState hero)
    {
        double ready = ReadyShare(hero, _slot);
        bool isReady = ready >= 1;
        _box.Texture = UiArt.Texture(isReady ? "box_panel_lit" : "box_panel");
        _recharge.Visible = !isReady;
        _recharge.Share = ready;
        Ui.SetColour(_key, isReady ? Ui.AccentBright : Ui.Dim);
        _name.Text = ClassInfo.AbilityName(hero.ClassKey, _slot);
        _state.Text = StateText(hero, ready);
        Ui.SetColour(_state, isReady ? Ui.Accent : Ui.Dim);
        _charge.Visible = _slot == 1 && hero.ChargeSeconds >= 0;
        if (_charge.Visible) _charge.Share = hero.ChargeSeconds / hero.ChargeMax;
    }

    private string StateText(HeroState hero, double ready)
    {
        if (hero.Down) return "down";
        if (_slot == 0 && hero.Loaded == false) return "empty";
        if (_slot == 2 && hero.Faith != null) return $"faith {hero.Faith:0}";
        return ready >= 1 ? "READY" : HudText.Seconds(hero.CooldownLeft[_slot]);
    }
}
