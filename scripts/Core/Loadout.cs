using System.Collections.Generic;

namespace Quest.Core;

/// <summary>
/// What a hero carries for the rest of the run: the weapon in hand, every weapon they own, and how many
/// levels of each upgrade they bought. Heroes with nothing to buy (the Cleric, the Elf) hold "".
/// </summary>
public sealed class Loadout
{
    private readonly HashSet<string> _owned = new();
    private readonly Dictionary<string, int> _levels = new();

    private Loadout(string weapon) => Equip(weapon);

    /// <summary>The weapon in hand, or "" for a class the shop sells nothing to.</summary>
    public string Weapon { get; private set; }

    /// <summary>Nothing bought and nothing in hand: the kits then use the class's starting weapon.</summary>
    public static Loadout Empty() => new("");

    /// <summary>The class's starting weapon from shop.startWeapons, or nothing.</summary>
    public static Loadout Starting(TuningData tuning, string classKey)
    {
        string path = $"shop.startWeapons.{classKey}";
        return new Loadout(tuning.Has(path) ? tuning.Str(path) : "");
    }

    public bool Holds(string weapon) => Weapon == weapon;
    public bool Owns(string weapon) => _owned.Contains(weapon);

    /// <summary>Puts a weapon in hand; it stays owned after the next swap.</summary>
    public void Equip(string weapon)
    {
        Weapon = weapon;
        if (weapon != "") _owned.Add(weapon);
    }

    /// <summary>How many levels of an upgrade were bought (0 for none).</summary>
    public int Level(string upgrade) => _levels.GetValueOrDefault(upgrade);

    public void Raise(string upgrade) => _levels[upgrade] = Level(upgrade) + 1;

    public Loadout Clone()
    {
        var copy = new Loadout(Weapon);
        copy._owned.UnionWith(_owned);
        foreach (var (upgrade, level) in _levels) copy._levels[upgrade] = level;
        return copy;
    }
}
