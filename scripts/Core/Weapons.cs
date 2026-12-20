namespace Quest.Core;

/// <summary>
/// The names of the weapons and upgrades sold in the shop (the keys under shop.items in tuning.json).
/// The fight rules use these to ask a hero's Loadout what they carry.
/// </summary>
public static class Weapons
{
    // Paladin
    /// <summary>His starting lance and shield (the designer calls it the sword).</summary>
    public const string Lance = "lance";
    public const string Hammer = "hammer";
    public const string LanceParry = "lance_parry";

    // Pirate
    /// <summary>His starting long cannon.</summary>
    public const string Cannon = "cannon";
    public const string Grapeshot = "grapeshot";
    public const string CannonRange = "cannon_range";
    public const string GrapeshotDamage = "grapeshot_dmg";
}
