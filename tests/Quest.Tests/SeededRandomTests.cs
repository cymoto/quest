using System.Linq;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>The seeded random numbers: the same seed always gives the same run.</summary>
public class SeededRandomTests
{
    [Fact]
    public void Same_seed_gives_the_same_sequence()
    {
        var a = new SeededRandom("bone-abbot-42");
        var b = new SeededRandom("bone-abbot-42");
        var first = Enumerable.Range(0, 100).Select(_ => a.NextULong()).ToList();
        var second = Enumerable.Range(0, 100).Select(_ => b.NextULong()).ToList();
        Assert.Equal(first, second);
    }

    [Fact]
    public void Different_seeds_give_different_sequences()
    {
        var a = new SeededRandom("alpha");
        var b = new SeededRandom("beta");
        Assert.NotEqual(a.NextULong(), b.NextULong());
    }

    [Fact]
    public void Same_seed_gives_the_same_known_values_on_every_machine()
    {
        // Pinned values: if this changes, saved seeds no longer build the same runs.
        // Worked out independently of this code (FNV-1a seed hash, then SplitMix64).
        var rng = new SeededRandom("quest");
        Assert.Equal(new[] { 462, 137, 861 }, Enumerable.Range(0, 3).Select(_ => rng.NextInt(1000)).ToArray());
    }

    [Fact]
    public void Forks_are_repeatable_and_independent_of_the_parent()
    {
        var parent = new SeededRandom("run");
        var fork1 = parent.Fork("fight1").NextULong();
        parent.NextULong();
        var fork2 = parent.Fork("fight1").NextULong();
        Assert.Equal(fork1, fork2);
        Assert.NotEqual(fork1, parent.Fork("fight2").NextULong());
    }

    [Fact]
    public void NextInt_stays_in_range()
    {
        var rng = new SeededRandom("range");
        Assert.All(Enumerable.Range(0, 1000), _ => Assert.InRange(rng.NextInt(6), 0, 5));
    }
}
