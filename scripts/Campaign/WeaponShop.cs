using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Campaign;

/// <summary>Whether a hero can take an item now, and if not, why.</summary>
public enum OfferState
{
    /// <summary>Theirs for the price (0 to swap back to a weapon they own).</summary>
    CanBuy,
    TooPoor,
    /// <summary>The weapon they are already holding.</summary>
    InHand,
    /// <summary>An upgrade already at its top level.</summary>
    Maxed,
    /// <summary>An upgrade for a weapon they don't own yet.</summary>
    Locked,
    /// <summary>Another class's item, or no such item.</summary>
    NotForSale,
}

/// <summary>An item's price for one hero and whether they can take it.</summary>
public sealed record ShopOffer(int Price, OfferState State)
{
    public bool CanBuy => State == OfferState.CanBuy;
}

/// <summary>
/// The weapon shop's rules (PLAN.md section 8.1). Pure and deterministic: every machine applies the same
/// purchases in the same order and ends up with the same gold and weapons.
/// </summary>
public sealed class WeaponShop
{
    private readonly Dictionary<string, ShopItem> _items;

    public WeaponShop(TuningData tuning)
    {
        _items = tuning.Node("shop.items").AsObject()
            .Where(p => !p.Key.StartsWith("_"))
            .ToDictionary(p => p.Key, p => ShopItem.Read(tuning, p.Key));
    }

    /// <summary>What the shop has for a class, in file order. Empty for classes with nothing to buy.</summary>
    public List<ShopItem> ItemsFor(string classKey) => _items.Values.Where(i => i.ClassKey == classKey).ToList();

    public ShopItem Item(string id) => _items.GetValueOrDefault(id);

    public ShopOffer Offer(PartyMember hero, string itemId)
    {
        var item = Item(itemId);
        if (item == null || item.ClassKey != hero.ClassKey) return new ShopOffer(0, OfferState.NotForSale);
        var (price, state) = item.IsUpgrade ? UpgradeOffer(hero.Loadout, item) : WeaponOffer(hero.Loadout, item);
        if (state == OfferState.CanBuy && price > hero.Gold) state = OfferState.TooPoor;
        return new ShopOffer(price, state);
    }

    private static (int, OfferState) WeaponOffer(Loadout loadout, ShopItem weapon)
    {
        if (loadout.Holds(weapon.Weapon)) return (0, OfferState.InHand);
        return (loadout.Owns(weapon.Weapon) ? 0 : weapon.Prices[0], OfferState.CanBuy);
    }

    private static (int, OfferState) UpgradeOffer(Loadout loadout, ShopItem upgrade)
    {
        int level = loadout.Level(upgrade.Id);
        if (level >= upgrade.TopLevel) return (0, OfferState.Maxed);
        return (upgrade.Prices[level], loadout.Owns(upgrade.Weapon) ? OfferState.CanBuy : OfferState.Locked);
    }

    /// <summary>Pays for the item and gives it to the hero. False (nothing changes) when the offer says they can't.</summary>
    public bool Buy(PartyMember hero, string itemId)
    {
        var offer = Offer(hero, itemId);
        if (!offer.CanBuy || !hero.SpendGold(offer.Price)) return false;
        var item = Item(itemId);
        if (item.IsUpgrade) hero.Loadout.Raise(item.Id);
        else hero.Loadout.Equip(item.Weapon);
        return true;
    }
}
