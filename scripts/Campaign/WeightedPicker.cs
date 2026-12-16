using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Campaign;

/// <summary>
/// Seeded weighted picking: each item gets a weight, and an item with twice the weight comes up twice as often.
/// A weight of 0 (or less) means "never". Uses one roll of the given generator, so the same seed picks the same.
/// </summary>
public static class WeightedPicker
{
    /// <summary>One item, or the type's default (null) when every weight is 0.</summary>
    public static T Pick<T>(IReadOnlyList<T> items, Func<T, double> weightOf, SeededRandom rng)
    {
        var weights = items.Select(item => Math.Max(0, weightOf(item))).ToList();
        double total = weights.Sum();
        if (total <= 0) return default;
        // Roll a point along a line made of every item's weight laid end to end, then find whose stretch it landed in.
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < items.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0) return items[i];
        }
        // Only rounding can get here: the roll was a hair short of the total, so it belongs to the last real stretch.
        return items[weights.FindLastIndex(w => w > 0)];
    }
}
