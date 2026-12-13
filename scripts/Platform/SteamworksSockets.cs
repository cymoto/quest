using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Quest.Core;
using Quest.Net.Steam;
using Steamworks;

namespace Quest.Platform;

/// <summary>
/// ISteamSockets on the real Steam, through Steamworks.NET (a C# copy of Valve's Steamworks SDK).
/// All the decisions live in SteamTransport, which is unit tested; this class only translates calls.
///
/// Steam ideas used here:
/// - Steam Networking Sockets gives peer-to-peer connections that Steam routes through its relay servers, so
///   players behind home routers can reach each other without opening ports.
/// - A "callback" is how Steam reports things: you register a method, and Steam calls it from inside
///   SteamAPI.RunCallbacks(), which SteamService calls once a frame. Here the status callback only writes
///   the change down; SteamTransport picks it up in its own Poll.
/// - Messages wait inside Steam until we take them. A poll group lets us take them from every connection at
/// - Steam hands out "handles" (HSteamNetConnection, HSteamListenSocket...): small numbers that stand for an
///   object living inside Steam, the way a file handle stands for an open file. We pass them back to name it.
/// This folder (scripts/Platform) is the only code that talks to Steam itself, and it isn't loaded by the unit
/// tests, which run SteamTransport over a fake ISteamSockets instead.
///   once. Each message is memory owned by Steam: we copy the bytes out, then Release it.
/// </summary>
public sealed class SteamworksSockets : ISteamSockets, IDisposable
{
    private const int MessagesPerBatch = 64;

    private readonly List<SteamLinkChange> _changes = new();
    private readonly HashSet<uint> _open = new();
    // Kept in a field so it isn't garbage collected: while it exists, Steam calls OnStatusChanged.
    private readonly Callback<SteamNetConnectionStatusChangedCallback_t> _statusChanged;
    private HSteamListenSocket _listener = HSteamListenSocket.Invalid;
    private HSteamNetPollGroup _pollGroup = HSteamNetPollGroup.Invalid;

    public SteamworksSockets()
    {
        _statusChanged = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnStatusChanged);
    }

    public ulong MySteamId => SteamUser.GetSteamID().m_SteamID;

    public void Listen()
    {
        // Virtual port 0: one game, one listen socket. No extra options.
        _listener = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null);
        EnsurePollGroup();
    }

    public void StopListening()
    {
        if (_listener != HSteamListenSocket.Invalid) SteamNetworkingSockets.CloseListenSocket(_listener);
        _listener = HSteamListenSocket.Invalid;
    }

    public uint Connect(ulong hostSteamId)
    {
        var host = new SteamNetworkingIdentity();
        host.SetSteamID(new CSteamID(hostSteamId));
        var connection = SteamNetworkingSockets.ConnectP2P(ref host, 0, 0, null);
        Track(connection);
        return connection.m_HSteamNetConnection;
    }

    public void Accept(uint connection)
    {
        var handle = new HSteamNetConnection(connection);
        var result = SteamNetworkingSockets.AcceptConnection(handle);
        if (result == EResult.k_EResultOK) Track(handle);
        else Log.Warn($"Steam: could not accept a connection ({result}).");
    }

    /// <summary>
    /// Steam reads the bytes straight from our memory, so the array is "pinned" (the garbage collector may not
    /// move it) for the length of the call.
    /// </summary>
    public void Send(uint connection, byte[] data, bool reliable)
    {
        // Reliable: Steam resends until it arrives, in order (lobby and story messages). UnreliableNoDelay: sent once,
        // straight away, and fine to lose (snapshots 20 times a second, where only the newest matters).
        int flags = reliable ? Constants.k_nSteamNetworkingSend_Reliable : Constants.k_nSteamNetworkingSend_UnreliableNoDelay;
        var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            SteamNetworkingSockets.SendMessageToConnection(
                new HSteamNetConnection(connection), pinned.AddrOfPinnedObject(), (uint)data.Length, flags, out _);
        }
        finally { pinned.Free(); }
    }

    public void Close(uint connection, bool linger)
    {
        SteamNetworkingSockets.CloseConnection(new HSteamNetConnection(connection), 0, "", linger);
        _open.Remove(connection);
    }

    public IReadOnlyList<SteamLinkChange> TakeChanges()
    {
        var taken = _changes.ToArray();
        _changes.Clear();
        return taken;
    }

    public IReadOnlyList<SteamMessage> TakeMessages()
    {
        var messages = new List<SteamMessage>();
        if (_pollGroup == HSteamNetPollGroup.Invalid) return messages;
        var batch = new IntPtr[MessagesPerBatch];
        int count;
        while ((count = SteamNetworkingSockets.ReceiveMessagesOnPollGroup(_pollGroup, batch, batch.Length)) > 0)
            for (int i = 0; i < count; i++) messages.Add(CopyAndRelease(batch[i]));
        return messages;
    }

    public void Dispose()
    {
        foreach (uint connection in new List<uint>(_open)) Close(connection, linger: false);
        StopListening();
        if (_pollGroup != HSteamNetPollGroup.Invalid) SteamNetworkingSockets.DestroyPollGroup(_pollGroup);
        _pollGroup = HSteamNetPollGroup.Invalid;
        _statusChanged.Dispose();
    }

    private static SteamMessage CopyAndRelease(IntPtr pointer)
    {
        var message = SteamNetworkingMessage_t.FromIntPtr(pointer);
        var bytes = new byte[message.m_cbSize];
        Marshal.Copy(message.m_pData, bytes, 0, bytes.Length);
        SteamNetworkingMessage_t.Release(pointer);
        return new SteamMessage(message.m_conn.m_HSteamNetConnection, bytes);
    }

    private void EnsurePollGroup()
    {
        if (_pollGroup == HSteamNetPollGroup.Invalid) _pollGroup = SteamNetworkingSockets.CreatePollGroup();
    }

    private void Track(HSteamNetConnection connection)
    {
        EnsurePollGroup();
        SteamNetworkingSockets.SetConnectionPollGroup(connection, _pollGroup);
        _open.Add(connection.m_HSteamNetConnection);
    }

    // Called by Steam (from inside RunCallbacks) whenever a connection changes state: someone knocking, a
    // connection becoming usable, or one closing.
    private void OnStatusChanged(SteamNetConnectionStatusChangedCallback_t status)
    {
        var state = StateOf(status.m_info.m_eState);
        if (state == null) return;
        ulong remote = status.m_info.m_identityRemote.GetSteamID().m_SteamID;
        _changes.Add(new SteamLinkChange(status.m_hConn.m_HSteamNetConnection, remote, state.Value));
    }

    /// <summary>Steam's states boiled down to ours; the in-between ones (finding a route...) are left out.</summary>
    private static SteamLinkState? StateOf(ESteamNetworkingConnectionState state) => state switch
    {
        ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting => SteamLinkState.Connecting,
        ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected => SteamLinkState.Connected,
        ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer => SteamLinkState.Closed,
        ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally => SteamLinkState.Closed,
        _ => null,
    };
}
