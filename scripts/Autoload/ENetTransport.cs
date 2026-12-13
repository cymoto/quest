using System;
using Godot;
using Quest.Core;
using Quest.Net;

namespace Quest.Autoload;

/// <summary>
/// The LAN / direct-IP transport (PLAN.md section 12, milestone 7): sends NetPackets over ENet, the UDP
/// networking library built into Godot. It is one of the swappable INetTransports: SteamTransport is the
/// other one, and the rest of the game can't tell which of the two it is talking through.
///
/// Godot ideas used here:
/// - ENetMultiplayerPeer is Godot's ENet wrapper. Games usually plug it into Godot's "high-level multiplayer"
///   (RPCs on nodes). We use it lower down, as a plain packet pipe: SetTargetPeer picks who gets the next
///   packet, PutPacket sends bytes, GetPacket reads what arrived. That is the same shape Steam's networking
///   has, which is what keeps transports swappable.
/// - Nothing arrives by itself: Poll() pumps the connection, and the peer's signals (PeerConnected,
///   PeerDisconnected) fire from inside it. NetSession calls Poll once a frame from _Process.
/// - The host is always peer id 1; Godot gives each client a random id when it connects.
/// </summary>
public sealed class ENetTransport : INetTransport
{
    private readonly ENetMultiplayerPeer _peer;
    // A client is "connecting" until the host answers. If the connection drops before that, joining failed.
    private bool _connecting;

    private ENetTransport(ENetMultiplayerPeer peer, bool connecting)
    {
        _peer = peer;
        _connecting = connecting;
        // MultiplayerPeer signals give the id as a long; ours are ints (Godot ids always fit).
        _peer.PeerConnected += id => OnPeerConnected((int)id);
        _peer.PeerDisconnected += id => PeerDisconnected?.Invoke((int)id);
    }

    /// <summary>Opens a game on this machine's port, or returns null (and logs why) when the port is taken.</summary>
    public static ENetTransport Host(int port, int maxClients)
    {
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateServer(port, maxClients);
        if (error != Error.Ok) { Log.Warn($"Net: could not host on port {port}: {error}"); return null; }
        Log.Info($"Net: hosting on port {port}.");
        return new ENetTransport(peer, connecting: false);
    }

    /// <summary>Starts connecting to a host; returns null (and logs why) when the address is no good.</summary>
    public static ENetTransport Join(string address, int port)
    {
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateClient(address, port);
        if (error != Error.Ok) { Log.Warn($"Net: could not join {address}: {error}"); return null; }
        Log.Info($"Net: joining {address}:{port}...");
        return new ENetTransport(peer, connecting: true);
    }

    public int LocalId => _peer.GetUniqueId();

    public event Action<int, NetPacket> Received;
    public event Action<int> PeerConnected;
    public event Action<int> PeerDisconnected;
    public event Action ConnectionFailed;

    private bool IsUp => _peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected;

    public void Send(int peerId, NetPacket packet, Delivery delivery) => Put(peerId, packet, delivery);

    /// <summary>Target 0 means "every connected peer" (MultiplayerPeer.TargetPeerBroadcast).</summary>
    public void SendToAll(NetPacket packet, Delivery delivery) => Put((int)MultiplayerPeer.TargetPeerBroadcast, packet, delivery);

    /// <summary>
    /// Reliable packets are resent until they arrive, in order. UnreliableOrdered ones are sent once and an
    /// older one that turns up late is thrown away: right for snapshots, where only the newest matters.
    /// </summary>
    private void Put(int target, NetPacket packet, Delivery delivery)
    {
        if (!IsUp) return;
        _peer.TransferMode = delivery == Delivery.Fast
            ? MultiplayerPeer.TransferModeEnum.UnreliableOrdered
            : MultiplayerPeer.TransferModeEnum.Reliable;
        _peer.SetTargetPeer(target);
        _peer.PutPacket(packet.ToBytes());
    }

    /// <summary>
    /// "Later" lets the packets already queued for that client (a refusal) go out first; a plain disconnect
    /// would throw them away. ENetPacketPeer is ENet's handle on one connection.
    /// </summary>
    public void Disconnect(int peerId) => _peer.GetPeer(peerId)?.PeerDisconnectLater();

    public void Close() => _peer.Close();

    public void Poll()
    {
        _peer.Poll();
        if (_connecting && _peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Disconnected) FailToConnect();
        while (_peer.GetAvailablePacketCount() > 0) ReadOnePacket();
    }

    private void OnPeerConnected(int peerId)
    {
        _connecting = false;
        PeerConnected?.Invoke(peerId);
    }

    private void FailToConnect()
    {
        _connecting = false;
        ConnectionFailed?.Invoke();
    }

    /// <summary>GetPacketPeer names the sender of the *next* packet, so it is read before GetPacket takes it.</summary>
    private void ReadOnePacket()
    {
        int from = _peer.GetPacketPeer();
        var packet = NetPacket.FromBytes(_peer.GetPacket());
        if (packet != null) Received?.Invoke(from, packet);
        else Log.Warn($"Net: dropped a packet from {from} that was not a message.");
    }
}
