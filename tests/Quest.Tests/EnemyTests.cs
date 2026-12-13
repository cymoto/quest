using System.Linq;
using Quest.Combat;
using Quest.Combat.Enemies;
using Quest.Combat.Units;
using Xunit;

namespace Quest.Tests;

/// <summary>The shield spearman: its shield soaks damage first, and it only strikes from the next square.</summary>
public class SpearmanTests
{
    [Fact]
    public void Shield_absorbs_damage_until_broken_and_leftover_goes_to_hp()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var spearman = sim.Spawn("spearman", 3, 5);
        Assert.Equal(150, spearman.Shield, 6);
        sim.DamageEnemy(spearman, 100, null);
        Assert.Equal(50, spearman.Shield, 6);
        Assert.Equal(50, spearman.Hp, 6);
        Assert.Equal("spearman", spearman.Sheet);
        sim.DamageEnemy(spearman, 70, null);
        Assert.Equal(0, spearman.Shield, 6);
        Assert.Equal(30, spearman.Hp, 6);
        Assert.Equal("spearman_broken", spearman.Sheet);
    }

    [Fact]
    public void The_shield_spearman_does_not_strike_from_two_squares_away()
    {
        var sim = CombatTestKit.Solo("elf", 2, 3);
        var elf = sim.OnlyHero();
        var spearman = sim.Spawn("spearman", 2, 5);
        sim.Run(1 / 0.6 + 0.01);
        Assert.Equal(elf.MaxHp, elf.Hp, 6);
        Assert.Equal(new GridPos(2, 4), spearman.Pos); // it steps in instead
    }

    [Fact]
    public void The_shield_spearman_strikes_from_the_next_square()
    {
        var sim = CombatTestKit.Solo("elf", 2, 3);
        var elf = sim.OnlyHero();
        sim.Spawn("spearman", 2, 4);
        sim.Run(1 / 0.6 + 0.01);
        Assert.True(elf.Hp < elf.MaxHp);
    }
}

/// <summary>Enemy archers: they keep to the last column, aim and shoot at rows with a hero, and how many can spawn.</summary>
public class ArcherTests
{
    [Fact]
    public void Archer_stays_on_its_column_and_moves_toward_a_hero_row()
    {
        var sim = CombatTestKit.Solo("elf", 4, 1);
        var archer = sim.Spawn("skeleton_archer", 0, 9);
        sim.Run(10);
        Assert.Equal(new GridPos(4, 9), archer.Pos);
    }

    [Fact]
    public void Archer_never_leaves_column_nine_over_a_long_fight()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        sim.OnlyHero().Invulnerable = true;
        var archer = sim.Spawn("skeleton_archer", 5, 9);
        for (int i = 0; i < 300; i++)
        {
            sim.Run(0.1);
            if (i % 30 == 0) sim.Move(sim.OnlyHero(), i % 60 == 0 ? 1 : -1, 0);
            Assert.Equal(9, archer.Pos.Col);
        }
    }

    [Fact]
    public void Archer_only_shoots_rows_with_a_standing_hero()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("elf", 0, 1), ("pirate", 3, 1));
        var archer = sim.Spawn("skeleton_archer", 3, 9);
        sim.DamageHero(sim.Heroes[1], 10000, 0); // its row now has only a downed hero
        sim.TakeEvents();
        sim.Run(0.5);
        Assert.DoesNotContain(sim.TakeEvents(), e => e.Kind == CombatEventKind.EnemyShot);
        Assert.Equal(3, archer.Pos.Row);
    }

    [Fact]
    public void Archer_aims_then_shoots_every_two_and_a_half_seconds_and_hits_the_hero()
    {
        var sim = CombatTestKit.Solo("elf", 2, 1);
        var elf = sim.OnlyHero();
        sim.Spawn("skeleton_archer", 2, 9);
        sim.TakeEvents();
        sim.Run(5.5);
        var shots = sim.TakeEvents().Count(e => e.Kind == CombatEventKind.EnemyShot);
        Assert.Equal(3, shots); // at 0.4, 2.9 and 5.4 s
        Assert.True(elf.Hp < elf.MaxHp);
    }

    [Fact]
    public void Archer_arrow_stops_on_a_parrying_paladin_and_flies_back_when_parried()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var archer = sim.Spawn("skeleton_archer", 2, 9);
        var blocker = sim.Spawn("skeleton", 2, 6);
        blocker.Frozen = true;
        // The archer's arrow passes over enemies and reaches the Paladin.
        sim.Run(0.4 + 6.5 / 6.0 + 0.05); // aim, then 6.5 squares at 6 a second
        var stuck = Assert.Single(sim.Projectiles, p => p.Kind == ProjectileKind.EnemyArrow);
        Assert.True(stuck.IsStuck);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        paladin.AnswerPrompt();
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        sim.Run(0.5);
        Assert.True(blocker.Hp < blocker.MaxHp); // first enemy in the way, not the archer
        Assert.Equal(archer.MaxHp, archer.Hp, 6);
    }

    [Fact]
    public void Spawns_never_exceed_the_archer_cap()
    {
        var tuning = TestData.Tuning();
        tuning.Set("fights.fight2.archerChance", 1);
        tuning.Root["fights"]!["fight2"]!["enemyChances"] = new System.Text.Json.Nodes.JsonObject();
        var sim = new CombatSim(new FightSetup { FightKey = "fight2", Seed = "cap", Heroes = { HeroSetup.Fresh(1, "paladin", tuning) } }, tuning);
        sim.OnlyHero().Invulnerable = true;
        sim.OnlyHero().PlayerControlled = false;
        for (int i = 0; i < 200; i++)
        {
            sim.Run(0.1);
            Assert.True(sim.LivingArcherCount() <= 3);
        }
        Assert.Equal(3, sim.LivingArcherCount());
    }
}

/// <summary>Boss fights: the boss arrives with wave one, calls in skeletons, and must die before the fight is won.</summary>
public class BossTests
{
    [Fact]
    public void Boss_calls_in_two_skeletons_every_ten_seconds()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        sim.OnlyHero().Invulnerable = true;
        var boss = sim.Spawn("boss", 5, 9);
        sim.Run(9.9);
        Assert.Equal(0, sim.Enemies.Count(e => e.Type.Id == "skeleton"));
        sim.Run(0.2);
        Assert.Equal(2, sim.Enemies.Count(e => e.Type.Id == "skeleton"));
    }

    [Fact]
    public void Boss_fight_brings_the_boss_with_wave_one_named_after_the_villain_with_story_hp()
    {
        var tuning = TestData.Tuning();
        var setup = new FightSetup
        {
            FightKey = "boss", Seed = "boss", BossName = "Lady Marrow", BossHpPercent = -10,
            Heroes = { HeroSetup.Fresh(1, "paladin", tuning) },
        };
        var sim = new CombatSim(setup, tuning);
        sim.Run(1.6);
        var boss = Assert.Single(sim.Enemies, e => e.IsBoss);
        Assert.Equal("Lady Marrow", boss.DisplayName);
        Assert.Equal(540, boss.MaxHp, 6);
    }

    [Fact]
    public void Boss_fight_is_not_won_until_the_boss_is_dead()
    {
        var tuning = TestData.Tuning();
        var setup = new FightSetup { FightKey = "boss", Seed = "boss2", Heroes = { HeroSetup.Fresh(1, "paladin", tuning) } };
        var sim = new CombatSim(setup, tuning);
        var hero = sim.OnlyHero();
        hero.Invulnerable = true;
        hero.PlayerControlled = false;
        for (int i = 0; i < 600 && !sim.Waves.AllWavesSpawned; i++)
        {
            sim.Run(0.1);
            foreach (var e in sim.Enemies.Where(e => !e.IsBoss).ToList()) sim.DamageEnemy(e, 1000, hero);
        }
        Assert.True(sim.Waves.AllWavesSpawned);
        sim.Run(0.1);
        Assert.False(sim.IsOver);
        foreach (var e in sim.Enemies.ToList()) sim.DamageEnemy(e, 100000, hero);
        sim.Run(0.1);
        Assert.Equal(FightOutcome.Won, sim.Outcome);
    }
}

/// <summary>Enemy kinds with no rules of their own yet still spawn, drawn as tinted skeletons.</summary>
public class PlaceholderEnemyTests
{
    [Theory]
    [InlineData("wyrm", 40)]
    public void Planned_and_unknown_enemies_spawn_as_tinted_skeletons(string type, double hp)
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var enemy = sim.Spawn(type, 3, 9);
        Assert.Equal(hp, enemy.MaxHp, 6);
        Assert.Equal("skeleton", enemy.Sheet);
        Assert.NotNull(enemy.Type.Tint);
    }
}
