using System;
using Godot;
using Quest.Core;
using Quest.Net;
using Quest.Scenes;

namespace Quest.Autoload;

/// <summary>
/// Autoload: who is playing. The lobby rules (joining, refusals, class picks, locking in, players leaving)
/// live in LobbySync, plain C# that is unit tested; this node opens connections for it and turns what it
/// reports into screen changes. In solo there is one player, who is also the host.
/// An autoload (created once at startup, kept across scene changes; see Tuning.cs) because the group must
/// outlive the Lobby and Class Select screens.
/// </summary>
public partial class GameSession : Node
{
    public const int SoloPlayerId = NetHub.HostId;

    public static GameSession Instance { get; private set; }

    /// <summary>The lobby over the network. RunState wires it to the run (CoopWiring).</summary>
    public LobbySync Sync { get; private set; }

    public LobbyState Lobby => Sync.Lobby;
    public int LocalPlayerId => Sync.LocalPlayerId;
    public bool IsOnline => Sync.IsOnline;
    public bool IsHost => Sync.IsHost;
    public LobbyPlayer LocalPlayer => Sync.LocalPlayer;

    /// <summary>A line for the main menu, e.g. "The host left the game."</summary>
    public string MenuMessage { get; set; } = "";

    /// <summary>Raised whenever the lobby changes, so open screens can redraw.</summary>
    public event Action LobbyChanged;

    private static NetSession Net => NetSession.Instance;

    // Godot creates the autoload node itself, so we keep a static reference to it when it enters the tree.
    // Any script can then write GameSession.Instance (a simple singleton). NetSession is earlier in the
    // autoload list, so its hub already exists here.
    public override void _EnterTree()
    {
        Instance = this;
        Sync = new LobbySync(Net.Hub);
        Sync.LobbyChanged += () => LobbyChanged?.Invoke();
        Sync.Accepted += () => ChangeScene(Screens.Lobby);
        Sync.ScreenOpened += OnScreenOpened;
        Sync.Ended += ShowMenu;
        // An event can have several subscribers; both run, in the order they were added.
        Sync.Ended += _ => Net.SteamLobby?.Leave();
        ListenToSteam(Net.SteamLobby);
    }

    // _Process runs every frame: keeps the Steam lobby closed to new friends while a run is under way.
    public override void _Process(double delta) => Net.SteamLobby?.KeepJoinable(Sync.RunInProgress());

    // ---- starting a group ----

    /// <summary>A fresh one-player group: you are the host and there is no vote timer.</summary>
    public void StartSolo() => Sync.StartSolo();

    /// <summary>Opens a game on this machine and waits in the lobby for others. False if the port is taken.</summary>
    public bool HostGame()
    {
        var transport = Net.OpenHost();
        if (transport == null) return false;
        Sync.HostGame(transport, MyName);
        return true;
    }

    /// <summary>Connects to a host; the lobby screen opens once the host accepts.</summary>
    public bool JoinGame(string address)
    {
        var transport = Net.OpenJoin(address);
        if (transport == null) return false;
        Sync.JoinGame(transport, MyName);
        return true;
    }

    // ---- playing over Steam ----

    /// <summary>The Steam name to show in the lobby; blank without Steam, which means "Host" or "Player N".</summary>
    private static string MyName => SteamService.Instance?.MyName ?? "";

    /// <summary>False when Steam isn't running (the Steam buttons are then greyed out).</summary>
    public bool CanUseSteam => Net.SteamLobby != null;

    /// <summary>The Steam lobby we're in (0 when none): the lobby screen invites friends to it.</summary>
    public ulong SteamLobbyId => Net.SteamLobby?.LobbyId ?? 0;

    /// <summary>Makes a friends-only Steam lobby; the lobby screen opens once Steam has made it.</summary>
    public void HostOnSteam() => Net.SteamLobby?.Host(LobbyState.MaxPlayers);

    /// <summary>Joins a friend's Steam lobby (from an invite); the lobby screen opens once their game lets us in.</summary>
    public void JoinOnSteam(ulong lobbyId)
    {
        if (!CanUseSteam || lobbyId == 0) return;
        if (IsOnline) Sync.End("");
        Log.Info($"Steam: joining lobby {lobbyId}...");
        Net.SteamLobby.Join(lobbyId);
    }

    private void ListenToSteam(Quest.Net.Steam.SteamLobbyFlow steam)
    {
        if (steam == null) return;
        steam.HostReady += transport =>
        {
            Sync.HostGame(transport, MyName);
            ChangeScene(Screens.Lobby);
        };
        steam.JoinReady += transport => Sync.JoinGame(transport, MyName);
        steam.Failed += ShowMenu;
        // Accepting a friend's invite in Steam (or "Join game" in the friends list) while the game is open.
        steam.JoinRequested += JoinOnSteam;
    }

    // ---- requests from this player (the host decides) ----

    public void Pick(string classKey) => Sync.Pick(classKey);
    public void LockIn() => Sync.LockIn();

    /// <summary>Host only: sends the lobby to everyone after changing options or picks.</summary>
    public void ShareLobby() => Sync.ShareLobby();

    /// <summary>Host only: opens a screen on every machine.</summary>
    public void OpenForEveryone(string scene) => Sync.OpenForEveryone(scene);

    /// <summary>Drops the connection and the run, and shows the main menu with a message.</summary>
    public void BackToMenu(string message) => Sync.End(message);

    // ---- what the lobby reports ----

    /// <summary>The host opened a screen. Going back to the lobby ends the run.</summary>
    private void OnScreenOpened(string scene)
    {
        if (scene == Screens.Lobby) RunState.Instance.EndRun();
        ChangeScene(scene);
    }

    /// <summary>Offline again (we left, were refused, or lost the host): back to the menu with the reason.</summary>
    private void ShowMenu(string message)
    {
        MenuMessage = message;
        if (message != "") Log.Info(message);
        ChangeScene(Screens.MainMenu);
    }

    // Frees the current screen's scene and loads the new one (at the end of this frame, not instantly).
    private void ChangeScene(string scene) => GetTree().ChangeSceneToFile(scene);
}
