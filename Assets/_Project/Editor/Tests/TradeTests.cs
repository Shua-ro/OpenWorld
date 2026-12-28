using NUnit.Framework;

/// <summary>Elda's and Bertram's prices, and that no gold or item is made or lost in a trade.</summary>
public class TradeTests
{
    long before;
    [SetUp] public void Empty() { before = Gold.Amount; Gold.Set(0); }
    [TearDown] public void PutBack() => Gold.Set(before);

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
        Assert.AreEqual(40, Gold.Amount);
        Assert.IsFalse(Trade.Elda.Sell(bag, 0, 11), "more than there are");
        Assert.IsTrue(Trade.Elda.Sell(bag, 0, 10));
        Assert.IsTrue(bag.IsEmpty(0));
        Assert.AreEqual(140, Gold.Amount);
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
        Assert.AreEqual(0, Gold.Amount);
    }

    [Test]
    public void BuyingNeedsGoldAndRoom()
    {
        var bag = new ItemSlots(1, 32);
        Item e = Stone(Grade.E);
        Gold.Set(39);
        Assert.AreEqual(1, Trade.Elda.MostOf(e, bag));
        Assert.IsFalse(Trade.Elda.Buy(e, 2, bag));
        Assert.IsTrue(Trade.Elda.Buy(e, 1, bag));
        Assert.AreEqual(19, Gold.Amount);
        Gold.Set(100000);
        Assert.AreEqual(31, Trade.Elda.MostOf(e, bag));
        Assert.IsFalse(Trade.Elda.Buy(Stone(Grade.D), 1, bag), "no room");
        Assert.AreEqual(100000, Gold.Amount);
        Assert.IsFalse(Trade.Elda.Buy(ItemLookup.FindItem("SlimeCore"), 1, new ItemSlots(1, 32)), "not for sale");
    }

    [Test]
    public void GoldIsWrittenShort()
    {
        Assert.AreEqual("1,240", Gold.Words(1240));
        Assert.AreEqual("999,999", Gold.Words(999999));
        Assert.AreEqual("3.2M", Gold.Words(3200000));
        Assert.AreEqual("1.9M", Gold.Words(1999999));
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
        Assert.AreEqual(0, Gold.Amount);
        foreach (string name in new[] { "Sword Level 1", "Sword Level 2", "Sword Level 3" }) Assert.AreEqual(0, Trade.Bertram.Pays(Gear(name, Rarity.Unique)), name);
    }

    [Test]
    public void BoughtGearIsCommonAndEachPieceItsOwn()
    {
        var bag = new ItemSlots(3, 32);
        Item rusty = ItemLookup.FindItem("Sword Level 1");
        Gold.Set(25);
        Assert.AreEqual(2, Trade.Bertram.MostOf(rusty, bag));
        Assert.IsTrue(Trade.Bertram.Buy(rusty, 2, bag));
        Assert.AreEqual(5, Gold.Amount);
        Assert.AreEqual(Rarity.Common, bag.GetItem(0).Rarity);
        Assert.AreNotSame(bag.GetItem(0), bag.GetItem(1));
        Assert.AreNotSame(rusty, bag.GetItem(0));
        Assert.IsFalse(Trade.Bertram.Buy(rusty, 1, bag), "too little gold");
        Gold.Set(1000);
        Assert.IsFalse(Trade.Bertram.Buy(rusty, 2, bag), "no room");
        Assert.IsTrue(bag.IsEmpty(2));
        Assert.AreEqual(1000, Gold.Amount);
        Assert.IsFalse(Trade.Bertram.Buy(ItemLookup.FindItem("Sword Level 3"), 1, bag), "the Iron Sword is not for sale");
    }
}
