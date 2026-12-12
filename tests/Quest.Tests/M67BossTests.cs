using System.Collections.Generic;
using System.Linq;
using Quest.Campaign;
using Quest.Combat;
using Quest.Combat.Units;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>Builds fights against the M6.7 bosses (PLAN.md sections 6.4 and 6.7 to 6.9).</summary>
public static class BossKit
{
    /// <summary>The boss fight for this key with one hero, the boss already arrived and the waves held off.</summary>
    public static (CombatSim Sim, EnemyUnit Boss) BossFight(string fightKey, string classKey = "paladin", int row = 2, int col = 1)
    {
        var tuning = CombatTestKit.QuietTuning();
        var setup = new FightSetup { FightKey = fightKey, Seed = "boss-test", BossName = "Test Boss" };
        var hero = HeroSetup.Fresh(1, classKey, tuning);
        hero.Start = new GridPos(row, col);
        setup.Heroes.Add(hero);
        var sim = new CombatSim(setup, tuning);
        return (sim, sim.SpawnBoss());
    }
}

/// <summary>Which boss fight the final node opens (PLAN.md section 6.4).</summary>
public class BossChoiceTests
{
    private static CampaignRun RunAtTheBoss()
    {
        var generator = new CampaignGenerator(TestData.Story(), StoryKit.Rules, TestData.Tuning());
        var run = generator.Generate("boss-choice", new[] { new RunPlayer(1, "elf") }, 1);
        while (!run.Current.IsBoss) run.Advance();
        return run;
    }

    [Theory]
    [InlineData("King Ossian the Hollow", "boss_troll")]
    [InlineData("Lady Marrow", "boss_lich")]
    [InlineData("Mother Ossuary", "boss_lich")]
    [InlineData("the Grave Admiral", "boss_admiral")]
    [InlineData("the Bone Abbot", "boss")]
    public void Each_villain_gets_the_boss_fight_listed_for_them(string villain, string fightKey)
    {
        var run = RunAtTheBoss();
        run.Data.Villain = villain;
        Assert.Equal(fightKey, run.FightSetup().FightKey);
        Assert.Equal(villain, run.FightSetup().BossName);
    }

    [Fact]
    public void Ordinary_fight_nodes_open_their_own_fight()
    {
        var generator = new CampaignGenerator(TestData.Story(), StoryKit.Rules, TestData.Tuning());
        var run = generator.Generate("boss-choice", new[] { new RunPlayer(1, "elf") }, 1);
        run.Data.Villain = "Lady Marrow";
        while (!run.Current.IsFight) run.Advance();
        Assert.Equal("fight1", run.FightSetup().FightKey);
    }

    [Theory]
    [InlineData("boss", "boss")]
    [InlineData("boss_troll", "troll_king")]
    [InlineData("boss_lich", "bone_lich")]
    [InlineData("boss_admiral", "grave_admiral")]
    public void A_fight_s_boss_type_decides_which_boss_arrives(string fightKey, string bossType)
    {
        var (_, boss) = BossKit.BossFight(fightKey);
        Assert.Equal(bossType, boss.Type.Id);
        Assert.True(boss.IsBoss);
        Assert.Equal("Test Boss", boss.DisplayName);
    }

    [Fact]
    public void Each_new_boss_is_drawn_twice_as_big()
    {
        foreach (var key in new[] { "boss_troll", "boss_lich", "boss_admiral" })
            Assert.Equal(2, BossKit.BossFight(key).Boss.Type.DrawScale, 6);
    }
}

/// <summary>What the new bosses share: warned attacks and phases (PLAN.md section 6.4).</summary>
public class BossSharedTests
{
    [Fact]
    public void A_warned_attack_hits_a_hero_who_stays_and_misses_one_who_steps_off()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 3), ("pirate", 3, 3));
        var (stays, stepsOff) = (sim.Heroes[0], sim.Heroes[1]);
        var king = sim.Spawn("troll_king", 2, 5);
        ((Quest.Combat.Enemies.TrollKingType)king.Type).Slam(king, sim);
        Assert.Contains(SnapshotBuilder.From(sim).DangerTiles, t => t.Row == 3 && t.Col == 3 && t.Kind == "slam");
        sim.Move(stepsOff, 1, 0);
        sim.Run(sim.Tuning.Num("enemies.troll_king.slamWarn") + 0.05);
        Assert.Equal(stays.MaxHp - sim.Stats.DamageTaken(sim.Tuning.Num("enemies.troll_king.slamDmg"), stays.Stats.DEF), stays.Hp, 6);
        Assert.Equal(stepsOff.MaxHp, stepsOff.Hp, 6);
    }

    [Fact]
    public void A_boss_changes_phase_once_at_half_hp_and_roars_without_acting()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var king = sim.Spawn("troll_king", 2, 8);
        sim.DamageEnemy(king, king.MaxHp * 0.51, null);
        sim.Run(0.02);
        Assert.Equal(2, SnapshotBuilder.From(sim).Enemies.Single(e => e.Id == king.Id).Phase);
        Assert.Equal("roar", king.Type.Pose(king));
        var at = king.Pos;
        var events = sim.TakeEvents();
        sim.Run(sim.Tuning.Num("enemies.troll_king.roarTime") - 0.1);
        Assert.Equal(at, king.Pos);
        sim.DamageEnemy(king, 50, null);
        sim.Run(1);
        events.AddRange(sim.TakeEvents());
        Assert.Single(events, e => e.Kind == CombatEventKind.BossPhaseChanged);
    }
}

/// <summary>The Mountain King (PLAN.md section 6.7).</summary>
public class TrollKingTests
{
    private static Quest.Combat.Enemies.TrollKingType King(EnemyUnit king) => (Quest.Combat.Enemies.TrollKingType)king.Type;

    [Fact]
    public void His_slam_covers_the_three_by_three_squares_in_front_of_him()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var king = sim.Spawn("troll_king", 2, 5);
        King(king).Slam(king, sim);
        var marked = SnapshotBuilder.From(sim).DangerTiles.Select(t => (t.Row, t.Col)).ToHashSet();
        var expected = from r in new[] { 1, 2, 3 } from c in new[] { 2, 3, 4 } select (r, c);
        Assert.True(marked.SetEquals(expected));
    }

    [Fact]
    public void A_boulder_lands_on_a_hero_pushes_them_left_and_leaves_rubble_that_blocks_walking_but_not_arrows()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var elf = sim.OnlyHero();
        var king = sim.Spawn("troll_king", 0, 9);
        King(king).TossBoulders(king, sim);
        sim.Run(sim.Tuning.Num("enemies.troll_king.boulderWarn") + 0.05);
        Assert.Equal(new GridPos(2, 1), elf.Pos);
        Assert.True(elf.Hp < elf.MaxHp);
        Assert.Contains(SnapshotBuilder.From(sim).Rubble, r => r.Row == 2 && r.Col == 2);
        Assert.False(sim.Move(elf, 0, 1));

        var skeleton = sim.Spawn("skeleton", 2, 6);
        skeleton.Frozen = true;
        sim.Use(elf, AbilitySlot.Basic);
        sim.Run(1);
        Assert.True(skeleton.Hp < skeleton.MaxHp);
    }

    [Fact]
    public void Rubble_stops_an_enemy_walking_and_goes_after_its_time()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var elf = sim.OnlyHero();
        elf.Invulnerable = true;
        var king = sim.Spawn("troll_king", 0, 9);
        King(king).TossBoulders(king, sim);
        sim.Run(sim.Tuning.Num("enemies.troll_king.boulderWarn") + 0.05);
        king.Frozen = true;
        var skeleton = sim.Spawn("skeleton", 2, 3);
        sim.Run(2.5);
        Assert.Equal(new GridPos(2, 3), skeleton.Pos);
        sim.Run(sim.Tuning.Num("enemies.troll_king.rubbleTime"));
        Assert.Empty(SnapshotBuilder.From(sim).Rubble);
        Assert.True(sim.Move(elf, 0, 1) || skeleton.Pos != new GridPos(2, 3));
    }

    [Fact]
    public void Phase_two_starts_once_and_calls_a_club_troll_and_a_rock_troll()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var king = sim.Spawn("troll_king", 2, 8);
        sim.DamageEnemy(king, king.MaxHp * 0.6, null);
        sim.Run(0.02);
        Assert.Equal(1, sim.LivingCount("club_troll"));
        Assert.Equal(1, sim.LivingCount("rock_troll"));
        sim.DamageEnemy(king, 10, null);
        sim.Run(0.5);
        Assert.Equal(1, sim.LivingCount("club_troll"));
        Assert.Equal(1, sim.LivingCount("rock_troll"));
    }

    [Fact]
    public void In_phase_two_he_moves_faster()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var king = sim.Spawn("troll_king", 2, 8);
        sim.Run(0.02);
        double before = king.SpeedFactor;
        sim.DamageEnemy(king, king.MaxHp * 0.6, null);
        sim.Run(0.02);
        Assert.Equal(before * sim.Tuning.Num("enemies.troll_king.phase2SpeedMult"), king.SpeedFactor, 6);
    }
}

/// <summary>The bone lich (PLAN.md section 6.8).</summary>
public class BoneLichTests
{
    private static List<EnemyUnit> Crystals(CombatSim sim) => sim.Enemies.Where(e => !e.IsDead && e.Type.Id == "soul_crystal").ToList();

    private static void BreakCrystals(CombatSim sim)
    {
        foreach (var crystal in Crystals(sim)) sim.DamageEnemy(crystal, 10000, null);
        sim.Run(0.02);
    }

    [Fact]
    public void She_arrives_with_three_crystals_on_columns_six_to_eight_in_different_rows()
    {
        var (sim, _) = BossKit.BossFight("boss_lich");
        var crystals = Crystals(sim);
        Assert.Equal(new[] { 6, 7, 8 }, crystals.Select(c => c.Pos.Col).OrderBy(c => c));
        Assert.Equal(3, crystals.Select(c => c.Pos.Row).Distinct().Count());
    }

    [Fact]
    public void She_takes_no_damage_while_a_crystal_lives()
    {
        var (sim, lich) = BossKit.BossFight("boss_lich");
        foreach (var crystal in Crystals(sim).Skip(1)) sim.DamageEnemy(crystal, 10000, null);
        sim.DamageEnemy(lich, 100, null);
        Assert.Equal(lich.MaxHp, lich.Hp, 6);
        Assert.Contains(sim.TakeEvents(), e => e.Kind == CombatEventKind.EnemyImmune && e.UnitId == lich.Id);
    }

    [Fact]
    public void She_takes_damage_once_every_crystal_is_broken()
    {
        var (sim, lich) = BossKit.BossFight("boss_lich");
        BreakCrystals(sim);
        sim.DamageEnemy(lich, 100, null);
        Assert.Equal(lich.MaxHp - 100, lich.Hp, 6);
        Assert.Equal(2, SnapshotBuilder.From(sim).Enemies.Single(e => e.Id == lich.Id).Phase);
    }

    [Fact]
    public void Two_crystals_grow_back_once_at_half_hp_on_columns_seven_and_eight()
    {
        var (sim, lich) = BossKit.BossFight("boss_lich");
        BreakCrystals(sim);
        sim.DamageEnemy(lich, lich.MaxHp * 0.55, null);
        sim.Run(0.02);
        Assert.Equal(new[] { 7, 8 }, Crystals(sim).Select(c => c.Pos.Col).OrderBy(c => c));
        double hp = lich.Hp;
        sim.DamageEnemy(lich, 50, null);
        Assert.Equal(hp, lich.Hp, 6);
        BreakCrystals(sim);
        sim.DamageEnemy(lich, 50, null);
        sim.Run(0.5);
        Assert.Empty(Crystals(sim));
    }

    [Fact]
    public void Her_frost_lance_hits_and_slows_every_hero_in_the_marked_row_without_stacking_with_an_ice_wizard()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 1), ("pirate", 2, 3), ("cleric", 4, 1));
        var lich = sim.Spawn("bone_lich", 0, 9);
        var wizard = sim.Spawn("ice_wizard", 2, 7);
        wizard.Frozen = true;
        ((Quest.Combat.Enemies.BoneLichType)lich.Type).FrostLance(lich, sim, row: 2);
        Assert.Equal(10, SnapshotBuilder.From(sim).DangerTiles.Count(t => t.Kind == "frost" && t.Row == 2));
        sim.Run(sim.Tuning.Num("enemies.bone_lich.lanceWarn") + 0.05);
        var (elf, pirate, cleric) = (sim.Heroes[0], sim.Heroes[1], sim.Heroes[2]);
        Assert.True(elf.Hp < elf.MaxHp && pirate.Hp < pirate.MaxHp);
        Assert.Equal(cleric.MaxHp, cleric.Hp, 6);
        Assert.Equal(System.Math.Min(sim.Tuning.Num("enemies.bone_lich.lanceSlowMult"), sim.Tuning.Num("enemies.ice_wizard.heroSlowMult")), elf.AuraRate, 6);
        Assert.Equal(1, cleric.AuraRate, 6);
    }
}

/// <summary>The Grave Admiral (PLAN.md section 6.9).</summary>
public class GraveAdmiralTests
{
    private static Quest.Combat.Enemies.GraveAdmiralType Admiral(EnemyUnit admiral) => (Quest.Combat.Enemies.GraveAdmiralType)admiral.Type;

    private static double FlightTime(CombatSim sim) => 9 / sim.Tuning.Num("enemies.grave_admiral.hookSpeed") + 0.1;

    [Fact]
    public void The_anchor_hits_the_hero_furthest_back_and_drags_them_three_squares()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 1), ("pirate", 4, 4));
        var elf = sim.Heroes[0];
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).ThrowAnchor(admiral, sim);
        sim.Run(FlightTime(sim));
        Assert.Equal(new GridPos(2, 4), elf.Pos);
        Assert.Equal(elf.MaxHp - sim.Stats.DamageTaken(sim.Tuning.Num("enemies.grave_admiral.hookDmg"), elf.Stats.DEF), elf.Hp, 6);
    }

    [Fact]
    public void The_anchor_stops_dragging_before_an_occupied_square()
    {
        var sim = CombatTestKit.Solo("elf", 2, 1);
        var elf = sim.OnlyHero();
        sim.Spawn("skeleton", 2, 3).Frozen = true;
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).ThrowAnchor(admiral, sim);
        sim.Run(FlightTime(sim));
        Assert.Equal(new GridPos(2, 2), elf.Pos);
    }

    [Fact]
    public void The_anchor_cancels_a_charge()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 1);
        var cleric = sim.OnlyHero();
        sim.Use(cleric, AbilitySlot.Skill);
        var kit = (Quest.Combat.Heroes.ClericKit)cleric.Kit;
        Assert.True(kit.IsCharging);
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).ThrowAnchor(admiral, sim);
        sim.Run(FlightTime(sim));
        Assert.False(kit.IsCharging);
    }

    [Fact]
    public void A_parried_anchor_does_nothing()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 1);
        var paladin = sim.OnlyHero();
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).ThrowAnchor(admiral, sim);
        for (int i = 0; i < 200 && paladin.Kit.ActivePrompt == null; i++) sim.Run(0.01);
        paladin.AnswerPrompt();
        sim.Run(1);
        Assert.Equal(new GridPos(2, 1), paladin.Pos);
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        Assert.Empty(sim.Projectiles);
        Assert.Equal(admiral.MaxHp, admiral.Hp, 6);
    }

    [Fact]
    public void The_tide_pushes_every_standing_hero_one_square_left_and_never_off_the_grid()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 1, 0), ("pirate", 2, 3), ("cleric", 2, 4));
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).Tide(admiral, sim);
        Assert.Equal(new GridPos(1, 0), sim.Heroes[0].Pos);
        Assert.Equal(new GridPos(2, 2), sim.Heroes[1].Pos);
        Assert.Equal(new GridPos(2, 3), sim.Heroes[2].Pos);
    }

    [Fact]
    public void The_broadside_hits_two_marked_columns_then_he_fades_so_only_holy_damage_hits()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).Broadside(admiral, sim);
        var columns = SnapshotBuilder.From(sim).DangerTiles.Where(t => t.Kind == "broadside").Select(t => t.Col).Distinct().ToList();
        Assert.Equal(2, columns.Count);
        Assert.All(columns, c => Assert.InRange(c, 0, 5));
        sim.Run(sim.Tuning.Num("enemies.grave_admiral.broadsideWarn") + 0.05);
        sim.DamageEnemy(admiral, 30, null);
        Assert.Equal(admiral.MaxHp, admiral.Hp, 6);
        sim.DamageEnemy(admiral, 30, null, DamageKind.Holy);
        Assert.Equal(admiral.MaxHp - 30, admiral.Hp, 6);
    }

    [Fact]
    public void A_broadside_hits_a_hero_in_a_marked_column_and_no_one_outside_them()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 0), ("pirate", 4, 0));
        var (inside, outside) = (sim.Heroes[0], sim.Heroes[1]);
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        Admiral(admiral).Broadside(admiral, sim);
        var marked = SnapshotBuilder.From(sim).DangerTiles.Where(t => t.Kind == "broadside").Select(t => t.Col).ToHashSet();
        inside.Pos = new GridPos(2, marked.First());
        outside.Pos = new GridPos(4, Enumerable.Range(0, 10).First(c => !marked.Contains(c)));
        sim.Run(sim.Tuning.Num("enemies.grave_admiral.broadsideWarn") + 0.05);
        Assert.Equal(inside.MaxHp - sim.Stats.DamageTaken(sim.Tuning.Num("enemies.grave_admiral.broadsideDmg"), inside.Stats.DEF), inside.Hp, 6);
        Assert.Equal(outside.MaxHp, outside.Hp, 6);
    }
}

/// <summary>What the screen needs from the snapshot to draw the boss attacks.</summary>
public class BossSnapshotTests
{
    [Fact]
    public void A_flying_anchor_says_who_threw_it_so_the_chain_can_be_drawn()
    {
        var sim = CombatTestKit.Solo("elf", 2, 1);
        var admiral = sim.Spawn("grave_admiral", 0, 8);
        ((Quest.Combat.Enemies.GraveAdmiralType)admiral.Type).ThrowAnchor(admiral, sim);
        var shot = Assert.Single(SnapshotBuilder.From(sim).Shots);
        Assert.Equal("Anchor", shot.Kind);
        Assert.Equal(admiral.Id, shot.ShooterId);
    }

    [Fact]
    public void A_warned_square_says_how_long_until_it_lands()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var king = sim.Spawn("troll_king", 2, 5);
        ((Quest.Combat.Enemies.TrollKingType)king.Type).Slam(king, sim);
        sim.Run(0.2);
        double warn = sim.Tuning.Num("enemies.troll_king.slamWarn");
        Assert.All(SnapshotBuilder.From(sim).DangerTiles, t => Assert.Equal(warn - 0.2, t.TimeLeft, 2));
    }

    [Fact]
    public void A_lit_keg_warns_with_the_fuse_time_left()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 4);
        var keg = sim.Spawn("powder_keg", 2, 5);
        sim.Run(keg.StepInterval + 0.3);
        double fuse = sim.Tuning.Num("enemies.powder_keg.fuseTime");
        var tiles = SnapshotBuilder.From(sim).DangerTiles;
        Assert.NotEmpty(tiles);
        Assert.All(tiles, t => Assert.InRange(t.TimeLeft, 0.01, fuse - 0.2));
    }

    [Fact]
    public void Rubble_says_how_long_it_has_left_so_it_can_fade_out()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        sim.PlaceRubble(new GridPos(1, 4), 5);
        sim.Run(1);
        var rubble = Assert.Single(SnapshotBuilder.From(sim).Rubble);
        Assert.Equal(4, rubble.TimeLeft, 2);
    }
}
