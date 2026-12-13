using System.Linq;
using Quest.Combat;
using Xunit;

namespace Quest.Tests;

/// <summary>Heroes moving on the grid: every square is reachable, the edges and other units block, moves take time.</summary>
public class HeroMovementTests
{
    [Fact]
    public void Hero_can_reach_every_square()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var hero = sim.OnlyHero();
        for (int row = 0; row < 6; row++)
        {
            for (int col = 0; col < 9; col++) Assert.True(sim.Move(hero, 0, row % 2 == 0 ? 1 : -1));
            if (row < 5) Assert.True(sim.Move(hero, 1, 0));
        }
        Assert.Equal(new GridPos(5, 0), hero.Pos);
    }

    [Fact]
    public void Hero_cannot_leave_the_grid()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var hero = sim.OnlyHero();
        Assert.False(sim.Move(hero, -1, 0));
        Assert.False(sim.Move(hero, 0, -1));
        sim.Move(hero, 0, 0);
        Assert.Equal(new GridPos(0, 0), hero.Pos);
    }

    [Fact]
    public void Hero_cannot_enter_a_square_with_a_hero_or_an_enemy()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("paladin", 2, 3), ("cleric", 2, 2));
        var paladin = sim.Heroes[0];
        Assert.False(sim.Move(paladin, 0, -1));
        sim.Spawn("skeleton", 3, 3);
        Assert.False(sim.Move(paladin, 1, 0));
        Assert.Equal(new GridPos(2, 3), paladin.Pos);
    }

    [Fact]
    public void Moves_wait_for_the_move_delay()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var hero = sim.OnlyHero();
        Assert.True(sim.TryMove(hero.Id, 0, 1));
        Assert.False(sim.TryMove(hero.Id, 0, 1));
        sim.Run(0.16);
        Assert.True(sim.TryMove(hero.Id, 0, 1));
    }

    [Fact]
    public void Moving_left_or_right_turns_the_hero()
    {
        var sim = CombatTestKit.Solo("elf", 1, 1);
        var hero = sim.OnlyHero();
        Assert.Equal(Facing.Right, hero.Facing);
        sim.Move(hero, 0, -1);
        Assert.Equal(Facing.Left, hero.Facing);
        sim.Move(hero, 1, 0);
        Assert.Equal(Facing.Left, hero.Facing);
    }
}

/// <summary>The basic skeleton: how often and where it walks, and how it attacks the hero in front of it.</summary>
public class SkeletonTests
{
    [Fact]
    public void Skeleton_steps_once_a_second()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 0);
        var skeleton = sim.Spawn("skeleton", 2, 9);
        sim.Run(0.95);
        Assert.Equal(9, skeleton.Pos.Col);
        sim.Run(0.1);
        Assert.Equal(8, skeleton.Pos.Col);
        sim.Run(1.0);
        Assert.Equal(7, skeleton.Pos.Col);
    }

    [Fact]
    public void Skeletons_can_share_a_square()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 0);
        var a = sim.Spawn("skeleton", 2, 8);
        var b = sim.Spawn("skeleton", 2, 9);
        b.StepTimer = 0.99;
        sim.Run(0.05);
        Assert.Equal(new GridPos(2, 8), b.Pos);
        Assert.Equal(a.Pos, b.Pos);
    }

    [Fact]
    public void Skeleton_moves_toward_the_nearest_row_with_a_hero()
    {
        var sim = CombatTestKit.Solo("paladin", 4, 0);
        var skeleton = sim.Spawn("skeleton", 1, 9);
        sim.Run(1.01);
        Assert.Equal(new GridPos(2, 9), skeleton.Pos);
        sim.Run(2.0);
        Assert.Equal(new GridPos(4, 9), skeleton.Pos);
        sim.Run(1.0);
        Assert.Equal(new GridPos(4, 8), skeleton.Pos);
    }

    [Fact]
    public void Skeleton_turns_at_both_edges()
    {
        var sim = CombatTestKit.Solo("paladin", 1, 5);
        var skeleton = sim.Spawn("skeleton", 1, 0);
        sim.Run(1.01);
        Assert.Equal(Facing.Right, skeleton.Facing);
        Assert.Equal(new GridPos(1, 0), skeleton.Pos);

        var other = sim.Spawn("skeleton", 1, 9, Facing.Right);
        sim.Run(1.0);
        Assert.Equal(Facing.Left, other.Facing);
    }

    [Fact]
    public void Skeleton_hits_the_hero_in_front()
    {
        var sim = CombatTestKit.Solo("elf", 2, 4);
        var hero = sim.OnlyHero();
        sim.Spawn("skeleton", 2, 5);
        double before = hero.Hp;
        sim.Run(1.01);
        double expected = sim.Stats.DamageTaken(sim.Tuning.Num("enemies.skeleton.dmg"), hero.Stats.DEF);
        Assert.Equal(before - expected, hero.Hp, 6);
    }

    [Fact]
    public void Skeleton_walks_over_downed_heroes_but_not_standing_ones()
    {
        var tuning = CombatTestKit.QuietTuning();
        var sim = CombatTestKit.Fight(tuning, ("elf", 0, 0), ("pirate", 2, 4));
        var pirate = sim.Heroes[1];
        sim.DamageHero(pirate, 10000, 0);
        Assert.True(pirate.IsDown);
        var skeleton = sim.Spawn("skeleton", 2, 5);
        sim.Run(1.01);
        // Row 2 now has no standing hero, so it heads for row 0 instead of hitting the downed pirate.
        Assert.Equal(new GridPos(1, 5), skeleton.Pos);
    }
}

/// <summary>Waves of enemies: their size for the party, where they spawn, and winning or losing the fight.</summary>
public class WaveTests
{
    [Fact]
    public void Wave_sizes_scale_with_party_size()
    {
        var tuning = TestData.Tuning();
        var solo = Quest.Combat.Waves.FightPlan.Build(tuning, "fight2", 1, new Quest.Core.NextFightChanges());
        var full = Quest.Combat.Waves.FightPlan.Build(tuning, "fight2", 4, new Quest.Core.NextFightChanges());
        Assert.Equal(new[] { 5, 8, 10, 13, 15 }, solo.Waves.Select(w => w.Total));
        Assert.Equal(new[] { 8, 12, 16, 20, 24 }, full.Waves.Select(w => w.Total));
    }

    [Fact]
    public void Clearing_every_wave_wins_the_fight()
    {
        var tuning = TestData.Tuning();
        tuning.Root["fights"]!["fight1"]!["waves"] = new System.Text.Json.Nodes.JsonArray(1, 1);
        tuning.Set("fights.fight1.spearmanChance", 0);
        var sim = CombatTestKit.Fight(tuning, ("paladin", 0, 0));
        var hero = sim.OnlyHero();
        hero.Invulnerable = true;
        for (int i = 0; i < 400 && !sim.IsOver; i++)
        {
            sim.Run(0.1);
            foreach (var e in sim.Enemies.ToList()) sim.DamageEnemy(e, 1000, hero);
        }
        Assert.Equal(FightOutcome.Won, sim.Outcome);
        Assert.Equal(2, sim.Waves.WavesCleared);
    }

    [Fact]
    public void Waves_cleared_counts_only_finished_waves()
    {
        var tuning = TestData.Tuning();
        tuning.Root["fights"]!["fight1"]!["waves"] = new System.Text.Json.Nodes.JsonArray(1, 1);
        tuning.Set("fights.fight1.spearmanChance", 0);
        var sim = CombatTestKit.Fight(tuning, ("paladin", 0, 0));
        sim.OnlyHero().Invulnerable = true;
        Assert.Equal(0, sim.Waves.WavesCleared);

        while (sim.Enemies.Count == 0) sim.Run(0.1);
        Assert.Equal(0, sim.Waves.WavesCleared);

        foreach (var e in sim.Enemies.ToList()) sim.DamageEnemy(e, 1000, sim.OnlyHero());
        sim.Run(0.1);
        // Wave 1 is cleared and the pause before wave 2 is running.
        Assert.Equal(1, sim.Waves.WavesCleared);
    }

    [Fact]
    public void Losing_every_hero_loses_the_fight()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        sim.DamageHero(sim.OnlyHero(), 10000, 0);
        sim.Run(0.1);
        Assert.Equal(FightOutcome.Lost, sim.Outcome);
    }

    [Fact]
    public void Enemies_spawn_on_the_last_column_facing_left()
    {
        var tuning = TestData.Tuning();
        var sim = CombatTestKit.Fight(tuning, ("paladin", 2, 3));
        sim.Run(1.6);
        var enemy = Assert.Single(sim.Enemies);
        Assert.Equal(9, enemy.Pos.Col);
        Assert.Equal(Facing.Left, enemy.Facing);
    }
}
