using System.Linq;
using Quest.Combat;
using Quest.Combat.Net;
using Quest.Core;
using Quest.Net;
using Xunit;

namespace Quest.Tests;

/// <summary>A run shared between machines: the same run everywhere, votes checked by the host, the same outcomes.</summary>
public abstract class RunSyncTests
{
    protected abstract ITestNetwork NewNetwork();

    private CoopTestKit Group() => new(NewNetwork(), HeroClasses.Paladin, HeroClasses.Elf, HeroClasses.Cleric);

    [Fact]
    public void Every_machine_builds_the_same_run_from_the_hosts_seed()
    {
        var kit = Group();
        kit.StartRun("same-seed");
        var host = kit.Host.Run.Run;
        foreach (var machine in kit.Clients)
        {
            var run = machine.Run.Run;
            Assert.Equal(host.Data.Quest, run.Data.Quest);
            Assert.Equal(host.Data.Villain, run.Data.Villain);
            Assert.Equal(host.Nodes.Select(n => n.Kind + n.Event?.Id), run.Nodes.Select(n => n.Kind + n.Event?.Id));
            Assert.Equal(host.Data.Party.Select(m => (m.PlayerId, m.ClassKey)), run.Data.Party.Select(m => (m.PlayerId, m.ClassKey)));
        }
        Assert.All(kit.Everyone, m => Assert.Equal(new[] { RunStop.Story }, m.Stops));
    }

    [Fact]
    public void Only_the_host_starts_a_run()
    {
        var kit = Group();
        kit.Client.Run.StartRun(kit.Client.Lobby.Lobby, "client-seed");
        kit.Flush();
        Assert.All(kit.Everyone, m => Assert.Null(m.Run.Run));
    }

    [Fact]
    public void A_vote_counts_once_the_host_accepts_it_and_bad_votes_are_ignored()
    {
        var kit = Group();
        kit.StartRun();
        kit.Client.Run.CastLocalVote(0);
        kit.Client.Run.CastLocalVote(1); // a second vote: locked already
        kit.Clients[1].Run.CastLocalVote(99); // no such choice
        Assert.Empty(kit.Client.Run.Votes.Votes); // nothing until the host says so
        kit.Flush();
        foreach (var machine in kit.Everyone)
        {
            Assert.Equal(0, machine.Run.Votes.Votes[kit.Client.Id]);
            Assert.Single(machine.Run.Votes.Votes);
        }
    }

    [Fact]
    public void When_everyone_has_voted_every_machine_gets_the_same_outcome()
    {
        var kit = Group();
        kit.StartRun();
        foreach (var machine in kit.Everyone) machine.Run.CastLocalVote(0);
        kit.Flush();
        string Outcome(CoopTestKit.Machine m) =>
            m.Run.Resolution.Vote.Winner + "|" + string.Join(",", m.Run.Run.Data.Party.Select(p => $"{p.ClassKey}:{p.Hp}:{p.Stats.STR}"));
        Assert.All(kit.Everyone, m => Assert.NotNull(m.Run.Resolution));
        Assert.All(kit.Clients, m => Assert.Equal(Outcome(kit.Host), Outcome(m)));
    }

    [Fact]
    public void The_vote_timer_closes_the_vote_on_the_host_without_the_missing_votes()
    {
        var kit = Group();
        kit.StartRun(voteTimer: 10);
        kit.Client.Run.CastLocalVote(1);
        kit.Flush();
        kit.Client.Run.Tick(11); // a client's clock never closes the vote
        kit.Flush();
        Assert.Null(kit.Client.Run.Resolution);
        kit.Host.Run.Tick(11);
        kit.Flush();
        Assert.All(kit.Everyone, m => Assert.Equal(new[] { kit.Client.Id }, m.Run.Resolution.Vote.VotersByChoice.SelectMany(v => v.Value)));
    }

    [Fact]
    public void Solo_runs_have_no_vote_timer()
    {
        var solo = new CoopTestKit.Machine();
        solo.Lobby.StartSolo();
        solo.Lobby.Lobby.VoteTimerSeconds = 30;
        solo.Lobby.Lobby.TryPick(solo.Id, HeroClasses.Pirate);
        solo.Run.StartRun(solo.Lobby.Lobby, "solo");
        Assert.False(solo.Run.Votes.HasTimer);
        solo.Run.CastLocalVote(0);
        Assert.NotNull(solo.Run.Resolution);
    }

    [Fact]
    public void The_host_moves_everyone_on_once_however_often_it_is_pressed()
    {
        var kit = Group();
        kit.StartRun();
        kit.Client.Run.FinishStoryNode(); // not the host: nothing happens
        foreach (var machine in kit.Everyone) machine.Run.CastLocalVote(0);
        kit.Flush();
        kit.Host.Run.FinishStoryNode();
        kit.Host.Run.FinishStoryNode();
        kit.Flush();
        Assert.All(kit.Everyone, m => Assert.Equal(1, m.Run.Run.Position));
    }

    [Fact]
    public void The_hosts_fight_result_is_applied_on_every_machine()
    {
        var kit = Group();
        kit.StartRun();
        GoToFight(kit);
        var result = new FightResult { Won = true, Heroes = kit.Host.Run.Run.Data.Party.Select(m => new HeroResult(m.PlayerId, m.ClassKey, 7, false, 0, 0, 0, 0)).ToList() };
        int position = kit.Host.Run.Run.Position;
        kit.Host.Run.FinishFight(CombatWire.Read<FightResult>(CombatWire.Write(result)));
        kit.Host.Run.FinishFight(result); // the result screen read twice: still one fight
        kit.Flush();
        foreach (var machine in kit.Everyone)
        {
            Assert.Equal(position + 1, machine.Run.Run.Position);
            Assert.Single(machine.Run.Run.Fights);
            Assert.All(machine.Run.Run.Data.Party, p => Assert.Equal(7, p.Hp));
        }
    }

    /// <summary>Votes through story stops until the run reaches a fight.</summary>
    private static void GoToFight(CoopTestKit kit)
    {
        while (kit.Host.Run.Run.Current.IsStory)
        {
            foreach (var machine in kit.Everyone) machine.Run.CastLocalVote(0);
            kit.Flush();
            kit.Host.Run.FinishStoryNode();
            kit.Flush();
        }
        Assert.All(kit.Everyone, m => Assert.Equal(RunStop.Fight, m.Stops.Last()));
    }

    /// <summary>The host's fight screen reports a win with everyone standing.</summary>
    private static void WinFight(CoopTestKit kit)
    {
        var party = kit.Host.Run.Run.Data.Party;
        kit.Host.Run.FinishFight(new FightResult { Won = true, Heroes = party.Select(m => new HeroResult(m.PlayerId, m.ClassKey, m.Hp, false, 0, 0, 0, 0)).ToList() });
        kit.Flush();
    }

    /// <summary>An Elf host with a Paladin (Client) and a Pirate (Clients[1]), standing in the first weapon shop.</summary>
    private CoopTestKit AtTheShop()
    {
        var kit = new CoopTestKit(NewNetwork(), HeroClasses.Elf, HeroClasses.Paladin, HeroClasses.Pirate);
        kit.StartRun();
        GoToFight(kit);
        WinFight(kit);
        return kit;
    }

    private static PartyMember Hero(CoopTestKit.Machine machine, int playerId) => machine.Run.Run.Data.Member(playerId);

    [Fact]
    public void After_the_first_fight_every_machine_opens_the_shop()
    {
        var kit = AtTheShop();
        Assert.All(kit.Everyone, m => Assert.Equal(RunStop.Shop, m.Stops.Last()));
        Assert.All(kit.Everyone, m => Assert.True(m.Run.Run.Current.IsShop));
        Assert.All(kit.Everyone, m => Assert.All(m.Run.Run.Data.Party, p => Assert.True(p.Gold > 0)));
    }

    [Fact]
    public void A_purchase_the_host_accepts_is_made_on_every_machine()
    {
        var kit = AtTheShop();
        int paladin = kit.Client.Id;
        int goldBefore = Hero(kit.Host, paladin).Gold;
        kit.Client.Run.Buy("hammer");
        Assert.Equal(Weapons.Lance, Hero(kit.Client, paladin).Loadout.Weapon); // nothing until the host says so
        kit.Flush();
        foreach (var machine in kit.Everyone)
        {
            Assert.Equal(Weapons.Hammer, Hero(machine, paladin).Loadout.Weapon);
            Assert.True(Hero(machine, paladin).Gold < goldBefore);
        }
    }

    [Fact]
    public void A_player_can_only_buy_their_own_classes_items()
    {
        var kit = AtTheShop();
        int pirate = kit.Clients[1].Id;
        kit.Clients[1].Run.Buy("hammer");
        kit.Flush();
        Assert.All(kit.Everyone, m => Assert.Equal(Weapons.Cannon, Hero(m, pirate).Loadout.Weapon));
        Assert.All(kit.Everyone, m => Assert.Equal(Weapons.Lance, Hero(m, kit.Client.Id).Loadout.Weapon));
    }

    [Fact]
    public void The_run_moves_on_once_every_player_is_done_shopping()
    {
        var kit = AtTheShop();
        int shopAt = kit.Host.Run.Run.Position;
        kit.Host.Run.LeaveShop();
        kit.Client.Run.LeaveShop();
        kit.Flush();
        Assert.All(kit.Everyone, m => Assert.Equal(shopAt, m.Run.Run.Position));
        Assert.All(kit.Everyone, m => Assert.True(m.Run.Shop.IsDone(kit.Client.Id)));
        kit.Client.Run.Buy("hammer"); // done means done
        kit.Clients[1].Run.LeaveShop();
        kit.Flush();
        Assert.All(kit.Everyone, m => Assert.Equal(shopAt + 1, m.Run.Run.Position));
        Assert.All(kit.Everyone, m => Assert.Equal(RunStop.Story, m.Stops.Last()));
        Assert.All(kit.Everyone, m => Assert.Equal(Weapons.Lance, Hero(m, kit.Client.Id).Loadout.Weapon));
    }

    [Fact]
    public void A_player_who_leaves_at_the_shop_isnt_waited_for()
    {
        var kit = AtTheShop();
        int shopAt = kit.Host.Run.Run.Position;
        var leaver = kit.Clients[1];
        kit.Host.Run.LeaveShop();
        kit.Client.Run.LeaveShop();
        kit.Flush();
        leaver.Lobby.End("closed the game");
        kit.Flush();
        Assert.All(kit.Everyone.Where(m => m != leaver), m => Assert.Equal(shopAt + 1, m.Run.Run.Position));
    }

    [Fact]
    public void A_player_who_leaves_mid_story_loses_their_hero_and_nobody_waits_for_their_vote()
    {
        var kit = Group();
        kit.StartRun();
        var leaver = kit.Clients[1];
        int leaverId = leaver.Id;
        kit.Host.Run.CastLocalVote(0);
        kit.Client.Run.CastLocalVote(0);
        kit.Flush();
        leaver.Lobby.End("closed the game");
        kit.Flush();
        foreach (var machine in kit.Everyone.Where(m => m != leaver))
        {
            Assert.Null(machine.Run.Run.Data.Member(leaverId));
            Assert.Equal(new[] { leaverId }, machine.Removed);
            Assert.NotNull(machine.Run.Resolution);
        }
        Assert.Null(leaver.Run.Run); // the leaver's own run is over
    }

    [Fact]
    public void A_player_who_leaves_mid_fight_is_removed_on_every_machine()
    {
        var kit = Group();
        kit.StartRun();
        GoToFight(kit);
        var leaver = kit.Client;
        int leaverId = leaver.Id;
        leaver.Lobby.End("crashed");
        kit.Flush();
        var stayed = kit.Everyone.Where(m => m != leaver).ToList();
        Assert.All(stayed, m => Assert.Null(m.Run.Run.Data.Member(leaverId)));
        Assert.All(stayed, m => Assert.Equal(new[] { leaverId }, m.Removed));
    }

    [Fact]
    public void When_the_host_leaves_the_run_ends_for_everyone()
    {
        var kit = Group();
        kit.StartRun();
        kit.Host.Lobby.End("");
        kit.Flush();
        Assert.All(kit.Clients, m => Assert.Null(m.Run.Run));
        Assert.All(kit.Clients, m => Assert.False(m.Hub.IsOnline));
    }

    [Fact]
    public void Nobody_can_join_a_run_under_way()
    {
        var kit = Group();
        kit.StartRun();
        var late = kit.Join();
        Assert.Null(late.Run.Run);
        Assert.False(late.Hub.IsOnline);
        Assert.Equal(3, kit.Host.Lobby.Lobby.Players.Count);
    }
}

/// <summary>A shared run on the in-memory network.</summary>
public sealed class RunSyncTestsOverLoopback : RunSyncTests
{
    protected override ITestNetwork NewNetwork() => new LoopbackTestNetwork();
}

/// <summary>A shared run on SteamTransport over a fake Steam.</summary>
public sealed class RunSyncTestsOverSteam : RunSyncTests
{
    protected override ITestNetwork NewNetwork() => new FakeSteamNetwork();
}
