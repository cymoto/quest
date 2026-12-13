using System.Collections.Generic;
using Quest.Core;
using Quest.Net;
using Quest.Net.Steam;
using Xunit;

namespace Quest.Tests;

/// <summary>Finding the host through a Steam lobby: hosting makes one, joining reads the host's Steam id from it.</summary>
public class SteamLobbyFlowTests
{
    private readonly FakeSteamNetwork _steam = new();
    private readonly FakeSteamLobbyServer _server = new();

    /// <summary>One machine: its Steam sockets and lobbies, the flow, and the game lobby on top.</summary>
    private sealed class Machine
    {
        public FakeSteamSockets Sockets { get; }
        public FakeSteamLobbies Lobbies { get; }
        public SteamLobbyFlow Flow { get; }
        public NetHub Hub { get; } = new();
        public LobbySync Lobby { get; }
        public List<string> Failures { get; } = new();
        public List<ulong> JoinRequests { get; } = new();

        public Machine(FakeSteamNetwork steam, FakeSteamLobbyServer server, uint account, string name)
        {
            Sockets = steam.Machine(account);
            Lobbies = new FakeSteamLobbies(server, Sockets.MySteamId);
            Flow = new SteamLobbyFlow(Lobbies, Sockets);
            Lobby = new LobbySync(Hub);
            Flow.HostReady += transport => Lobby.HostGame(steam.Track(transport), name);
            Flow.JoinReady += transport => Lobby.JoinGame(steam.Track(transport), name);
            Flow.Failed += Failures.Add;
            Flow.JoinRequested += JoinRequests.Add;
        }
    }

    private Machine NewMachine(uint account, string name = "") => new(_steam, _server, account, name);

    private Machine HostedBy(string name = "Ada")
    {
        var host = NewMachine(1, name);
        host.Flow.Host(LobbyState.MaxPlayers);
        host.Flow.Poll();
        return host;
    }

    [Fact]
    public void Hosting_makes_a_four_seat_lobby_that_names_the_host_and_opens_the_game()
    {
        var host = HostedBy();
        var lobby = _server.Lobbies[host.Flow.LobbyId];
        Assert.Equal(LobbyState.MaxPlayers, lobby.Seats);
        Assert.Equal(host.Sockets.MySteamId.ToString(), lobby.Data[SteamLobbyFlow.HostKey]);
        Assert.True(host.Lobby.IsHost);
        Assert.True(host.Sockets.Listening);
        Assert.Equal("Ada", host.Lobby.LocalPlayer.Name);
    }

    [Fact]
    public void Joining_the_lobby_connects_to_the_host_and_shows_both_names()
    {
        var host = HostedBy("Ada");
        var guest = NewMachine(2, "Grace");
        guest.Flow.Join(host.Flow.LobbyId);
        guest.Flow.Poll();
        _steam.Flush();
        Assert.Equal(new[] { "Ada", "Grace" }, host.Lobby.Lobby.Players.ConvertAll(p => p.Name));
        Assert.Equal(2, guest.Lobby.Lobby.Players.Count);
        Assert.Equal(guest.Hub.MyId, guest.Lobby.LocalPlayer.PlayerId);
    }

    [Fact]
    public void A_lobby_that_could_not_be_made_says_so()
    {
        _server.FailCreates = true;
        var host = NewMachine(1);
        host.Flow.Host(LobbyState.MaxPlayers);
        host.Flow.Poll();
        Assert.Equal(new[] { SteamLobbyFlow.HostFailedMessage }, host.Failures);
        Assert.False(host.Lobby.IsOnline);
    }

    [Fact]
    public void A_lobby_that_cannot_be_entered_says_so()
    {
        var guest = NewMachine(2);
        guest.Flow.Join(4242);
        guest.Flow.Poll();
        Assert.Equal(new[] { SteamLobbyFlow.JoinFailedMessage }, guest.Failures);
        Assert.False(guest.Lobby.IsOnline);
    }

    [Fact]
    public void A_lobby_without_a_host_is_left_with_a_message()
    {
        var host = HostedBy();
        ulong lobby = host.Flow.LobbyId;
        _server.Lobbies[lobby].Data.Clear();
        var guest = NewMachine(2);
        guest.Flow.Join(lobby);
        guest.Flow.Poll();
        Assert.Equal(new[] { SteamLobbyFlow.JoinFailedMessage }, guest.Failures);
        Assert.DoesNotContain(guest.Sockets.MySteamId, _server.Lobbies[lobby].Members);
    }

    [Fact]
    public void Accepting_an_invite_in_Steam_is_passed_on_as_a_join_request()
    {
        var guest = NewMachine(2);
        guest.Lobbies.AcceptInvite(777);
        guest.Flow.Poll();
        Assert.Equal(new ulong[] { 777 }, guest.JoinRequests);
    }

    [Fact]
    public void Leaving_leaves_the_steam_lobby()
    {
        var host = HostedBy();
        ulong lobby = host.Flow.LobbyId;
        host.Flow.Leave();
        Assert.Empty(_server.Lobbies[lobby].Members);
        Assert.Equal(0ul, host.Flow.LobbyId);
    }

    [Fact]
    public void The_lobby_closes_to_new_friends_while_a_run_is_under_way()
    {
        var host = HostedBy();
        ulong lobby = host.Flow.LobbyId;
        host.Flow.KeepJoinable(runInProgress: false);
        host.Flow.KeepJoinable(runInProgress: true);
        host.Flow.KeepJoinable(runInProgress: true);
        host.Flow.KeepJoinable(runInProgress: false);
        Assert.Equal(new[] { (lobby, false), (lobby, true) }, host.Lobbies.JoinableChanges);
    }

    [Fact]
    public void A_guest_never_changes_whether_the_lobby_is_joinable()
    {
        var host = HostedBy();
        var guest = NewMachine(2);
        guest.Flow.Join(host.Flow.LobbyId);
        guest.Flow.Poll();
        guest.Flow.KeepJoinable(runInProgress: true);
        Assert.Empty(guest.Lobbies.JoinableChanges);
    }

    [Theory]
    [InlineData(new[] { "+connect_lobby", "109775240000000001" }, 109775240000000001ul)]
    [InlineData(new[] { "--", "--host", "+connect_lobby", "42" }, 42ul)]
    [InlineData(new[] { "+connect_lobby" }, 0ul)]
    [InlineData(new[] { "+connect_lobby", "nope" }, 0ul)]
    [InlineData(new string[0], 0ul)]
    public void Steam_can_start_the_game_with_a_lobby_to_join(string[] args, ulong lobby)
    {
        Assert.Equal(lobby, SteamLobbyFlow.LobbyFromCommandLine(args));
    }
}
