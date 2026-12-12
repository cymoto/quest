using Quest.Combat;
using Quest.Combat.Units;
using Xunit;

namespace Quest.Tests;

/// <summary>Where heroes can walk and how far their basic attacks reach.</summary>
public class HeroRangeAndMovementTests
{
    [Theory]
    [InlineData(0, 0, -1, 0)]
    [InlineData(0, 0, 0, -1)]
    [InlineData(5, 9, 1, 0)]
    [InlineData(5, 9, 0, 1)]
    public void A_hero_cannot_walk_off_the_grid(int row, int col, int dRow, int dCol)
    {
        var sim = CombatTestKit.Solo("elf", row, col);
        Assert.False(sim.TryMove(sim.OnlyHero().Id, dRow, dCol));
        Assert.Equal(new GridPos(row, col), sim.OnlyHero().Pos);
    }

    [Fact]
    public void A_hero_cannot_walk_onto_an_enemy_or_another_hero()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 2), ("pirate", 3, 2));
        var skeleton = sim.Spawn("skeleton", 2, 3);
        skeleton.Frozen = true;
        Assert.False(sim.TryMove(sim.Heroes[0].Id, 0, 1));
        Assert.False(sim.TryMove(sim.Heroes[0].Id, 1, 0));
        Assert.Equal(new GridPos(2, 2), sim.Heroes[0].Pos);
    }

    [Fact]
    public void A_hero_waits_out_the_move_cooldown_between_steps()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var elf = sim.OnlyHero();
        Assert.True(sim.TryMove(elf.Id, 0, 1));
        Assert.False(sim.TryMove(elf.Id, 0, 1));
        sim.Run(sim.Tuning.Num("general.moveCooldown") + 0.01);
        Assert.True(sim.TryMove(elf.Id, 0, 1));
        Assert.Equal(new GridPos(2, 4), elf.Pos);
    }

    [Theory]
    [InlineData("paladin")]
    [InlineData("cleric")]
    public void Melee_basics_hit_the_square_in_front_and_nothing_further(string classKey)
    {
        var sim = CombatTestKit.Solo(classKey, 2, 2);
        var near = sim.Spawn("boss", 2, 3);
        near.Frozen = true;
        Assert.True(sim.Use(sim.OnlyHero(), AbilitySlot.Basic));
        sim.Run(0.5);
        Assert.True(near.Hp < near.MaxHp);

        var far = CombatTestKit.Solo(classKey, 2, 2);
        var two = far.Spawn("boss", 2, 4);
        two.Frozen = true;
        far.Use(far.OnlyHero(), AbilitySlot.Basic);
        far.Run(0.5);
        Assert.Equal(two.MaxHp, two.Hp, 6);
    }

    [Fact]
    public void A_melee_basic_hits_the_way_the_hero_faces()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 5);
        var behind = sim.Spawn("boss", 2, 4);
        behind.Frozen = true;
        sim.OnlyHero().Facing = Facing.Right;
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(0.5);
        Assert.Equal(behind.MaxHp, behind.Hp, 6);
    }

    [Fact]
    public void An_arrow_stays_in_its_row()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var other = sim.Spawn("boss", 3, 5);
        other.Frozen = true;
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(3);
        Assert.Equal(other.MaxHp, other.Hp, 6);
    }
}
