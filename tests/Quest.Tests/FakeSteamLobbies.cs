using System.Collections.Generic;
using System.Linq;
using Quest.Net.Steam;

namespace Quest.Tests;

/// <summary>Steam's lobby servers, in memory: lobbies with seats, members, data and a joinable switch.</summary>
public sealed class FakeSteamLobbyServer
{
    /// <summary>One fake lobby: its seats, members, key/value data and whether others may join.</summary>
    public sealed class Lobby
    {
        public int Seats;
        public bool Joinable = true;
        public readonly List<ulong> Members = new();
        public readonly Dictionary<string, string> Data = new();
    }

    public Dictionary<ulong, Lobby> Lobbies { get; } = new();
    public bool FailCreates { get; set; }
    private ulong _nextId = 109775240000000001;

    internal ulong Add(int seats)
    {
        ulong id = _nextId++;
        Lobbies[id] = new Lobby { Seats = seats };
        return id;
    }
}

/// <summary>One machine's view of the FakeSteamLobbyServer.</summary>
public sealed class FakeSteamLobbies : ISteamLobbies
{
    private readonly FakeSteamLobbyServer _server;
    private readonly ulong _me;
    private readonly List<SteamLobbyEvent> _events = new();

    public FakeSteamLobbies(FakeSteamLobbyServer server, ulong mySteamId)
    {
        _server = server;
        _me = mySteamId;
    }

    public List<(ulong Lobby, bool Joinable)> JoinableChanges { get; } = new();

    public void Create(int seats)
    {
        if (_server.FailCreates) { Raise(SteamLobbyEventKind.CreateFailed, 0); return; }
        ulong id = _server.Add(seats);
        _server.Lobbies[id].Members.Add(_me);
        Raise(SteamLobbyEventKind.Created, id);
        Raise(SteamLobbyEventKind.Entered, id);
    }

    public void Join(ulong lobbyId)
    {
        var lobby = _server.Lobbies.GetValueOrDefault(lobbyId);
        bool canEnter = lobby != null && lobby.Joinable && lobby.Members.Count < lobby.Seats;
        if (canEnter) lobby.Members.Add(_me);
        Raise(canEnter ? SteamLobbyEventKind.Entered : SteamLobbyEventKind.EnterFailed, lobbyId);
    }

    public void Leave(ulong lobbyId) => _server.Lobbies.GetValueOrDefault(lobbyId)?.Members.Remove(_me);
    public void SetData(ulong lobbyId, string key, string value) => _server.Lobbies[lobbyId].Data[key] = value;
    public string GetData(ulong lobbyId, string key) => _server.Lobbies.GetValueOrDefault(lobbyId)?.Data.GetValueOrDefault(key) ?? "";

    public void SetJoinable(ulong lobbyId, bool joinable)
    {
        _server.Lobbies[lobbyId].Joinable = joinable;
        JoinableChanges.Add((lobbyId, joinable));
    }

    public IReadOnlyList<SteamLobbyEvent> TakeEvents()
    {
        var taken = _events.ToList();
        _events.Clear();
        return taken;
    }

    /// <summary>Plays the player accepting an invite to this lobby in Steam.</summary>
    public void AcceptInvite(ulong lobbyId) => Raise(SteamLobbyEventKind.JoinRequested, lobbyId);

    private void Raise(SteamLobbyEventKind kind, ulong lobby) => _events.Add(new(kind, lobby));
}
