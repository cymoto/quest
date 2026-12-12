using System.Collections.Generic;
using System.Linq;

namespace Quest.Core;

/// <summary>A hero's four stats: STR, DEF, AGI and FAI. Stats never go below zero (a guess, see NOTES.md).</summary>
public sealed class StatBlock
{
    public static readonly string[] Names = { "STR", "DEF", "AGI", "FAI" };

    private readonly Dictionary<string, int> _values = Names.ToDictionary(n => n, _ => 0);

    public static bool IsStat(string name) => Names.Contains(name);

    public int this[string stat]
    {
        get => _values[stat];
        set => _values[stat] = System.Math.Max(0, value);
    }

    public int STR => this["STR"];
    public int DEF => this["DEF"];
    public int AGI => this["AGI"];
    public int FAI => this["FAI"];

    public StatBlock Clone()
    {
        var copy = new StatBlock();
        foreach (var name in Names) copy[name] = this[name];
        return copy;
    }

    public override string ToString() => string.Join(" ", Names.Select(n => $"{n} {this[n]}"));
}
