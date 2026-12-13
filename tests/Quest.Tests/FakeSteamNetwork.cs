using System.Collections.Generic;
using System.Linq;
using Quest.Net;
using Quest.Net.Steam;

namespace Quest.Tests;

/// <summary>
/// A pretend Steam in memory: machines with Steam ids, connections that need accepting, and closes that drop
/// unsent messages unless they linger. It plays the part of Steam Networking Sockets for SteamTransport tests.
/// Machines get account numbers 1 (the host), 2, 3... so their player ids match the in-memory network's.
/// </summary>
public sealed class FakeSteamNetwork : ITestNetwork
{
    private readonly List<FakeSteamSockets> _machines = new();
    private readonly List<INetTransport> _transports = new();
    private readonly Dictionary<uint, (FakeSteamSockets A, FakeSteamSockets B)> _links = new();
    private uint _nextHandle = 100;
    private uint _nextAccount = 2;

    public bool DropFastMessages { get; set; }
    public FakeSteamSockets HostSockets { get; private set; }

    public INetTransport Host() => Track(SteamTransport.Host(HostSockets = Machine(1)));

    /// <summary>A client that connects to whoever hosts (or to a made-up Steam id when nobody does).</summary>
    public INetTransport Join() =>
        Track(SteamTransport.Join(Machine(_nextAccount++), HostSockets?.MySteamId ?? SteamPeerIds.IndividualAccount(999)));

    /// <summary>Polls every transport until nothing is left in flight.</summary>
    public void Flush()
    {
        for (int quietRounds = 0, round = 0; quietRounds < 2 && round < 10000; round++)
        {
            bool busy = _machines.Any(m => m.HasMail);
            foreach (var transport in _transports.ToList()) transport.Poll();
            quietRounds = busy ? 0 : quietRounds + 1;
        }
    }

    public FakeSteamSockets SocketsOf(uint account) =>
        _machines.Last(m => m.MySteamId == SteamPeerIds.IndividualAccount(account));

    public FakeSteamSockets Machine(uint account)
    {
        var machine = new FakeSteamSockets(this, SteamPeerIds.IndividualAccount(account));
        _machines.Add(machine);
        return machine;
    }

    /// <summary>Polls this transport in Flush too (for transports made outside Host() and Join()).</summary>
    public T Track<T>(T transport) where T : INetTransport
    {
        _transports.Add(transport);
        return transport;
    }

    internal uint Dial(FakeSteamSockets from, ulong toSteamId)
    {
        uint handle = _nextHandle++;
        var host = _machines.FirstOrDefault(m => m.MySteamId == toSteamId && m.Listening);
        if (host == null) { from.Change(handle, toSteamId, SteamLinkState.Closed); return handle; }
        _links[handle] = (from, host);
        from.Change(handle, toSteamId, SteamLinkState.Connecting);
        host.Change(handle, from.MySteamId, SteamLinkState.Connecting);
        return handle;
    }

    internal void Accept(uint handle)
    {
        if (!_links.TryGetValue(handle, out var link)) return;
        link.A.Change(handle, link.B.MySteamId, SteamLinkState.Connected);
        link.B.Change(handle, link.A.MySteamId, SteamLinkState.Connected);
    }

    internal void Deliver(FakeSteamSockets from, uint handle, byte[] data, bool reliable)
    {
        if (!reliable && DropFastMessages) return;
        if (_links.TryGetValue(handle, out var link)) Other(link, from).Mail(handle, data);
    }

    internal void Hang(FakeSteamSockets from, uint handle, bool linger)
    {
        if (!_links.Remove(handle, out var link)) return;
        var other = Other(link, from);
        if (!linger) other.DropMail(handle);
        other.Change(handle, from.MySteamId, SteamLinkState.Closed);
    }

    private static FakeSteamSockets Other((FakeSteamSockets A, FakeSteamSockets B) link, FakeSteamSockets me) =>
        link.A == me ? link.B : link.A;
}

/// <summary>One machine's Steam in a FakeSteamNetwork.</summary>
public sealed class FakeSteamSockets : ISteamSockets
{
    private readonly FakeSteamNetwork _network;
    private readonly List<SteamLinkChange> _changes = new();
    private readonly List<SteamMessage> _messages = new();

    internal FakeSteamSockets(FakeSteamNetwork network, ulong steamId)
    {
        _network = network;
        MySteamId = steamId;
    }

    public ulong MySteamId { get; }
    public bool Listening { get; private set; }
    public List<uint> Closed { get; } = new();
    internal bool HasMail => _changes.Count > 0 || _messages.Count > 0;

    public void Listen() => Listening = true;
    public void StopListening() => Listening = false;
    public uint LastConnection { get; private set; }
    public uint Connect(ulong hostSteamId) => LastConnection = _network.Dial(this, hostSteamId);
    public void Accept(uint connection) => _network.Accept(connection);
    public void Send(uint connection, byte[] data, bool reliable) => _network.Deliver(this, connection, data, reliable);

    public void Close(uint connection, bool linger)
    {
        Closed.Add(connection);
        _network.Hang(this, connection, linger);
    }

    public IReadOnlyList<SteamLinkChange> TakeChanges() => Take(_changes);
    public IReadOnlyList<SteamMessage> TakeMessages() => Take(_messages);

    internal void Change(uint connection, ulong remote, SteamLinkState state) => _changes.Add(new(connection, remote, state));
    internal void Mail(uint connection, byte[] data) => _messages.Add(new(connection, data));
    internal void DropMail(uint connection) => _messages.RemoveAll(m => m.Connection == connection);

    private static IReadOnlyList<T> Take<T>(List<T> items)
    {
        var taken = items.ToList();
        items.Clear();
        return taken;
    }
}
