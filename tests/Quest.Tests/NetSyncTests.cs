using System.Collections.Generic;
using System.Linq;
using Quest.Combat;
using Quest.Combat.Net;
using Quest.Combat.Prompts;
using Quest.Combat.Units;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>Online fights: data survives the trip, the host shares the fight, clients answer their own prompts.</summary>
public class NetSyncTests
{
    private static CombatSim PaladinAndElf() =>
        CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("paladin", 2, 2), ("elf", 3, 1));

    [Fact]
    public void Snapshots_events_commands_and_results_survive_the_wire()
    {
        var sim = PaladinAndElf();
        sim.Spawn("skeleton", 2, 5);
        sim.Run(0.1);
        var snapshot = SnapshotBuilder.From(sim);
        var back = CombatWire.Read<CombatSnapshot>(CombatWire.Write(snapshot));
        Assert.Equal(CombatWire.Write(snapshot), CombatWire.Write(back));

        var events = new List<CombatEvent> { new(CombatEventKind.EnemyDamaged, 3, 1, 12.5, new GridPos(2, 5), "x") };
        Assert.Equal(events, CombatWire.ReadEvents(CombatWire.WriteEvents(events)));

        var command = CombatCommand.Move(7, -1, 0);
        Assert.Equal(command, CombatWire.Read<CombatCommand>(CombatWire.Write(command)));

        var result = sim.Result();
        Assert.Equal(CombatWire.Write(result), CombatWire.Write(CombatWire.Read<FightResult>(CombatWire.Write(result))));
    }

    [Fact]
    public void The_host_sends_about_twenty_snapshots_a_second_and_every_event()
    {
        int snapshots = 0;
        var events = new List<CombatEvent>();
        var sim = PaladinAndElf();
        var host = new HostedCombatSession(new LocalCombatSession(sim, 1), events.AddRange, _ => snapshots++, _ => { });
        sim.Spawn("skeleton", 2, 5);
        for (int i = 0; i < 60; i++)
        {
            host.Update(1.0 / 60);
            host.TakeEvents();
        }
        Assert.InRange(snapshots, 19, 21);
        host.Send(CombatCommand.Use(1, AbilitySlot.Basic));
        host.Update(1.0 / 60);
        Assert.Contains(host.TakeEvents(), e => e.Kind == CombatEventKind.HeroAbility);
        Assert.Contains(events, e => e.Kind == CombatEventKind.HeroAbility);
    }

    [Fact]
    public void A_client_can_only_command_its_own_hero()
    {
        var sim = PaladinAndElf();
        var host = new HostedCombatSession(new LocalCombatSession(sim, 1), _ => { }, _ => { }, _ => { });
        var elf = sim.HeroOfPlayer(2);
        host.Receive(fromPlayerId: 3, CombatCommand.Move(2, -1, 0));
        Assert.Equal(new GridPos(3, 1), elf.Pos);
        host.Receive(fromPlayerId: 2, CombatCommand.Move(2, -1, 0));
        Assert.Equal(new GridPos(2, 1), elf.Pos);
    }

    [Fact]
    public void The_host_sends_the_result_once_when_the_fight_ends()
    {
        var results = new List<FightResult>();
        var sim = PaladinAndElf();
        var host = new HostedCombatSession(new LocalCombatSession(sim, 1), _ => { }, _ => { }, results.Add);
        sim.DebugWin();
        for (int i = 0; i < 10; i++) host.Update(0.1);
        Assert.Single(results);
        Assert.True(results[0].Won);
    }

    [Fact]
    public void A_client_answers_its_own_prompt_locally_and_sends_only_the_pass()
    {
        var sent = new List<CombatCommand>();
        var client = new RemoteCombatSession(2, sent.Add);
        var prompt = new PromptState { Id = 5, PlayerId = 2, Arrows = { "up", "left" }, Duration = 2, TimeLeft = 2 };
        client.ReceiveSnapshot(new CombatSnapshot { Prompts = { prompt } });

        client.Send(CombatCommand.Press(2, Arrow.Up));
        Assert.Equal(1, client.Snapshot.Prompts[0].Progress);
        client.Send(CombatCommand.Press(2, Arrow.Down)); // wrong: back to the start
        Assert.Equal(0, client.Snapshot.Prompts[0].Progress);
        client.Send(CombatCommand.Press(2, Arrow.Up));
        client.Send(CombatCommand.Press(2, Arrow.Left));
        Assert.Equal(new[] { CombatCommand.Answer(2, true) }, sent);
    }

    [Fact]
    public void A_new_prompt_starts_a_fresh_answer_and_other_players_prompts_are_ignored()
    {
        var sent = new List<CombatCommand>();
        var client = new RemoteCombatSession(2, sent.Add);
        client.ReceiveSnapshot(new CombatSnapshot { Prompts = { new() { Id = 1, PlayerId = 2, Arrows = { "up", "up" } } } });
        client.Send(CombatCommand.Press(2, Arrow.Up));
        client.ReceiveSnapshot(new CombatSnapshot { Prompts = { new() { Id = 2, PlayerId = 2, Arrows = { "down" } } } });
        Assert.Equal(0, client.Snapshot.Prompts[0].Progress);
        client.ReceiveSnapshot(new CombatSnapshot { Prompts = { new() { Id = 3, PlayerId = 1, Arrows = { "down" } } } });
        client.Send(CombatCommand.Press(2, Arrow.Down));
        Assert.Empty(sent);
    }

    [Fact]
    public void Client_moves_and_abilities_go_to_the_host()
    {
        var sent = new List<CombatCommand>();
        var client = new RemoteCombatSession(2, sent.Add);
        client.Send(CombatCommand.Move(2, 0, 1));
        client.Send(CombatCommand.Use(2, AbilitySlot.Ult));
        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public void A_remote_players_pass_resolves_their_heroes_prompt_on_the_host()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        sim.RemotePlayers.Add(1);
        var host = new HostedCombatSession(new LocalCombatSession(sim, 2), _ => { }, _ => { }, _ => { });
        var (cleric, elf) = (sim.Heroes[0], sim.Heroes[1]);
        elf.Hp = 10;
        ((Quest.Combat.Heroes.ClericKit)cleric.Kit).Meter.Add(50);
        sim.Use(cleric, AbilitySlot.Ult);
        Assert.Equal(0.5, cleric.Kit.ActivePrompt.Allowance, 6);
        host.Receive(1, CombatCommand.Answer(1, true));
        Assert.Equal(50, elf.Hp, 6);
    }

    [Fact]
    public void A_player_who_leaves_mid_fight_loses_their_hero()
    {
        var sim = PaladinAndElf();
        sim.RemovePlayer(2);
        Assert.Single(sim.Heroes);
        Assert.Null(sim.HeroOfPlayer(2));
        sim.Run(1);
        Assert.False(sim.IsOver);
    }
}

/// <summary>The lobby can be sent over the network and arrives unchanged.</summary>
public class LobbyWireTests
{
    [Fact]
    public void The_lobby_survives_the_wire()
    {
        var lobby = new LobbyState { VoteTimerSeconds = 20, Seed = "abc" };
        lobby.Add(1, "Host", isHost: true);
        lobby.Add(7, "Player 2", isHost: false);
        lobby.TryPick(7, HeroClasses.Pirate);
        lobby.TryLock(7);
        var back = CombatWire.Read<LobbyState>(CombatWire.Write(lobby));
        Assert.Equal(CombatWire.Write(lobby), CombatWire.Write(back));
        Assert.Equal(HeroClasses.Pirate, back.Player(7).ClassKey);
        Assert.True(back.Player(7).Locked);
        Assert.Equal(1, back.Host.PlayerId);
    }

    [Fact]
    public void Votes_keyed_by_player_survive_the_wire()
    {
        var votes = new Dictionary<int, int> { [1] = 0, [123456] = 2 };
        Assert.Equal(votes, CombatWire.Read<Dictionary<int, int>>(CombatWire.Write(votes)));
    }
}
