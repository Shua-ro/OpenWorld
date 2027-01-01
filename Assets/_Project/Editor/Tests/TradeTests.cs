using NUnit.Framework;
using UnityEngine;

/// <summary>Elda's and Bertram's prices, and that no money or item is made or lost in a trade.</summary>
public class TradeTests
{
    long before;
    [SetUp] public void Empty() { before = Money.Amount; Money.Set(0); }
    [TearDown] public void PutBack() => Money.Set(before);

    static Item Stone(Grade g) => ItemLookup.FindItem(ManaStones.NameOf(g));

    [Test]
    public void EveryPricedItemExists()
    {
        foreach (var p in Trade.Elda.prices) Assert.NotNull(ItemLookup.FindItem(p.item), p.item);
        Assert.AreEqual(6, Trade.Elda.Wares().Count);
    }

    [Test]
    public void SheNeverSellsForLessThanShePays()
    {
        foreach (var p in Trade.Elda.prices) if (p.asks > 0) Assert.Greater(p.asks, p.pays, p.item);
    }

    [Test]
    public void SellingPaysForEachOne()
    {
        var bag = new ItemSlots(2, 32);
        bag.TryAdd(Stone(Grade.E), 14);
        Assert.IsTrue(Trade.Elda.Sell(bag, 0, 4));
        Assert.AreEqual(10, bag.GetCount(0));
        Assert.AreEqual(40, Money.Amount);
        Assert.IsFalse(Trade.Elda.Sell(bag, 0, 11), "more than there are");
        Assert.IsTrue(Trade.Elda.Sell(bag, 0, 10));
        Assert.IsTrue(bag.IsEmpty(0));
        Assert.AreEqual(140, Money.Amount);
    }

    [Test]
    public void TheOfferAddsUpAndSellsOnlyItsPlaces()
    {
        var bag = new ItemSlots(4, 32);
        bag.Set(0, Stone(Grade.E), 5);
        bag.Set(1, Stone(Grade.F), 3);
        bag.Set(2, Stone(Grade.E), 7); // the same stone, a stack of its own
        bag.Set(3, Stone(Grade.F), 9);
        var offer = new Offer(bag, Trade.Elda);
        Assert.IsTrue(offer.Toggle(2));
        Assert.IsTrue(offer.Toggle(1));
        offer.SetCount(2, 4);
        offer.SetCount(1, 99);
        Assert.AreEqual(3, offer.CountAt(1));
        Assert.AreEqual(43, offer.Total);
        Assert.IsTrue(offer.Sell());
        Assert.AreEqual(43, Money.Amount);
        Assert.AreEqual(5, bag.GetCount(0));
        Assert.IsTrue(bag.IsEmpty(1));
        Assert.AreEqual(3, bag.GetCount(2));
        Assert.AreEqual(9, bag.GetCount(3));
        Assert.AreEqual(0, offer.Places.Count);
        Assert.IsFalse(offer.Sell(), "nothing twice");
        Assert.AreEqual(43, Money.Amount);
    }

    [Test]
    public void AddAllLeavesRolledGearAndKeepItTheRest()
    {
        var bag = new ItemSlots(5, 32);
        bag.Set(0, Gear("Sword Level 1", Rarity.Magic), 1);
        bag.Set(1, Gear("Sword Level 1", Rarity.Common), 1);
        bag.Set(2, Gear("Sword Level 1", Rarity.Rare), 1);
        bag.Set(3, ItemLookup.FindItem("GulpersTooth").Copy(), 1);
        bag.Set(4, Stone(Grade.F), 3); // he buys no stones
        var offer = new Offer(bag, Trade.Bertram);
        Assert.IsFalse(offer.Toggle(4));
        offer.AddAll();
        CollectionAssert.AreEqual(new[] { 1 }, offer.Places);
        Assert.IsFalse(offer.CanAddMore);
        offer.Toggle(2);
        offer.Toggle(0);
        Assert.AreEqual(1, offer.Rares);
        offer.TakeOutRares();
        CollectionAssert.AreEqual(new[] { 1, 0 }, offer.Places);
        Assert.AreEqual(3, offer.Total);
    }

    [Test]
    public void AChangedPlaceLeavesTheOffer()
    {
        var bag = new ItemSlots(2, 32);
        bag.Set(0, Stone(Grade.E), 5);
        bag.Set(1, Stone(Grade.F), 5);
        var offer = new Offer(bag, Trade.Elda);
        offer.AddAll();
        bag.Set(0, Stone(Grade.F), 2);
        bag.Set(1, Stone(Grade.F), 4);
        offer.Tidy();
        CollectionAssert.AreEqual(new[] { 1 }, offer.Places);
        Assert.AreEqual(4, offer.CountAt(1));
    }

    [Test]
    public void SheDoesNotBuyEverything()
    {
        foreach (var item in new[] { Stone(Grade.S), Stone(Grade.C), ItemLookup.FindItem("SlimeGel"), ItemLookup.FindItem("Health Potion"), ItemLookup.FindItem("TomeWhirlwind") })
        {
            var bag = new ItemSlots(1, 32);
            bag.TryAdd(item);
            Assert.IsFalse(Trade.Elda.Sell(bag, 0, 1), item.itemName);
            Assert.IsFalse(bag.IsEmpty(0));
        }
        Assert.AreEqual(0, Money.Amount);
    }

    [Test]
    public void BuyingNeedsMoneyAndRoom()
    {
        var bag = new ItemSlots(1, 32);
        Item e = Stone(Grade.E);
        Money.Set(39);
        Assert.AreEqual(1, Trade.Elda.MostOf(e, bag));
        Assert.IsFalse(Trade.Elda.Buy(e, 2, bag));
        Assert.IsTrue(Trade.Elda.Buy(e, 1, bag));
        Assert.AreEqual(19, Money.Amount);
        Money.Set(100000);
        Assert.AreEqual(31, Trade.Elda.MostOf(e, bag));
        Assert.IsFalse(Trade.Elda.Buy(Stone(Grade.D), 1, bag), "no room");
        Assert.AreEqual(100000, Money.Amount);
        Assert.IsFalse(Trade.Elda.Buy(ItemLookup.FindItem("SlimeCore"), 1, new ItemSlots(1, 32)), "not for sale");
    }

    [TestCase(0, 0, 0, 0)]
    [TestCase(40, 0, 0, 40)]
    [TestCase(100, 0, 1, 0)]
    [TestCase(120, 0, 1, 20)]
    [TestCase(400, 0, 4, 0)]
    [TestCase(10000, 1, 0, 0)]
    [TestCase(10120, 1, 1, 20)]
    [TestCase(9999, 0, 99, 99)]
    public void ATotalIsSplitIntoCoins(long total, long gold, int silver, int bronze) => Assert.AreEqual((gold, silver, bronze), Money.Split(total));

    [TestCase(0, "0B")]
    [TestCase(40, "40B")]
    [TestCase(100, "1S")]
    [TestCase(120, "1S 20B")]
    [TestCase(400, "4S")]
    [TestCase(10000, "1G")]
    [TestCase(10120, "1G 1S 20B")]
    [TestCase(10020, "1G 20B")]
    [TestCase(12400000, "1,240G")]
    [TestCase(19999990000, "1.9M" + "G")]
    public void OnlyCoinsThatAreNotZeroLargestFirst(long total, string words) =>
        Assert.AreEqual(words, System.Text.RegularExpressions.Regex.Replace(Money.Coins(total, " "), "<space=1><sprite=\"Coins\" name=\"(.)[a-z]+\">", "$1"));

    [Test]
    public void TheCoinPicturesAreThere()
    {
        var coins = Resources.Load<TMPro.TMP_SpriteAsset>("Sprite Assets/Coins");
        Assert.NotNull(coins);
        foreach (string name in new[] { "Bronze", "Silver", "Gold" }) Assert.GreaterOrEqual(coins.GetSpriteIndexFromName(name), 0, name);
    }

    [Test]
    public void ChangeIsGivenByItself()
    {
        Money.Set(100); // 1 silver
        Assert.IsTrue(Trade.Bertram.Buy(ItemLookup.FindItem("Sword Level 1"), 1, new ItemSlots(1, 32)));
        Assert.AreEqual(90, Money.Amount);
        Assert.AreEqual((0L, 0, 90), Money.Split(Money.Amount));
    }

    static Item Gear(string name, Rarity rarity) => ItemLookup.FindItem(name).With(rarity, "", null);

    [Test]
    public void EldasPricesAreAsDecided()
    {
        var decided = new (string item, int pays, int asks)[]
        {
            (ManaStones.NameOf(Grade.F), 1, 2), (ManaStones.NameOf(Grade.E), 10, 20), (ManaStones.NameOf(Grade.D), 200, 400), ("Health Potion", 0, 10),
            ("TomeCrescentWave", 0, 400), ("TomeWhirlwind", 0, 400), ("SlimeCore", 5, 0), ("SwallowedIron", 50, 0),
        };
        Assert.AreEqual(decided.Length, Trade.Elda.prices.Length);
        foreach (var (name, pays, asks) in decided)
        {
            Item item = ItemLookup.FindItem(name);
            Assert.AreEqual(pays, Trade.Elda.Pays(item), name);
            Assert.AreEqual(asks, Trade.Elda.Asks(item), name);
        }
    }

    /// <summary>Card 63, decided 2026-12-30: 200, 600 and 1000 points with her.</summary>
    [TestCase(199, 0, 0)]
    [TestCase(200, 10, 0)]
    [TestCase(600, 10, 10)]
    [TestCase(1000, 20, 20)]
    public void AffinityMakesEldasPricesBetter(int points, int less, int more)
    {
        var elda = Resources.Load<AffinityData>("Affinity/Elda");
        Assert.AreEqual((less, more), Affinity.Prices(elda, points));
        foreach (var p in Trade.Elda.prices)
            if (p.asks > 0) Assert.Less(Merchant.PaysMore(p.pays, more), Merchant.AsksLess(p.asks, less), p.item);
    }

    [TestCase(2, 2, 2)]
    [TestCase(20, 18, 16)]
    [TestCase(400, 360, 320)]
    [TestCase(10, 9, 8)]
    public void SheAsksWholeBronze(int now, int ten, int twenty) => Assert.AreEqual((ten, twenty), (Merchant.AsksLess(now, 10), Merchant.AsksLess(now, 20)));

    [TestCase(1, 1, 1)]
    [TestCase(10, 11, 12)]
    [TestCase(200, 220, 240)]
    [TestCase(5, 5, 6)]
    [TestCase(50, 55, 60)]
    public void ShePaysWholeBronze(int now, int ten, int twenty) => Assert.AreEqual((ten, twenty), (Merchant.PaysMore(now, 10), Merchant.PaysMore(now, 20)));

    [Test]
    public void EldaBuysNoGearAndBertramNothingElse()
    {
        foreach (var pickup in ItemLookup.All)
        {
            Item item = pickup.item;
            if (item.IsGear) Assert.AreEqual(0, Trade.Elda.Pays(item) + Trade.Elda.Asks(item), item.itemName);
            else Assert.AreEqual(0, Trade.Bertram.Pays(item) + Trade.Bertram.Asks(item), item.itemName);
        }
    }

    [Test]
    public void BertramsWaresAndPrices()
    {
        var decided = new (string label, int asks)[] { ("Rusty Sword", 10), ("Worn Leather Cap", 60), ("Worn Leather Trousers", 90), ("Worn Leather Vest", 120), ("Steel Sword", 150) };
        var wares = Trade.Bertram.Wares();
        Assert.AreEqual(decided.Length, wares.Count);
        for (int i = 0; i < decided.Length; i++)
        {
            Assert.AreEqual(decided[i].label, wares[i].Label);
            Assert.AreEqual(decided[i].asks, Trade.Bertram.Asks(wares[i]), decided[i].label);
            Assert.AreEqual(Rarity.Common, wares[i].Rarity);
        }
    }

    [TestCase("Sword Level 1", 1, 2, 10)]
    [TestCase("WornLeatherVest", 1, 2, 10)]
    [TestCase("Sword Level 2", 1, 3, 15)]
    [TestCase("Sword Level 3", 5, 12, 60)]
    public void BertramPaysByGradeAndRarity(string name, int common, int magic, int rare)
    {
        Assert.AreEqual(common, Trade.Bertram.Pays(Gear(name, Rarity.Common)));
        Assert.AreEqual(magic, Trade.Bertram.Pays(Gear(name, Rarity.Magic)));
        Assert.AreEqual(rare, Trade.Bertram.Pays(Gear(name, Rarity.Rare)));
    }

    [Test]
    public void BertramNeverBuysUniques()
    {
        var bag = new ItemSlots(1, 32);
        bag.TryAdd(ItemLookup.FindItem("GulpersTooth").Copy());
        Assert.AreEqual(Rarity.Unique, bag.GetItem(0).Rarity);
        Assert.IsFalse(Trade.Bertram.Sell(bag, 0, 1));
        Assert.IsFalse(bag.IsEmpty(0));
        Assert.AreEqual(0, Money.Amount);
        foreach (string name in new[] { "Sword Level 1", "Sword Level 2", "Sword Level 3" }) Assert.AreEqual(0, Trade.Bertram.Pays(Gear(name, Rarity.Unique)), name);
    }

    [Test]
    public void BoughtGearIsCommonAndEachPieceItsOwn()
    {
        var bag = new ItemSlots(3, 32);
        Item rusty = ItemLookup.FindItem("Sword Level 1");
        Money.Set(25);
        Assert.AreEqual(2, Trade.Bertram.MostOf(rusty, bag));
        Assert.IsTrue(Trade.Bertram.Buy(rusty, 2, bag));
        Assert.AreEqual(5, Money.Amount);
        Assert.AreEqual(Rarity.Common, bag.GetItem(0).Rarity);
        Assert.AreNotSame(bag.GetItem(0), bag.GetItem(1));
        Assert.AreNotSame(rusty, bag.GetItem(0));
        Assert.IsFalse(Trade.Bertram.Buy(rusty, 1, bag), "too little money");
        Money.Set(1000);
        Assert.IsFalse(Trade.Bertram.Buy(rusty, 2, bag), "no room");
        Assert.IsTrue(bag.IsEmpty(2));
        Assert.AreEqual(1000, Money.Amount);
        Assert.IsFalse(Trade.Bertram.Buy(ItemLookup.FindItem("Sword Level 3"), 1, bag), "the Iron Sword is not for sale");
    }
}
