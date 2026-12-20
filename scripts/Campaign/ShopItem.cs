using Quest.Core;

namespace Quest.Campaign;

/// <summary>
/// One thing the weapon shop sells, read from shop.items in tuning.json. A weapon is bought once and then swapped
/// to for free; an upgrade has one price per level (so Prices.Length is its top level) and needs its weapon owned.
/// </summary>
public sealed record ShopItem(string Id, string ClassKey, bool IsUpgrade, string Weapon, int[] Prices, string Name, string Text)
{
    public int TopLevel => Prices.Length;

    public static ShopItem Read(TuningData tuning, string id)
    {
        string path = $"shop.items.{id}";
        return new ShopItem(id,
            tuning.Str($"{path}.class"),
            tuning.Str($"{path}.kind") == "upgrade",
            tuning.Str($"{path}.weapon"),
            tuning.Ints($"{path}.prices"),
            tuning.Str($"{path}.name"),
            tuning.Str($"{path}.text"));
    }
}
