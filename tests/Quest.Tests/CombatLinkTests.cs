using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat;
using Quest.Combat.Heroes;
using Quest.Combat.Net;
using Quest.Combat.Prompts;
using Quest.Combat.Units;
using Quest.Net;
using Xunit;

namespace Quest.Tests;

/// <summary>A fight shared over the in-memory network: the host runs it, a client watches it and plays its own hero.</summary>
public abstract class CombatLinkTests
{
    protected abstract ITestNetwork NewNetwork();

    private const double Frame = 1.0 / 60;

    private readonly NetTestKit _net;
    private readonly CombatSim _sim;
    private readonly HostedCombatSession _host;
    private readonly RemoteCombatSession _client;

    /// <summary>The host plays the Elf (player 1); the client plays the Cleric (player 2), standing behind the Elf.</summary>
    protected CombatLinkTests()
    {
        _net = new NetTestKit(NewNetwork());
        _sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 3), ("cleric", 2, 2));
        Assert.Equal(_net.Client.MyId, _sim.Heroes[1].PlayerId);
        _host = CombatLink.Host(_net.Host, new LocalCombatSession(_sim, NetHub.HostId));
        _client = CombatLink.Watch(_net.Client);
    }

    private HeroUnit Elf => _sim.Heroes[0];
    private HeroUnit Cleric => _sim.Heroes[1];

    /// <summary>Runs the host for a while, sending what it sends, and lets the client draw it.</summary>
    private void Play(double seconds)
    {
        for (double t = 0; t < seconds; t += Frame)
        {
            _host.Update(Frame);
            _host.TakeEvents();
            _net.Flush();
            _client.Update(Frame);
        }
    }

    [Fact]
    public void Every_hero_but_the_hosts_own_is_remote_on_the_host()
    {
        Assert.False(_sim.IsRemotePlayer(Elf.PlayerId));
        Assert.True(_sim.IsRemotePlayer(Cleric.PlayerId));
    }

    [Fact]
    public void A_client_moves_its_own_hero_through_the_host()
    {
        _client.Send(CombatCommand.Move(_client.LocalPlayerId, -1, 0));
        _net.Flush();
        Play(Frame);
        Assert.Equal(1, Cleric.Pos.Row);
        Assert.Equal(1, _client.Snapshot.Heroes.First(h => h.PlayerId == _client.LocalPlayerId).Row);
    }

    [Fact]
    public void The_client_sees_the_hosts_enemies_and_events()
    {
        _sim.Spawn("skeleton", 2, 6);
        _host.Send(CombatCommand.Use(NetHub.HostId, AbilitySlot.Basic));
        Play(0.2);
        Assert.Contains(_client.Snapshot.Enemies, e => e.TypeId == "skeleton");
        Assert.Contains(_client.TakeEvents(), e => e.Kind == CombatEventKind.HeroAbility);
    }

    [Fact]
    public void A_client_answers_its_own_prompt_and_the_host_heals_the_party()
    {
        Elf.Hp = 10;
        ((ClericKit)Cleric.Kit).Meter.Add(50);
        _client.Send(CombatCommand.Use(_client.LocalPlayerId, AbilitySlot.Ult));
        _net.Flush();
        Play(Frame * 2);
        var prompt = _client.Snapshot.Prompts.Single(p => p.PlayerId == _client.LocalPlayerId);
        foreach (string arrow in prompt.Arrows) _client.Send(CombatCommand.Press(_client.LocalPlayerId, Enum.Parse<Arrow>(arrow, ignoreCase: true)));
        _net.Flush();
        Play(Frame);
        Assert.True(Elf.Hp > 10);
        Assert.Null(Cleric.Kit.ActivePrompt);
    }

    [Fact]
    public void An_unanswered_remote_prompt_waits_out_the_lag_allowance_then_fails()
    {
        Elf.Hp = 10;
        ((ClericKit)Cleric.Kit).Meter.Add(50);
        _client.Send(CombatCommand.Use(_client.LocalPlayerId, AbilitySlot.Ult));
        _net.Flush();
        double window = _sim.Tuning.Num("cleric.ultWindow");
        double allowance = _sim.Tuning.Num("general.promptLagAllowance");
        Play(window + allowance - 0.1);
        Assert.NotNull(Cleric.Kit.ActivePrompt);
        Play(0.2);
        Assert.Null(Cleric.Kit.ActivePrompt);
        Assert.Equal(10, Elf.Hp, 6);
    }

    [Fact]
    public void With_every_snapshot_lost_the_events_and_the_result_still_arrive()
    {
        _net.Network.DropFastMessages = true;
        _host.Send(CombatCommand.Use(NetHub.HostId, AbilitySlot.Basic));
        Play(0.1);
        Assert.Contains(_client.TakeEvents(), e => e.Kind == CombatEventKind.HeroAbility);
        _sim.DebugWin();
        Play(0.2);
        Assert.True(_client.Result?.Won);
    }

    [Fact]
    public void Unlinking_stops_the_fight_messages()
    {
        CombatLink.Unlink(_net.Host);
        CombatLink.Unlink(_net.Client);
        var before = Cleric.Pos;
        _client.Send(CombatCommand.Move(_client.LocalPlayerId, -1, 0));
        _net.Flush();
        Play(Frame);
        Assert.Equal(before, Cleric.Pos);
    }
}

/// <summary>A shared fight on the in-memory network.</summary>
public sealed class CombatLinkTestsOverLoopback : CombatLinkTests
{
    protected override ITestNetwork NewNetwork() => new LoopbackTestNetwork();
}

/// <summary>A shared fight on SteamTransport over a fake Steam.</summary>
public sealed class CombatLinkTestsOverSteam : CombatLinkTests
{
    protected override ITestNetwork NewNetwork() => new FakeSteamNetwork();
}
