using Godot;
using Quest.Core;
using Quest.Net;
using Quest.Net.Steam;

namespace Quest.Autoload;

/// <summary>
/// Autoload: this machine's connection (PLAN.md section 12). It owns the NetHub that every networked feature
/// talks to (the lobby, the run, fights) and plugs a transport into it: ENet for LAN / direct-IP play, or
/// Steam's peer-to-peer connections, found through a Steam lobby (SteamLobby). The rules of who sends what
/// live in plain C# (scripts/Net) and are unit tested; this node only opens connections and pumps them once a
/// frame.
///
/// Godot ideas used here:
/// - An autoload is a node Godot creates at startup and keeps for the whole game (see Tuning.cs). The
///   connection must live here because every screen is a scene that is freed when the next one opens.
/// - _Process(delta) runs once every frame. Polling there means network messages are handled on the main
///   thread, between frames, so handlers can safely change scenes and nodes.
/// </summary>
public partial class NetSession : Node
{
    /// <summary>The local network port (a network setting, not gameplay).</summary>
    public const int Port = 7777;

    public static NetSession Instance { get; private set; }

    /// <summary>Where messages are sent and handled. Offline it delivers everything on this machine.</summary>
    public NetHub Hub { get; } = new();

    /// <summary>Finding and hosting games through Steam lobbies; null when Steam isn't running.</summary>
    public SteamLobbyFlow SteamLobby { get; private set; }

    // SteamService is earlier in the autoload list, so Steam has started (or failed to) by now.
    public override void _EnterTree()
    {
        Instance = this;
        var steam = SteamService.Instance;
        if (steam is { IsRunning: true }) SteamLobby = new SteamLobbyFlow(steam.Lobbies, steam.Sockets);
    }

    public override void _Process(double delta)
    {
        SteamLobby?.Poll();
        Hub.Poll();
    }

    /// <summary>
    /// A transport for hosting. ENet gets one more slot than the lobby has, so a fifth player can connect
    /// long enough to be told "the game is full" instead of just timing out.
    /// </summary>
    public INetTransport OpenHost() => ENetTransport.Host(Port, LobbyState.MaxPlayers);

    /// <summary>A transport for joining this address, or null when it is not a usable address.</summary>
    public INetTransport OpenJoin(string address) => ENetTransport.Join(address, Port);

    // Closing the game: tell the others now instead of letting them time out.
    public override void _ExitTree()
    {
        Hub.Leave();
        SteamLobby?.Leave();
    }
}
