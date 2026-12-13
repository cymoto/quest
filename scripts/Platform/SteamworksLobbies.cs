using System;
using System.Collections.Generic;
using Quest.Net.Steam;
using Steamworks;

namespace Quest.Platform;

/// <summary>
/// ISteamLobbies on the real Steam, through Steamworks.NET's SteamMatchmaking. SteamLobbyFlow (unit tested)
/// makes the decisions; this class only translates calls and writes down what Steam reports.
///
/// Steam ideas used here:
/// - A CallResult is the answer to one particular request (here "make a lobby"), delivered later from
///   SteamAPI.RunCallbacks. A Callback hears every report of one kind (here "entered a lobby" and
///   "the player wants to join a friend's lobby", which Steam sends when an invite is accepted or
///   "Join game" is picked in the friends list).
/// - A lobby is Steam's meeting room for players: it holds who's in, a few text key/value pairs (we store the
///   host's Steam id there) and invites. It carries no game traffic; that goes over SteamworksSockets.
/// - CSteamID wraps the 64-bit number Steam uses for players and lobbies alike.
/// </summary>
public sealed class SteamworksLobbies : ISteamLobbies, IDisposable
{
    private readonly List<SteamLobbyEvent> _events = new();
    // Kept in fields so they aren't garbage collected while Steam may still call them.
    private readonly CallResult<LobbyCreated_t> _created;
    private readonly Callback<LobbyEnter_t> _entered;
    private readonly Callback<GameLobbyJoinRequested_t> _joinRequested;

    public SteamworksLobbies()
    {
        _created = CallResult<LobbyCreated_t>.Create(OnCreated);
        _entered = Callback<LobbyEnter_t>.Create(OnEntered);
        _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
    }

    // CreateLobby returns a "call handle" at once; Set ties it to _created so OnCreated hears the answer later.
    // CreateLobby returns a "call handle" at once; Set ties it to _created so OnCreated hears the answer later.
    public void Create(int seats) => _created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, seats));
    public void Join(ulong lobbyId) => SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
    public void Leave(ulong lobbyId) => SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
    public void SetData(ulong lobbyId, string key, string value) => SteamMatchmaking.SetLobbyData(new CSteamID(lobbyId), key, value);
    public string GetData(ulong lobbyId, string key) => SteamMatchmaking.GetLobbyData(new CSteamID(lobbyId), key) ?? "";
    public void SetJoinable(ulong lobbyId, bool joinable) => SteamMatchmaking.SetLobbyJoinable(new CSteamID(lobbyId), joinable);

    public IReadOnlyList<SteamLobbyEvent> TakeEvents()
    {
        var taken = _events.ToArray();
        _events.Clear();
        return taken;
    }

    public void Dispose()
    {
        _created.Dispose();
        _entered.Dispose();
        _joinRequested.Dispose();
    }

    /// <summary>ioFailure means Steam's servers never answered.</summary>
    private void OnCreated(LobbyCreated_t result, bool ioFailure)
    {
        bool made = !ioFailure && result.m_eResult == EResult.k_EResultOK;
        Raise(made ? SteamLobbyEventKind.Created : SteamLobbyEventKind.CreateFailed, made ? result.m_ulSteamIDLobby : 0);
    }

    private void OnEntered(LobbyEnter_t entered)
    {
        bool success = entered.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess;
        Raise(success ? SteamLobbyEventKind.Entered : SteamLobbyEventKind.EnterFailed, entered.m_ulSteamIDLobby);
    }

    private void OnJoinRequested(GameLobbyJoinRequested_t request) =>
        Raise(SteamLobbyEventKind.JoinRequested, request.m_steamIDLobby.m_SteamID);

    private void Raise(SteamLobbyEventKind kind, ulong lobbyId) => _events.Add(new SteamLobbyEvent(kind, lobbyId));
}
