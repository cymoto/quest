using System;

namespace Quest.Net;

/// <summary>How a message travels: Reliable always arrives, in order; Fast may be dropped (fine for snapshots).</summary>
public enum Delivery { Reliable, Fast }

/// <summary>
/// The pipe between machines, and the one part that changes between ways of playing online (PLAN.md section 12):
/// LoopbackTransport (in memory, for tests), ENetTransport (LAN / direct IP) and later a SteamTransport.
/// It only moves packets and reports connections; NetHub decides what they mean.
///
/// The shape is a star: clients talk only to the host (id 1), never to each other.
/// - On the host, PeerConnected/PeerDisconnected report clients coming and going.
/// - On a client, PeerConnected(1) means "connected to the host" and PeerDisconnected(1) means "lost the host".
/// Events fire from inside Poll(), so a game calls Poll() once a frame and everything happens on one thread.
/// </summary>
public interface INetTransport
{
    /// <summary>This machine's id: 1 on the host, a number the transport picks on a client.</summary>
    int LocalId { get; }

    /// <summary>Sends to one machine (a client may only send to the host).</summary>
    void Send(int peerId, NetPacket packet, Delivery delivery);

    /// <summary>Host only: sends to every connected client.</summary>
    void SendToAll(NetPacket packet, Delivery delivery);

    /// <summary>Host only: drops one client after the messages already sent to it.</summary>
    void Disconnect(int peerId);

    /// <summary>Ends this machine's connection. A host closing drops every client.</summary>
    void Close();

    /// <summary>Delivers what has arrived since the last call, by raising the events below.</summary>
    void Poll();

    event Action<int, NetPacket> Received;
    event Action<int> PeerConnected;
    event Action<int> PeerDisconnected;
    /// <summary>Client only: the host could not be reached.</summary>
    event Action ConnectionFailed;
}
