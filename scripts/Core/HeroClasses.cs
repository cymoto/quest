using System.Collections.Generic;
using System.Globalization;

namespace Quest.Core;

/// <summary>The four classes. Data uses lower-case keys; the screen shows the display name.</summary>
public static class HeroClasses
{
    public const string Paladin = "paladin";
    public const string Cleric = "cleric";
    public const string Elf = "elf";
    public const string Pirate = "pirate";

    public static readonly IReadOnlyList<string> All = new[] { Paladin, Cleric, Elf, Pirate };

    public static bool IsClass(string key) => key != null && ((IList<string>)All).Contains(key);

    public static string DisplayName(string key) =>
        string.IsNullOrEmpty(key) ? "" : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key);

    /// <summary>The class's starting STR, DEF, AGI and FAI from tuning.json.</summary>
    public static StatBlock BaseStats(TuningData tuning, string key)
    {
        var stats = new StatBlock();
        foreach (var name in StatBlock.Names) stats[name] = tuning.Int($"{key}.{name}");
        return stats;
    }

    public static double BaseHp(TuningData tuning, string key) => tuning.Num($"{key}.hp");
}
