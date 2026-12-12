using System.Linq;
using Quest.Combat;
using Quest.Combat.Heroes;
using Quest.Combat.Units;
using Xunit;

namespace Quest.Tests;

public class MeleeAbilityTests
{
    [Theory]
    [InlineData("paladin")]
    [InlineData("cleric")]
    public void Melee_hits_every_enemy_in_the_square_in_front(string classKey)
    {
        var sim = CombatTestKit.Solo(classKey, 2, 3);
        var a = sim.Spawn("skeleton", 2, 4);
        var b = sim.Spawn("skeleton", 2, 4);
        var other = sim.Spawn("skeleton", 2, 5);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        Assert.True(a.Hp < a.MaxHp);
        Assert.True(b.Hp < b.MaxHp);
        Assert.Equal(other.MaxHp, other.Hp);
    }

    [Fact]
    public void Str_scales_melee_damage()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        double expected = sim.Tuning.Num("paladin.basicDmg") * (1 + 5 * 0.03);
        Assert.Equal(skeleton.MaxHp - expected, skeleton.Hp, 6);
    }
}

public class ShotTests
{
    [Fact]
    public void Basic_arrow_stops_at_the_first_enemy()
    {
        var sim = CombatTestKit.Solo("elf", 1, 1);
        var first = sim.Spawn("skeleton", 1, 5);
        var second = sim.Spawn("skeleton", 1, 7);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(1.5);
        Assert.True(first.Hp < first.MaxHp);
        Assert.Equal(second.MaxHp, second.Hp);
    }

    [Fact]
    public void Cannonball_stops_at_the_first_enemy()
    {
        var sim = CombatTestKit.Solo("pirate", 4, 1);
        var first = sim.Spawn("skeleton", 4, 6);
        var second = sim.Spawn("skeleton", 4, 8);
        sim.Use(sim.OnlyHero(), AbilitySlot.Basic);
        sim.Run(1.5);
        Assert.True(first.IsDead || first.Hp < first.MaxHp);
        Assert.Equal(second.MaxHp, second.Hp);
    }

    [Fact]
    public void Pierce_hits_every_enemy_ahead_in_the_row()
    {
        var sim = CombatTestKit.Solo("elf", 1, 1);
        var enemies = new[] { sim.Spawn("skeleton", 1, 3), sim.Spawn("skeleton", 1, 6), sim.Spawn("skeleton", 1, 9) };
        var behind = sim.Spawn("skeleton", 1, 0);
        sim.Use(sim.OnlyHero(), AbilitySlot.Skill);
        sim.Run(1.2);
        Assert.All(enemies, e => Assert.True(e.Hp < e.MaxHp));
        Assert.Equal(behind.MaxHp, behind.Hp);
    }

    [Fact]
    public void Volley_fires_one_arrow_in_all_six_rows()
    {
        var sim = CombatTestKit.Solo("elf", 1, 1);
        var targets = Enumerable.Range(0, 6).Select(r => sim.Spawn("skeleton", r, 8)).ToList();
        sim.Use(sim.OnlyHero(), AbilitySlot.Ult);
        Assert.Equal(6, sim.Projectiles.Count);
        sim.Run(1.2);
        Assert.All(targets, e => Assert.True(e.Hp < e.MaxHp));
    }

    [Fact]
    public void Volley_starts_from_her_column()
    {
        var sim = CombatTestKit.Solo("elf", 1, 4);
        var inHerColumn = sim.Spawn("skeleton", 3, 4);
        var behind = sim.Spawn("skeleton", 3, 2);
        sim.Use(sim.OnlyHero(), AbilitySlot.Ult);
        sim.Run(1.2);
        Assert.True(inHerColumn.Hp < inHerColumn.MaxHp);
        Assert.Equal(behind.MaxHp, behind.Hp);
    }
}

public class PirateTests
{
    private static PirateKit Kit(HeroUnit hero) => (PirateKit)hero.Kit;

    [Fact]
    public void Pirate_cannot_fire_unloaded()
    {
        var sim = CombatTestKit.Solo("pirate", 4, 1);
        var pirate = sim.OnlyHero();
        Assert.True(sim.Use(pirate, AbilitySlot.Basic));
        Assert.False(Kit(pirate).Loaded);
        Assert.False(sim.Use(pirate, AbilitySlot.Basic));
    }

    [Fact]
    public void Reload_fails_when_already_loaded()
    {
        var sim = CombatTestKit.Solo("pirate", 4, 1);
        Assert.False(sim.Use(sim.OnlyHero(), AbilitySlot.Skill));
    }

    [Fact]
    public void Pirate_cannot_move_while_reloading_and_reloads_in_time_over_agi()
    {
        var sim = CombatTestKit.Solo("pirate", 4, 1);
        var pirate = sim.OnlyHero();
        sim.Use(pirate, AbilitySlot.Basic);
        Assert.True(sim.Use(pirate, AbilitySlot.Skill));
        Assert.False(sim.Move(pirate, -1, 0));
        double reload = 2 / sim.CooldownRate(pirate);
        sim.Run(reload - 0.05);
        Assert.False(Kit(pirate).Loaded);
        sim.Run(0.1);
        Assert.True(Kit(pirate).Loaded);
        Assert.True(sim.Move(pirate, -1, 0));
    }

    [Fact]
    public void Pirate_cannot_move_or_act_while_burning()
    {
        var sim = CombatTestKit.Solo("pirate", 4, 1);
        var pirate = sim.OnlyHero();
        Assert.True(sim.Use(pirate, AbilitySlot.Ult));
        Assert.False(sim.Move(pirate, -1, 0));
        Assert.False(sim.Use(pirate, AbilitySlot.Basic));
        sim.Run(2.05);
        Assert.True(sim.Move(pirate, -1, 0));
    }

    [Fact]
    public void Fire_burns_every_enemy_in_the_row_ahead_for_its_whole_damage()
    {
        var sim = CombatTestKit.Solo("pirate", 4, 1);
        var near = sim.Spawn("skeleton", 4, 3);
        var far = sim.Spawn("boss", 4, 9); // 600 HP, so all 8 ticks land
        near.Frozen = far.Frozen = true;  // keep them in place
        sim.Use(sim.OnlyHero(), AbilitySlot.Ult);
        sim.Run(2.1);
        var burned = sim.TakeEvents().Where(e => e.Kind == CombatEventKind.EnemyDamaged && e.UnitId == far.Id);
        Assert.Equal(30 * 2 * (1 + 8 * 0.03), burned.Sum(e => e.Amount), 6);
        Assert.True(near.IsDead);
    }
}

public class ClericTests
{
    [Fact]
    public void Drain_slows_only_enemies_ahead_in_her_row()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        var ahead = sim.Spawn("skeleton", 2, 8);
        var behind = sim.Spawn("skeleton", 2, 0, Facing.Right);
        var otherRow = sim.Spawn("skeleton", 3, 8);
        sim.Use(sim.OnlyHero(), AbilitySlot.Skill);
        sim.Run(0.1);
        Assert.Equal(0.4, ahead.SpeedFactor, 6);
        Assert.Equal(1, behind.SpeedFactor, 6);
        Assert.Equal(1, otherRow.SpeedFactor, 6);
    }

    [Fact]
    public void Drain_heals_her_per_drained_enemy()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        var cleric = sim.OnlyHero();
        cleric.Hp = 20;
        sim.Spawn("skeleton", 2, 8).Frozen = true;
        sim.Spawn("skeleton", 2, 9).Frozen = true;
        sim.Use(cleric, AbilitySlot.Skill);
        sim.Run(1.01);
        Assert.Equal(20 + 4 * 2 * 1.0, cleric.Hp, 6);
    }

    [Fact]
    public void Heal_revives_a_downed_hero_in_front()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var cleric = sim.Heroes[0];
        var elf = sim.Heroes[1];
        sim.DamageHero(elf, 10000, 0);
        Assert.True(elf.IsDown);
        Assert.True(sim.Use(cleric, AbilitySlot.Ult));
        cleric.AnswerPrompt();
        Assert.False(elf.IsDown);
        Assert.Equal(60, elf.Hp, 6);
    }

    [Fact]
    public void Heal_with_nobody_in_front_fails_and_does_not_go_on_cooldown()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        var cleric = sim.OnlyHero();
        Assert.False(sim.Use(cleric, AbilitySlot.Ult));
        Assert.True(cleric.IsReady(AbilitySlot.Ult));
        Assert.Null(cleric.Kit.ActivePrompt);
    }

    [Fact]
    public void A_missed_heal_prompt_still_starts_the_cooldown()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var elf = sim.Heroes[1];
        elf.Hp = 10;
        sim.Use(sim.Heroes[0], AbilitySlot.Ult);
        sim.Run(4.1);
        Assert.Null(sim.Heroes[0].Kit.ActivePrompt);
        Assert.Equal(10, elf.Hp, 6);
        Assert.False(sim.Heroes[0].IsReady(AbilitySlot.Ult));
    }

    [Fact]
    public void A_wrong_arrow_resets_the_prompt()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var cleric = sim.Heroes[0];
        sim.Use(cleric, AbilitySlot.Ult);
        var prompt = cleric.Kit.ActivePrompt;
        cleric.Kit.PressArrow(prompt.Arrows[0]);
        cleric.Kit.PressArrow(prompt.Arrows[1]);
        Assert.Equal(2, prompt.Progress);
        cleric.Kit.PressArrow(cleric.WrongArrow());
        Assert.Equal(0, prompt.Progress);
    }

    [Fact]
    public void An_idle_cleric_heals_without_a_prompt()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        sim.Heroes[0].PlayerControlled = false;
        sim.Heroes[1].Hp = 10;
        sim.Use(sim.Heroes[0], AbilitySlot.Ult);
        Assert.Equal(70, sim.Heroes[1].Hp, 6);
    }
}

public class PaladinTests
{
    [Fact]
    public void Shield_soaks_damage_after_def()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        paladin.PlayerControlled = false; // no parry
        sim.Use(paladin, AbilitySlot.Skill);
        Assert.Equal(40, paladin.Shield, 6);
        sim.DamageHero(paladin, 30, 0);
        Assert.Equal(40 - 30 * 50.0 / 60, paladin.Shield, 6);
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
    }

    [Fact]
    public void A_new_shield_keeps_the_larger_amount_and_the_longer_time()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        sim.Use(paladin, AbilitySlot.Skill);   // 40 for 5 s
        sim.Use(paladin, AbilitySlot.Ult);     // 30 for 6 s
        Assert.Equal(40, paladin.Shield, 6);
        Assert.Equal(6, paladin.ShieldTimeLeft, 6);
    }

    [Fact]
    public void Shield_all_covers_every_standing_hero()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("paladin", 2, 3), ("elf", 1, 1), ("pirate", 4, 1));
        sim.DamageHero(sim.Heroes[2], 10000, 0);
        sim.Use(sim.Heroes[0], AbilitySlot.Ult);
        Assert.Equal(30, sim.Heroes[0].Shield, 6);
        Assert.Equal(30, sim.Heroes[1].Shield, 6);
        Assert.Equal(0, sim.Heroes[2].Shield, 6);
    }

    [Fact]
    public void A_passed_parry_blocks_the_hit_and_damages_the_attacker()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Run(1.01);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        Assert.True(skeleton.Frozen);
        paladin.AnswerPrompt();
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        Assert.Equal(40 - 20 * 1.15, skeleton.Hp, 6);
        Assert.False(skeleton.Frozen);
        Assert.Equal(1, paladin.Totals.Parries);
    }

    [Fact]
    public void A_missed_parry_lands_every_queued_attack_at_once()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        sim.Spawn("skeleton", 2, 4);
        sim.Spawn("skeleton", 2, 4).StepTimer = 0.5;
        sim.Run(1.6);
        Assert.Equal(2, ((PaladinKit)paladin.Kit).ActivePrompt.QueueLength);
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        sim.Run(1.0); // the first prompt (started at 0.5 s) runs out at 2.5 s
        double perHit = 8 * 50.0 / 60;
        Assert.Equal(paladin.MaxHp - 2 * perHit, paladin.Hp, 6);
        Assert.Null(paladin.Kit.ActivePrompt);
    }

    [Fact]
    public void A_queued_attacker_dying_drops_only_its_attack()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var first = sim.Spawn("skeleton", 2, 4);
        var second = sim.Spawn("skeleton", 2, 4);
        second.StepTimer = 0.5;
        sim.Run(1.6);
        Assert.Equal(2, paladin.Kit.ActivePrompt.QueueLength);
        sim.DamageEnemy(first, 1000, null);
        sim.Run(0.05);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        Assert.Equal(1, paladin.Kit.ActivePrompt.QueueLength);
        Assert.Equal(0, paladin.Kit.ActivePrompt.Progress);
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        Assert.True(second.Frozen);
    }

    [Fact]
    public void Each_queued_attack_gets_a_fresh_prompt()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        sim.Spawn("skeleton", 2, 4);
        sim.Spawn("skeleton", 2, 4).StepTimer = 0.5;
        sim.Run(1.6);
        var firstPrompt = paladin.Kit.ActivePrompt;
        paladin.AnswerPrompt();
        Assert.NotSame(firstPrompt, paladin.Kit.ActivePrompt);
        Assert.Equal(2, paladin.Kit.ActivePrompt.Duration, 6);
        Assert.Equal(paladin.Kit.ActivePrompt.Duration, paladin.Kit.ActivePrompt.TimeLeft, 6);
    }

    [Fact]
    public void An_idle_paladin_does_not_parry()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        paladin.PlayerControlled = false;
        sim.Spawn("skeleton", 2, 4);
        sim.Run(1.01);
        Assert.Null(paladin.Kit.ActivePrompt);
        Assert.True(paladin.Hp < paladin.MaxHp);
    }

    [Fact]
    public void Going_down_clears_the_queue()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Run(1.01);
        sim.DamageHero(paladin, 10000, 0);
        Assert.Null(paladin.Kit.ActivePrompt);
        Assert.False(skeleton.Frozen);
    }
}
