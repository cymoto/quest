using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Net.Steam;

/// <summary>
/// The online transport (PLAN.md milestone 8): sends NetPackets over Steam Networking Sockets, Valve's
/// peer-to-peer connections. Steam's relay network carries them, so nobody opens ports or sees an IP address.
/// It is one of the swappable INetTransports, so the rest of the game can't tell it from ENet.
///
/// - The host listens and accepts every incoming connection; LobbySync then decides who may stay.
/// - A client connects to the host's Steam id (which the Steam lobby gives it).
/// - A client's id is its Steam account number (SteamPeerIds), so host and client agree without asking.
/// - Steam only reports things; this class turns those reports into the transport events, all inside Poll.
/// </summary>
public sealed class SteamTransport : INetTransport
{
    private readonly ISteamSockets _steam;
    private readonly bool _isHost;
    // Who is connected: player id -> Steam connection handle. On a client the only entry is the host (1).
    private readonly Dictionary<int, uint> _connections = new();
    // Clients this host dropped; reported as disconnected on the next Poll, like a connection that ended.
    private readonly Queue<int> _kicked = new();
    private uint _hostConnection;
    private bool _closed;

    private SteamTransport(ISteamSockets steam, bool isHost)
    {
        _steam = steam;
        _isHost = isHost;
    }

    /// <summary>Opens a game on this machine for others to connect to.</summary>
    public static SteamTransport Host(ISteamSockets steam)
    {
        steam.Listen();
        Log.Info("Steam: hosting, waiting for players.");
        return new SteamTransport(steam, isHost: true);
    }

    /// <summary>Starts connecting to the host; PeerConnected(1) or ConnectionFailed follows.</summary>
    public static SteamTransport Join(ISteamSockets steam, ulong hostSteamId)
    {
        var transport = new SteamTransport(steam, isHost: false);
        transport._hostConnection = steam.Connect(hostSteamId);
        Log.Info("Steam: connecting to the host...");
        return transport;
    }

    public int LocalId => _isHost ? NetHub.HostId : SteamPeerIds.PeerIdFor(_steam.MySteamId);

    public event Action<int, NetPacket> Received;
    public event Action<int> PeerConnected;
    public event Action<int> PeerDisconnected;
    public event Action ConnectionFailed;

    // ---- sending ----

    public void Send(int peerId, NetPacket packet, Delivery delivery)
    {
        if (!_closed && _connections.TryGetValue(peerId, out uint connection))
            _steam.Send(connection, packet.ToBytes(), reliable: delivery == Delivery.Reliable);
    }

    public void SendToAll(NetPacket packet, Delivery delivery)
    {
        foreach (int peerId in _connections.Keys.ToList()) Send(peerId, packet, delivery);
    }

    /// <summary>Host only: drops a client, letting what was already sent to it (a refusal) arrive first.</summary>
    public void Disconnect(int peerId)
    {
        if (!_isHost || !_connections.Remove(peerId, out uint connection)) return;
        _steam.Close(connection, linger: true);
        _kicked.Enqueue(peerId);
    }

    /// <summary>Ends every connection (letting the last messages out) and, on the host, stops taking new ones.</summary>
    public void Close()
    {
        if (_closed) return;
        _closed = true;
        foreach (uint connection in OpenConnections()) _steam.Close(connection, linger: true);
        if (_isHost) _steam.StopListening();
        _connections.Clear();
        _kicked.Clear();
    }

    private IEnumerable<uint> OpenConnections() =>
        _isHost || _connections.Count > 0 ? _connections.Values.ToList() : new List<uint> { _hostConnection };

    // ---- receiving ----

    /// <summary>
    /// Handles what Steam reported since the last call. Closed connections are handled last, after their final
    /// messages, because Steam still hands over what arrived before the other side closed.
    /// </summary>
    public void Poll()
    {
        if (_closed) return;
        ReportKicks();
        var changes = _steam.TakeChanges();
        foreach (var change in changes.Where(c => c.State != SteamLinkState.Closed)) Handle(change);
        DeliverMessages();
        foreach (var change in changes.Where(c => c.State == SteamLinkState.Closed)) HandleClosed(change);
    }

    private void ReportKicks()
    {
        while (!_closed && _kicked.Count > 0) PeerDisconnected?.Invoke(_kicked.Dequeue());
    }

    private void Handle(SteamLinkChange change)
    {
        if (_closed) return;
        if (_isHost) HandleOnHost(change);
        else if (change.Connection == _hostConnection && change.State == SteamLinkState.Connected) ConnectToHost();
    }

    private void HandleOnHost(SteamLinkChange change)
    {
        int peerId = SteamPeerIds.PeerIdFor(change.RemoteSteamId);
        bool alreadyHere = _connections.TryGetValue(peerId, out uint known) && known != change.Connection;
        if (alreadyHere) { _steam.Close(change.Connection, linger: false); return; }
        if (change.State == SteamLinkState.Connecting) _steam.Accept(change.Connection);
        else if (_connections.TryAdd(peerId, change.Connection)) PeerConnected?.Invoke(peerId);
    }

    private void ConnectToHost()
    {
        if (!_connections.TryAdd(NetHub.HostId, _hostConnection)) return;
        Log.Info("Steam: connected to the host.");
        PeerConnected?.Invoke(NetHub.HostId);
    }

    private void HandleClosed(SteamLinkChange change)
    {
        if (_closed) return;
        int? peerId = PeerFor(change.Connection);
        // Steam keeps a closed connection's handle until we close it too.
        _steam.Close(change.Connection, linger: false);
        if (peerId is int id)
        {
            _connections.Remove(id);
            PeerDisconnected?.Invoke(id);
        }
        else if (!_isHost && change.Connection == _hostConnection)
        {
            Log.Warn("Steam: could not reach the host.");
            _closed = true;
            ConnectionFailed?.Invoke();
        }
    }

    private void DeliverMessages()
    {
        foreach (var message in _steam.TakeMessages())
        {
            if (_closed) return;
            if (PeerFor(message.Connection) is int from) Deliver(from, message.Data);
        }
    }

    private void Deliver(int from, byte[] data)
    {
        var packet = NetPacket.FromBytes(data);
        if (packet != null) Received?.Invoke(from, packet);
        else Log.Warn($"Steam: dropped bytes from {from} that were not a message.");
    }

    private int? PeerFor(uint connection)
    {
        foreach (var (peerId, known) in _connections)
            if (known == connection) return peerId;
        return null;
    }
}
