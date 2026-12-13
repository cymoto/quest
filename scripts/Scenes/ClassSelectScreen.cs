using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Core;
using Quest.UI;

namespace Quest.Scenes;

/// <summary>
/// Class select: four class cards. Click one to pick it (nobody can take a class someone else has), lock in,
/// and the host starts the run once everyone has locked. WASD or the arrows move between cards; J, Enter or
/// a click on a card picks it, then locks in, then (for the host) starts. Keys 1-4 also pick; K or Esc goes back.
/// The picks are stored in the lobby (GameSession autoload); this screen only shows and changes them.
/// In an online game nothing here changes the lobby directly: Session.Pick and LockIn send a request, the host
/// checks it, and the screen redraws when the updated lobby comes back (LobbyChanged).
/// </summary>
public partial class ClassSelectScreen : Control
{
    private readonly List<ClassCard> _cards = new();
    private Label _hint;
    private Button _lock;
    private Button _start;

    private static GameSession Session => GameSession.Instance;
    private static LobbyState Lobby => Session.Lobby;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor: make a solo group so the screen works.
        if (Session.Lobby.Players.Count == 0) Session.StartSolo();
        AddChild(Ui.Backdrop());
        var column = new VBoxContainer { Position = new Vector2(8, 4) };
        AddChild(column);
        column.AddChild(Ui.Label("Choose your hero", Ui.Large, Ui.Accent));
        column.AddChild(Ui.Label("Click a hero or press J to pick it, then again to lock in.", Ui.Small, Ui.Dim));
        column.AddChild(CardRow());
        column.AddChild(ButtonRow());
        // Redraw whenever the host shares a new lobby (someone picked or locked).
        // Unsubscribed in _ExitTree, since the autoload outlives this screen.
        Session.LobbyChanged += Refresh;
        Refresh();
        FocusStartingCard();
    }

    /// <summary>
    /// Gives keyboard focus to your own pick, or else the first free card, so WASD and J work straight away.
    /// GrabFocus moves keyboard focus to a Control; the direction keys then move it to the nearest neighbour.
    /// </summary>
    private void FocusStartingCard()
    {
        var mine = _cards.FirstOrDefault(c => c.ClassKey == Session.LocalPlayer?.ClassKey);
        var free = _cards.FirstOrDefault(c => Lobby.HolderOf(c.ClassKey) == null);
        (mine ?? free ?? _cards[0]).GrabFocus();
    }

    public override void _ExitTree() => Session.LobbyChanged -= Refresh;

    private Control CardRow()
    {
        var row = new HBoxContainer();
        foreach (var classKey in HeroClasses.All)
        {
            var card = ClassCard.Make(classKey);
            // Subscribe to the card's C# event: clicking a card calls Pick with its class.
            card.Confirmed += Confirm;
            _cards.Add(card);
            row.AddChild(card);
        }
        return row;
    }

    private Control ButtonRow()
    {
        var row = new HBoxContainer();
        _lock = Ui.Button("Lock in");
        _lock.Pressed += Lock;
        row.AddChild(_lock);
        _start = Ui.Button("Start run");
        _start.Pressed += StartRun;
        row.AddChild(_start);
        _hint = Ui.Label("", Ui.Normal, Ui.Dim);
        row.AddChild(_hint);
        return row;
    }

    // ---- actions: requests to the host, who answers by sharing the lobby (in solo the host is this machine) ----

    /// <summary>A card was clicked or confirmed: pick it, lock in, or start, depending on where you are.</summary>
    private void Confirm(string classKey)
    {
        switch (Lobby.ConfirmOn(Session.LocalPlayerId, classKey))
        {
            case ClassConfirm.Pick: Pick(classKey); break;
            case ClassConfirm.Lock: Lock(); break;
            case ClassConfirm.Start: StartRun(); break;
        }
    }

    private static void Pick(string classKey) => Session.Pick(classKey);

    private static void Lock() => Session.LockIn();

    private void StartRun()
    {
        if (!Session.IsHost || !Lobby.EveryoneLocked) return;
        RunState.Instance.StartRun(Lobby, Lobby.Seed);
    }

    public void Refresh()
    {
        foreach (var card in _cards) card.ShowHolder(Lobby.HolderOf(card.ClassKey), Session.LocalPlayerId);
        var me = Session.LocalPlayer;
        _lock.Disabled = me?.ClassKey == null || me.Locked;
        _start.Disabled = !Session.IsHost || !Lobby.EveryoneLocked;
        _hint.Text = Lobby.EveryoneLocked ? (Session.IsHost ? "Everyone is ready." : "Waiting for the host...")
            : $"{Lobby.Players.Count(p => p.Locked)}/{Lobby.Players.Count} locked";
    }

    // Input events reach _UnhandledInput only if no focused control (like a button) used them first.
    public override void _UnhandledInput(InputEvent e)
    {
        // An InputEvent is one thing that happened on a device: a key press, a mouse click, a mouse move. Here a raw
        // number key picks a class directly; the rest goes through named input actions.
        if (e is InputEventKey { Pressed: true } key && key.Keycode is >= Key.Key1 and <= Key.Key4)
            Pick(HeroClasses.All[(int)(key.Keycode - Key.Key1)]);
        else if (e.IsActionPressed("ui_accept")) { if (!_lock.Disabled) Lock(); else StartRun(); }
        else if (e.IsActionPressed("ui_cancel") && !Session.IsOnline) GetTree().ChangeSceneToFile(Screens.Lobby);
    }
}
