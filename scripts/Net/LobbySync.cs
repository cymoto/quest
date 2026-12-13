using System;
using System.Linq;
using Quest.Core;

namespace Quest.Net;

/// <summary>
/// The lobby over the network (PLAN.md sections 11 and 12): who is in the group, their class picks and the
/// host's options. Clients ask (hello, pick, lock) and the host decides, then sends the whole lobby to
/// everyone. In solo the same calls run on this machine alone.
/// </summary>
public sealed class LobbySync
{
    public const string FullMessage = "The game is full.";
    public const string RunStartedMessage = "The run has already started.";
    public const string HostLeftMessage = "The host left the game.";
    public const string NoHostMessage = "Could not connect to the host.";

    private readonly NetHub _hub;
    private bool _accepted;

    public LobbySync(NetHub hub)
    {
        _hub = hub;
        _hub.OnRequest<string>(NetMessages.Hello, (from, _) => OnHello(from));
        _hub.OnRequest<string>(NetMessages.Pick, (from, classKey) => ShareIf(Lobby.TryPick(from, classKey)));
        _hub.OnRequest<object>(NetMessages.Lock, (from, _) => ShareIf(Lobby.TryLock(from)));
        _hub.On<string>(NetMessages.Refused, (_, reason) => End($"Could not join: {reason}"));
        _hub.On<LobbyState>(NetMessages.Lobby, (_, lobby) => OnLobby(lobby));
        _hub.On<string>(NetMessages.Screen, (_, screen) => ScreenOpened?.Invoke(screen));
        _hub.ConnectedToHost += () => _hub.ToHost(NetMessages.Hello, "");
        _hub.ConnectionFailed += () => End(NoHostMessage);
        _hub.HostLost += () => End(HostLeftMessage);
        _hub.PeerLeft += OnPeerLeft;
    }

    public LobbyState Lobby { get; private set; } = new();
    public int LocalPlayerId => _hub.MyId;
    public bool IsOnline => _hub.IsOnline;
    public bool IsHost => _hub.IsHost;
    public LobbyPlayer LocalPlayer => Lobby.Player(LocalPlayerId);

    /// <summary>Host: asked before letting anyone in. Nobody joins a run already under way.</summary>
    public Func<bool> RunInProgress { get; set; } = () => false;

    /// <summary>The lobby changed (a join, a pick, an option), so open screens can redraw.</summary>
    public event Action LobbyChanged;
    /// <summary>Client: the host let us in (the first lobby arrived).</summary>
    public event Action Accepted;
    /// <summary>The host opened this screen for everyone.</summary>
    public event Action<string> ScreenOpened;
    /// <summary>This machine is offline again, with a line for the main menu (refused, host left...).</summary>
    public event Action<string> Ended;
    /// <summary>Host: a player's connection ended; their hero leaves the run too.</summary>
    public event Action<int> PlayerDropped;

    // ---- starting a group ----

    /// <summary>A fresh one-player group: you are the host and there is no vote timer.</summary>
    public void StartSolo()
    {
        _hub.Leave();
        Lobby = new LobbyState { VoteTimerSeconds = 0 };
        Lobby.Add(NetHub.HostId, "You", isHost: true);
    }

    /// <summary>Opens a game on this transport and waits for others.</summary>
    public void HostGame(INetTransport transport)
    {
        _hub.HostWith(transport);
        Lobby = new LobbyState();
        Lobby.Add(NetHub.HostId, "Host", isHost: true);
    }

    /// <summary>Starts joining; Accepted follows when the host lets us in, or Ended when it doesn't.</summary>
    public void JoinGame(INetTransport transport)
    {
        Lobby = new LobbyState();
        _accepted = false;
        _hub.JoinWith(transport);
    }

    /// <summary>Goes offline and reports why (also used when this player leaves on purpose).</summary>
    public void End(string message)
    {
        _hub.Leave();
        Ended?.Invoke(message);
    }

    // ---- requests from this player (the host decides) ----

    public void Pick(string classKey) => _hub.ToHost(NetMessages.Pick, classKey);
    public void LockIn() => _hub.ToHost(NetMessages.Lock);

    /// <summary>Host only: sends the lobby to everyone after changing options or picks.</summary>
    public void ShareLobby()
    {
        if (IsHost) _hub.ToEveryone(NetMessages.Lobby, Lobby);
    }

    /// <summary>Host only: opens a screen on every machine.</summary>
    public void OpenForEveryone(string screen)
    {
        if (IsHost) _hub.ToEveryone(NetMessages.Screen, screen);
    }

    // ---- the host's side ----

    /// <summary>A client asks to join. Too late (run started) or too many: refuse and drop them.</summary>
    private void OnHello(int from)
    {
        if (from == _hub.MyId || Lobby.Player(from) != null) { ShareLobby(); return; }
        string refusal = RefusalFor();
        if (refusal != null) { Refuse(from, refusal); return; }
        Lobby.Add(from, FreePlayerName(), isHost: false);
        ShareLobby();
    }

    private string RefusalFor() => RunInProgress() ? RunStartedMessage : Lobby.IsFull ? FullMessage : null;

    private void Refuse(int peerId, string reason)
    {
        _hub.ToPeer(peerId, NetMessages.Refused, reason);
        _hub.Kick(peerId);
    }

    /// <summary>"Player 2" to "Player 4": the lowest number nobody in the lobby has.</summary>
    private string FreePlayerName()
    {
        int number = 2;
        while (Lobby.Players.Any(p => p.Name == $"Player {number}")) number++;
        return $"Player {number}";
    }

    private void ShareIf(bool changed)
    {
        if (changed) ShareLobby();
    }

    private void OnPeerLeft(int peerId)
    {
        if (Lobby.Player(peerId) == null) return;
        Log.Info($"{Lobby.Player(peerId).Name} left.");
        Lobby.Remove(peerId);
        ShareLobby();
        PlayerDropped?.Invoke(peerId);
    }

    // ---- every machine ----

    /// <summary>The host's lobby arrived. On a client the first one means we are in.</summary>
    private void OnLobby(LobbyState lobby)
    {
        if (!IsHost) Lobby = lobby;
        LobbyChanged?.Invoke();
        if (IsHost || _accepted) return;
        _accepted = true;
        Accepted?.Invoke();
    }
}
