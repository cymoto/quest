using System.Linq;
using Quest.Combat;
using Quest.Combat.Units;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>Each fight-start change from story events alters the fight as PLAN.md section 6.5 says.</summary>
public class FightStartTests
{
    private const double Step = 1.0 / 60;

    /// <summary>A solo Elf fight with real waves and the given changes.</summary>
    private static CombatSim FightWith(System.Action<NextFightChanges> change)
    {
        var tuning = TestData.Tuning();
        var setup = new FightSetup { FightKey = "fight1", Seed = "flags" };
        setup.Heroes.Add(HeroSetup.Fresh(1, HeroClasses.Elf, tuning));
        change(setup.Changes);
        return new CombatSim(setup, tuning);
    }

    /// <summary>Steps until the first enemy appears; returns the sim time it appeared.</summary>
    private static double RunUntilFirstEnemy(CombatSim sim)
    {
        while (sim.Enemies.Count == 0 && sim.Time < 30) sim.Step(Step);
        return sim.Time;
    }

    [Fact]
    public void Ambush_spawns_enemies_two_squares_closer()
    {
        var plain = FightWith(_ => { });
        var ambushed = FightWith(c => c.Flags.Add("ambush"));
        RunUntilFirstEnemy(plain);
        RunUntilFirstEnemy(ambushed);
        Assert.Equal(plain.Grid.LastCol, plain.Enemies[0].Pos.Col);
        Assert.Equal(plain.Grid.LastCol - 2, ambushed.Enemies[0].Pos.Col);
    }

    [Fact]
    public void Headstart_delays_the_first_wave_by_two_seconds()
    {
        double plain = RunUntilFirstEnemy(FightWith(_ => { }));
        double headstart = RunUntilFirstEnemy(FightWith(c => c.Flags.Add("headstart")));
        Assert.Equal(2, headstart - plain, 1);
    }

    [Fact]
    public void Shield_gives_every_hero_thirty_shield_for_six_seconds()
    {
        var sim = FightWith(c => c.Flags.Add("shield"));
        var hero = sim.OnlyHero();
        Assert.Equal(30, hero.Shield, 6);
        sim.Run(5.9);
        Assert.Equal(30, hero.Shield, 6);
        sim.Run(0.2);
        Assert.Equal(0, hero.Shield, 6);
    }

    [Fact]
    public void Slow_halves_enemy_speed_for_the_first_five_seconds()
    {
        var sim = FightWith(c => c.Flags.Add("slow"));
        RunUntilFirstEnemy(sim);
        sim.Step(Step);
        Assert.Equal(0.5, sim.Enemies[0].SpeedFactor, 6);
        sim.Run(5 - sim.Time + 0.1);
        Assert.Equal(1, sim.Enemies[0].SpeedFactor, 6);
    }

    [Fact]
    public void A_ready_ability_starts_the_fight_off_cooldown()
    {
        var plain = FightWith(_ => { }).OnlyHero();
        var ready = FightWith(c => c.Ready.Add((HeroClasses.Elf, "ult"))).OnlyHero();
        Assert.False(plain.IsReady(AbilitySlot.Ult));
        Assert.True(ready.IsReady(AbilitySlot.Ult));
        Assert.False(ready.IsReady(AbilitySlot.Skill));
    }

    [Fact]
    public void Extra_and_removed_spawns_change_wave_one()
    {
        int plain = FightWith(_ => { }).Plan.Waves[0].Total;
        Assert.Equal(plain + 2, FightWith(c => c.AddSpawn("bone_hound", 2)).Plan.Waves[0].Total);
        Assert.Equal(plain - 1, FightWith(c => c.AddRemove("skeleton", 1)).Plan.Waves[0].Total);
    }
}

/// <summary>Picking, locking and starting in the lobby (PLAN.md section 11).</summary>
public class LobbyTests
{
    private static LobbyState TwoPlayers()
    {
        var lobby = new LobbyState();
        lobby.Add(1, "Host", isHost: true);
        lobby.Add(2, "Guest", isHost: false);
        return lobby;
    }

    [Fact]
    public void Confirming_a_class_card_picks_then_locks_then_starts()
    {
        var lobby = TwoPlayers();
        Assert.Equal(ClassConfirm.Pick, lobby.ConfirmOn(1, HeroClasses.Elf));
        lobby.TryPick(1, HeroClasses.Elf);
        Assert.Equal(ClassConfirm.Lock, lobby.ConfirmOn(1, HeroClasses.Elf));
        lobby.TryLock(1);
        Assert.Equal(ClassConfirm.None, lobby.ConfirmOn(1, HeroClasses.Elf)); // the guest hasn't locked yet
        lobby.TryPick(2, HeroClasses.Pirate);
        lobby.TryLock(2);
        Assert.Equal(ClassConfirm.Start, lobby.ConfirmOn(1, HeroClasses.Elf));
        Assert.Equal(ClassConfirm.None, lobby.ConfirmOn(2, HeroClasses.Pirate)); // only the host starts
    }

    [Fact]
    public void Confirming_a_class_card_someone_else_has_or_after_locking_does_nothing()
    {
        var lobby = TwoPlayers();
        lobby.TryPick(2, HeroClasses.Elf);
        Assert.Equal(ClassConfirm.None, lobby.ConfirmOn(1, HeroClasses.Elf));
        lobby.TryPick(1, HeroClasses.Cleric);
        lobby.TryLock(1);
        Assert.Equal(ClassConfirm.None, lobby.ConfirmOn(1, HeroClasses.Pirate));
    }

    [Fact]
    public void Nobody_can_pick_a_class_someone_else_has()
    {
        var lobby = TwoPlayers();
        Assert.True(lobby.TryPick(1, HeroClasses.Elf));
        Assert.False(lobby.TryPick(2, HeroClasses.Elf));
        Assert.True(lobby.TryPick(2, HeroClasses.Pirate));
    }

    [Fact]
    public void Players_can_change_until_they_lock()
    {
        var lobby = TwoPlayers();
        lobby.TryPick(1, HeroClasses.Elf);
        Assert.True(lobby.TryPick(1, HeroClasses.Cleric));
        Assert.Null(lobby.HolderOf(HeroClasses.Elf));
        Assert.True(lobby.TryLock(1));
        Assert.False(lobby.TryPick(1, HeroClasses.Elf));
    }

    [Fact]
    public void The_run_can_start_only_when_everyone_has_locked()
    {
        var lobby = TwoPlayers();
        Assert.False(lobby.TryLock(2)); // no class yet
        lobby.TryPick(1, HeroClasses.Elf);
        lobby.TryLock(1);
        Assert.False(lobby.EveryoneLocked);
        lobby.TryPick(2, HeroClasses.Paladin);
        lobby.TryLock(2);
        Assert.True(lobby.EveryoneLocked);
        lobby.ResetPicks();
        Assert.False(lobby.EveryoneLocked);
    }
}

/// <summary>A story vote: when it closes (everyone voted, or the timer ran out), leavers, and refused choices.</summary>
public class VoteSessionTests
{
    [Fact]
    public void Closes_when_everyone_has_voted_and_votes_lock()
    {
        var votes = new Quest.Story.VoteSession(new[] { 1, 2 }, 3, 0);
        Assert.True(votes.Cast(1, 0));
        Assert.False(votes.Cast(1, 2));
        Assert.False(votes.IsClosed);
        Assert.True(votes.Cast(2, 1));
        Assert.True(votes.IsClosed);
    }

    [Fact]
    public void The_timer_closes_the_vote_without_the_players_who_did_not_vote()
    {
        var votes = new Quest.Story.VoteSession(new[] { 1, 2, 3 }, 2, 10);
        votes.Cast(1, 1);
        votes.Tick(9.9);
        Assert.False(votes.IsClosed);
        votes.Tick(0.2);
        Assert.True(votes.IsClosed);
        Assert.Single(votes.Votes);
    }

    [Fact]
    public void A_player_leaving_is_no_longer_waited_for()
    {
        var votes = new Quest.Story.VoteSession(new[] { 1, 2 }, 2, 0);
        votes.Cast(1, 0);
        votes.RemovePlayer(2);
        Assert.True(votes.IsClosed);
    }

    [Fact]
    public void Out_of_range_choices_are_refused()
    {
        var votes = new Quest.Story.VoteSession(new[] { 1 }, 2, 0);
        Assert.False(votes.Cast(1, 2));
        Assert.False(votes.Cast(9, 0));
    }
}
