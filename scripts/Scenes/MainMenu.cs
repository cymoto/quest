using System;
using Godot;
using Quest.Core;
using Quest.Autoload;
using Quest.Combat;
using Quest.Net.Steam;
using Quest.UI;
using Quest.UI.Combat;
using Quest.UI.Combat.Hud;
using Quest.UI.Menu;

namespace Quest.Scenes;

/// <summary>
/// Main menu. Each button is one line in AddButtons; Settings comes in a later milestone.
/// This is the game's main scene (set in project.godot), so it is the first screen you see on F5.
/// Control is Godot's base type for UI nodes: anything with a rectangle on screen that can take mouse and keyboard focus.
///
/// For testing several windows on one PC, the command line can skip the menu:
///   -- --host          host a game and open the lobby
///   -- --join [ip]     join a game (127.0.0.1 when no address is given)
///   -- --fight KEY     straight into a quick fight from tuning.json "fights" (test, mixedTest, fight2...)
/// Steam adds "+connect_lobby ID" itself when a friend's invite starts the game; the menu then joins that lobby.
/// In the editor, Debug > Customize Run Instances can start several windows with different arguments.
/// </summary>
public partial class MainMenu : Control
{
    private const string DefaultAddress = "127.0.0.1";
    // static: survives the scene being freed and rebuilt, so coming back to the menu doesn't re-run --host or --join.
    private static bool _commandLineUsed;

    private VBoxContainer _buttons;
    private LineEdit _address;
    private Label _message;

    private static GameSession Session => GameSession.Instance;

    // _Ready runs once when the node and all its children have entered the scene tree. It's where a screen
    // builds itself. (A node's constructor runs too early: it isn't in the tree yet.)
    public override void _Ready()
    {
        // Anchors pin a Control's edges to its parent; FullRect makes this screen fill the whole window.
        SetAnchorsPreset(LayoutPreset.FullRect);
        // The castle at dusk behind everything: added first, so everything added after draws on top of it.
        AddChild(new MenuBackdrop());
        var title = Ui.Label("Quest", Ui.Title * 2, Ui.Accent);
        title.Position = new Vector2(30, 24);
        // A dark outline around each letter keeps the title readable while clouds drift behind it.
        title.AddThemeColorOverride("font_outline_color", Ui.Background);
        title.AddThemeConstantOverride("outline_size", 4);
        AddChild(title);
        // A VBoxContainer stacks its children vertically, so buttons need no positions of their own.
        _buttons = new VBoxContainer { CustomMinimumSize = new Vector2(160, 0) };
        // A PanelContainer draws the theme's panel box (black with a teal border) and sizes itself to fit
        // its one child, here the column of buttons.
        var frame = new PanelContainer { Position = new Vector2(26, 76) };
        AddChild(frame);
        frame.AddChild(_buttons);
        AddButtons();
        AddMessage();
        // Keyboard focus on the first button, so arrow keys and Enter work without a mouse.
        _buttons.GetChild<Button>(0).GrabFocus();
        UseCommandLineOnce();
    }

    private void AddButtons()
    {
        AddButton("Play solo", PlaySolo);
        AddSteamButton();
        AddButton("Host game", HostGame);
        AddJoinRow();
        AddButton("Quick fight", () => StartQuickFight("test"));
        AddButton("Mixed test fight", () => StartQuickFight("mixedTest"));
        AddButton("New enemies test", () => StartQuickFight("mixedTest2"));
        AddBossTestRow();
        AddButton("Sprite gallery", () => Go(Screens.Gallery));
        AddButton("Quit", () => GetTree().Quit());
    }

    private void AddButton(string text, Action onPressed)
    {
        var button = Ui.Button(text);
        // Pressed is a *signal*: Godot's name for an event a node sends out. In C# you connect to it with +=.
        button.Pressed += onPressed;
        _buttons.AddChild(button);
    }

    /// <summary>
    /// "Host on Steam": makes a Steam lobby your friends can join from your invite. Friends never need a join
    /// button: accepting the invite in Steam brings them in. Greyed out when Steam isn't open.
    /// </summary>
    private void AddSteamButton()
    {
        var button = Ui.Button(Session.CanUseSteam ? "Host on Steam" : "Host on Steam (Steam isn't running)");
        button.Disabled = !Session.CanUseSteam;
        button.Pressed += HostOnSteam;
        _buttons.AddChild(button);
    }

    private void HostOnSteam()
    {
        _message.Text = "Making a Steam lobby...";
        Session.HostOnSteam();
    }

    /// <summary>"Join game" with the host's address beside it (LAN, or the same computer).</summary>
    private void AddJoinRow()
    {
        // An HBoxContainer lays its children out left to right.
        var row = new HBoxContainer();
        var join = Ui.Button("Join game");
        join.Pressed += () => JoinGame(_address.Text.Trim());
        row.AddChild(join);
        // A LineEdit is Godot's one-line text box.
        _address = new LineEdit { Text = DefaultAddress, CustomMinimumSize = new Vector2(90, 0) };
        _address.AddThemeFontSizeOverride("font_size", Ui.Normal);
        row.AddChild(_address);
        _buttons.AddChild(row);
    }

    /// <summary>
    /// "Boss:" then one small button per boss fight listed in tuning.json fights.bossTest, so each new boss can
    /// be tried at once with all four heroes. The buttons sit in an HBoxContainer, so left and right
    /// (or A and D) move focus between them.
    /// </summary>
    private void AddBossTestRow()
    {
        var row = new HBoxContainer();
        row.AddChild(Ui.Label("Boss:", Ui.Normal, Ui.Accent));
        foreach (var fightKey in Tuning.Data.Strs("fights.bossTest.fights"))
        {
            var button = Ui.Button(HudText.BossTestName(fightKey));
            button.Pressed += () => StartQuickFight(fightKey);
            row.AddChild(button);
        }
        _buttons.AddChild(row);
    }

    /// <summary>Shows why we came back here (the host left, a join failed...), then clears it.</summary>
    private void AddMessage()
    {
        _message = Ui.Label(Session.MenuMessage, Ui.Normal, Ui.Bad);
        // Right of the button column, near the bottom: the column is tall enough to cover anything below it.
        _message.Position = new Vector2(206, 240);
        AddChild(_message);
        Session.MenuMessage = "";
    }

    private void PlaySolo()
    {
        Session.StartSolo();
        Go(Screens.Lobby);
    }

    private void HostGame()
    {
        if (Session.HostGame()) Go(Screens.Lobby);
        else _message.Text = $"Could not host (is port {NetSession.Port} in use?).";
    }

    /// <summary>The lobby opens when the host accepts us (GameSession), or a message comes back here.</summary>
    private void JoinGame(string address)
    {
        if (string.IsNullOrEmpty(address)) address = DefaultAddress;
        _message.Text = Session.JoinGame(address) ? $"Joining {address}..." : $"Could not join {address}.";
    }

    /// <summary>
    /// Straight into combat with all four heroes and a test fight from tuning.json: no lobby, no story.
    /// "mixedTest" sends one of every enemy kind (PLAN.md section 6.3).
    /// </summary>
    private void StartQuickFight(string fightKey)
    {
        var setup = DebugFightTools.QuickSetup(fightKey);
        setup.Scenery = CommandLineScenery();
        FightLauncher.Prepare(setup, null);
        Go(Screens.Combat);
    }

    /// <summary>Handles --host and --join the first time the menu opens.</summary>
    private void UseCommandLineOnce()
    {
        if (_commandLineUsed) return;
        _commandLineUsed = true;
        // OS.GetCmdlineArgs is every argument the game was started with. Steam starts the game with
        // "+connect_lobby <id>" when a friend accepts an invite, and those come before any "--".
        ulong steamLobby = SteamLobbyFlow.LobbyFromCommandLine(OS.GetCmdlineArgs());
        if (steamLobby != 0) { JoinSteamLobby(steamLobby); return; }
        // OS.GetCmdlineUserArgs returns the arguments after "--" on the command line.
        var args = OS.GetCmdlineUserArgs();
        int join = Array.IndexOf(args, "--join");
        int fight = Array.IndexOf(args, "--fight");
        // The scene can't be changed while _Ready is still running, so CallDeferred waits until the end of the frame.
        // Callable.From wraps a C# lambda so Godot can call it; MethodName.HostGame names one of our own methods.
        if (fight >= 0 && fight + 1 < args.Length) Callable.From(() => StartQuickFight(args[fight + 1])).CallDeferred();
        else if (Array.IndexOf(args, "--host") >= 0) CallDeferred(MethodName.HostGame);
        else if (join >= 0) JoinGame(join + 1 < args.Length && !args[join + 1].StartsWith("--") ? args[join + 1] : DefaultAddress);
    }

    private void JoinSteamLobby(ulong lobbyId)
    {
        _message.Text = "Joining your friend's game on Steam...";
        Session.JoinOnSteam(lobbyId);
    }

    /// <summary>--scenery forest/night picks a quick fight's background (default: the day field).</summary>
    private static Scenery CommandLineScenery()
    {
        var args = OS.GetCmdlineUserArgs();
        int at = Array.IndexOf(args, "--scenery");
        return at >= 0 && at + 1 < args.Length ? Scenery.Parse(args[at + 1]) : Scenery.Default;
    }

    // GetTree() is the SceneTree: the object that runs the game loop and holds the current scene.
    private void Go(string scene) => GetTree().ChangeSceneToFile(scene);
}
