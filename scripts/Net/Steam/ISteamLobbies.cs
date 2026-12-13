using System.Collections.Generic;

namespace Quest.Net.Steam;

/// <summary>What happened with a Steam lobby.</summary>
public enum SteamLobbyEventKind
{
    /// <summary>Our new lobby exists (LobbyId is it).</summary>
    Created,
    /// <summary>Steam could not make the lobby.</summary>
    CreateFailed,
    /// <summary>We are in the lobby (Steam also sends this to whoever created it).</summary>
    Entered,
    /// <summary>We could not get in (full, gone, or not allowed).</summary>
    EnterFailed,
    /// <summary>The player chose to join a friend's lobby from Steam (an invite or "Join game").</summary>
    JoinRequested,
}

/// <summary>One lobby event from Steam: what happened, and to which lobby.</summary>
public readonly record struct SteamLobbyEvent(SteamLobbyEventKind Kind, ulong LobbyId);

/// <summary>
/// The few Steam Matchmaking calls the game needs. A Steam lobby is a small shared notice board on Steam's
/// servers: friends can see it, be invited to it and join it, and it holds a few key/value strings. We use it
/// only so friends can find the host; the game's own lobby (LobbySync) still decides who plays.
/// The game's adapter is scripts/Steam/SteamworksLobbies.cs; tests use a fake. Pull-based like ISteamSockets.
/// </summary>
public interface ISteamLobbies
{
    /// <summary>Makes a friends-only lobby with this many seats; Created or CreateFailed follows.</summary>
    void Create(int seats);

    /// <summary>Asks to enter a lobby; Entered or EnterFailed follows.</summary>
    void Join(ulong lobbyId);

    void Leave(ulong lobbyId);

    /// <summary>Lobby owner only: writes a value everyone in or joining the lobby can read.</summary>
    void SetData(ulong lobbyId, string key, string value);

    /// <summary>A value from the lobby, or empty when it has none.</summary>
    string GetData(ulong lobbyId, string key);

    /// <summary>Lobby owner only: whether friends may still join.</summary>
    void SetJoinable(ulong lobbyId, bool joinable);

    /// <summary>What happened since the last call, oldest first.</summary>
    IReadOnlyList<SteamLobbyEvent> TakeEvents();
}
