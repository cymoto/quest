using System;
using System.Linq;
using Quest.Combat;
using Quest.Combat.Units;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>How the shop's weapons and upgrades fight: the Paladin's hammer and sharper parry, the Pirate's cannons.</summary>
public class WeaponCombatTests
{
    /// <summary>A quiet fight with one hero whose loadout the test sets up (equips, upgrade levels).</summary>
    private static CombatSim Armed(string classKey, int row, int col, Action<Loadout> arm)
    {
        var tuning = CombatTestKit.QuietTuning();
        var hero = HeroSetup.Fresh(1, classKey, tuning);
        hero.Start = new GridPos(row, col);
        arm(hero.Loadout);
        var setup = new FightSetup { FightKey = "fight1", Seed = "test" };
        setup.Heroes.Add(hero);
        return new CombatSim(setup, tuning);
    }

    private static void Raise(Loadout loadout, string upgrade, int levels)
    {
        for (int i = 0; i < levels; i++) loadout.Raise(upgrade);
    }

    private static double StrScale(CombatSim sim) => 1 + sim.OnlyHero().Stats.STR * sim.Tuning.Num("stats.dmgPerSTR");

    // ---- the Paladin's hammer ----

    [Fact]
    public void The_hammer_lands_its_big_hit_on_the_square_in_front_after_the_wind_up()
    {
        var sim = Armed("paladin", 2, 3, l => l.Equip(Weapons.Hammer));
        var skeleton = sim.Spawn("skeleton", 2, 4);
        skeleton.Frozen = true; // stands still for the test
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        Assert.Equal(skeleton.MaxHp, skeleton.Hp); // still coming down
        sim.Run(sim.Tuning.Num("paladin.hammer.hitDelay") + 0.01);
        double expected = sim.Tuning.Num("paladin.hammer.dmg") * StrScale(sim);
        Assert.Equal(Math.Max(0, skeleton.MaxHp - expected), Math.Max(0, skeleton.Hp), 6);
        Assert.Contains(sim.TakeEvents(), e => e.Kind == CombatEventKind.HammerLanded && e.Pos == new GridPos(2, 4));
    }

    [Fact]
    public void The_hammer_is_slow_and_holds_him_in_place_while_it_comes_down()
    {
        var sim = Armed("paladin", 2, 3, l => l.Equip(Weapons.Hammer));
        var paladin = sim.OnlyHero();
        Assert.Equal(sim.Tuning.Num("paladin.hammer.cd"), paladin.Kit.CooldownLength(AbilitySlot.Basic), 6);
        sim.Use(paladin, AbilitySlot.Basic);
        Assert.False(sim.Move(paladin, 0, -1));
        Assert.False(paladin.Kit.CanAct);
        sim.Run(sim.Tuning.Num("paladin.hammer.hitDelay") + 0.01);
        Assert.True(sim.Move(paladin, 0, -1));
    }

    [Fact]
    public void Going_down_mid_swing_cancels_the_hammer()
    {
        var sim = Armed("paladin", 2, 3, l => l.Equip(Weapons.Hammer));
        var paladin = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 4);
        skeleton.Frozen = true;
        sim.Use(paladin, AbilitySlot.Basic);
        sim.DamageHero(paladin, 100000, 0);
        sim.Run(1);
        Assert.Equal(skeleton.MaxHp, skeleton.Hp);
    }

    [Fact]
    public void With_the_hammer_a_parry_blocks_the_hit_but_doesnt_hit_back()
    {
        var sim = Armed("paladin", 2, 3, l => l.Equip(Weapons.Hammer));
        var paladin = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Run(1.01);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        paladin.AnswerPrompt();
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        Assert.Equal(skeleton.MaxHp, skeleton.Hp, 6);
        Assert.Equal(1, paladin.Totals.Parries);
    }

    [Fact]
    public void With_the_hammer_a_parried_arrow_just_drops()
    {
        var sim = Armed("paladin", 2, 3, l => l.Equip(Weapons.Hammer));
        var paladin = sim.OnlyHero();
        sim.Spawn("skeleton_archer", 2, 8);
        sim.Run(3);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        paladin.AnswerPrompt();
        Assert.DoesNotContain(sim.Projectiles, p => p.Kind == ProjectileKind.ParriedArrow);
    }

    // ---- the Paladin's lance and its parry upgrade ----

    [Fact]
    public void Each_sharper_parry_level_adds_to_the_parry_damage()
    {
        var sim = Armed("paladin", 2, 3, l => Raise(l, Weapons.LanceParry, 2));
        var paladin = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Run(1.01);
        paladin.AnswerPrompt();
        double counter = sim.Tuning.Num("paladin.parryDmg") + 2 * sim.Tuning.Num("paladin.lance.parryDmgPerLevel");
        Assert.Equal(Math.Max(0, skeleton.MaxHp - counter * StrScale(sim)), Math.Max(0, skeleton.Hp), 6);
    }

    // ---- the Pirate's long cannon and its range ----

    [Fact]
    public void The_cannonball_drops_after_its_range()
    {
        var sim = Armed("pirate", 4, 0, _ => { });
        int range = sim.Tuning.Int("pirate.cannon.range");
        var inRange = sim.Spawn("skeleton", 4, range);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(2);
        Assert.True(inRange.Hp < inRange.MaxHp);

        sim = Armed("pirate", 4, 0, _ => { });
        var tooFar = sim.Spawn("skeleton", 4, range + 1);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(2);
        Assert.Equal(tooFar.MaxHp, tooFar.Hp);
        Assert.Empty(sim.Projectiles);
    }

    [Fact]
    public void A_longer_barrel_adds_range_per_level()
    {
        var sim = Armed("pirate", 4, 0, l => Raise(l, Weapons.CannonRange, 1));
        int range = sim.Tuning.Int("pirate.cannon.range") + sim.Tuning.Int("pirate.cannon.rangePerLevel");
        var target = sim.Spawn("skeleton", 4, range);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(2);
        Assert.True(target.Hp < target.MaxHp);
    }

    // ---- the Pirate's grape shot cannon ----

    [Fact]
    public void Grape_shot_hits_every_enemy_in_the_block_in_front_and_nothing_further()
    {
        var sim = Armed("pirate", 2, 1, l => l.Equip(Weapons.Grapeshot));
        var inBlock = new[] { sim.Spawn("skeleton", 2, 2), sim.Spawn("skeleton", 2, 3), sim.Spawn("skeleton", 3, 2), sim.Spawn("skeleton", 3, 3), sim.Spawn("skeleton", 3, 3) };
        var outside = new[] { sim.Spawn("skeleton", 2, 4), sim.Spawn("skeleton", 1, 2), sim.Spawn("skeleton", 4, 3), sim.Spawn("skeleton", 2, 0) };
        Assert.True(sim.Use(sim.OnlyHero(), AbilitySlot.Basic));
        double expected = sim.Tuning.Num("pirate.grapeshot.dmg") * StrScale(sim);
        Assert.All(inBlock, e => Assert.Equal(e.MaxHp - expected, e.Hp, 6));
        Assert.All(outside, e => Assert.Equal(e.MaxHp, e.Hp));
        Assert.Contains(sim.TakeEvents(), e => e.Kind == CombatEventKind.GrapeShot);
    }

    [Fact]
    public void Grape_shot_on_the_bottom_row_spreads_up_instead()
    {
        var sim = Armed("pirate", 5, 1, l => l.Equip(Weapons.Grapeshot));
        var above = sim.Spawn("skeleton", 4, 2);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        Assert.True(above.Hp < above.MaxHp);
    }

    [Fact]
    public void Grape_shot_still_needs_loading()
    {
        var sim = Armed("pirate", 2, 1, l => l.Equip(Weapons.Grapeshot));
        var pirate = sim.OnlyHero();
        Assert.True(sim.Use(pirate, AbilitySlot.Basic));
        Assert.False(sim.Use(pirate, AbilitySlot.Basic));
    }

    [Fact]
    public void Heavier_shot_adds_damage_per_level()
    {
        var sim = Armed("pirate", 2, 1, l => { l.Equip(Weapons.Grapeshot); Raise(l, Weapons.GrapeshotDamage, 2); });
        var target = sim.Spawn("club_troll", 2, 2);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        double damage = sim.Tuning.Num("pirate.grapeshot.dmg") + 2 * sim.Tuning.Num("pirate.grapeshot.dmgPerLevel");
        Assert.Equal(target.MaxHp - damage * StrScale(sim), target.Hp, 6);
    }

    // ---- what the screens see ----

    [Fact]
    public void The_snapshot_says_which_weapon_each_hero_holds()
    {
        var sim = Armed("pirate", 2, 1, l => l.Equip(Weapons.Grapeshot));
        Assert.Equal(Weapons.Grapeshot, SnapshotBuilder.From(sim).Heroes.Single().Weapon);
    }
}
