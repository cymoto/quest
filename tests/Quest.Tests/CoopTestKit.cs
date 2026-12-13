using System.Collections.Generic;
using System.Linq;
using Quest.Core;
using Quest.Data;
using Quest.Net;
using Quest.Story;

namespace Quest.Tests;

/// <summary>
/// A whole co-op group in one test: a host and clients on a test network (in memory or a fake Steam), each machine with its own
/// hub, lobby and run, wired together the way the game's autoloads wire them (CoopWiring).
/// </summary>
public sealed class CoopTestKit
{
    private static readonly StoryLibrary Library = TestData.Story();
    private static readonly TuningData Tuning = TestData.Tuning();

    /// <summary>One machine and what it saw.</summary>
    public sealed class Machine
    {
        public NetHub Hub { get; } = new();
        public LobbySync Lobby { get; }
        public RunSync Run { get; }
        public List<RunStop> Stops { get; } = new();
        public List<int> Removed { get; } = new();

        public Machine()
        {
            Lobby = new LobbySync(Hub);
            Run = new RunSync(Hub, Library, StoryKit.Rules, Tuning);
            CoopWiring.Connect(Lobby, Run);
            Run.StopOpened += Stops.Add;
            Run.PlayerRemoved += Removed.Add;
        }

        public int Id => Hub.MyId;
    }

    public ITestNetwork Network { get; }
    public Machine Host { get; } = new();
    public List<Machine> Clients { get; } = new();
    public IEnumerable<Machine> Everyone => Clients.Prepend(Host);
    public Machine Client => Clients[0];

    /// <summary>A lobby with these classes picked and locked: the host takes the first.</summary>
    public CoopTestKit(ITestNetwork network, params string[] classes)
    {
        Network = network;
        Host.Lobby.HostGame(Network.Host());
        foreach (var _ in classes.Skip(1)) Join();
        var machines = Everyone.ToList();
        for (int i = 0; i < classes.Length; i++)
        {
            machines[i].Lobby.Pick(classes[i]);
            machines[i].Lobby.LockIn();
        }
        Flush();
    }

    public Machine Join()
    {
        var client = new Machine();
        client.Lobby.JoinGame(Network.Join());
        Clients.Add(client);
        Flush();
        return client;
    }

    public void Flush() => Network.Flush();

    public void StartRun(string seed = "net-test", int voteTimer = 0)
    {
        Host.Lobby.Lobby.VoteTimerSeconds = voteTimer;
        Host.Run.StartRun(Host.Lobby.Lobby, seed);
        Flush();
    }
}
