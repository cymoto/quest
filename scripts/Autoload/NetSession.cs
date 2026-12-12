using System;
using System.Collections.Generic;
using Godot;
using Quest.Combat.Net;
using Quest.Core;

namespace Quest.Autoload;

/// <summary>
/// Autoload: the session layer (PLAN.md section 12), the only code that talks to the network.
///
/// The game is host-authoritative: players send *requests* to the host (ToHost: "I pick the Elf",
/// "I vote B") and the host sends *results* to everyone (ToEveryone: "the lobby is now...", "the vote
/// closed with..."). Every machine then applies the same results the same way.
/// Offline (solo) uses the very same calls: ToHost and ToEveryone are delivered straight back to this
/// machine, so solo and online share one code path.
///
/// Messages are a type name plus a JSON payload. Other code registers a handler per type with On(...).
///
/// Godot ideas used here:
/// - An autoload (a node that lives for the whole game) because the connection must survive scene changes.
/// - Godot's "high-level multiplayer": a MultiplayerPeer (here ENet, a UDP networking library) carries
///   messages, and RPCs ("remote procedure calls") let one machine call a method on the same node on
///   another machine. The node must sit at the same path everywhere, which an autoload guarantees
///   (/root/NetSession). The host is always peer id 1.
/// - Multiplayer.PeerConnected and friends are signals the multiplayer API sends when peers come and go.
/// </summary>
public partial class NetSession : Node
{
    public enum Role { Offline, Host, Client }

    /// <summary>The local network port (a network setting, not gameplay).</summary>
    public const int Port = 7777;
    public const int HostId = 1;

    private readonly Dictionary<string, Action<int, string>> _handlers = new();

    public static NetSession Instance { get; private set; }

    public Role Mode { get; private set; } = Role.Offline;
    public bool IsOnline => Mode != Role.Offline;
    public bool IsHost => Mode != Role.Client;
    /// <summary>This machine's player id: 1 for the host and in solo, the peer id for a client.</summary>
    public int MyId => IsOnline ? Multiplayer.GetUniqueId() : HostId;

    public event Action<int> PeerJoined;
    public event Action<int> PeerLeft;
    public event Action ConnectedToHost;
    public event Action ConnectionFailed;
    public event Action HostLost;

    public override void _EnterTree() => Instance = this;

    // _Ready: connect to the multiplayer API's signals once.
    public override void _Ready()
    {
        Multiplayer.PeerConnected += id => PeerJoined?.Invoke((int)id);
        Multiplayer.PeerDisconnected += id => PeerLeft?.Invoke((int)id);
        Multiplayer.ConnectedToServer += () => ConnectedToHost?.Invoke();
        Multiplayer.ConnectionFailed += OnConnectionFailed;
        Multiplayer.ServerDisconnected += OnHostLost;
    }

    // ---- connecting ----

    /// <summary>Opens a game on this machine for up to three others to join.</summary>
    public bool Host()
    {
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateServer(Port, LobbyState.MaxPlayers - 1);
        if (error != Error.Ok) { Log.Warn($"Net: could not host on port {Port}: {error}"); return false; }
        UsePeer(peer, Role.Host);
        Log.Info($"Net: hosting on port {Port}.");
        return true;
    }

    /// <summary>Starts joining a host; ConnectedToHost or ConnectionFailed follows.</summary>
    public bool Join(string address)
    {
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateClient(address, Port);
        if (error != Error.Ok) { Log.Warn($"Net: could not join {address}: {error}"); return false; }
        UsePeer(peer, Role.Client);
        Log.Info($"Net: joining {address}:{Port}...");
        return true;
    }

    /// <summary>Closes any connection and goes back to offline.</summary>
    public void Leave()
    {
        if (!IsOnline) return;
        Multiplayer.MultiplayerPeer?.Close();
        UsePeer(new OfflineMultiplayerPeer(), Role.Offline);
    }

    /// <summary>The host drops one player (e.g. a join that came too late).</summary>
    public void Kick(int peerId)
    {
        if (Mode == Role.Host && Multiplayer.MultiplayerPeer is ENetMultiplayerPeer enet) enet.DisconnectPeer(peerId);
    }

    private void UsePeer(MultiplayerPeer peer, Role mode)
    {
        Multiplayer.MultiplayerPeer = peer;
        Mode = mode;
    }

    private void OnConnectionFailed()
    {
        UsePeer(new OfflineMultiplayerPeer(), Role.Offline);
        ConnectionFailed?.Invoke();
    }

    private void OnHostLost()
    {
        UsePeer(new OfflineMultiplayerPeer(), Role.Offline);
        HostLost?.Invoke();
    }

    // ---- messages ----

    /// <summary>Registers the handler for one message type (replacing any earlier one). It gets the sender's id and the JSON.</summary>
    public void On(string type, Action<int, string> handler) => _handlers[type] = handler;

    /// <summary>Like On, with the payload already read into T.</summary>
    public void On<T>(string type, Action<int, T> handler) => On(type, (from, json) => handler(from, CombatWire.Read<T>(json)));

    public void Off(string type) => _handlers.Remove(type);

    /// <summary>A request for the host. On the host (and offline) it is handled right here.</summary>
    public void ToHost(string type, object payload = null)
    {
        string json = CombatWire.Write(payload);
        if (IsHost) Deliver(MyId, type, json);
        else RpcId(HostId, MethodName.HostReceives, type, json);
    }

    /// <summary>Host only: a result for every machine, this one included.</summary>
    public void ToEveryone(string type, object payload = null)
    {
        string json = CombatWire.Write(payload);
        if (IsOnline) Rpc(MethodName.PeerReceives, type, json);
        Deliver(HostId, type, json);
    }

    /// <summary>Host only: a message for the clients alone. Fast messages may be dropped (fine for snapshots).</summary>
    public void ToClients(string type, object payload, bool fast = false)
    {
        if (Mode != Role.Host) return;
        string json = CombatWire.Write(payload);
        if (fast) Rpc(MethodName.PeerReceivesFast, type, json);
        else Rpc(MethodName.PeerReceives, type, json);
    }

    /// <summary>Host only: a message for one client.</summary>
    public void ToPeer(int peerId, string type, object payload = null)
    {
        if (Mode == Role.Host) RpcId(peerId, MethodName.PeerReceives, type, CombatWire.Write(payload));
    }

    // The [Rpc] attribute marks a method other machines may call. AnyPeer: any client may call it
    // (the host checks what it receives). The default mode only lets the host (the "authority") call it.
    // Reliable messages always arrive, in order; UnreliableOrdered may drop old ones, which suits snapshots.

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void HostReceives(string type, string json)
    {
        if (Mode == Role.Host) Deliver(Multiplayer.GetRemoteSenderId(), type, json);
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PeerReceives(string type, string json) => Deliver(HostId, type, json);

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void PeerReceivesFast(string type, string json) => Deliver(HostId, type, json);

    private void Deliver(int from, string type, string json)
    {
        if (_handlers.TryGetValue(type, out var handler)) handler(from, json);
    }
}
