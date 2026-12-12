using System.Collections.Generic;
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

/// <summary>The bone hound's leap (PLAN.md section 6.2, M6.7).</summary>
public class BoneHoundTests
{
    private static (CombatSim Sim, HeroUnit Elf, EnemyUnit Hound) HoundBehindElf(int houndCol = 5)
    {
        var sim = CombatTestKit.Solo("elf", 2, houndCol - 1);
        return (sim, sim.OnlyHero(), sim.Spawn("bone_hound", 2, houndCol));
    }

    [Fact]
    public void A_bone_hound_leaps_over_the_hero_in_front_and_lands_facing_back()
    {
        var (sim, elf, hound) = HoundBehindElf();
        sim.Run(hound.StepInterval + 0.01);
        Assert.Equal(new GridPos(2, 3), hound.Pos);
        Assert.Equal(Facing.Right, hound.Facing);
        Assert.Equal(elf.MaxHp, elf.Hp, 6);
        sim.Run(hound.StepInterval);
        Assert.True(elf.Hp < elf.MaxHp); // it bites on its next step
    }

    [Fact]
    public void A_bone_hound_leaps_only_once()
    {
        var (sim, elf, hound) = HoundBehindElf();
        sim.Run(hound.StepInterval + 0.01); // leaps to column 3, facing the elf with column 5 free behind her
        sim.Run(hound.StepInterval);
        Assert.Equal(new GridPos(2, 3), hound.Pos);
        Assert.True(elf.Hp < elf.MaxHp);
    }

    [Fact]
    public void A_bone_hound_does_not_leap_when_the_square_behind_the_hero_is_taken()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 4), ("pirate", 2, 3));
        var hound = sim.Spawn("bone_hound", 2, 5);
        sim.Run(hound.StepInterval + 0.01);
        Assert.Equal(new GridPos(2, 5), hound.Pos);
        Assert.True(sim.Heroes[0].Hp < sim.Heroes[0].MaxHp);
    }

    [Fact]
    public void A_bone_hound_does_not_leap_off_the_grid()
    {
        var (sim, elf, hound) = HoundBehindElf(houndCol: 1);
        sim.Run(hound.StepInterval + 0.01);
        Assert.Equal(new GridPos(2, 1), hound.Pos);
        Assert.True(elf.Hp < elf.MaxHp);
    }

    [Fact]
    public void A_bone_hound_in_mid_leap_cannot_be_hit()
    {
        var (sim, _, hound) = HoundBehindElf();
        sim.Run(hound.StepInterval + 0.01);
        sim.DamageEnemy(hound, 10, null);
        Assert.Equal(hound.MaxHp, hound.Hp, 6);
        sim.Run(sim.Tuning.Num("enemies.bone_hound.airTime"));
        sim.DamageEnemy(hound, 10, null);
        Assert.Equal(hound.MaxHp - 10, hound.Hp, 6);
    }
}

/// <summary>The powder keg (PLAN.md section 6.2, M6.7).</summary>
public class PowderKegTests
{
    private static EnemyUnit Still(EnemyUnit enemy)
    {
        enemy.Frozen = true;
        return enemy;
    }

    [Fact]
    public void A_powder_keg_next_to_a_hero_lights_its_fuse_and_blows_up_its_3_by_3()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 4), ("pirate", 0, 4));
        var (elf, pirate) = (sim.Heroes[0], sim.Heroes[1]);
        var keg = sim.Spawn("powder_keg", 2, 5);
        var inside = Still(sim.Spawn("skeleton", 3, 6));
        var outside = Still(sim.Spawn("skeleton", 2, 7));
        sim.Run(keg.StepInterval + 0.01); // lights the fuse instead of attacking
        Assert.Equal(elf.MaxHp, elf.Hp, 6);
        Assert.Equal(9, SnapshotBuilder.From(sim).DangerTiles.Count);
        sim.Run(sim.Tuning.Num("enemies.powder_keg.fuseTime"));
        Assert.Equal(elf.MaxHp - sim.Stats.DamageTaken(35, elf.Stats.DEF), elf.Hp, 6);
        Assert.Equal(pirate.MaxHp, pirate.Hp, 6);
        Assert.Equal(inside.MaxHp - 35, inside.Hp, 6);
        Assert.Equal(outside.MaxHp, outside.Hp, 6);
        Assert.True(keg.IsDead);
        Assert.Empty(SnapshotBuilder.From(sim).DangerTiles);
    }

    [Fact]
    public void A_powder_keg_killed_early_still_blows_up_where_it_fell_a_moment_later()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var keg = sim.Spawn("powder_keg", 2, 5);
        var nextToIt = Still(sim.Spawn("skeleton", 2, 6));
        sim.DamageEnemy(keg, 100, null);
        sim.Run(0.1);
        Assert.Equal(nextToIt.MaxHp, nextToIt.Hp, 6);
        sim.Run(0.15);
        Assert.Equal(nextToIt.MaxHp - 35, nextToIt.Hp, 6);
    }

    [Fact]
    public void One_blast_sets_off_a_keg_next_to_it()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var first = sim.Spawn("powder_keg", 2, 5);
        var second = Still(sim.Spawn("powder_keg", 2, 6));
        var beyond = Still(sim.Spawn("skeleton", 2, 7));
        sim.DamageEnemy(first, 100, null);
        sim.Run(0.25);
        Assert.True(second.IsDead);
        Assert.Equal(beyond.MaxHp, beyond.Hp, 6);
        sim.Run(0.25);
        Assert.Equal(beyond.MaxHp - 35, beyond.Hp, 6);
    }
}

/// <summary>The wraith (PLAN.md section 6.2, M6.7).</summary>
public class WraithTests
{
    private static double SolidTime(CombatSim sim) => sim.Tuning.Num("enemies.wraith.solidTime");

    [Fact]
    public void A_wraith_walks_through_a_hero_in_its_way()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 4, 5), ("pirate", 3, 5));
        var wraith = sim.Spawn("wraith", 2, 5);
        sim.Run(wraith.StepInterval + 0.01);
        Assert.Equal(new GridPos(3, 5), wraith.Pos);
    }

    /// <summary>A frozen wraith with a frozen skeleton behind it, waited until the wraith fades.</summary>
    private static (CombatSim Sim, HeroUnit Hero, EnemyUnit Wraith, EnemyUnit Behind) FadedWraith(string heroClass)
    {
        var sim = CombatTestKit.Solo(heroClass, 2, 2);
        var wraith = sim.Spawn("wraith", 2, 6);
        var behind = sim.Spawn("skeleton", 2, 8);
        wraith.Frozen = behind.Frozen = true;
        sim.Run(SolidTime(sim) + 0.05);
        Assert.Equal("faded", wraith.Type.Pose(wraith));
        return (sim, sim.OnlyHero(), wraith, behind);
    }

    [Theory]
    [InlineData("elf", ProjectileKind.Arrow)]
    [InlineData("pirate", ProjectileKind.Cannonball)]
    public void Shots_fly_through_a_faded_wraith(string heroClass, ProjectileKind kind)
    {
        var (sim, hero, wraith, behind) = FadedWraith(heroClass);
        sim.ShootFromHero(hero, kind, 2, 20, 10);
        sim.Run(0.5);
        Assert.Equal(wraith.MaxHp, wraith.Hp, 6);
        Assert.True(behind.Hp < behind.MaxHp);
    }

    [Fact]
    public void The_holy_arrow_hits_a_faded_wraith()
    {
        var (sim, cleric, wraith, behind) = FadedWraith("cleric");
        sim.ShootFromHero(cleric, ProjectileKind.HolyArrow, 2, 20, 10);
        sim.Run(0.5);
        Assert.True(wraith.Hp < wraith.MaxHp);
        Assert.Equal(behind.MaxHp, behind.Hp, 6);
    }

    [Fact]
    public void A_solid_wraith_is_hit_by_an_arrow()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var wraith = sim.Spawn("wraith", 2, 6);
        wraith.Frozen = true;
        sim.ShootFromHero(sim.OnlyHero(), ProjectileKind.Arrow, 2, 20, 10);
        sim.Run(0.5);
        Assert.True(wraith.Hp < wraith.MaxHp);
    }

    [Fact]
    public void A_wraith_hit_drains_15_faith()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 4);
        var cleric = sim.OnlyHero();
        var kit = (Quest.Combat.Heroes.ClericKit)cleric.Kit;
        kit.Meter.Add(50);
        double before = kit.Faith;
        var wraith = sim.Spawn("wraith", 2, 5);
        sim.Run(wraith.StepInterval + 0.01);
        Assert.True(cleric.Hp < cleric.MaxHp);
        Assert.Equal(before - 15, kit.Faith, 6);
    }
}

/// <summary>The bog slime and slimelings (PLAN.md section 6.2, M6.7).</summary>
public class BogSlimeTests
{
    [Fact]
    public void A_bog_slime_splits_into_two_slimelings_in_the_rows_above_and_below()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var slime = sim.Spawn("bog_slime", 3, 6);
        sim.DamageEnemy(slime, 1000, null);
        var slimelings = sim.Enemies.Where(e => !e.IsDead && e.Type.Id == "slimeling").Select(e => e.Pos).OrderBy(p => p.Row).ToList();
        Assert.Equal(new[] { new GridPos(2, 6), new GridPos(4, 6) }, slimelings);
    }

    [Fact]
    public void At_the_top_edge_one_slimeling_lands_on_the_slime_s_own_square()
    {
        var sim = CombatTestKit.Solo("elf", 5, 0);
        var slime = sim.Spawn("bog_slime", 0, 6);
        sim.DamageEnemy(slime, 1000, null);
        var slimelings = sim.Enemies.Where(e => !e.IsDead && e.Type.Id == "slimeling").Select(e => e.Pos).OrderBy(p => p.Row).ToList();
        Assert.Equal(new[] { new GridPos(0, 6), new GridPos(1, 6) }, slimelings);
    }

    [Fact]
    public void Slimelings_do_not_split()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        var slimeling = sim.Spawn("slimeling", 3, 6);
        sim.DamageEnemy(slimeling, 1000, null);
        Assert.DoesNotContain(sim.Enemies, e => !e.IsDead);
    }

    [Fact]
    public void Slimelings_face_the_way_the_slime_faced()
    {
        var sim = CombatTestKit.Solo("elf", 0, 9);
        var slime = sim.Spawn("bog_slime", 3, 6, Facing.Right);
        sim.DamageEnemy(slime, 1000, null);
        Assert.All(sim.Enemies.Where(e => !e.IsDead), e => Assert.Equal(Facing.Right, e.Facing));
    }
}

/// <summary>The grave worm (PLAN.md section 6.2, M6.7).</summary>
public class GraveWormTests
{
    [Fact]
    public void A_burrowed_worm_shows_as_burrowed_so_the_screen_draws_it_underground()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var worm = sim.Spawn("grave_worm", 2, 6);
        Assert.Equal("burrowed", worm.Type.Pose(worm));
    }

    [Fact]
    public void A_burrowed_worm_cannot_be_hit_and_shots_pass_over_it()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var worm = sim.Spawn("grave_worm", 2, 6);
        var behind = sim.Spawn("skeleton", 2, 8);
        worm.Frozen = behind.Frozen = true;
        sim.DamageEnemy(worm, 10, null);
        sim.ShootFromHero(sim.OnlyHero(), ProjectileKind.Arrow, 2, 20, 10);
        sim.Run(0.5);
        Assert.Equal(worm.MaxHp, worm.Hp, 6);
        Assert.True(behind.Hp < behind.MaxHp);
    }

    [Fact]
    public void A_burrowed_worm_is_not_blocked_by_heroes()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 4, 3), ("pirate", 3, 5));
        var worm = sim.Spawn("grave_worm", 2, 5);
        sim.Run(worm.StepInterval + 0.01);
        Assert.Equal(new GridPos(3, 5), worm.Pos);
    }

    [Fact]
    public void A_hero_can_walk_over_a_burrowed_worm()
    {
        var sim = CombatTestKit.Solo("elf", 2, 2);
        var worm = sim.Spawn("grave_worm", 2, 3);
        worm.Frozen = true;
        Assert.True(sim.Move(sim.OnlyHero(), 0, 1));
    }

    [Fact]
    public void A_worm_surfaces_in_front_of_the_frontmost_hero_after_the_warning_then_never_moves()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 3), ("pirate", 2, 6));
        var pirate = sim.Heroes[1];
        var worm = sim.Spawn("grave_worm", 2, 9);
        sim.Run(worm.StepInterval + 0.01); // in the heroes' row: the ground starts to shake
        Assert.Contains(SnapshotBuilder.From(sim).DangerTiles, t => t.Row == 2 && t.Col == 7);
        Assert.Equal(pirate.MaxHp, pirate.Hp, 6);
        sim.Run(sim.Tuning.Num("enemies.grave_worm.eruptWarn"));
        Assert.Equal(new GridPos(2, 7), worm.Pos);
        Assert.Equal(pirate.MaxHp - sim.Stats.DamageTaken(15, pirate.Stats.DEF), pirate.Hp, 6);
        sim.DamageEnemy(worm, 10, null);
        Assert.Equal(worm.MaxHp - 10, worm.Hp, 6); // surfaced, it can be hit
        sim.Move(pirate, -2, 0);
        sim.Run(10);
        Assert.Equal(new GridPos(2, 7), worm.Pos);
    }

    [Fact]
    public void A_surfaced_worm_bites_the_hero_in_front_every_bite_interval()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("pirate", 2, 6));
        var pirate = sim.OnlyHero();
        pirate.Invulnerable = true;
        var worm = sim.Spawn("grave_worm", 2, 9);
        sim.Run(worm.StepInterval + sim.Tuning.Num("enemies.grave_worm.eruptWarn") + 0.02);
        sim.TakeEvents();
        sim.Run(3 * sim.Tuning.Num("enemies.grave_worm.biteEvery") + 0.02);
        Assert.Equal(3, sim.TakeEvents().Count(e => e.Kind == CombatEventKind.EnemyStruck && e.UnitId == worm.Id));
    }
}

/// <summary>enemyChances and maxAlive in fights (PLAN.md section 6.3, M6.7).</summary>
public class SpawnChanceTests
{
    private static Quest.Combat.Waves.FightPlan Plan()
    {
        var tuning = TestData.Tuning();
        tuning.Root["fights"]!["fight1"]!["enemyChances"] = System.Text.Json.Nodes.JsonNode.Parse("""{"bone_hound": 0.1, "armored_skeleton": 0.2}""");
        tuning.Root["fights"]!["fight1"]!["maxAlive"] = System.Text.Json.Nodes.JsonNode.Parse("""{"bone_hound": 2}""");
        tuning.Set("fights.fight1.archerChance", 0.2);
        tuning.Set("fights.fight1.spearmanChance", 0.25);
        tuning.Set("fights.fight1.maxArchers", 3);
        return Quest.Combat.Waves.FightPlan.Build(tuning, "fight1", 4, new Quest.Core.NextFightChanges());
    }

    [Theory]
    [InlineData(0.05, "bone_hound")]
    [InlineData(0.15, "armored_skeleton")]
    [InlineData(0.35, "skeleton_archer")]
    [InlineData(0.6, "spearman")]
    [InlineData(0.9, "skeleton")]
    public void Enemy_chances_come_first_in_order_then_archers_then_spearmen(double roll, string expected)
    {
        Assert.Equal(expected, Plan().PickType(roll, _ => 0));
    }

    [Fact]
    public void A_type_at_its_max_alive_becomes_a_skeleton()
    {
        Assert.Equal("skeleton", Plan().PickType(0.05, type => type == "bone_hound" ? 2 : 0));
        Assert.Equal("skeleton", Plan().PickType(0.35, type => type == "skeleton_archer" ? 3 : 0));
    }

    [Fact]
    public void Chances_and_caps_hold_over_many_seeded_spawns()
    {
        var plan = Plan();
        var rng = new Quest.Core.SeededRandom("chances");
        var alive = new System.Collections.Generic.Dictionary<string, int>();
        int hounds = 0, armored = 0;
        const int spawns = 20000;
        for (int i = 0; i < spawns; i++)
        {
            string type = plan.PickType(rng.NextDouble(), t => alive.GetValueOrDefault(t));
            alive[type] = alive.GetValueOrDefault(type) + 1;
            Assert.True(alive.GetValueOrDefault("bone_hound") <= 2);
            if (type == "bone_hound") hounds++;
            if (type == "armored_skeleton") armored++;
            if (i % 3 == 0) alive.Clear(); // enemies die now and then
        }
        Assert.InRange(armored / (double)spawns, 0.18, 0.22);
        Assert.InRange(hounds / (double)spawns, 0.08, 0.11); // a 10% chance, held back a little by the cap
    }
}
