using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Enemies;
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
    /// <summary>Chances for any enemy type, rolled before the archer and spearman chances, in file order.</summary>
    public List<(string Type, double Chance)> EnemyChances = new();
    /// <summary>The most of a type that may be alive at once; a roll for a type at its cap gives a skeleton.</summary>
    public Dictionary<string, int> MaxAlive = new();
    /// <summary>The wave (counting from 1) the boss arrives with, or 0 for no boss.</summary>
    public int BossWave;
    /// <summary>The boss's enemy type: fights.X.bossType, or the crowned skeleton when the fight doesn't name one.</summary>
    public string BossType = StarterEnemies.Boss;

    /// <summary>Seconds between spawns when this fight sets its own (the mixed test fight), else null.</summary>
    public double? SpawnEvery;
    /// <summary>True when each wave's listed enemies come in a random order.</summary>
    public bool ShuffleSpawns;

    public static FightPlan Build(TuningData tuning, string fightKey, int heroCount, NextFightChanges changes)
    {
        var key = $"fights.{fightKey}";
        if (tuning.Has($"{key}.enemies")) return FixedWave(tuning, key, changes);
        var plan = new FightPlan
        {
            ArcherChance = tuning.Num($"{key}.archerChance"),
            SpearmanChance = tuning.Num($"{key}.spearmanChance"),
            MaxArchers = tuning.Int($"{key}.maxArchers"),
            BossWave = tuning.Has($"{key}.bossArrivesWithWave") ? tuning.Int($"{key}.bossArrivesWithWave") : 0,
        };
        if (tuning.Has($"{key}.bossType")) plan.BossType = tuning.Str($"{key}.bossType");
        if (tuning.Has($"{key}.enemyChances")) plan.EnemyChances = tuning.NumsByKey($"{key}.enemyChances");
        if (tuning.Has($"{key}.maxAlive"))
            foreach (var (type, count) in tuning.Counts($"{key}.maxAlive")) plan.MaxAlive[type] = count;
        plan.MaxAlive[StarterEnemies.Archer] = plan.MaxArchers;
        double scale = PartyScale(tuning, heroCount);
        foreach (var size in tuning.Ints($"{key}.waves"))
            plan.Waves.Add(new WavePlan { RandomSpawns = ScaledSize(size, scale) });
        plan.ApplyStoryChanges(changes);
        return plan;
    }

    /// <summary>
    /// A fight that lists exactly which enemies come (the mixed test fight): one wave with each listed enemy,
    /// in a random order, not scaled by party size.
    /// </summary>
    private static FightPlan FixedWave(TuningData tuning, string key, NextFightChanges changes)
    {
        var wave = new WavePlan();
        foreach (var (type, count) in tuning.Counts($"{key}.enemies")) wave.ExtraSpawns.AddRange(Enumerable.Repeat(type, count));
        var plan = new FightPlan { SpawnEvery = tuning.Num($"{key}.spawnEvery"), ShuffleSpawns = true };
        plan.Waves.Add(wave);
        plan.ApplyStoryChanges(changes);
        return plan;
    }

    /// <summary>
    /// The type of a random spawn from one roll (0 to 1): each of the enemy chances in order, then the archer chance,
    /// then the spearman chance, otherwise a skeleton. A type already at its max alive gives a skeleton instead.
    /// </summary>
    public string PickType(double roll, Func<string, int> livingCount)
    {
        double edge = 0;
        foreach (var (type, chance) in Rolls())
        {
            edge += chance;
            if (roll < edge) return IsAtCap(type, livingCount) ? StarterEnemies.Skeleton : type;
        }
        return StarterEnemies.Skeleton;
    }

    private IEnumerable<(string Type, double Chance)> Rolls() =>
        EnemyChances.Append((StarterEnemies.Archer, ArcherChance)).Append((StarterEnemies.Spearman, SpearmanChance));

    private bool IsAtCap(string type, Func<string, int> livingCount) =>
        MaxAlive.TryGetValue(type, out int cap) && livingCount(type) >= cap;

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
        if (first.RandomSpawns > 0) first.RandomSpawns = Math.Max(1, first.RandomSpawns - changes.TotalRemoved);
    }
}
