using System.Collections.Generic;
using Quest.Core;

namespace Quest.UI;

/// <summary>
/// Which sprite sheet draws a hero. Shop weapons that change how a hero looks have their own sheet named
/// class_weapon (paladin_hammer, pirate_grapeshot, in assets/sprites/heroes); everything else uses the class's sheet.
/// </summary>
public static class HeroSheets
{
    private static readonly HashSet<string> WeaponsWithOwnSheet = new() { Weapons.Hammer, Weapons.Grapeshot };

    public static string For(string classKey, string weapon) =>
        WeaponsWithOwnSheet.Contains(weapon ?? "") ? $"{classKey}_{weapon}" : classKey;
}
