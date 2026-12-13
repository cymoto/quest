using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>How the four stats (STR, DEF, AGI, FAI) turn into damage, protection, recharge speed and max HP.</summary>
public class StatRulesTests
{
    private readonly TuningData _tuning = TestData.Tuning();
    private StatRules Rules => new(_tuning);

    [Fact]
    public void Str_adds_three_percent_damage_per_point()
    {
        Assert.Equal(100, Rules.DamageDealt(100, 0), 6);
        Assert.Equal(115, Rules.DamageDealt(100, 5), 6);
    }

    [Fact]
    public void Def_of_fifty_halves_damage_taken()
    {
        Assert.Equal(20, Rules.DamageTaken(20, 0), 6);
        Assert.Equal(10, Rules.DamageTaken(20, 50), 6);
        Assert.Equal(20 * 50.0 / 60, Rules.DamageTaken(20, 10), 6);
    }

    [Fact]
    public void Agi_speeds_up_cooldowns_two_percent_per_point()
    {
        Assert.Equal(1.0, Rules.CooldownRate(0), 6);
        Assert.Equal(1.16, Rules.CooldownRate(8), 6);
    }

    [Fact]
    public void Agi_divides_the_pirate_reload_time()
    {
        double reload = _tuning.Num("pirate.reloadTime");
        int agi = _tuning.Int("pirate.AGI");
        Assert.Equal(2 / 1.04, reload / Rules.CooldownRate(agi), 6);
    }

    [Theory]
    [InlineData("paladin", 140)]
    [InlineData("cleric", 90)]
    [InlineData("elf", 80)]
    [InlineData("pirate", 110)]
    public void Fai_gives_five_max_hp_per_point(string classKey, double expectedMaxHp)
    {
        var hero = new PartyMember(1, classKey, _tuning);
        Assert.Equal(expectedMaxHp, hero.MaxHp, 6);
        Assert.Equal(expectedMaxHp, hero.Hp, 6);
    }

    [Fact]
    public void Changing_fai_moves_current_hp_by_the_same_amount()
    {
        var elf = new PartyMember(1, "elf", _tuning);
        elf.Hurt(30);                 // 50 / 80
        elf.ChangeStat("FAI", 2);     // max +10, current +10
        Assert.Equal(90, elf.MaxHp, 6);
        Assert.Equal(60, elf.Hp, 6);
        elf.ChangeStat("FAI", -3);    // max -15, current -15
        Assert.Equal(75, elf.MaxHp, 6);
        Assert.Equal(45, elf.Hp, 6);
    }

    [Fact]
    public void Losing_fai_never_takes_a_hero_below_one_hp()
    {
        var elf = new PartyMember(1, "elf", _tuning);
        elf.Hurt(1000);
        Assert.Equal(1, elf.Hp, 6);
        elf.ChangeStat("FAI", -3);
        Assert.Equal(1, elf.Hp, 6);
    }

    [Fact]
    public void Stats_never_go_below_zero()
    {
        var elf = new PartyMember(1, "elf", _tuning);
        elf.ChangeStat("DEF", -10);
        Assert.Equal(0, elf.Stats.DEF);
    }
}
