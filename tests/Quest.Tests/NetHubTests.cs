using System.Collections.Generic;
using Quest.Net;
using Xunit;

namespace Quest.Tests;

/// <summary>The message hub over the in-memory network: requests go to the host, results go to everyone.</summary>
public abstract class NetHubTests
{
    protected abstract ITestNetwork NewNetwork();

    /// <summary>A made-up message type for these tests.</summary>
    private sealed record Ping(string Text);

    [Fact]
    public void Offline_requests_and_results_are_handled_right_here()
    {
        var hub = new NetHub();
        var seen = new List<string>();
        hub.OnRequest<Ping>("ask", (from, ping) => seen.Add($"ask {from} {ping.Text}"));
        hub.On<Ping>("tell", (from, ping) => seen.Add($"tell {from} {ping.Text}"));
        hub.ToHost("ask", new Ping("a"));
        hub.ToEveryone("tell", new Ping("b"));
        Assert.Equal(new[] { "ask 1 a", "tell 1 b" }, seen);
        Assert.False(hub.IsOnline);
        Assert.True(hub.IsHost);
        Assert.Equal(NetHub.HostId, hub.MyId);
    }

    [Fact]
    public void A_clients_request_reaches_the_host_with_the_clients_id()
    {
        var kit = new NetTestKit(NewNetwork());
        int from = 0;
        kit.Host.OnRequest<Ping>("ask", (id, _) => from = id);
        kit.Client.ToHost("ask", new Ping("hi"));
        kit.Flush();
        Assert.Equal(kit.Client.MyId, from);
        Assert.NotEqual(NetHub.HostId, from);
    }

    [Fact]
    public void A_result_reaches_every_machine_including_the_host()
    {
        var kit = new NetTestKit(NewNetwork(), clients: 3);
        var got = new List<int>();
        kit.Host.On<Ping>("tell", (_, _) => got.Add(kit.Host.MyId));
        foreach (var client in kit.Clients) client.On<Ping>("tell", (from, _) => { Assert.Equal(NetHub.HostId, from); got.Add(client.MyId); });
        kit.Host.ToEveryone("tell", new Ping("all"));
        kit.Flush();
        Assert.Equal(4, got.Count);
        Assert.Equal(4, new HashSet<int>(got).Count);
    }

    [Fact]
    public void Requests_only_go_to_request_handlers_and_results_only_to_result_handlers()
    {
        var kit = new NetTestKit(NewNetwork());
        var seen = new List<string>();
        kit.Host.On<Ping>("x", (_, _) => seen.Add("host result"));
        kit.Client.OnRequest<Ping>("y", (_, _) => seen.Add("client request"));
        kit.Client.ToHost("x", new Ping("a client pretending to be the host"));
        kit.Host.ToEveryone("y", new Ping("never a request"));
        kit.Flush();
        Assert.Empty(seen);
    }

    [Fact]
    public void ToPeer_reaches_one_client_and_ToClients_skips_the_host()
    {
        var kit = new NetTestKit(NewNetwork(), clients: 2);
        var one = new List<string>();
        var clients = new List<string>();
        kit.Host.On<Ping>("one", (_, _) => one.Add("host"));
        kit.Host.On<Ping>("clients", (_, _) => clients.Add("host"));
        for (int i = 0; i < 2; i++)
        {
            string name = $"client{i}";
            kit.Clients[i].On<Ping>("one", (_, _) => one.Add(name));
            kit.Clients[i].On<Ping>("clients", (_, _) => clients.Add(name));
        }
        kit.Host.ToPeer(kit.Clients[1].MyId, "one", new Ping(""));
        kit.Host.ToClients("clients", new Ping(""));
        kit.Flush();
        Assert.Equal(new[] { "client1" }, one);
        Assert.Equal(new[] { "client0", "client1" }, clients);
    }

    [Fact]
    public void Fast_messages_may_be_lost_but_reliable_ones_always_arrive()
    {
        var kit = new NetTestKit(NewNetwork());
        kit.Network.DropFastMessages = true;
        var seen = new List<string>();
        kit.Client.On<Ping>("snap", (_, _) => seen.Add("snap"));
        kit.Client.On<Ping>("event", (_, _) => seen.Add("event"));
        kit.Host.ToClients("snap", new Ping(""), fast: true);
        kit.Host.ToClients("event", new Ping(""));
        kit.Flush();
        Assert.Equal(new[] { "event" }, seen);
    }

    [Fact]
    public void Joining_tells_the_client_it_is_in_and_the_host_who_came()
    {
        var network = NewNetwork();
        var host = new NetHub();
        host.HostWith(network.Host());
        var client = new NetHub();
        int joined = 0;
        bool connected = false;
        host.PeerJoined += id => joined = id;
        client.ConnectedToHost += () => connected = true;
        client.JoinWith(network.Join());
        Assert.Equal(NetHub.Role.Client, client.Mode);
        Assert.False(client.IsHost);
        network.Flush();
        Assert.True(connected);
        Assert.Equal(client.MyId, joined);
    }

    [Fact]
    public void Joining_when_nobody_hosts_fails_and_goes_back_offline()
    {
        var network = NewNetwork();
        var client = new NetHub();
        bool failed = false;
        client.ConnectionFailed += () => failed = true;
        client.JoinWith(network.Join());
        network.Flush();
        Assert.True(failed);
        Assert.Equal(NetHub.Role.Offline, client.Mode);
    }

    [Fact]
    public void A_client_leaving_tells_the_host()
    {
        var kit = new NetTestKit(NewNetwork(), clients: 2);
        int left = 0;
        kit.Host.PeerLeft += id => left = id;
        int leaverId = kit.Clients[0].MyId;
        kit.Clients[0].Leave();
        kit.Flush();
        Assert.Equal(leaverId, left);
        Assert.False(kit.Clients[0].IsOnline);
        kit.Host.ToClients("anything", new Ping("")); // goes to the one left, without failing
        kit.Flush();
    }

    [Fact]
    public void The_host_leaving_tells_every_client_and_they_go_offline()
    {
        var kit = new NetTestKit(NewNetwork(), clients: 2);
        int lost = 0;
        foreach (var client in kit.Clients) client.HostLost += () => lost++;
        kit.Host.Leave();
        kit.Flush();
        Assert.Equal(2, lost);
        Assert.All(kit.Clients, c => Assert.Equal(NetHub.Role.Offline, c.Mode));
        Assert.Equal(NetHub.Role.Offline, kit.Host.Mode);
    }

    [Fact]
    public void A_kicked_client_still_gets_the_messages_sent_before_the_kick()
    {
        var kit = new NetTestKit(NewNetwork());
        string reason = null;
        bool lost = false;
        kit.Client.On<string>("refused", (_, text) => reason = text);
        kit.Client.HostLost += () => lost = true;
        kit.Host.ToPeer(kit.Client.MyId, "refused", "full");
        kit.Host.Kick(kit.Client.MyId);
        kit.Flush();
        Assert.Equal("full", reason);
        Assert.True(lost);
    }

    [Fact]
    public void Packets_survive_the_byte_codec()
    {
        var packet = new NetPacket("vote_cast", "{\"PlayerId\":2,\"Choice\":1,\"Text\":\"é\\n\"}");
        Assert.Equal(packet, NetPacket.FromBytes(packet.ToBytes()));
        Assert.Null(NetPacket.FromBytes(new byte[] { 1, 2, 3 }));
    }
}

/// <summary>The hub copes with bad input (garbled or unexpected messages) without crashing the host.</summary>
public class NetHubSafetyTests
{
    /// <summary>A made-up message type for these tests.</summary>
    private sealed record Ping(int Number);

    [Fact]
    public void A_garbled_message_is_ignored_instead_of_crashing_the_host()
    {
        var network = new LoopbackNetwork();
        var host = new NetHub();
        host.HostWith(network.Host());
        var client = network.Join();
        network.Flush();
        int calls = 0;
        host.OnRequest<Ping>("ask", (_, _) => calls++);
        client.Send(NetHub.HostId, new NetPacket("ask", "{not json"), Delivery.Reliable);
        client.Send(NetHub.HostId, new NetPacket("ask", "{\"Number\":3}"), Delivery.Reliable);
        network.Flush();
        Assert.Equal(1, calls);
    }
}

/// <summary>The message hub on the in-memory network.</summary>
public sealed class NetHubTestsOverLoopback : NetHubTests
{
    protected override ITestNetwork NewNetwork() => new LoopbackTestNetwork();
}

/// <summary>The message hub on SteamTransport over a fake Steam.</summary>
public sealed class NetHubTestsOverSteam : NetHubTests
{
    protected override ITestNetwork NewNetwork() => new FakeSteamNetwork();
}
