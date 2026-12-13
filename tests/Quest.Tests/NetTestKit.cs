using System.Collections.Generic;
using Quest.Net;

namespace Quest.Tests;

/// <summary>Several machines on one in-memory network: a host hub and client hubs, all on a LoopbackNetwork.</summary>
public sealed class NetTestKit
{
    public LoopbackNetwork Network { get; } = new();
    public NetHub Host { get; } = new();
    public List<NetHub> Clients { get; } = new();

    public NetTestKit(int clients = 1)
    {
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
