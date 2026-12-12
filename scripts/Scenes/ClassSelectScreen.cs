using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Core;
using Quest.UI;

namespace Quest.Scenes;

/// <summary>
/// Class select: four class cards. Click one to pick it (nobody can take a class someone else has), lock in,
/// and the host starts the run once everyone has locked. Keys 1-4 pick, Enter locks or starts.
/// The picks are stored in the lobby (GameSession autoload); this screen only shows and changes them.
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
        column.AddChild(CardRow());
        column.AddChild(ButtonRow());
        // Redraw whenever the host shares a new lobby (someone picked or locked).
        // Unsubscribed in _ExitTree, since the autoload outlives this screen.
        Session.LobbyChanged += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Session.LobbyChanged -= Refresh;

    private Control CardRow()
    {
        var row = new HBoxContainer();
        foreach (var classKey in HeroClasses.All)
        {
            var card = ClassCard.Make(classKey);
            // Subscribe to the card's C# event: clicking a card calls Pick with its class.
            card.Picked += Pick;
            _cards.Add(card);
            row.AddChild(card);
        }
        return row;
    }

    private Control ButtonRow()
    {
        var row = new HBoxContainer();
        _lock = Ui.Button("Lock in", Ui.Large);
        _lock.Pressed += Lock;
        row.AddChild(_lock);
        _start = Ui.Button("Start run", Ui.Large);
        _start.Pressed += StartRun;
        row.AddChild(_start);
        _hint = Ui.Label("", Ui.Normal, Ui.Dim);
        row.AddChild(_hint);
        return row;
    }

    // ---- actions: requests to the host, who answers by sharing the lobby (in solo the host is this machine) ----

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
        if (e is InputEventKey { Pressed: true } key && key.Keycode is >= Key.Key1 and <= Key.Key4)
            Pick(HeroClasses.All[(int)(key.Keycode - Key.Key1)]);
        else if (e.IsActionPressed("ui_accept")) { if (!_lock.Disabled) Lock(); else StartRun(); }
        else if (e.IsActionPressed("ui_cancel") && !Session.IsOnline) GetTree().ChangeSceneToFile(Screens.Lobby);
    }
}
