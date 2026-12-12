using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Combat.Waves;

/// <summary>One wave: how many enemies of a random type, plus enemies of a set type added by the story.</summary>
public sealed class WavePlan
{
    public int RandomSpawns;
    public List<string> ExtraSpawns = new();
    public int Total => RandomSpawns + ExtraSpawns.Count;
}

/// <summary>
/// A fight's waves and spawn chances from tuning.json "fights", scaled for party size, with the story's
/// enemy changes applied to wave 1 (PLAN.md sections 6.3 and 6.5).
/// </summary>
public sealed class FightPlan
{
    public List<WavePlan> Waves = new();
    public double ArcherChance;
    public double SpearmanChance;
    public int MaxArchers;
    /// <summary>The wave (counting from 1) the boss arrives with, or 0 for no boss.</summary>
    public int BossWave;

    public static FightPlan Build(TuningData tuning, string fightKey, int heroCount, NextFightChanges changes)
    {
        var key = $"fights.{fightKey}";
        var plan = new FightPlan
        {
            ArcherChance = tuning.Num($"{key}.archerChance"),
            SpearmanChance = tuning.Num($"{key}.spearmanChance"),
            MaxArchers = tuning.Int($"{key}.maxArchers"),
            BossWave = tuning.Has($"{key}.bossArrivesWithWave") ? tuning.Int($"{key}.bossArrivesWithWave") : 0,
        };
        double scale = PartyScale(tuning, heroCount);
        foreach (var size in tuning.Ints($"{key}.waves"))
            plan.Waves.Add(new WavePlan { RandomSpawns = ScaledSize(size, scale) });
        plan.ApplyStoryChanges(changes);
        return plan;
    }

    /// <summary>0.5 + 0.125 per hero: 5/8 size alone, full size with four.</summary>
    public static double PartyScale(TuningData tuning, int heroCount) =>
        tuning.Num("fights.partyScale.base") + tuning.Num("fights.partyScale.perHero") * heroCount;

    /// <summary>Rounded, never below 1.</summary>
    public static int ScaledSize(int size, double scale) => Math.Max(1, (int)Math.Round(size * scale, MidpointRounding.AwayFromZero));

    /// <summary>Story spawns are added to wave 1; removals take spawns out of wave 1, never below 1 (guesses).</summary>
    private void ApplyStoryChanges(NextFightChanges changes)
    {
        if (changes == null || Waves.Count == 0) return;
        var first = Waves[0];
        foreach (var (type, count) in changes.Spawns)
            first.ExtraSpawns.AddRange(Enumerable.Repeat(type, count));
        first.RandomSpawns = Math.Max(1, first.RandomSpawns - changes.TotalRemoved);
    }
}
