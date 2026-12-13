using System.Collections.Generic;

namespace Quest.Net.Steam;

/// <summary>Where one Steam connection stands.</summary>
public enum SteamLinkState
{
    /// <summary>Being set up. On the host this is an incoming connection waiting to be accepted.</summary>
    Connecting,
    /// <summary>Up: messages flow both ways.</summary>
    Connected,
    /// <summary>Over: the other side closed it, or it broke or never got through.</summary>
    Closed,
}

/// <summary>A connection changed state. Connection is Steam's handle for it; RemoteSteamId is who is on the other end.</summary>
public readonly record struct SteamLinkChange(uint Connection, ulong RemoteSteamId, SteamLinkState State);

/// <summary>One message that arrived on a connection.</summary>
public readonly record struct SteamMessage(uint Connection, byte[] Data);

/// <summary>
/// The few calls of Steam Networking Sockets (Valve's peer-to-peer connections over Steam's relay network) that
/// SteamTransport needs, with plain numbers instead of Steam types. The game talks to Steam through an adapter
/// (scripts/Steam/SteamworksSockets.cs); tests use a fake, so all the transport's logic is tested without Steam.
///
/// It is pull-based: Steam reports changes from callbacks, and the adapter keeps them until TakeChanges, so the
/// transport handles everything inside its own Poll.
/// </summary>
public interface ISteamSockets
{
    /// <summary>The Steam id of the user signed in on this machine.</summary>
    ulong MySteamId { get; }

    /// <summary>Host: starts taking incoming connections.</summary>
    void Listen();

    /// <summary>Host: stops taking new connections.</summary>
    void StopListening();

    /// <summary>Client: starts connecting to the host's Steam id and returns the new connection's handle.</summary>
    uint Connect(ulong hostSteamId);

    /// <summary>Host: lets an incoming connection in (it then becomes Connected).</summary>
    void Accept(uint connection);

    /// <summary>Sends bytes. Reliable ones are resent until they arrive, in order; the others are sent once.</summary>
    void Send(uint connection, byte[] data, bool reliable);

    /// <summary>Ends a connection. With linger, what was already sent still goes out first.</summary>
    void Close(uint connection, bool linger);

    /// <summary>The changes since the last call, oldest first.</summary>
    IReadOnlyList<SteamLinkChange> TakeChanges();

    /// <summary>The messages that arrived since the last call, oldest first.</summary>
    IReadOnlyList<SteamMessage> TakeMessages();
}
