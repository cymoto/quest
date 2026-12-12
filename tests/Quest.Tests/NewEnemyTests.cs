using System.Linq;
using Quest.Combat;
using Quest.Combat.Units;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>The rock troll, club troll, ice wizard and necromancer (PLAN.md section 6.2), and the mixed test fight.</summary>
public class NewEnemyTests
{
    [Fact]
    public void A_rock_troll_throws_rocks_that_join_the_parry_queue_and_fly_back_when_parried()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var troll = sim.Spawn("rock_troll", 2, 9);
        sim.Run(0.85); // 0.8 s wind-up, then the rock flies at 5 squares a second
        var rock = Assert.Single(sim.Projectiles);
        Assert.Equal(ProjectileKind.Rock, rock.Kind);
        sim.Run(1.4);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        paladin.AnswerPrompt();
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        Assert.Contains(sim.Projectiles, p => p.Kind == ProjectileKind.ParriedRock);
        sim.Run(1);
        Assert.True(troll.Hp < troll.MaxHp);
    }

    [Fact]
    public void A_club_troll_is_a_slow_melee_giant_with_a_big_hit()
    {
        var sim = CombatTestKit.Solo("elf", 2, 3);
        var elf = sim.OnlyHero();
        var troll = sim.Spawn("club_troll", 2, 4);
        Assert.Equal(200, troll.MaxHp, 6);
        sim.Run(1 / 0.35 + 0.05);
        Assert.Equal(elf.MaxHp - sim.Stats.DamageTaken(30, elf.Stats.DEF), elf.Hp, 6);
    }

    [Fact]
    public void The_ice_wizard_stops_at_column_five()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var wizard = sim.Spawn("ice_wizard", 2, 9);
        sim.Run(20);
        Assert.Equal(new GridPos(2, 5), wizard.Pos);
    }

    [Fact]
    public void The_ice_wizard_slows_only_heroes_in_his_row_and_only_while_alive()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 0), ("pirate", 3, 0));
        var (elf, pirate) = (sim.Heroes[0], sim.Heroes[1]);
        var wizard = sim.Spawn("ice_wizard", 2, 6);
        wizard.Frozen = true;
        elf.SetCooldown(AbilitySlot.Skill, 5);
        pirate.SetCooldown(AbilitySlot.Skill, 5);
        sim.Run(1);
        double normal = sim.CooldownRate(elf);
        Assert.Equal(5 - normal * 0.6, elf.CooldownLeft(AbilitySlot.Skill), 4);
        Assert.Equal(5 - sim.CooldownRate(pirate), pirate.CooldownLeft(AbilitySlot.Skill), 4);
        Assert.Contains(2, SnapshotBuilder.From(sim).SlowedRows);
        sim.DamageEnemy(wizard, 1000, null);
        sim.Run(1.0 / 60);
        Assert.Equal(1, elf.AuraRate);
    }

    [Fact]
    public void The_ice_wizard_slows_hero_movement()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        var wizard = sim.Spawn("ice_wizard", 2, 8);
        wizard.Frozen = true;
        sim.Run(0.05);
        var elf = sim.OnlyHero();
        Assert.True(sim.TryMove(elf.Id, 0, 1));
        double moveCd = sim.Tuning.Num("general.moveCooldown");
        sim.Run(moveCd + 0.02);
        Assert.False(sim.TryMove(elf.Id, 0, 1)); // still cooling down at x0.6
        sim.Run(moveCd / 0.6 - moveCd);
        Assert.True(sim.TryMove(elf.Id, 0, 1));
    }

    [Fact]
    public void Two_ice_wizards_in_a_row_do_not_stack()
    {
        var sim = CombatTestKit.Solo("elf", 2, 0);
        foreach (var col in new[] { 6, 7 }) sim.Spawn("ice_wizard", 2, col).Frozen = true;
        sim.Run(0.05);
        Assert.Equal(0.6, sim.OnlyHero().AuraRate, 6);
    }

    [Fact]
    public void A_necromancer_never_moves_and_buffs_only_other_enemies_in_his_row()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 2, 3), ("pirate", 4, 3));
        var necro = sim.Spawn("necromancer", 2, 9);
        var buffed = sim.Spawn("skeleton", 2, 4);
        var plain = sim.Spawn("skeleton", 4, 4);
        sim.Run(1.0 / 60);
        Assert.Equal(1.5, buffed.DamageMult, 6);
        Assert.Equal(1.3, buffed.SpeedFactor, 6);
        Assert.Equal(1, plain.DamageMult, 6);
        Assert.Equal(1, necro.DamageMult, 6);
        sim.Run(10);
        Assert.Equal(new GridPos(2, 9), necro.Pos);
        Assert.Equal(Facing.Left, necro.Facing);
    }

    [Fact]
    public void A_buffed_enemy_hits_half_as_hard_again_and_the_buff_ends_when_he_dies()
    {
        var sim = CombatTestKit.Solo("elf", 2, 3);
        var elf = sim.OnlyHero();
        var necro = sim.Spawn("necromancer", 2, 9);
        sim.Spawn("skeleton", 2, 4);
        sim.Run(1 / 1.3 + 0.02);
        Assert.Equal(elf.MaxHp - sim.Stats.DamageTaken(8 * 1.5, elf.Stats.DEF), elf.Hp, 6);
        sim.DamageEnemy(necro, 1000, null);
        sim.Run(1.0 / 60);
        Assert.All(sim.Enemies, e => Assert.Equal(1, e.DamageMult, 6));
    }

    [Fact]
    public void Two_necromancers_in_a_row_do_not_stack()
    {
        var sim = CombatTestKit.Solo("elf", 0, 0);
        sim.Spawn("necromancer", 2, 9);
        sim.Spawn("necromancer", 2, 8);
        var skeleton = sim.Spawn("skeleton", 2, 4);
        skeleton.Frozen = true;
        sim.Run(1.0 / 60);
        Assert.Equal(1.5, skeleton.DamageMult, 6);
        Assert.Equal(1.3, skeleton.SpeedFactor, 6);
    }

    [Fact]
    public void The_mixed_test_fight_sends_its_listed_enemies_and_plays_to_an_end()
    {
        var tuning = TestData.Tuning();
        var setup = new FightSetup { FightKey = "mixedTest", Seed = "mixed" };
        foreach (var classKey in HeroClasses.All)
        {
            var hero = HeroSetup.Fresh(setup.Heroes.Count + 1, classKey, tuning);
            hero.PlayerControlled = false;
            setup.Heroes.Add(hero);
        }
        var sim = new CombatSim(setup, tuning);
        Assert.Equal(12, sim.Plan.Waves.Single().Total);
        var seen = new System.Collections.Generic.HashSet<string>();
        while (!sim.IsOver && sim.Time < 600)
        {
            sim.Step(0.1);
            foreach (var e in sim.TakeEvents().Where(e => e.Kind == CombatEventKind.EnemySpawned)) seen.Add(e.Text);
        }
        Assert.True(sim.IsOver);
        Assert.Subset(seen, new System.Collections.Generic.HashSet<string> { "skeleton" });
        Assert.Superset(new System.Collections.Generic.HashSet<string>
            { "skeleton", "spearman", "skeleton_archer", "rock_troll", "club_troll", "ice_wizard", "necromancer" }, seen);
    }
}
