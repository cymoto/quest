using System.Collections.Generic;
using System.Linq;
using Quest.Core;
using Quest.Net;
using Xunit;

namespace Quest.Tests;

/// <summary>Hosting, joining, class picks and leaving, between machines on the in-memory network.</summary>
public abstract class LobbySyncTests
{
    protected abstract ITestNetwork NewNetwork();

    /// <summary>One machine's lobby, with what it was told.</summary>
    private sealed class Machine
    {
        public NetHub Hub { get; } = new();
        public LobbySync Lobby { get; }
        public List<string> Ended { get; } = new();
        public List<string> Screens { get; } = new();
        public int Accepted { get; private set; }

        public Machine()
        {
            Lobby = new LobbySync(Hub);
            Lobby.Ended += Ended.Add;
            Lobby.ScreenOpened += Screens.Add;
            Lobby.Accepted += () => Accepted++;
        }

        public LobbyState State => Lobby.Lobby;
        public int Id => Hub.MyId;
    }

    private readonly ITestNetwork _network;
    private readonly Machine _host = new();

    protected LobbySyncTests()
    {
        _network = NewNetwork();
        _host.Lobby.HostGame(_network.Host());
    }

    private Machine Join(string name = "")
    {
        var client = new Machine();
        client.Lobby.JoinGame(_network.Join(), name);
        _network.Flush();
        return client;
    }

    [Fact]
    public void Solo_is_one_offline_player_who_hosts_with_no_vote_timer()
    {
        var solo = new Machine();
        solo.Lobby.StartSolo();
        Assert.False(solo.Lobby.IsOnline);
        Assert.Single(solo.State.Players);
        Assert.True(solo.Lobby.LocalPlayer.IsHost);
        Assert.Equal(0, solo.State.VoteTimerSeconds);
    }

    [Fact]
    public void Hosting_puts_the_host_in_the_lobby_alone()
    {
        Assert.True(_host.Lobby.IsOnline);
        Assert.True(_host.Lobby.IsHost);
        Assert.Equal(NetHub.HostId, _host.Lobby.LocalPlayer.PlayerId);
        Assert.Single(_host.State.Players);
    }

    [Fact]
    public void A_player_who_joins_is_added_and_everyone_gets_the_same_lobby()
    {
        var first = Join();
        var second = Join();
        Assert.Equal(3, _host.State.Players.Count);
        Assert.Equal(1, first.Accepted);
        foreach (var machine in new[] { first, second })
            Assert.Equal(_host.State.Players.Select(p => p.PlayerId), machine.State.Players.Select(p => p.PlayerId));
        Assert.Equal(second.Id, second.Lobby.LocalPlayer.PlayerId);
        Assert.False(second.Lobby.LocalPlayer.IsHost);
    }

    [Fact]
    public void A_player_who_joins_with_a_name_is_shown_by_it_and_a_blank_name_gets_a_number()
    {
        var named = Join("Rowan");
        var blank = Join("   ");
        Assert.Equal("Rowan", _host.State.Player(named.Id).Name);
        Assert.Equal("Player 2", _host.State.Player(blank.Id).Name);
        Assert.Equal("Rowan", blank.State.Player(named.Id).Name);
    }

    [Fact]
    public void Names_are_trimmed_and_cut_to_the_limit()
    {
        var player = Join("  " + new string('a', LobbySync.NameLimit + 5) + "  ");
        Assert.Equal(new string('a', LobbySync.NameLimit), _host.State.Player(player.Id).Name);
    }

    [Fact]
    public void Two_players_with_the_same_name_are_told_apart()
    {
        var host = new Machine();
        var network = NewNetwork();
        host.Lobby.HostGame(network.Host(), "Sam");
        var client = new Machine();
        client.Lobby.JoinGame(network.Join(), "Sam");
        network.Flush();
        Assert.Equal("Sam", host.State.Player(NetHub.HostId).Name);
        Assert.Equal("Sam (2)", host.State.Player(client.Id).Name);
    }

    [Fact]
    public void Saying_hello_twice_does_not_add_a_player_twice()
    {
        var client = Join();
        client.Hub.ToHost(NetMessages.Hello, "");
        _network.Flush();
        Assert.Equal(2, _host.State.Players.Count);
    }

    [Fact]
    public void New_players_take_the_lowest_free_player_number()
    {
        var two = Join();
        Join();
        two.Lobby.End("bye");
        _network.Flush();
        Join();
        Assert.Equal(new[] { "Host", "Player 2", "Player 3" }, _host.State.Players.Select(p => p.Name).OrderBy(n => n));
    }

    [Fact]
    public void A_fifth_player_is_turned_away_with_a_reason()
    {
        for (int i = 0; i < 3; i++) Join();
        var fifth = Join();
        Assert.Equal(LobbyState.MaxPlayers, _host.State.Players.Count);
        Assert.Equal(new[] { "Could not join: " + LobbySync.FullMessage }, fifth.Ended);
        Assert.False(fifth.Hub.IsOnline);
        Assert.Equal(0, fifth.Accepted);
    }

    [Fact]
    public void Nobody_can_join_once_the_run_has_started()
    {
        _host.Lobby.RunInProgress = () => true;
        var late = Join();
        Assert.Single(_host.State.Players);
        Assert.Equal(new[] { "Could not join: " + LobbySync.RunStartedMessage }, late.Ended);
    }

    [Fact]
    public void Two_players_cannot_pick_the_same_class_and_a_locked_pick_stays()
    {
        var a = Join();
        var b = Join();
        a.Lobby.Pick(HeroClasses.Elf);
        _network.Flush();
        b.Lobby.Pick(HeroClasses.Elf);
        a.Lobby.LockIn();
        _network.Flush();
        a.Lobby.Pick(HeroClasses.Pirate);
        _network.Flush();
        foreach (var machine in new[] { _host, a, b })
        {
            Assert.Equal(HeroClasses.Elf, machine.State.Player(a.Id).ClassKey);
            Assert.True(machine.State.Player(a.Id).Locked);
            Assert.Null(machine.State.Player(b.Id).ClassKey);
        }
    }

    [Fact]
    public void Host_options_reach_every_player()
    {
        var client = Join();
        _host.State.VoteTimerSeconds = 30;
        _host.Lobby.ShareLobby();
        _network.Flush();
        Assert.Equal(30, client.State.VoteTimerSeconds);
    }

    [Fact]
    public void Only_the_host_can_change_the_lobby_or_the_screen()
    {
        var client = Join();
        client.State.VoteTimerSeconds = 99;
        client.Lobby.ShareLobby();
        client.Lobby.OpenForEveryone("res://scenes/Cheat.tscn");
        _network.Flush();
        Assert.NotEqual(99, _host.State.VoteTimerSeconds);
        Assert.Empty(_host.Screens);
    }

    [Fact]
    public void The_host_opens_a_screen_for_everyone()
    {
        var client = Join();
        _host.Lobby.OpenForEveryone("res://scenes/ClassSelect.tscn");
        _network.Flush();
        Assert.Equal(new[] { "res://scenes/ClassSelect.tscn" }, _host.Screens);
        Assert.Equal(new[] { "res://scenes/ClassSelect.tscn" }, client.Screens);
    }

    [Fact]
    public void A_player_who_leaves_frees_their_class_and_is_reported_once()
    {
        var a = Join();
        var b = Join();
        var dropped = new List<int>();
        _host.Lobby.PlayerDropped += dropped.Add;
        a.Lobby.Pick(HeroClasses.Pirate);
        _network.Flush();
        int leaver = a.Id;
        a.Lobby.End("left");
        _network.Flush();
        Assert.Equal(new[] { leaver }, dropped);
        Assert.Null(b.State.Player(leaver));
        Assert.Null(b.State.HolderOf(HeroClasses.Pirate));
    }

    [Fact]
    public void When_the_host_leaves_everyone_goes_back_to_the_menu_with_a_message()
    {
        var a = Join();
        var b = Join();
        _host.Lobby.End("");
        _network.Flush();
        Assert.Equal(new[] { LobbySync.HostLeftMessage }, a.Ended);
        Assert.Equal(new[] { LobbySync.HostLeftMessage }, b.Ended);
        Assert.False(a.Hub.IsOnline);
    }

    [Fact]
    public void A_join_with_nobody_hosting_ends_with_a_message()
    {
        var lonely = new Machine();
        lonely.Lobby.JoinGame(NewNetwork().Join());
        lonely.Hub.Poll();
        Assert.Equal(new[] { LobbySync.NoHostMessage }, lonely.Ended);
    }
}

/// <summary>The lobby on the in-memory network.</summary>
public sealed class LobbySyncTestsOverLoopback : LobbySyncTests
{
    protected override ITestNetwork NewNetwork() => new LoopbackTestNetwork();
}

/// <summary>The lobby on SteamTransport over a fake Steam.</summary>
public sealed class LobbySyncTestsOverSteam : LobbySyncTests
{
    protected override ITestNetwork NewNetwork() => new FakeSteamNetwork();
}
