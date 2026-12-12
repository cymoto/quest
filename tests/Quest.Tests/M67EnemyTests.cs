using System.Linq;
using Quest.Combat;
using Quest.Combat.Units;
using Xunit;

namespace Quest.Tests;

/// <summary>The armored skeleton (PLAN.md section 6.2, M6.7).</summary>
public class ArmoredSkeletonTests
{
    [Fact]
    public void Armor_takes_8_off_a_basic_hit()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var armored = sim.Spawn("armored_skeleton", 2, 4);
        armored.Frozen = true;
        sim.Use(paladin, AbilitySlot.Basic);
        double hit = sim.Stats.DamageDealt(sim.Tuning.Num("paladin.basicDmg"), paladin.Stats.STR);
        Assert.Equal(armored.MaxHp - (hit - 8), armored.Hp, 6);
    }

    [Fact]
    public void Armor_never_takes_a_hit_below_1()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var armored = sim.Spawn("armored_skeleton", 2, 4);
        sim.DamageEnemy(armored, 3, null);
        Assert.Equal(armored.MaxHp - 1, armored.Hp, 6);
    }

    [Fact]
    public void Armor_takes_nothing_off_the_holy_lance()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var armored = sim.Spawn("armored_skeleton", 2, 5);
        armored.Frozen = true;
        sim.Use(paladin, AbilitySlot.Skill);
        sim.Run(sim.Tuning.Num("paladin.holyLance.hitDelay") + 0.02);
        double hit = sim.Stats.DamageDealt(sim.Tuning.Num("paladin.holyLance.dmg"), paladin.Stats.STR);
        Assert.Equal(armored.MaxHp - hit, armored.Hp, 6);
    }

    [Fact]
    public void Armor_takes_nothing_off_the_holy_arrow()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 3);
        var cleric = sim.OnlyHero();
        var armored = sim.Spawn("armored_skeleton", 2, 6);
        armored.Frozen = true;
        sim.ShootFromHero(cleric, ProjectileKind.HolyArrow, 2, 10, 20);
        sim.Run(1);
        Assert.Equal(armored.MaxHp - sim.Stats.DamageDealt(20, cleric.Stats.STR), armored.Hp, 6);
    }

    [Fact]
    public void The_armored_skeleton_uses_its_own_sheet()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var armored = sim.Spawn("armored_skeleton", 2, 4);
        Assert.Equal("armored_skeleton", armored.Sheet);
        Assert.Null(armored.Type.Tint);
    }
}
