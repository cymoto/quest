using System.Collections.Generic;
using Godot;
using Quest.Core;

namespace Quest.UI;

/// <summary>
/// Display text for each class: ability names and one-line descriptions for class cards and the HUD.
/// Text only; the numbers behind the abilities live in data/tuning.json. Color is Godot's colour type
/// (red, green, blue, alpha from 0 to 1).
/// </summary>
public static class ClassInfo
{
    // One entry per class: lines in slot order (basic, skill, ult, then any extra such as the Paladin's parry).
    // The text before each colon is the short name the HUD shows.
    private static readonly Dictionary<string, string[]> Abilities = new()
    {
        [HeroClasses.Paladin] = new[]
        {
            "Lance: hits the square in front",
            "Holy lance: hits every enemy 1-3 squares ahead",
            "Holy wave: sweeps every enemy to the far right",
            "Parry: enter 4 arrows to block a hit",
        },
        [HeroClasses.Cleric] = new[]
        {
            "Censer: hits the square in front",
            "Holy arrow: hold to charge, fills faith",
            "Heal: spend faith to heal or revive",
        },
        [HeroClasses.Elf] = new[]
        {
            "Arrow: down her row",
            "Pierce: hits every enemy ahead",
            "Volley: one arrow in every row",
        },
        [HeroClasses.Pirate] = new[]
        {
            "Cannon: big hit, only when loaded",
            "Reload: stands still to reload",
            "Fire: burns the whole row ahead",
        },
    };

    public static IReadOnlyList<string> AbilityLines(string classKey) => Abilities[classKey];

    /// <summary>The short name of an ability (slot 0 basic, 1 skill, 2 ult): the text before the colon.</summary>
    public static string AbilityName(string classKey, int slot) =>
        Abilities.TryGetValue(classKey, out var lines) && slot < lines.Length ? lines[slot].Split(':')[0] : "";

    /// <summary>A tint per class for small markers such as vote portraits.</summary>
    public static Color Colour(string classKey) => classKey switch
    {
        HeroClasses.Paladin => new Color(0.85f, 0.25f, 0.25f),
        HeroClasses.Cleric => new Color(0.95f, 0.85f, 0.4f),
        HeroClasses.Elf => new Color(0.35f, 0.8f, 0.4f),
        HeroClasses.Pirate => new Color(0.35f, 0.55f, 0.95f),
        _ => Colors.White,
    };

    /// <summary>"STR 6  DEF 2  AGI 8  FAI 3"; with a base block, changes show as "(+2)".</summary>
    public static string StatLine(StatBlock stats, StatBlock baseStats = null)
    {
        var parts = new List<string>();
        foreach (var name in StatBlock.Names)
        {
            int diff = baseStats == null ? 0 : stats[name] - baseStats[name];
            parts.Add(diff == 0 ? $"{name} {stats[name]}" : $"{name} {stats[name]} ({(diff > 0 ? "+" : "")}{diff})");
        }
        return string.Join("  ", parts);
    }
}
