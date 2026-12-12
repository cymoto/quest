using System.Linq;
using Quest.Combat;
using Quest.Combat.Units;
using Xunit;

namespace Quest.Tests;

/// <summary>A projectile hits the first unit it reaches, whichever of them moved (bug report: shots passing through).</summary>
public class ProjectileCollisionTests
{
    private static Projectile HeroShot(CombatSim sim, HeroUnit hero, double x, int dir = Facing.Right, bool pierces = false)
    {
        hero.Facing = dir;
        var shot = sim.ShootFromHero(hero, ProjectileKind.Arrow, hero.Pos.Row, 6, 10, pierces);
        shot.X = x;
        return shot;
    }

    private static Projectile EnemyShot(CombatSim sim, EnemyUnit shooter, int row, double x, int dir = Facing.Left)
    {
        shooter.Facing = dir;
        var shot = sim.ShootFromEnemy(shooter, 6, 7);
        shot.Row = row;
        shot.X = x;
        return shot;
    }

    [Fact]
    public void An_enemy_walking_into_a_shot_from_the_front_is_hit_instead_of_the_one_behind()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var first = sim.Spawn("boss", 2, 4);
        var behind = sim.Spawn("boss", 2, 7);
        first.Frozen = behind.Frozen = true;
        HeroShot(sim, sim.OnlyHero(), x: 3.6);
        sim.MoveEnemy(first, new GridPos(2, 3)); // steps past the arrow between two frames
        sim.Run(1);
        Assert.True(first.Hp < first.MaxHp);
        Assert.Equal(behind.MaxHp, behind.Hp, 6);
    }

    [Fact]
    public void An_enemy_stepping_into_the_row_onto_a_shot_is_hit()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var stepper = sim.Spawn("boss", 1, 3);
        var behind = sim.Spawn("boss", 2, 7);
        stepper.Frozen = behind.Frozen = true;
        HeroShot(sim, sim.OnlyHero(), x: 3.2);
        sim.MoveEnemy(stepper, new GridPos(2, 3));
        sim.Run(1);
        Assert.True(stepper.Hp < stepper.MaxHp);
        Assert.Equal(behind.MaxHp, behind.Hp, 6);
    }

    [Fact]
    public void An_enemy_stepping_into_the_row_behind_a_shot_is_not_hit()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var stepper = sim.Spawn("boss", 1, 3);
        stepper.Frozen = true;
        HeroShot(sim, sim.OnlyHero(), x: 3.8);
        sim.MoveEnemy(stepper, new GridPos(2, 3));
        sim.Run(1);
        Assert.Equal(stepper.MaxHp, stepper.Hp, 6);
    }

    [Fact]
    public void A_hero_stepping_through_an_enemy_arrow_is_hit()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 3), ("pirate", 2, 0));
        var (elf, pirate) = (sim.Heroes[0], sim.Heroes[1]);
        var archer = sim.Spawn("skeleton_archer", 0, 9);
        archer.Frozen = true;
        EnemyShot(sim, archer, row: 2, x: 4.4);
        Assert.True(sim.Move(elf, 0, 1)); // steps from 3 onto square 4, where the arrow is
        sim.Run(1);
        Assert.True(elf.Hp < elf.MaxHp);
        Assert.Equal(pirate.MaxHp, pirate.Hp, 6);
    }

    [Fact]
    public void A_hero_walking_past_an_enemy_arrow_between_frames_is_hit()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 4), ("pirate", 2, 0));
        var (elf, pirate) = (sim.Heroes[0], sim.Heroes[1]);
        var archer = sim.Spawn("skeleton_archer", 0, 9);
        archer.Frozen = true;
        EnemyShot(sim, archer, row: 2, x: 4.6); // just right of the elf, flying left
        elf.Facing = Facing.Right;
        Assert.True(sim.Move(elf, 0, 1)); // 4 -> 5: crosses the arrow
        sim.Run(1);
        Assert.True(elf.Hp < elf.MaxHp);
        Assert.Equal(pirate.MaxHp, pirate.Hp, 6);
    }

    [Fact]
    public void A_shot_hits_the_nearest_of_two_enemies_in_its_row()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var near = sim.Spawn("boss", 2, 3);
        var far = sim.Spawn("boss", 2, 6);
        near.Frozen = far.Frozen = true;
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(2);
        Assert.True(near.Hp < near.MaxHp);
        Assert.Equal(far.MaxHp, far.Hp, 6);
    }

    [Fact]
    public void A_shot_hits_an_enemy_right_in_front_of_the_shooter()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var adjacent = sim.Spawn("boss", 2, 3);
        adjacent.Frozen = true;
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(1);
        Assert.True(adjacent.Hp < adjacent.MaxHp);
    }

    [Fact]
    public void A_shot_leftwards_hits_the_first_enemy_to_its_left()
    {
        var sim = CombatTestKit.Solo("elf", 2, 8);
        var near = sim.Spawn("boss", 2, 5);
        var far = sim.Spawn("boss", 2, 1);
        near.Frozen = far.Frozen = true;
        sim.OnlyHero().Facing = Facing.Left;
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(2);
        Assert.True(near.Hp < near.MaxHp);
        Assert.Equal(far.MaxHp, far.Hp, 6);
    }

    [Fact]
    public void A_piercing_shot_hits_every_enemy_once_even_when_one_walks_into_it()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var walker = sim.Spawn("boss", 2, 4);
        var far = sim.Spawn("boss", 2, 7);
        walker.Frozen = far.Frozen = true;
        HeroShot(sim, sim.OnlyHero(), x: 3.6, pierces: true);
        sim.MoveEnemy(walker, new GridPos(2, 3));
        sim.Run(2);
        Assert.Equal(walker.MaxHp - sim.Stats.DamageDealt(10, sim.OnlyHero().Stats.STR), walker.Hp, 6);
        Assert.True(far.Hp < far.MaxHp);
    }

    [Fact]
    public void Enemy_arrows_pass_over_enemies_and_hero_shots_pass_over_heroes()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 0), ("pirate", 2, 3));
        var (elf, pirate) = (sim.Heroes[0], sim.Heroes[1]);
        var archer = sim.Spawn("skeleton_archer", 2, 9);
        var skeleton = sim.Spawn("boss", 2, 6);
        archer.Frozen = skeleton.Frozen = true;
        EnemyShot(sim, archer, row: 2, x: 8.4);
        sim.Run(0.6); // the enemy arrow crosses the skeleton's square
        Assert.Equal(skeleton.MaxHp, skeleton.Hp, 6);
        sim.Run(2);
        Assert.True(pirate.Hp < pirate.MaxHp); // first hero it reaches
        Assert.Equal(elf.MaxHp, elf.Hp, 6);
    }

    [Fact]
    public void A_shot_ends_at_the_grid_edge()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(5);
        Assert.Empty(sim.Projectiles);
    }
}
