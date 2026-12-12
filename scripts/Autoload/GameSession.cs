using Godot;
using Quest.Core;

namespace Quest.Autoload;

/// <summary>
/// Autoload: who is playing. Holds the lobby (players, class picks, host options) and which player this
/// machine is. In solo there is one player, who is also the host.
/// An autoload (created once at startup, kept across scene changes; see Tuning.cs) because the group must
/// outlive the Lobby and Class Select screens.
/// </summary>
public partial class GameSession : Node
{
    public const int SoloPlayerId = 1;

    public static GameSession Instance { get; private set; }

    public LobbyState Lobby { get; private set; } = new();
    public int LocalPlayerId { get; set; } = SoloPlayerId;
    public bool IsOnline { get; set; }

    public bool IsHost => Lobby.Player(LocalPlayerId)?.IsHost ?? true;
    public LobbyPlayer LocalPlayer => Lobby.Player(LocalPlayerId);

    // Godot creates the autoload node itself, so we keep a static reference to it when it enters the tree.
    // Any script can then write GameSession.Instance (a simple singleton).
    public override void _EnterTree() => Instance = this;

    /// <summary>A fresh one-player group: you are the host and there is no vote timer.</summary>
    public void StartSolo()
    {
        IsOnline = false;
        LocalPlayerId = SoloPlayerId;
        Lobby = new LobbyState { VoteTimerSeconds = 0 };
        Lobby.Add(SoloPlayerId, "You", isHost: true);
    }

    /// <summary>Replaces the whole lobby (clients get it from the host).</summary>
    public void UseLobby(LobbyState lobby) => Lobby = lobby;
}
