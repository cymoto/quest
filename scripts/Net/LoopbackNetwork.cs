using System;
using System.Collections.Generic;
using System.Linq;

namespace Quest.Net;

/// <summary>
/// A pretend network in memory, so tests can run a host and up to three clients in one process.
/// Nothing is delivered until Flush() (or a transport's own Poll()), like packets that take a moment to arrive.
/// Set DropFastMessages to see what happens when every snapshot is lost.
/// </summary>
public sealed class LoopbackNetwork
{
    private readonly List<LoopbackTransport> _machines = new();
    private int _nextClientId = NetHub.HostId + 1;

    public bool DropFastMessages { get; set; }

    internal LoopbackTransport HostMachine { get; private set; }

    /// <summary>A transport for the host (id 1). Only one machine hosts at a time.</summary>
    public LoopbackTransport Host()
    {
        HostMachine = Add(new LoopbackTransport(this, NetHub.HostId));
        return HostMachine;
    }

    /// <summary>A transport for a client. It connects (or fails to, with no host) on its first Poll.</summary>
    public LoopbackTransport Join()
    {
        var client = Add(new LoopbackTransport(this, _nextClientId++));
        client.Post(client.TryConnect);
        return client;
    }

    /// <summary>Polls every machine until nothing is left in flight (replies to replies included).</summary>
    public void Flush()
    {
        const int maxRounds = 10000;
        for (int round = 0; round < maxRounds && _machines.Any(m => m.HasMail); round++)
            foreach (var machine in _machines.ToList()) machine.Poll();
    }

    internal LoopbackTransport Machine(int id) => _machines.FirstOrDefault(m => m.LocalId == id);

    private LoopbackTransport Add(LoopbackTransport machine)
    {
        _machines.Add(machine);
        return machine;
    }
}

/// <summary>One machine's end of a LoopbackNetwork. Everything it receives waits in an inbox until Poll().</summary>
public sealed class LoopbackTransport : INetTransport
{
    private readonly LoopbackNetwork _network;
    private readonly Queue<Action> _inbox = new();
    private readonly HashSet<int> _links = new();
    private bool _closed;

    internal LoopbackTransport(LoopbackNetwork network, int id)
    {
        _network = network;
        LocalId = id;
    }

    public int LocalId { get; }
    internal bool HasMail => _inbox.Count > 0;
    private bool IsHost => LocalId == NetHub.HostId;

    public event Action<int, NetPacket> Received;
    public event Action<int> PeerConnected;
    public event Action<int> PeerDisconnected;
    public event Action ConnectionFailed;

    public void Send(int peerId, NetPacket packet, Delivery delivery)
    {
        if (_closed || !_links.Contains(peerId)) return;
        if (delivery == Delivery.Fast && _network.DropFastMessages) return;
        var target = _network.Machine(peerId);
        target.Post(() => target.Received?.Invoke(LocalId, packet));
    }

    public void SendToAll(NetPacket packet, Delivery delivery)
    {
        foreach (int peer in _links.ToList()) Send(peer, packet, delivery);
    }

    public void Disconnect(int peerId)
    {
        if (!IsHost || !_links.Remove(peerId)) return;
        _network.Machine(peerId).Unlink(LocalId);
        Post(() => PeerDisconnected?.Invoke(peerId));
    }

    public void Close()
    {
        foreach (int peer in _links.ToList()) _network.Machine(peer).Unlink(LocalId);
        _links.Clear();
        _closed = true;
        _inbox.Clear();
    }

    /// <summary>Delivers what was in the inbox when the call began (later mail waits for the next Poll).</summary>
    public void Poll()
    {
        for (int count = _inbox.Count; count > 0 && _inbox.Count > 0; count--) _inbox.Dequeue()();
    }

    internal void Post(Action delivery)
    {
        if (!_closed) _inbox.Enqueue(delivery);
    }

    internal void TryConnect()
    {
        var host = _network.HostMachine;
        if (host == null || host._closed) { ConnectionFailed?.Invoke(); return; }
        _links.Add(host.LocalId);
        host._links.Add(LocalId);
        host.Post(() => host.PeerConnected?.Invoke(LocalId));
        PeerConnected?.Invoke(host.LocalId);
    }

    /// <summary>The other end went away: forget the link and hear about it on the next Poll.</summary>
    private void Unlink(int peerId)
    {
        if (!_links.Remove(peerId)) return;
        Post(() => PeerDisconnected?.Invoke(peerId));
    }
}
