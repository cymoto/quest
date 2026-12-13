using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Core;
using Quest.UI;
using Quest.UI.Menu;

namespace Quest.Scenes;

/// <summary>
/// The lobby: the player list, the host's options (vote timer, a seed for debugging) and "Choose classes"
/// for the host, which opens class select on every machine.
/// The lobby data lives in the GameSession autoload, not here: this screen is a scene and is freed when
/// you leave it, while the group must last the whole session. Online, the host changes options and
/// everyone else sees them when the host shares the lobby.
/// Like every screen in Scenes/, it builds its controls in code in _Ready instead of laying them out in the
/// Godot editor, so the whole screen can be read in one file.
/// </summary>
public partial class LobbyScreen : Control
{
    private VBoxContainer _playerList;
    private LineEdit _seed;
    private OptionButton _timer;
    private Button _start;
    private Label _hint;

    private static GameSession Session => GameSession.Instance;
    private static LobbyState Lobby => Session.Lobby;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor: make a solo group so the screen works.
        if (Lobby.Players.Count == 0) Session.StartSolo();
        AddChild(Ui.Backdrop());
        var column = new VBoxContainer { Position = new Vector2(24, 16), CustomMinimumSize = new Vector2(300, 0) };
        AddChild(column);
        column.AddChild(Ui.Label(Session.IsOnline ? "Lobby" : "Solo run", Ui.Title, Ui.Accent));
        _playerList = new VBoxContainer();
        column.AddChild(_playerList);
        column.AddChild(HostOptions());
        column.AddChild(Buttons());
        _hint = Ui.Label("", Ui.Small, Ui.Dim);
        column.AddChild(_hint);
        AddSteamInvites();
        // Redraw whenever the lobby changes. Unsubscribed in _ExitTree, since the autoload outlives this screen.
        // LobbyChanged is a plain C# event on the GameSession autoload (Godot signals and C# events work the same
        // way from the reader's side: subscribe with +=, unsubscribe with -=).
        Session.LobbyChanged += Refresh;
        Refresh();
        _start.GrabFocus();
    }

    // _ExitTree runs when the node leaves the scene tree, for example when the game changes to another screen.
    // Unsubscribing here stops the long-lived autoload from calling into a screen that no longer exists.
    public override void _ExitTree() => Session.LobbyChanged -= Refresh;

    /// <summary>In a Steam game, the friends box sits on the right so anyone in the lobby can invite more.</summary>
    private void AddSteamInvites()
    {
        if (Session.SteamLobbyId == 0) return;
        AddChild(new SteamInvitePanel(Session.SteamLobbyId) { Position = new Vector2(300, 16) });
    }

    private Control HostOptions()
    {
        // A GridContainer places its children in rows of Columns cells: here label, control, label, control.
        var grid = new GridContainer { Columns = 2 };
        grid.AddChild(Ui.Label("Vote timer", Ui.Normal));
        // An OptionButton is a drop-down list. Each item has a label and an id (here the seconds).
        _timer = new OptionButton();
        foreach (var seconds in Tuning.Data.Ints("story.voteTimerOptions")) _timer.AddItem(seconds == 0 ? "Off" : $"{seconds} s", seconds);
        _timer.ItemSelected += _ => SetOption(() => Lobby.VoteTimerSeconds = _timer.GetSelectedId());
        grid.AddChild(_timer);
        grid.AddChild(Ui.Label("Seed (debug)", Ui.Normal));
        // A LineEdit is a one-line text box; TextChanged is its signal for every edit.
        // FocusMode.Click: only a mouse click puts the cursor in the box. Otherwise moving through the menu with
        // WASD would land in it and the next W or J would be typed as text.
        _seed = new LineEdit
        {
            PlaceholderText = "blank = random", Text = Lobby.Seed, CustomMinimumSize = new Vector2(140, 0),
            FocusMode = FocusModeEnum.Click,
        };
        _seed.TextChanged += text => SetOption(() => Lobby.Seed = text.Trim());
        grid.AddChild(_seed);
        return grid;
    }

    /// <summary>Host only: change an option, then share the lobby so everyone sees it.</summary>
    private static void SetOption(System.Action change)
    {
        if (!Session.IsHost) return;
        change();
        Session.ShareLobby();
    }

    private Control Buttons()
    {
        // HBoxContainer: like VBoxContainer but left to right.
        var row = new HBoxContainer();
        _start = Ui.Button("Choose classes");
        _start.Pressed += () => Session.OpenForEveryone(Screens.ClassSelect);
        row.AddChild(_start);
        var back = Ui.Button(Session.IsOnline ? "Leave" : "Back");
        back.Pressed += Leave;
        row.AddChild(back);
        return row;
    }

    private static void Leave() => Session.BackToMenu("");

    /// <summary>Redraws the player list and enables what the local player may change.</summary>
    public void Refresh()
    {
        foreach (var child in _playerList.GetChildren()) child.QueueFree();
        foreach (var player in Lobby.Players)
        {
            string tags = (player.IsHost ? "  (host)" : "") + (player.PlayerId == Session.LocalPlayerId ? "  (you)" : "");
            _playerList.AddChild(Ui.Label(player.Name + tags, Ui.Normal));
        }
        bool host = Session.IsHost;
        _timer.Disabled = !host || !Session.IsOnline;
        _seed.Editable = host;
        if (!host) _seed.Text = Lobby.Seed;
        _start.Disabled = !host;
        _timer.Select(_timer.GetItemIndex(Lobby.VoteTimerSeconds));
        _hint.Text = Hint(host);
    }

    private static string Hint(bool host)
    {
        if (!Session.IsOnline) return "";
        if (!host) return "Waiting for the host to choose classes...";
        if (Session.SteamLobbyId != 0) return $"{Lobby.Players.Count}/{LobbyState.MaxPlayers} players. Invite friends on the right.";
        // IP is Godot's networking helper; this lists this computer's own network addresses (dropping the IPv6 ones,
        // which have no dots), so the host can tell friends on the same network what to type.
        var addresses = IP.GetLocalAddresses().Where(a => a.Contains('.') && !a.StartsWith("127.")).Take(2);
        return $"{Lobby.Players.Count}/{LobbyState.MaxPlayers} players. Others join with: {string.Join(" or ", addresses.Append("127.0.0.1"))}";
    }

    // "ui_cancel" (Esc) and "ui_accept" (Enter, Space) are input actions Godot defines for every project.
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) Leave();
    }
}
