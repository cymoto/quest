using System.Linq;
using Quest.Combat;
using Quest.Combat.Units;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>Enemies move toward and attack the nearest standing hero (bug report: enemies not tracking players).</summary>
public class EnemyTargetingTests
{
    [Fact]
    public void An_enemy_with_a_hero_behind_it_in_its_row_turns_and_attacks()
    {
        var sim = CombatTestKit.Solo("elf", 2, 7);
        var elf = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 5); // facing left, the elf is behind it
        sim.Run(3.05);
        Assert.Equal(Facing.Right, skeleton.Facing);
        Assert.True(elf.Hp < elf.MaxHp);
    }

    [Fact]
    public void An_enemy_right_above_a_hero_comes_around_and_attacks()
    {
        var sim = CombatTestKit.Solo("elf", 3, 5);
        var elf = sim.OnlyHero();
        sim.Spawn("skeleton", 2, 5);
        sim.Run(5.05);
        Assert.True(elf.Hp < elf.MaxHp);
    }

    [Fact]
    public void An_enemy_heads_for_the_nearest_hero()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 0, 1), ("pirate", 4, 6));
        var skeleton = sim.Spawn("skeleton", 3, 9);
        sim.Run(1.05);
        Assert.Equal(4, skeleton.Pos.Row);
    }

    [Fact]
    public void An_enemy_follows_a_hero_who_changes_rows()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var elf = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 6);
        sim.Run(1.05);
        Assert.Equal(new GridPos(2, 5), skeleton.Pos);
        sim.Move(elf, 2, 0);
        sim.Move(elf, 2, 0);
        sim.Run(2.05);
        Assert.Equal(4, skeleton.Pos.Row);
    }

    [Fact]
    public void An_enemy_ignores_downed_heroes_and_goes_for_one_still_standing()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 6), ("pirate", 5, 6));
        var (elf, pirate) = (sim.Heroes[0], sim.Heroes[1]);
        sim.DamageHero(elf, 10000, 0);
        var skeleton = sim.Spawn("skeleton", 2, 8);
        sim.Run(3.05);
        Assert.Equal(5, skeleton.Pos.Row);
        Assert.Equal(new GridPos(2, 6), elf.Pos);
    }

    [Fact]
    public void An_enemy_never_steps_onto_a_standing_heros_square_and_never_leaves_the_grid()
    {
        var tuning = TestData.Tuning();
        var setup = new FightSetup { FightKey = "mixedTest", Seed = "walk" };
        foreach (var classKey in HeroClasses.All)
        {
            var hero = HeroSetup.Fresh(setup.Heroes.Count + 1, classKey, tuning);
            hero.PlayerControlled = false;
            setup.Heroes.Add(hero);
        }
        var sim = new CombatSim(setup, tuning);
        foreach (var hero in sim.Heroes) hero.Invulnerable = true;
        var rng = new SeededRandom("wander");
        for (int frame = 0; frame < 60 * 90; frame++)
        {
            if (frame % 20 == 0) WanderEveryHero(sim, rng);
            sim.Step(1.0 / 60);
            foreach (var enemy in sim.Enemies.Where(e => !e.IsDead))
            {
                Assert.True(sim.Grid.Contains(enemy.Pos), $"{enemy.Type.Id} left the grid at {enemy.Pos}");
                Assert.Null(sim.Grid.StandingHeroAt(enemy.Pos));
            }
        }
    }

    private static void WanderEveryHero(CombatSim sim, SeededRandom rng)
    {
        foreach (var hero in sim.Heroes)
        {
            var (dRow, dCol) = rng.Pick(new[] { (1, 0), (-1, 0), (0, 1), (0, -1) });
            sim.TryMove(hero.Id, dRow, dCol);
        }
    }

    [Theory]
    [InlineData("skeleton", 1)]
    [InlineData("spearman", 1)]
    [InlineData("club_troll", 1)]
    [InlineData("boss", 1)]
    public void Melee_enemies_strike_only_within_their_reach(string type, int reach)
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var elf = sim.OnlyHero();
        var enemy = sim.Spawn(type, 2, 2 + reach + 1);
        enemy.Frozen = false;
        sim.Step(enemy.StepInterval + 0.01);
        Assert.Equal(elf.MaxHp, elf.Hp, 6); // one square too far: it steps in
        Assert.Equal(new GridPos(2, 2 + reach), enemy.Pos);
    }

    [Fact]
    public void The_ice_wizard_holds_his_column_but_strikes_a_hero_next_to_him()
    {
        var sim = CombatTestKit.Solo("elf", 2, 3);
        var elf = sim.OnlyHero();
        var wizard = sim.Spawn("ice_wizard", 2, 5);
        sim.Run(1 / 0.8 + 0.01);
        Assert.Equal(new GridPos(2, 5), wizard.Pos); // holds at column 5
        Assert.Equal(elf.MaxHp, elf.Hp, 6);
        sim.Move(elf, 0, 1);
        sim.Run(1 / 0.8 + 0.01);
        Assert.True(elf.Hp < elf.MaxHp);
    }

    [Fact]
    public void Archers_only_shoot_along_their_row_toward_the_left()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 2), ("pirate", 1, 2));
        var archer = sim.Spawn("skeleton_archer", 2, 9);
        sim.Run(0.5);
        var arrow = Assert.Single(sim.Projectiles);
        Assert.Equal(2, arrow.Row);
        Assert.Equal(Facing.Left, arrow.Dir);
        Assert.Equal(new GridPos(2, 9), archer.Pos);
    }

    [Fact]
    public void An_archer_does_not_shoot_at_a_hero_behind_it()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 8));
        sim.Spawn("skeleton_archer", 2, 7);
        sim.Run(3);
        Assert.Empty(sim.Projectiles);
    }

    [Fact]
    public void A_rock_troll_moves_to_the_row_of_a_hero_in_front_not_one_behind_it()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 8), ("pirate", 0, 2));
        var troll = sim.Spawn("rock_troll", 2, 7);
        sim.Run(troll.StepInterval + 0.01); // one step
        Assert.Equal(new GridPos(1, 7), troll.Pos);
    }
}
