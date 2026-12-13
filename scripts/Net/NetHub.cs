using System;
using System.Collections.Generic;
using System.Text.Json;
using Quest.Combat.Net;
using Quest.Core;

namespace Quest.Net;

/// <summary>
/// The message layer every networked feature talks to (PLAN.md section 12). It sits on an INetTransport and
/// knows nothing about which one.
///
/// The game is host-authoritative: players send *requests* to the host (ToHost: "I pick the Elf", "I vote B")
/// and the host sends *results* to everyone (ToEveryone: "the lobby is now...", "the vote closed with...").
/// Every machine then applies the same results the same way. Requests and results have separate handlers
/// (OnRequest and On), so a client can never send the host a result, nor the host a request to a client.
///
/// Offline (solo) there is no transport and the same calls are delivered straight back to this machine,
/// so solo and online share one code path.
/// </summary>
public sealed class NetHub
{
    /// <summary>Offline: solo, everything handled here. Host: runs the rules for everyone. Client: asks the host.</summary>
    public enum Role { Offline, Host, Client }

    /// <summary>The host's id on every transport.</summary>
    public const int HostId = 1;

    private readonly Dictionary<string, Action<int, string>> _requests = new();
    private readonly Dictionary<string, Action<int, string>> _results = new();
    private INetTransport _transport;

    public Role Mode { get; private set; } = Role.Offline;
    public bool IsOnline => Mode != Role.Offline;
    public bool IsHost => Mode != Role.Client;
    /// <summary>This machine's player id: 1 for the host and in solo, the transport's id for a client.</summary>
    public int MyId => IsOnline ? _transport.LocalId : HostId;

    /// <summary>Host: a client connected.</summary>
    public event Action<int> PeerJoined;
    /// <summary>Host: a client's connection ended.</summary>
    public event Action<int> PeerLeft;
    public event Action ConnectedToHost;
    public event Action ConnectionFailed;
    public event Action HostLost;

    // ---- connecting ----

    /// <summary>Opens a game on this transport for others to join.</summary>
    public void HostWith(INetTransport transport) => Use(transport, Role.Host);

    /// <summary>Starts joining through this transport; ConnectedToHost or ConnectionFailed follows.</summary>
    public void JoinWith(INetTransport transport) => Use(transport, Role.Client);

    /// <summary>Closes any connection and goes back to offline.</summary>
    public void Leave()
    {
        var transport = _transport;
        if (transport == null) return;
        Detach();
        transport.Close();
    }

    /// <summary>Host only: drops one client (e.g. a join that came too late).</summary>
    public void Kick(int peerId)
    {
        if (Mode == Role.Host) _transport.Disconnect(peerId);
    }

    /// <summary>Delivers whatever has arrived. Call once a frame.</summary>
    public void Poll() => _transport?.Poll();

    private void Use(INetTransport transport, Role mode)
    {
        Leave();
        _transport = transport;
        Mode = mode;
        transport.Received += OnReceived;
        transport.PeerConnected += OnPeerConnected;
        transport.PeerDisconnected += OnPeerDisconnected;
        transport.ConnectionFailed += OnConnectionFailed;
    }

    private void Detach()
    {
        _transport.Received -= OnReceived;
        _transport.PeerConnected -= OnPeerConnected;
        _transport.PeerDisconnected -= OnPeerDisconnected;
        _transport.ConnectionFailed -= OnConnectionFailed;
        _transport = null;
        Mode = Role.Offline;
    }

    private void OnPeerConnected(int peerId)
    {
        if (Mode == Role.Host) PeerJoined?.Invoke(peerId);
        else ConnectedToHost?.Invoke();
    }

    private void OnPeerDisconnected(int peerId)
    {
        if (Mode == Role.Host) { PeerLeft?.Invoke(peerId); return; }
        Leave();
        HostLost?.Invoke();
    }

    private void OnConnectionFailed()
    {
        Leave();
        ConnectionFailed?.Invoke();
    }

    // ---- handlers ----

    /// <summary>Handles a result from the host (on every machine). Replaces any earlier handler for the type.</summary>
    public void On(string type, Action<int, string> handler) => _results[type] = handler;

    /// <summary>Like On, with the payload already read into T.</summary>
    public void On<T>(string type, Action<int, T> handler) => On(type, Typed(handler));

    /// <summary>Handles a request on the host: from a client, or from the host's own player.</summary>
    public void OnRequest(string type, Action<int, string> handler) => _requests[type] = handler;

    public void OnRequest<T>(string type, Action<int, T> handler) => OnRequest(type, Typed(handler));

    /// <summary>Forgets both handlers for a message type.</summary>
    public void Off(string type)
    {
        _requests.Remove(type);
        _results.Remove(type);
    }

    private static Action<int, string> Typed<T>(Action<int, T> handler) =>
        (from, json) => handler(from, CombatWire.Read<T>(json));

    // ---- sending ----

    /// <summary>A request for the host. On the host (and offline) it is handled right here.</summary>
    public void ToHost(string type, object payload = null)
    {
        var packet = Pack(type, payload);
        if (IsHost) Deliver(_requests, MyId, packet);
        else _transport.Send(HostId, packet, Delivery.Reliable);
    }

    /// <summary>Host only: a result for every machine, this one included.</summary>
    public void ToEveryone(string type, object payload = null)
    {
        if (!IsHost) return;
        var packet = Pack(type, payload);
        if (IsOnline) _transport.SendToAll(packet, Delivery.Reliable);
        Deliver(_results, HostId, packet);
    }

    /// <summary>Host only: a result for the clients alone. Fast ones may be dropped (fine for snapshots).</summary>
    public void ToClients(string type, object payload, bool fast = false)
    {
        if (Mode == Role.Host) _transport.SendToAll(Pack(type, payload), fast ? Delivery.Fast : Delivery.Reliable);
    }

    /// <summary>Host only: a result for one client.</summary>
    public void ToPeer(int peerId, string type, object payload = null)
    {
        if (Mode == Role.Host) _transport.Send(peerId, Pack(type, payload), Delivery.Reliable);
    }

    private static NetPacket Pack(string type, object payload) => new(type, CombatWire.Write(payload));

    // ---- receiving ----

    /// <summary>The host takes only requests; a client takes only results, and only from the host.</summary>
    private void OnReceived(int from, NetPacket packet)
    {
        if (Mode == Role.Host) Deliver(_requests, from, packet);
        else if (from == HostId) Deliver(_results, HostId, packet);
    }

    /// <summary>A payload that isn't valid JSON for its type is logged and dropped: nobody can crash the host with one.</summary>
    private static void Deliver(Dictionary<string, Action<int, string>> handlers, int from, NetPacket packet)
    {
        if (!handlers.TryGetValue(packet.Type, out var handler)) return;
        try { handler(from, packet.Json); }
        catch (JsonException e) { Log.Warn($"Net: dropped a bad '{packet.Type}' message from {from}: {e.Message}"); }
    }
}
