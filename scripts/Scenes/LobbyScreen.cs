using Godot;
using Quest.Autoload;
using Quest.Core;
using Quest.UI;

namespace Quest.Scenes;

/// <summary>
/// The lobby: the player list, the host's options (vote timer, a seed for debugging) and Start for the host.
/// Start goes to class select. Online play fills the player list from the network (milestone 7).
/// The lobby data lives in the GameSession autoload, not here: this screen is a scene and is freed when
/// you leave it, while the group must last the whole session.
/// </summary>
public partial class LobbyScreen : Control
{
    private VBoxContainer _playerList;
    private LineEdit _seed;
    private OptionButton _timer;
    private Button _start;

    private static GameSession Session => GameSession.Instance;
    private LobbyState Lobby => Session.Lobby;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor: make a solo group so the screen works.
        if (Session.Lobby.Players.Count == 0) Session.StartSolo();
        AddChild(Ui.Backdrop());
        var column = new VBoxContainer { Position = new Vector2(24, 16), CustomMinimumSize = new Vector2(300, 0) };
        AddChild(column);
        column.AddChild(Ui.Label(Session.IsOnline ? "Lobby" : "Solo run", Ui.Title, Ui.Gold));
        _playerList = new VBoxContainer();
        column.AddChild(_playerList);
        column.AddChild(HostOptions());
        column.AddChild(Buttons());
        Refresh();
    }

    private Control HostOptions()
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddChild(Ui.Label("Vote timer", Ui.Normal));
        // An OptionButton is a drop-down list. Each item has a label and an id (here the seconds).
        _timer = new OptionButton();
        foreach (var seconds in Tuning.Data.Ints("story.voteTimerOptions")) _timer.AddItem(seconds == 0 ? "Off" : $"{seconds} s", seconds);
        _timer.ItemSelected += _ => Lobby.VoteTimerSeconds = _timer.GetSelectedId();
        grid.AddChild(_timer);
        grid.AddChild(Ui.Label("Seed (debug)", Ui.Normal));
        // A LineEdit is a one-line text box; TextChanged is its signal for every edit.
        _seed = new LineEdit { PlaceholderText = "blank = random", Text = Lobby.Seed, CustomMinimumSize = new Vector2(140, 0) };
        _seed.TextChanged += text => Lobby.Seed = text.Trim();
        grid.AddChild(_seed);
        return grid;
    }

    private Control Buttons()
    {
        var row = new HBoxContainer();
        _start = Ui.Button("Choose classes", Ui.Large);
        _start.Pressed += () => GetTree().ChangeSceneToFile(Screens.ClassSelect);
        row.AddChild(_start);
        var back = Ui.Button("Back", Ui.Large);
        back.Pressed += () => GetTree().ChangeSceneToFile(Screens.MainMenu);
        row.AddChild(back);
        return row;
    }

    /// <summary>Redraws the player list and enables what the local player may change.</summary>
    public void Refresh()
    {
        foreach (var child in _playerList.GetChildren()) child.QueueFree();
        foreach (var player in Lobby.Players)
            _playerList.AddChild(Ui.Label($"{player.Name}{(player.IsHost ? "  (host)" : "")}", Ui.Normal));
        bool host = Session.IsHost;
        _timer.Disabled = !host || !Session.IsOnline;
        _seed.Editable = host;
        _start.Disabled = !host;
        _timer.Select(_timer.GetItemIndex(Lobby.VoteTimerSeconds));
    }

    // "ui_cancel" (Esc) and "ui_accept" (Enter, Space) are input actions Godot defines for every project.
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) GetTree().ChangeSceneToFile(Screens.MainMenu);
    }
}
