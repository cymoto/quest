using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Campaign;
using Quest.Core;
using Quest.UI;
using Quest.UI.Story;

namespace Quest.Scenes;

/// <summary>
/// The weapon shop between fights (PLAN.md section 8.1). Each player sees their own hero, holding their weapon,
/// with their gold and what the shop sells their class: weapons to buy or swap to, and upgrades by level. The
/// side panel shows who is still shopping. Done shopping waits for the others; once everyone is done the run
/// moves on. Purchases go through the RunState autoload to the host, who checks them and tells everyone, so
/// this screen only shows the shop and asks; it redraws when the ShopChanged event says something changed.
///
/// Godot basics used here: a Control is a UI node with a rectangle on screen; containers (VBoxContainer,
/// HBoxContainer) lay their children out for us. A Node2D (the hero's sprite) can sit inside a Control too;
/// it is placed by Position and drawn at Scale.
/// </summary>
public partial class ShopScreen : Control
{
    private const float HeroScale = 2;

    private VBoxContainer _items;
    private VBoxContainer _party;
    private Label _gold;
    private Button _done;
    private Label _waiting;
    private Node2D _heroSpot;
    private string _shownSheet;

    private static RunState State => RunState.Instance;
    private static CampaignRun Run => State.Run;
    private static WeaponShop Shop => Run.Shop;
    private static PartyMember Me => Run.Data.Member(GameSession.Instance.LocalPlayerId);

    public override void _Ready()
    {
        // Fill the whole screen: anchors pin the Control's edges to its parent's edges.
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor there is no run, and no shop to stand in: go back to the menu.
        // The scene can't change during _Ready, so CallDeferred runs it at the end of the frame.
        if (Run?.Current?.IsShop != true) { CallDeferred(MethodName.GoToMenu); return; }
        AddChild(Ui.Backdrop());
        BuildLayout();
        // The autoload outlives this screen, so _ExitTree must unsubscribe, or the event would later call a freed node.
        State.ShopChanged += Refresh;
        Refresh();
    }

    // _ExitTree runs when the node leaves the scene tree (here: when the scene changes).
    public override void _ExitTree()
    {
        if (State != null) State.ShopChanged -= Refresh;
    }

    private void GoToMenu() => GetTree().ChangeSceneToFile(Screens.MainMenu);

    // ---- layout (480 by 270 base pixels) ----

    private void BuildLayout()
    {
        // Framed backgrounds first, so the controls added after them draw on top.
        AddChild(Ui.Frame(new Rect2(2, 16, 334, 253)));
        AddChild(Ui.Frame(new Rect2(336, 16, 143, 253)));
        var map = Place(new RunMap(), new Rect2(4, 2, 472, 12));
        map.Show(Run.Nodes, Run.Position, Me?.ClassKey ?? HeroClasses.Paladin);
        Place(Ui.Label("Weapon shop", Ui.Large, Ui.Gold), new Rect2(10, 18, 200, 20));
        _gold = Place(Ui.Label("", Ui.Normal, Ui.Gold), new Rect2(10, 40, 200, 10));
        // The hero stands on this spot (a Node2D, so its Position is where the sprite's feet go).
        _heroSpot = new Node2D { Position = new Vector2(48, 132) };
        AddChild(_heroSpot);
        _items = Place(new VBoxContainer(), new Rect2(96, 56, 232, 180));
        _party = Place(new VBoxContainer(), new Rect2(340, 18, 136, 248));
        _done = Place(Ui.Button("Done shopping"), new Rect2(10, 244, 110, 20));
        // Pressed is a Godot signal (a notification a node sends); += runs our method whenever it fires.
        _done.Pressed += State.LeaveShop;
        _waiting = Place(Ui.Label("Waiting for the others...", Ui.Normal, Ui.Dim), new Rect2(128, 248, 200, 12));
    }

    /// <summary>Adds a control at a fixed rectangle. Returns it so the caller can keep a reference.</summary>
    private T Place<T>(T control, Rect2 rect) where T : Control
    {
        control.Position = rect.Position;
        control.Size = rect.Size;
        AddChild(control);
        return control;
    }

    // ---- showing the shop ----

    /// <summary>Redraws everything from the run: called once at the start and whenever the shop changes.</summary>
    private void Refresh()
    {
        if (Run?.Current?.IsShop != true || State.Shop == null) return;
        var me = Me;
        bool done = me == null || State.Shop.IsDone(me.PlayerId);
        _gold.Text = me == null ? "" : $"{me.DisplayName}: {me.Gold} gold";
        ShowHero(me);
        ShowItems(me, done);
        ShowParty();
        _done.Visible = !done;
        _waiting.Visible = done;
        FocusFirstButton();
    }

    /// <summary>The hero's sprite, drawn with the weapon in hand. Rebuilt only when the weapon (and so the sheet) changes.</summary>
    private void ShowHero(PartyMember me)
    {
        string sheet = me == null ? null : HeroSheets.For(me.ClassKey, me.Loadout.Weapon);
        if (sheet == _shownSheet) return;
        _shownSheet = sheet;
        // QueueFree deletes the old sprite at the end of the frame.
        foreach (var child in _heroSpot.GetChildren()) child.QueueFree();
        if (sheet == null) return;
        var sprite = SpriteLibrary.MakeSprite(sheet);
        // Scale draws the 1x pixel art bigger; nearest-pixel filtering (the project default) keeps it crisp.
        sprite.Scale = Vector2.One * HeroScale;
        _heroSpot.AddChild(sprite);
    }

    private void ShowItems(PartyMember me, bool done)
    {
        foreach (var child in _items.GetChildren()) child.QueueFree();
        var items = me == null ? new() : Shop.ItemsFor(me.ClassKey);
        if (items.Count == 0)
        {
            _items.AddChild(Wrapped($"Nothing here for the {me?.DisplayName ?? "party"} yet.", Ui.Dim));
            return;
        }
        foreach (var item in items) AddItem(me, item, done);
    }

    /// <summary>One item: a button that buys it (greyed out when it can't be bought now), and a line about it.</summary>
    private void AddItem(PartyMember me, ShopItem item, bool done)
    {
        var offer = Shop.Offer(me, item.Id);
        var button = Ui.Button($"{ItemTitle(me, item)}  {OfferText(offer)}");
        button.Alignment = HorizontalAlignment.Left;
        button.Disabled = done || !offer.CanBuy;
        button.Pressed += () => State.Buy(item.Id);
        _items.AddChild(button);
        _items.AddChild(Wrapped(item.Text, Ui.Dim));
    }

    /// <summary>The item's name, with its level for an upgrade ("Sharper parry 1/3").</summary>
    private static string ItemTitle(PartyMember me, ShopItem item) =>
        item.IsUpgrade ? $"{item.Name} {me.Loadout.Level(item.Id)}/{item.TopLevel}" : item.Name;

    private static string OfferText(ShopOffer offer) => offer.State switch
    {
        OfferState.InHand => "(in hand)",
        OfferState.Maxed => "(top level)",
        OfferState.Locked => "(buy its weapon first)",
        _ when offer.Price == 0 => "(swap, free)",
        _ => $"({offer.Price} gold)",
    };

    /// <summary>Each player's hero, weapon, gold and whether they are done.</summary>
    private void ShowParty()
    {
        foreach (var child in _party.GetChildren()) child.QueueFree();
        _party.AddChild(Ui.Label("Party", Ui.Normal, Ui.Accent));
        foreach (var member in Run.Data.Party)
        {
            bool done = State.Shop.IsDone(member.PlayerId);
            _party.AddChild(Ui.Label($"{member.DisplayName}  {member.Gold} gold", Ui.Small));
            string weapon = WeaponName(member);
            if (weapon != "") _party.AddChild(Ui.Label(weapon, Ui.Small, Ui.Dim));
            _party.AddChild(Ui.Label(done ? "Done" : "Shopping...", Ui.Small, done ? Ui.Good : Ui.Gold));
        }
    }

    /// <summary>The shop's name for the weapon in the hero's hands, or "" for a class without one.</summary>
    private static string WeaponName(PartyMember member) =>
        Shop.ItemsFor(member.ClassKey).FirstOrDefault(i => !i.IsUpgrade && member.Loadout.Holds(i.Weapon))?.Name ?? "";

    /// <summary>
    /// Focus is which control takes keyboard and controller input. After a redraw the old buttons are gone, so
    /// focus goes to the first item that can be bought, or else to Done, so Enter always does something useful.
    /// </summary>
    private void FocusFirstButton()
    {
        var target = _items.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled && !b.IsQueuedForDeletion());
        if (target != null) target.GrabFocus();
        else if (_done.Visible) _done.GrabFocus();
    }

    private static Label Wrapped(string text, Color colour)
    {
        var label = Ui.Label(text, Ui.Small, colour);
        // Word wrap needs a width to wrap at, which CustomMinimumSize gives the label.
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(228, 0);
        return label;
    }
}
