using System.Linq;
using Quest.Campaign;
using Quest.Combat;
using Quest.Core;
using Xunit;

namespace Quest.Tests;

/// <summary>The weapon shop's rules: what each hero starts with, gold from fights, buying, swapping and upgrades.</summary>
public class WeaponShopTests
{
    private static readonly TuningData Tuning = TestData.Tuning();
    private static readonly WeaponShop Shop = new(Tuning);

    private static PartyMember Hero(string classKey, int gold = 0)
    {
        var member = new PartyMember(1, classKey, Tuning);
        member.AddGold(gold);
        return member;
    }

    private static int Price(string itemId, int level = 0) => Tuning.Ints($"shop.items.{itemId}.prices")[level];

    [Fact]
    public void Heroes_start_with_their_class_weapon_and_no_gold()
    {
        Assert.Equal(Weapons.Lance, Hero(HeroClasses.Paladin).Loadout.Weapon);
        Assert.Equal(Weapons.Cannon, Hero(HeroClasses.Pirate).Loadout.Weapon);
        Assert.Equal("", Hero(HeroClasses.Elf).Loadout.Weapon);
        Assert.Equal(0, Hero(HeroClasses.Paladin).Gold);
    }

    [Fact]
    public void Only_the_paladin_and_the_pirate_have_anything_to_buy()
    {
        Assert.Equal(new[] { "lance", "lance_parry", "hammer" }, Shop.ItemsFor(HeroClasses.Paladin).Select(i => i.Id));
        Assert.Equal(new[] { "cannon", "cannon_range", "grapeshot", "grapeshot_dmg" }, Shop.ItemsFor(HeroClasses.Pirate).Select(i => i.Id));
        Assert.Empty(Shop.ItemsFor(HeroClasses.Elf));
        Assert.Empty(Shop.ItemsFor(HeroClasses.Cleric));
    }

    [Fact]
    public void Buying_the_hammer_costs_its_price_and_puts_it_in_his_hands()
    {
        var paladin = Hero(HeroClasses.Paladin, gold: 150);
        Assert.True(Shop.Buy(paladin, "hammer"));
        Assert.Equal(Weapons.Hammer, paladin.Loadout.Weapon);
        Assert.Equal(150 - Price("hammer"), paladin.Gold);
    }

    [Fact]
    public void A_hero_who_cant_afford_an_item_keeps_their_gold()
    {
        var paladin = Hero(HeroClasses.Paladin, gold: Price("hammer") - 1);
        Assert.Equal(OfferState.TooPoor, Shop.Offer(paladin, "hammer").State);
        Assert.False(Shop.Buy(paladin, "hammer"));
        Assert.Equal(Weapons.Lance, paladin.Loadout.Weapon);
        Assert.Equal(Price("hammer") - 1, paladin.Gold);
    }

    [Fact]
    public void A_weapon_bought_once_can_be_swapped_back_and_forth_for_free()
    {
        var paladin = Hero(HeroClasses.Paladin, gold: Price("hammer"));
        Shop.Buy(paladin, "hammer");
        Assert.Equal(OfferState.InHand, Shop.Offer(paladin, "hammer").State);
        Assert.True(Shop.Buy(paladin, "lance"));
        Assert.Equal(0, Shop.Offer(paladin, "hammer").Price);
        Assert.True(Shop.Buy(paladin, "hammer"));
        Assert.Equal(Weapons.Hammer, paladin.Loadout.Weapon);
        Assert.Equal(0, paladin.Gold);
    }

    [Fact]
    public void Each_upgrade_level_costs_the_next_price_until_the_top_level()
    {
        var paladin = Hero(HeroClasses.Paladin, gold: 1000);
        var prices = Tuning.Ints("shop.items.lance_parry.prices");
        foreach (var price in prices)
        {
            Assert.Equal(price, Shop.Offer(paladin, "lance_parry").Price);
            Assert.True(Shop.Buy(paladin, "lance_parry"));
        }
        Assert.Equal(prices.Length, paladin.Loadout.Level("lance_parry"));
        Assert.Equal(OfferState.Maxed, Shop.Offer(paladin, "lance_parry").State);
        Assert.False(Shop.Buy(paladin, "lance_parry"));
        Assert.Equal(1000 - prices.Sum(), paladin.Gold);
    }

    [Fact]
    public void An_upgrade_waits_until_its_weapon_is_bought()
    {
        var pirate = Hero(HeroClasses.Pirate, gold: 1000);
        Assert.Equal(OfferState.Locked, Shop.Offer(pirate, "grapeshot_dmg").State);
        Assert.False(Shop.Buy(pirate, "grapeshot_dmg"));
        Shop.Buy(pirate, "grapeshot");
        Assert.True(Shop.Buy(pirate, "grapeshot_dmg"));
        Assert.Equal(1, pirate.Loadout.Level("grapeshot_dmg"));
    }

    [Fact]
    public void Upgrades_stay_with_their_weapon_when_the_hero_swaps()
    {
        var pirate = Hero(HeroClasses.Pirate, gold: 1000);
        Shop.Buy(pirate, "cannon_range");
        Shop.Buy(pirate, "grapeshot");
        Shop.Buy(pirate, "cannon");
        Assert.Equal(1, pirate.Loadout.Level("cannon_range"));
        Assert.Equal(Weapons.Cannon, pirate.Loadout.Weapon);
    }

    [Fact]
    public void A_hero_cant_buy_another_classes_items()
    {
        var elf = Hero(HeroClasses.Elf, gold: 1000);
        Assert.False(Shop.Buy(elf, "hammer"));
        Assert.False(Shop.Buy(elf, "no_such_item"));
        Assert.Equal(1000, elf.Gold);
    }

    [Fact]
    public void A_fight_takes_a_copy_of_the_heroes_loadout()
    {
        var paladin = Hero(HeroClasses.Paladin, gold: 1000);
        Shop.Buy(paladin, "hammer");
        var setup = HeroSetup.FromMember(paladin);
        Shop.Buy(paladin, "lance");
        Assert.Equal(Weapons.Hammer, setup.Loadout.Weapon);
    }
}

/// <summary>Where the shop sits in a run, and the gold that fights pay into it.</summary>
public class ShopCampaignTests
{
    private static CampaignRun NewRun(params string[] classes)
    {
        var players = classes.Select((c, i) => new RunPlayer(i + 1, c));
        return new CampaignGenerator(TestData.Story(StoryKit.Rules), StoryKit.Rules, TestData.Tuning()).Generate("shop-test", players, 1);
    }

    private static void MoveTo(CampaignRun run, string kind)
    {
        while (run.Current.Kind != kind) run.Advance();
    }

    private static FightResult Won(CampaignRun run) => new()
    {
        Won = true,
        Heroes = run.Data.Party.Select(m => new HeroResult(m.PlayerId, m.ClassKey, m.Hp, false, 0, 0, 0, 0)).ToList(),
    };

    [Fact]
    public void A_shop_follows_each_fight_before_the_boss()
    {
        var kinds = NewRun(HeroClasses.Paladin).Nodes.Select(n => n.Kind).ToList();
        Assert.Equal(CampaignNode.ShopKind, kinds[kinds.IndexOf("fight1") + 1]);
        Assert.Equal(CampaignNode.ShopKind, kinds[kinds.IndexOf("fight2") + 1]);
        Assert.Equal(CampaignNode.BossKind, kinds.Last());
    }

    [Fact]
    public void A_shop_is_neither_a_story_stop_nor_a_fight()
    {
        var run = NewRun(HeroClasses.Paladin);
        var shop = run.Nodes.First(n => n.IsShop);
        Assert.False(shop.IsStory);
        Assert.False(shop.IsFight);
        Assert.Null(shop.Event);
        var progress = new RunProgress(run.Nodes, shop.Index);
        Assert.Equal("fight2", progress.NextFightKind);
    }

    [Fact]
    public void Winning_a_fight_pays_every_hero_its_gold()
    {
        var run = NewRun(HeroClasses.Paladin, HeroClasses.Pirate);
        MoveTo(run, "fight1");
        run.ApplyFightResult(Won(run));
        int gold = run.Data.Party[0].Gold;
        Assert.Equal(TestData.Tuning().Int("shop.goldPerFight.fight1"), gold);
        Assert.All(run.Data.Party, m => Assert.Equal(gold, m.Gold));
    }

    [Fact]
    public void Losing_a_fight_pays_nothing()
    {
        var run = NewRun(HeroClasses.Paladin);
        MoveTo(run, "fight1");
        run.ApplyFightResult(new FightResult { Won = false });
        Assert.Equal(0, run.Data.Party[0].Gold);
    }

    [Fact]
    public void The_shop_closes_once_every_hero_is_done()
    {
        var visit = new ShopVisit(new[] { 1, 2 });
        Assert.True(visit.MarkDone(1));
        Assert.False(visit.MarkDone(1));
        Assert.False(visit.MarkDone(7));
        Assert.False(visit.IsClosed);
        visit.RemovePlayer(2);
        Assert.True(visit.IsClosed);
        Assert.True(visit.IsDone(1));
    }
}
