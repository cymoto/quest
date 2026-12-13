using System.Collections.Generic;
using Quest.Net;

namespace Quest.Tests;

/// <summary>Several machines on one test network (in memory or a fake Steam): a host hub and client hubs.</summary>
public sealed class NetTestKit
{
    public ITestNetwork Network { get; }
    public NetHub Host { get; } = new();
    public List<NetHub> Clients { get; } = new();

    public NetTestKit(ITestNetwork network, int clients = 1)
    {
        Network = network;
        Host.HostWith(Network.Host());
        for (int i = 0; i < clients; i++) Join();
        Network.Flush();
    }

    public NetHub Join()
    {
        var client = new NetHub();
        client.JoinWith(Network.Join());
        Clients.Add(client);
        return client;
    }

    public NetHub Client => Clients[0];

    /// <summary>Delivers everything in flight, including replies to replies.</summary>
    public void Flush() => Network.Flush();
}
