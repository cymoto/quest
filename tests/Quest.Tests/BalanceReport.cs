using System.Linq;
using Quest.Combat;
using Quest.Core;
using Xunit;
using Xunit.Abstractions;

namespace Quest.Tests;

/// <summary>
/// Plays fight 1 and fight 2 with one hero at solo wave size using the scripted AutoPlayer, and prints how far
/// each class got and how long it took. Not a pass/fail balance check: it shows the designer where the
/// numbers sit. Run: dotnet test tests/Quest.Tests --filter Balance --logger "console;verbosity=detailed"
/// </summary>
public class BalanceReport
{
    private readonly ITestOutputHelper _out;
    private const double Dt = 1.0 / 30;
    private const double MaxSeconds = 600;
    private const int Runs = 5;
    private const double ParrySkill = 0.8;

    public BalanceReport(ITestOutputHelper output) => _out = output;

    [Theory]
    [InlineData("fight1")]
    [InlineData("fight2")]
    [Trait("Category", "Balance")]
    public void Solo_fights_play_through_to_a_win_or_a_loss(string fightKey)
    {
        var tuning = TestData.Tuning();
        foreach (var classKey in HeroClasses.All)
        {
            var results = Enumerable.Range(0, Runs).Select(run => PlayOnce(tuning, fightKey, classKey, $"{fightKey}-{classKey}-{run}")).ToList();
            Assert.All(results, r => Assert.True(r.Seconds < MaxSeconds, "fight should end"));
            _out.WriteLine($"{fightKey} solo {HeroClasses.DisplayName(classKey),-8}: won {results.Count(r => r.Won)}/{Runs}, " +
                           $"waves cleared {string.Join(",", results.Select(r => r.WavesCleared))}, " +
                           $"seconds {string.Join(",", results.Select(r => r.Seconds.ToString("0")))}");
        }
    }

    [Theory]
    [InlineData("boss_troll")]
    [InlineData("boss_lich")]
    [InlineData("boss_admiral")]
    [InlineData("mixedTest2")]
    [Trait("Category", "Balance")]
    public void Boss_and_test_fights_play_through_with_four_heroes(string fightKey)
    {
        var tuning = TestData.Tuning();
        var results = Enumerable.Range(0, Runs).Select(run => PlayParty(tuning, fightKey, $"{fightKey}-party-{run}")).ToList();
        Assert.All(results, r => Assert.True(r.Seconds < MaxSeconds, "fight should end"));
        _out.WriteLine($"{fightKey} party of 4: won {results.Count(r => r.Won)}/{Runs}, " +
                       $"seconds {string.Join(",", results.Select(r => r.Seconds.ToString("0")))}");
    }

    private static FightResult PlayParty(TuningData tuning, string fightKey, string seed)
    {
        var setup = new FightSetup { FightKey = fightKey, Seed = seed, BossName = "Test Boss" };
        int player = 1;
        foreach (var classKey in HeroClasses.All) setup.Heroes.Add(HeroSetup.Fresh(player++, classKey, tuning));
        var sim = new CombatSim(setup, tuning);
        var players = sim.Heroes.Select(h => new AutoPlayer(sim, h, ParrySkill, $"{seed}-{h.Id}")).ToList();
        while (!sim.IsOver && sim.Time < MaxSeconds)
        {
            foreach (var p in players) p.Act(Dt);
            sim.Step(Dt);
        }
        return sim.Result();
    }

    private static FightResult PlayOnce(TuningData tuning, string fightKey, string classKey, string seed)
    {
        var setup = new FightSetup { FightKey = fightKey, Seed = seed, Heroes = { HeroSetup.Fresh(1, classKey, tuning) } };
        var sim = new CombatSim(setup, tuning);
        var player = new AutoPlayer(sim, sim.Heroes[0], ParrySkill, seed);
        while (!sim.IsOver && sim.Time < MaxSeconds)
        {
            player.Act(Dt);
            sim.Step(Dt);
        }
        return sim.Result();
    }
}
