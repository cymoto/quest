using System.Collections.Generic;
using System.Text;
using Quest.Net;
using Quest.Net.Steam;
using Xunit;

namespace Quest.Tests;

/// <summary>
/// The Steam transport's own details, on a fake Steam. Everything else it must do (requests, results, leaving,
/// kicks, lost fast messages, whole lobbies, runs and fights) runs in the *OverSteam versions of the co-op tests.
/// </summary>
public class SteamTransportTests
{
    private readonly FakeSteamNetwork _steam = new();

    /// <summary>A host transport with everything it reports written down.</summary>
    private sealed class Watched
    {
        public INetTransport Transport { get; }
        public List<string> Seen { get; } = new();

        public Watched(INetTransport transport)
        {
            Transport = transport;
            transport.PeerConnected += id => Seen.Add($"connected {id}");
            transport.PeerDisconnected += id => Seen.Add($"disconnected {id}");
            transport.ConnectionFailed += () => Seen.Add("failed");
            transport.Received += (id, packet) => Seen.Add($"{packet.Type} from {id}");
        }
    }

    [Fact]
    public void A_client_is_known_by_its_steam_account_number_on_both_sides()
    {
        var host = new Watched(_steam.Host());
        var client = new Watched(_steam.Join());
        _steam.Flush();
        Assert.Equal(NetHub.HostId, host.Transport.LocalId);
        Assert.Equal(2, client.Transport.LocalId);
        Assert.Equal(new[] { "connected 2" }, host.Seen);
        Assert.Equal(new[] { "connected 1" }, client.Seen);
    }

    [Fact]
    public void Nothing_is_reported_until_Poll()
    {
        var host = new Watched(_steam.Host());
        _steam.Join();
        Assert.Empty(host.Seen);
        _steam.Flush();
        Assert.Equal(new[] { "connected 2" }, host.Seen);
    }

    [Fact]
    public void A_host_that_cannot_be_reached_fails_the_join_once()
    {
        var client = new Watched(_steam.Join());
        _steam.Flush();
        Assert.Equal(new[] { "failed" }, client.Seen);
    }

    [Fact]
    public void A_second_connection_from_the_same_steam_user_is_turned_away()
    {
        var host = new Watched(_steam.Host());
        _steam.Join();
        _steam.Flush();
        var sameUser = _steam.Machine(2);
        uint second = sameUser.Connect(_steam.HostSockets.MySteamId);
        _steam.Flush();
        Assert.Contains(second, _steam.HostSockets.Closed);
        Assert.Equal(new[] { "connected 2" }, host.Seen);
    }

    [Fact]
    public void Bytes_that_are_not_a_message_are_dropped()
    {
        var host = new Watched(_steam.Host());
        _steam.Join();
        _steam.Flush();
        var client = _steam.SocketsOf(2);
        client.Send(client.LastConnection, Encoding.UTF8.GetBytes("no newline here"), reliable: true);
        client.Send(client.LastConnection, new NetPacket("hello", "\"\"").ToBytes(), reliable: true);
        _steam.Flush();
        Assert.Equal(new[] { "connected 2", "hello from 2" }, host.Seen);
    }

    [Fact]
    public void Closing_the_host_closes_every_connection_and_stops_new_ones()
    {
        var host = new Watched(_steam.Host());
        var a = new Watched(_steam.Join());
        var b = new Watched(_steam.Join());
        _steam.Flush();
        host.Transport.Close();
        _steam.Flush();
        Assert.False(_steam.HostSockets.Listening);
        Assert.Equal(new[] { "connected 1", "disconnected 1" }, a.Seen);
        Assert.Equal(new[] { "connected 1", "disconnected 1" }, b.Seen);
        Assert.Equal(new[] { "connected 2", "connected 3" }, host.Seen);
    }

    [Fact]
    public void A_kick_lets_the_last_messages_out_before_the_connection_ends()
    {
        var host = new Watched(_steam.Host());
        var client = new Watched(_steam.Join());
        _steam.Flush();
        host.Transport.Send(2, new NetPacket("refused", "\"full\""), Delivery.Reliable);
        host.Transport.Disconnect(2);
        _steam.Flush();
        Assert.Equal(new[] { "connected 1", "refused from 1", "disconnected 1" }, client.Seen);
        Assert.Equal(new[] { "connected 2", "disconnected 2" }, host.Seen);
    }
}
