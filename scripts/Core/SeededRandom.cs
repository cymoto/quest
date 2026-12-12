using System;
using System.Collections.Generic;

namespace Quest.Core;

/// <summary>
/// Deterministic random numbers from a seed string (SplitMix64). Every machine that uses the same seed gets
/// the same sequence, which is how every player builds the same run. Fork gives an independent stream
/// for one purpose (e.g. one fight) so adding rolls in one place never shifts the rolls in another.
/// </summary>
public sealed class SeededRandom
{
    private ulong _state;

    public string Seed { get; }

    public SeededRandom(string seed)
    {
        Seed = seed ?? "";
        _state = Hash(Seed);
    }

    /// <summary>A separate generator for one purpose, from this seed plus a label.</summary>
    public SeededRandom Fork(string label) => new($"{Seed}/{label}");

    public ulong NextULong()
    {
        ulong z = _state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A number from 0 (inclusive) to 1 (exclusive).</summary>
    public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

    /// <summary>A whole number from 0 to maxExclusive - 1.</summary>
    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        return (int)(NextDouble() * maxExclusive);
    }

    public bool Chance(double probability) => NextDouble() < probability;

    public T Pick<T>(IReadOnlyList<T> items) => items[NextInt(items.Count)];

    /// <summary>A new list with the items in a seeded random order.</summary>
    public List<T> Shuffled<T>(IEnumerable<T> items)
    {
        var list = new List<T>(items);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = NextInt(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    /// <summary>FNV-1a, so the seed string maps to the same number on every platform.</summary>
    private static ulong Hash(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char c in text)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }
        return hash;
    }
}
