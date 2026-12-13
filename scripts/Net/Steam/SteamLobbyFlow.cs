using System;
using System.Collections.Generic;
using Quest.Core;

namespace Quest.Net.Steam;

/// <summary>
/// How friends find each other on Steam. The host makes a friends-only Steam lobby and writes its own Steam id
/// in it; a friend who joins the lobby (from an invite or the Steam friends list) reads that id and connects.
/// Once connected, the game's own lobby (LobbySync) takes over; the Steam lobby only stays so more friends can
/// find the game, and stops taking them while a run is under way.
/// </summary>
public sealed class SteamLobbyFlow
{
    public const string HostKey = "host";
    public const string HostFailedMessage = "Could not make a Steam lobby.";
    public const string JoinFailedMessage = "Could not join the Steam lobby.";
    private const string ConnectLobbyArgument = "+connect_lobby";

    private readonly ISteamLobbies _lobbies;
    private readonly ISteamSockets _sockets;
    private bool _hosting;
    private bool _joinable = true;

    public SteamLobbyFlow(ISteamLobbies lobbies, ISteamSockets sockets)
    {
        _lobbies = lobbies;
        _sockets = sockets;
    }

    /// <summary>The Steam lobby we are in, or 0.</summary>
    public ulong LobbyId { get; private set; }

    /// <summary>Hosting: the lobby is up, so here is the transport to host the game on.</summary>
    public event Action<INetTransport> HostReady;
    /// <summary>Joining: we're in the lobby, so here is a transport connecting to its host.</summary>
    public event Action<INetTransport> JoinReady;
    /// <summary>Making or joining a lobby went wrong, with a line for the main menu.</summary>
    public event Action<string> Failed;
    /// <summary>The player chose a friend's lobby in Steam (an invite or "Join game"); join it when free to.</summary>
    public event Action<ulong> JoinRequested;

    // ---- what the player does ----

    public void Host(int seats)
    {
        Leave();
        _hosting = true;
        _lobbies.Create(seats);
    }

    public void Join(ulong lobbyId)
    {
        Leave();
        LobbyId = lobbyId;
        _lobbies.Join(lobbyId);
    }

    public void Leave()
    {
        if (LobbyId != 0) _lobbies.Leave(LobbyId);
        LobbyId = 0;
        _hosting = false;
        _joinable = true;
    }

    /// <summary>Host: called every frame; tells Steam only when the run starts or stops.</summary>
    public void KeepJoinable(bool runInProgress)
    {
        if (!_hosting || LobbyId == 0 || _joinable == !runInProgress) return;
        _joinable = !runInProgress;
        _lobbies.SetJoinable(LobbyId, _joinable);
    }

    // ---- what Steam reports ----

    /// <summary>Handles what Steam reported since the last call. Call once a frame.</summary>
    public void Poll()
    {
        foreach (var lobbyEvent in _lobbies.TakeEvents()) Handle(lobbyEvent);
    }

    private void Handle(SteamLobbyEvent lobbyEvent)
    {
        switch (lobbyEvent.Kind)
        {
            case SteamLobbyEventKind.Created: OnCreated(lobbyEvent.LobbyId); break;
            case SteamLobbyEventKind.CreateFailed: Fail(HostFailedMessage); break;
            case SteamLobbyEventKind.Entered: OnEntered(lobbyEvent.LobbyId); break;
            case SteamLobbyEventKind.EnterFailed: Fail(JoinFailedMessage); break;
            case SteamLobbyEventKind.JoinRequested: JoinRequested?.Invoke(lobbyEvent.LobbyId); break;
        }
    }

    private void OnCreated(ulong lobbyId)
    {
        if (!_hosting) return;
        LobbyId = lobbyId;
        _lobbies.SetData(lobbyId, HostKey, _sockets.MySteamId.ToString());
        Log.Info($"Steam: made lobby {lobbyId}.");
        HostReady?.Invoke(SteamTransport.Host(_sockets));
    }

    /// <summary>Steam also says "entered" to the lobby's creator; only a guest connects from here.</summary>
    private void OnEntered(ulong lobbyId)
    {
        if (_hosting || lobbyId != LobbyId) return;
        ulong host = HostOf(lobbyId);
        if (host == 0 || host == _sockets.MySteamId) { Fail(JoinFailedMessage); return; }
        Log.Info($"Steam: in lobby {lobbyId}, connecting to its host.");
        JoinReady?.Invoke(SteamTransport.Join(_sockets, host));
    }

    private ulong HostOf(ulong lobbyId) =>
        ulong.TryParse(_lobbies.GetData(lobbyId, HostKey), out ulong host) ? host : 0;

    private void Fail(string message)
    {
        Log.Warn($"Steam: {message}");
        Leave();
        Failed?.Invoke(message);
    }

    /// <summary>
    /// Steam starts the game with "+connect_lobby &lt;id&gt;" when the player accepts an invite while the game
    /// isn't running. Returns that lobby, or 0.
    /// </summary>
    public static ulong LobbyFromCommandLine(IReadOnlyList<string> args)
    {
        for (int i = 0; i + 1 < args.Count; i++)
            if (args[i] == ConnectLobbyArgument && ulong.TryParse(args[i + 1], out ulong lobby)) return lobby;
        return 0;
    }
}
