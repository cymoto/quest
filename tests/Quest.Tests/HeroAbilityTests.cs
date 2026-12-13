using System.Linq;
using Quest.Combat;
using Quest.Combat.Heroes;
using Quest.Combat.Units;
using Xunit;

namespace Quest.Tests;

/// <summary>Melee attacks: they hit every enemy in the square in front, harder with more STR.</summary>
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

/// <summary>Hero shots (arrows, cannonballs, the piercing arrow and the volley): what they hit and where they stop.</summary>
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

/// <summary>The Pirate: loading the cannon, the reload that roots him, and the fire that burns a row.</summary>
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

/// <summary>The Cleric: the charged holy arrow, the faith meter, and the healing ultimate with its prompt.</summary>
public class ClericTests
{
    private static ClericKit Kit(HeroUnit hero) => (ClericKit)hero.Kit;

    /// <summary>Holds the skill for this many seconds, then lets go.</summary>
    private static void ChargeAndFire(CombatSim sim, HeroUnit cleric, double seconds)
    {
        Assert.False(sim.Use(cleric, AbilitySlot.Skill)); // starts charging; no cooldown yet
        Assert.True(Kit(cleric).IsCharging);
        sim.Run(seconds);
        sim.ReleaseAbility(cleric.Id, AbilitySlot.Skill);
    }

    private static void FillFaith(HeroUnit cleric, double amount) => Kit(cleric).Meter.Add(amount);

    [Theory]
    [InlineData(0, 1, 3)]
    [InlineData(5, 20, 25)]
    [InlineData(1, 1 + 19.0 / 31, 3 + 22.0 / 31)]
    public void Holy_arrow_damage_and_faith_follow_the_charge_curve(double seconds, double damage, double faith)
    {
        var curve = new ChargeCurve(5, 2);
        Assert.Equal(damage, curve.Value(1, 20, seconds), 6);
        Assert.Equal(faith, curve.Value(3, 25, seconds), 6);
    }

    [Fact]
    public void A_full_charge_hits_every_enemy_ahead_in_her_row_and_fills_faith_per_hit()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        var cleric = sim.OnlyHero();
        var enemies = new[] { sim.Spawn("boss", 2, 5), sim.Spawn("boss", 2, 8) };
        var behind = sim.Spawn("skeleton", 2, 0, Facing.Right);
        foreach (var e in enemies.Append(behind)) e.Frozen = true;
        ChargeAndFire(sim, cleric, 6); // holding past 5 s keeps the full charge
        sim.Run(1.5);
        double damage = 20 * (1 + 3 * 0.03);
        Assert.All(enemies, e => Assert.Equal(e.MaxHp - damage, e.Hp, 6));
        Assert.Equal(behind.MaxHp, behind.Hp, 6);
        Assert.Equal(50, Kit(cleric).Faith, 6);
    }

    [Fact]
    public void Holy_arrow_passes_through_heroes()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("paladin", 2, 4));
        var skeleton = sim.Spawn("skeleton", 2, 7);
        skeleton.Frozen = true;
        ChargeAndFire(sim, sim.Heroes[0], 0);
        sim.Run(1.0);
        Assert.True(skeleton.Hp < skeleton.MaxHp);
        Assert.Equal(sim.Heroes[1].MaxHp, sim.Heroes[1].Hp, 6);
    }

    [Fact]
    public void She_cannot_move_or_act_while_charging_and_the_cooldown_starts_on_release()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        var cleric = sim.OnlyHero();
        sim.Use(cleric, AbilitySlot.Skill);
        Assert.False(sim.Move(cleric, 1, 0));
        Assert.False(sim.UseAbility(cleric.Id, AbilitySlot.Basic));
        Assert.True(cleric.IsReady(AbilitySlot.Skill));
        sim.ReleaseAbility(cleric.Id, AbilitySlot.Skill);
        Assert.False(Kit(cleric).IsCharging);
        Assert.Equal(4, cleric.CooldownLeft(AbilitySlot.Skill), 6);
        Assert.False(sim.Move(cleric, 1, 0)); // busy for 0.3 s after firing
        sim.Run(0.31);
        Assert.True(sim.Move(cleric, 1, 0));
    }

    [Fact]
    public void The_heal_cannot_be_cast_again_while_its_prompt_is_waiting()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var (cleric, elf) = (sim.Heroes[0], sim.Heroes[1]);
        elf.Hp = 10;
        FillFaith(cleric, 100);
        Assert.True(sim.Use(cleric, AbilitySlot.Ult));
        var firstPrompt = cleric.Kit.ActivePrompt;
        FillFaith(cleric, 50); // faith refilled while the prompt waits
        Assert.False(sim.Use(cleric, AbilitySlot.Ult));
        Assert.Same(firstPrompt, cleric.Kit.ActivePrompt);
        Assert.Equal(50, Kit(cleric).Faith, 6);
    }

    [Fact]
    public void Going_down_cancels_a_charge_with_no_cooldown()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 0, 0));
        var cleric = sim.Heroes[0];
        sim.Use(cleric, AbilitySlot.Skill);
        sim.DamageHero(cleric, 10000, 0);
        Assert.False(Kit(cleric).IsCharging);
        Assert.True(cleric.IsReady(AbilitySlot.Skill));
    }

    [Fact]
    public void The_heal_scales_with_faith_and_empties_the_meter()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var (cleric, elf) = (sim.Heroes[0], sim.Heroes[1]);
        elf.Hp = 10;
        FillFaith(cleric, 50);
        Assert.True(sim.Use(cleric, AbilitySlot.Ult));
        Assert.Equal(0, Kit(cleric).Faith, 6);
        cleric.AnswerPrompt();
        Assert.Equal(10 + 80 * 0.5, elf.Hp, 6);
        Assert.True(cleric.IsReady(AbilitySlot.Ult)); // no cooldown
    }

    [Fact]
    public void The_heal_revives_a_downed_hero_at_the_heal_amount()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var (cleric, elf) = (sim.Heroes[0], sim.Heroes[1]);
        sim.DamageHero(elf, 10000, 0);
        FillFaith(cleric, 100);
        sim.Use(cleric, AbilitySlot.Ult);
        cleric.AnswerPrompt();
        Assert.False(elf.IsDown);
        Assert.Equal(80, elf.Hp, 6);
    }

    [Fact]
    public void With_nobody_in_front_the_heal_fails_and_keeps_the_meter()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        var cleric = sim.OnlyHero();
        FillFaith(cleric, 40);
        Assert.False(sim.Use(cleric, AbilitySlot.Ult));
        Assert.Equal(40, Kit(cleric).Faith, 6);
        Assert.Null(cleric.Kit.ActivePrompt);
    }

    [Fact]
    public void The_heal_needs_at_least_ten_faith()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        FillFaith(sim.Heroes[0], 9);
        Assert.False(sim.Use(sim.Heroes[0], AbilitySlot.Ult));
        Assert.Equal(9, Kit(sim.Heroes[0]).Faith, 6);
    }

    [Fact]
    public void A_missed_heal_prompt_still_empties_the_meter()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var (cleric, elf) = (sim.Heroes[0], sim.Heroes[1]);
        elf.Hp = 10;
        FillFaith(cleric, 60);
        sim.Use(cleric, AbilitySlot.Ult);
        sim.Run(4.1);
        Assert.Null(cleric.Kit.ActivePrompt);
        Assert.Equal(10, elf.Hp, 6);
        Assert.Equal(0, Kit(cleric).Faith, 6);
    }

    [Fact]
    public void A_wrong_arrow_resets_the_prompt()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("cleric", 2, 2), ("elf", 2, 3));
        var cleric = sim.Heroes[0];
        FillFaith(cleric, 50);
        sim.Use(cleric, AbilitySlot.Ult);
        var prompt = cleric.Kit.ActivePrompt;
        cleric.Kit.PressArrow(prompt.Arrows[0]);
        cleric.Kit.PressArrow(prompt.Arrows[1]);
        Assert.Equal(2, prompt.Progress);
        cleric.Kit.PressArrow(cleric.WrongArrow());
        Assert.Equal(0, prompt.Progress);
    }

    [Fact]
    public void Faith_starts_each_fight_empty()
    {
        var sim = CombatTestKit.Solo("cleric", 2, 2);
        Assert.Equal(0, Kit(sim.OnlyHero()).Faith, 6);
    }
}

/// <summary>The Paladin: shields, the holy lance, the holy wave and the parry prompt.</summary>
public class PaladinTests
{
    private static double LanceDamage(CombatSim sim, HeroUnit paladin) => sim.Stats.DamageDealt(22, paladin.Stats.STR);

    [Fact]
    public void A_shield_soaks_damage_after_def_and_a_new_one_keeps_the_larger_amount_and_longer_time()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        paladin.PlayerControlled = false; // no parry
        sim.GiveShield(paladin, 40, 5);
        sim.GiveShield(paladin, 30, 6);
        Assert.Equal(40, paladin.Shield, 6);
        Assert.Equal(6, paladin.ShieldTimeLeft, 6);
        sim.DamageHero(paladin, 30, 0);
        Assert.Equal(40 - 30 * 50.0 / 60, paladin.Shield, 6);
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
    }

    [Fact]
    public void Holy_lance_hits_every_enemy_one_to_three_squares_ahead_after_a_short_delay()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("paladin", 2, 2), ("elf", 2, 3));
        var paladin = sim.Heroes[0];
        var hit = new[] { sim.Spawn("boss", 2, 3), sim.Spawn("boss", 2, 4), sim.Spawn("boss", 2, 5), sim.Spawn("boss", 2, 5) };
        var missed = new[] { sim.Spawn("boss", 2, 6), sim.Spawn("boss", 2, 1), sim.Spawn("boss", 1, 3) };
        foreach (var e in hit.Concat(missed)) e.Frozen = true;
        Assert.True(sim.Use(paladin, AbilitySlot.Skill));
        sim.Run(0.1);
        Assert.All(hit, e => Assert.Equal(e.MaxHp, e.Hp, 6)); // not yet: lands after 0.15 s
        sim.Run(0.1);
        Assert.All(hit, e => Assert.Equal(e.MaxHp - LanceDamage(sim, paladin), e.Hp, 6));
        Assert.All(missed, e => Assert.Equal(e.MaxHp, e.Hp, 6));
        Assert.Equal(sim.Heroes[1].MaxHp, sim.Heroes[1].Hp, 6); // passes through the elf
        Assert.Equal(7, paladin.Kit.CooldownLength(AbilitySlot.Skill), 6);
    }

    [Fact]
    public void Holy_lance_follows_his_facing()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 5);
        var paladin = sim.OnlyHero();
        paladin.Facing = Facing.Left;
        var behind = sim.Spawn("boss", 2, 6);
        var ahead = sim.Spawn("boss", 2, 2);
        behind.Frozen = ahead.Frozen = true;
        sim.Use(paladin, AbilitySlot.Skill);
        sim.Run(0.2);
        Assert.True(ahead.Hp < ahead.MaxHp);
        Assert.Equal(behind.MaxHp, behind.Hp, 6);
    }

    [Fact]
    public void Holy_wave_carries_every_enemy_to_the_far_column_or_up_to_a_hero_and_moves_no_hero()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("paladin", 0, 0), ("elf", 3, 6));
        var free = sim.Spawn("skeleton", 1, 2);
        var stacked = sim.Spawn("skeleton", 1, 2);
        var blocked = sim.Spawn("skeleton", 3, 2);
        var behindHero = sim.Spawn("skeleton", 3, 7);
        var heroSquares = sim.Heroes.Select(h => h.Pos).ToList();
        Assert.True(sim.Use(sim.Heroes[0], AbilitySlot.Ult));
        sim.Run(0.75); // the front crosses the grid in under 0.7 s; set-down enemies then wait 0.4 s
        Assert.Equal(new GridPos(1, 9), free.Pos);
        Assert.Equal(new GridPos(1, 9), stacked.Pos);
        Assert.Equal(new GridPos(3, 5), blocked.Pos);
        Assert.Equal(new GridPos(3, 9), behindHero.Pos);
        Assert.Equal(heroSquares, sim.Heroes.Select(h => h.Pos).ToList());
        sim.Run(0.1);
        Assert.Empty(sim.HolyWaves);
        Assert.All(new[] { free, stacked, blocked }, e => Assert.Equal(e.MaxHp, e.Hp, 6)); // no damage
    }

    [Fact]
    public void A_carried_enemy_waits_before_its_next_step()
    {
        var sim = CombatTestKit.Solo("paladin", 0, 0);
        var skeleton = sim.Spawn("skeleton", 4, 8);
        sim.Use(sim.OnlyHero(), AbilitySlot.Ult);
        while (skeleton.Pos.Col < 9 || skeleton.Carried) sim.Run(1.0 / 60);
        Assert.Equal(new GridPos(4, 9), skeleton.Pos);
        Assert.Equal(1 - 0.4, skeleton.StepTimer, 6);
    }

    [Fact]
    public void Holy_wave_drops_queued_parry_attacks_without_penalty()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Run(1.05); // it strikes; the strike waits in the parry queue
        Assert.True(skeleton.Frozen);
        Assert.NotNull(paladin.Kit.ActivePrompt);
        paladin.Ready();
        sim.Use(paladin, AbilitySlot.Ult);
        sim.Run(0.75);
        Assert.False(skeleton.Frozen);
        Assert.Null(paladin.Kit.ActivePrompt);
        Assert.Equal(paladin.MaxHp, paladin.Hp, 6);
        Assert.Equal(new GridPos(2, 9), skeleton.Pos);
    }

    [Fact]
    public void A_paladin_who_leaves_lets_go_of_the_attacks_in_his_parry_queue()
    {
        var sim = CombatTestKit.Fight(CombatTestKit.QuietTuning(), ("paladin", 2, 3), ("elf", 0, 0));
        var skeleton = sim.Spawn("skeleton", 2, 4);
        sim.Run(1.05); // it strikes; the strike waits in the parry queue
        Assert.True(skeleton.Frozen);
        sim.RemovePlayer(1);
        Assert.False(skeleton.Frozen);
    }

    [Fact]
    public void A_parry_asks_for_8_arrows_with_half_a_second_each()
    {
        var sim = CombatTestKit.Solo("paladin", 2, 3);
        var paladin = sim.OnlyHero();
        sim.Spawn("skeleton", 2, 4);
        sim.Run(1.01);
        var prompt = paladin.Kit.ActivePrompt;
        Assert.Equal(8, prompt.Arrows.Count);
        Assert.Equal(4, prompt.Duration, 6);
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
        sim.Run(sim.Tuning.Num("paladin.parryWindow") - 1.0); // the first prompt (started at 0.5 s) runs out at 0.5 s + parryWindow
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
        Assert.Equal(sim.Tuning.Num("paladin.parryWindow"), paladin.Kit.ActivePrompt.Duration, 6);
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
