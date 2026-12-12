using System;
using Godot;
using Quest.Core;
using Quest.Scenes;

namespace Quest.Autoload;

/// <summary>
/// Autoload: who is playing. Holds the lobby (players, class picks, host options) and which player this
/// machine is, and handles the lobby's network messages: joining, class picks, locking in, and screen changes
/// the host makes for everyone. In solo there is one player, who is also the host.
/// An autoload (created once at startup, kept across scene changes; see Tuning.cs) because the group must
/// outlive the Lobby and Class Select screens.
/// </summary>
public partial class GameSession : Node
{
    public const int SoloPlayerId = NetSession.HostId;

    public static GameSession Instance { get; private set; }

    public LobbyState Lobby { get; private set; } = new();
    public int LocalPlayerId => Net.MyId;
    public bool IsOnline => Net.IsOnline;
    public bool IsHost => Net.IsHost;
    public LobbyPlayer LocalPlayer => Lobby.Player(LocalPlayerId);

    /// <summary>A line for the main menu, e.g. "The host left the game."</summary>
    public string MenuMessage { get; set; } = "";

    /// <summary>Raised whenever the lobby changes, so open screens can redraw.</summary>
    public event Action LobbyChanged;

    private static NetSession Net => NetSession.Instance;

    // Godot creates the autoload node itself, so we keep a static reference to it when it enters the tree.
    // Any script can then write GameSession.Instance (a simple singleton).
    public override void _EnterTree() => Instance = this;

    // _Ready runs after _EnterTree. NetSession is earlier in the autoload list, so it already exists here.
    public override void _Ready()
    {
        Net.On<string>(NetMessages.Hello, OnHello);
        Net.On<string>(NetMessages.Refused, OnRefused);
        Net.On<LobbyState>(NetMessages.Lobby, OnLobby);
        Net.On<string>(NetMessages.Pick, OnPick);
        Net.On<object>(NetMessages.Lock, (from, _) => { if (Lobby.TryLock(from)) ShareLobby(); });
        Net.On<string>(NetMessages.Screen, (_, scene) => OnScreen(scene));
        Net.ConnectedToHost += () => Net.ToHost(NetMessages.Hello, "");
        Net.ConnectionFailed += () => BackToMenu("Could not connect to the host.");
        Net.HostLost += () => BackToMenu("The host left the game.");
        Net.PeerLeft += OnPeerLeft;
    }

    // ---- starting a group ----

    /// <summary>A fresh one-player group: you are the host and there is no vote timer.</summary>
    public void StartSolo()
    {
        Net.Leave();
        Lobby = new LobbyState { VoteTimerSeconds = 0 };
        Lobby.Add(SoloPlayerId, "You", isHost: true);
    }

    /// <summary>Opens a game on this machine and waits in the lobby for others.</summary>
    public bool HostGame()
    {
        if (!Net.Host()) return false;
        Lobby = new LobbyState();
        Lobby.Add(NetSession.HostId, "Host", isHost: true);
        return true;
    }

    /// <summary>Connects to a host; the lobby screen opens once the host accepts.</summary>
    public bool JoinGame(string address)
    {
        Lobby = new LobbyState();
        return Net.Join(address);
    }

    // ---- requests from this player (the host decides) ----

    public void Pick(string classKey) => Net.ToHost(NetMessages.Pick, classKey);
    public void LockIn() => Net.ToHost(NetMessages.Lock);

    /// <summary>Host only: sends the lobby to everyone after changing options or picks.</summary>
    public void ShareLobby()
    {
        if (IsHost) Net.ToEveryone(NetMessages.Lobby, Lobby);
    }

    /// <summary>Host only: opens a screen on every machine.</summary>
    public void OpenForEveryone(string scene)
    {
        if (IsHost) Net.ToEveryone(NetMessages.Screen, scene);
    }

    // ---- message handlers ----

    /// <summary>Host: a client asks to join. Too late (run started) or too many: refuse.</summary>
    private void OnHello(int from, string _)
    {
        if (from == Net.MyId) return;
        string refusal = RunState.Instance.Run != null ? "The run has already started." : Lobby.IsFull ? "The game is full." : null;
        if (refusal != null) { Net.ToPeer(from, NetMessages.Refused, refusal); return; }
        Lobby.Add(from, $"Player {Lobby.Players.Count + 1}", isHost: false);
        ShareLobby();
    }

    /// <summary>Everyone: the host opened a screen. Going back to the lobby ends the run.</summary>
    private void OnScreen(string scene)
    {
        if (scene == Screens.Lobby) RunState.Instance.EndRun();
        ChangeScene(scene);
    }

    private void OnRefused(int _, string reason) => BackToMenu($"Could not join: {reason}");

    /// <summary>Everyone: the host's lobby. A client that just joined opens the lobby screen.</summary>
    private void OnLobby(int _, LobbyState lobby)
    {
        if (!IsHost) Lobby = lobby;
        LobbyChanged?.Invoke();
        if (GetTree().CurrentScene is MainMenu) ChangeScene(Screens.Lobby);
    }

    private void OnPick(int from, string classKey)
    {
        if (Lobby.TryPick(from, classKey)) ShareLobby();
    }

    /// <summary>Host: someone closed their game. Their hero leaves the run too (RunState).</summary>
    private void OnPeerLeft(int peerId)
    {
        if (!IsHost || Lobby.Player(peerId) == null) return;
        Log.Info($"{Lobby.Player(peerId).Name} left.");
        Lobby.Remove(peerId);
        ShareLobby();
        RunState.Instance.PlayerLeft(peerId);
    }

    /// <summary>Drops the connection and the run, and shows the main menu with a message.</summary>
    public void BackToMenu(string message)
    {
        Net.Leave();
        RunState.Instance.EndRun();
        MenuMessage = message;
        Log.Info(message);
        ChangeScene(Screens.MainMenu);
    }

    private void ChangeScene(string scene) => GetTree().ChangeSceneToFile(scene);
}
