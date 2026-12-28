using NUnit.Framework;

/// <summary>Elda's prices, and that no gold or item is made or lost in a trade.</summary>
public class TradeTests
{
    long before;
    [SetUp] public void Empty() { before = Gold.Amount; Gold.Set(0); }
    [TearDown] public void PutBack() => Gold.Set(before);

    static Item Stone(Grade g) => ItemLookup.FindItem(ManaStones.NameOf(g));

    [Test]
    public void EveryPricedItemExists()
    {
        foreach (var p in Trade.Prices) Assert.NotNull(ItemLookup.FindItem(p.item), p.item);
        Assert.AreEqual(6, Trade.Wares().Count);
    }

    [Test]
    public void SheNeverSellsForLessThanShePays()
    {
        foreach (var p in Trade.Prices) if (p.asks > 0) Assert.Greater(p.asks, p.pays, p.item);
    }

    [Test]
    public void SellingPaysForEachOne()
    {
        var bag = new ItemSlots(2, 32);
        bag.TryAdd(Stone(Grade.E), 14);
        Assert.IsTrue(Trade.Sell(bag, 0, 4));
        Assert.AreEqual(10, bag.GetCount(0));
        Assert.AreEqual(40, Gold.Amount);
        Assert.IsFalse(Trade.Sell(bag, 0, 11), "more than there are");
        Assert.IsTrue(Trade.Sell(bag, 0, 10));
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
            Assert.IsFalse(Trade.Sell(bag, 0, 1), item.itemName);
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
        Assert.AreEqual(1, Trade.MostOf(e, bag));
        Assert.IsFalse(Trade.Buy(e, 2, bag));
        Assert.IsTrue(Trade.Buy(e, 1, bag));
        Assert.AreEqual(19, Gold.Amount);
        Gold.Set(100000);
        Assert.AreEqual(31, Trade.MostOf(e, bag));
        Assert.IsFalse(Trade.Buy(Stone(Grade.D), 1, bag), "no room");
        Assert.AreEqual(100000, Gold.Amount);
        Assert.IsFalse(Trade.Buy(ItemLookup.FindItem("SlimeCore"), 1, new ItemSlots(1, 32)), "not for sale");
    }

    [Test]
    public void GoldIsWrittenShort()
    {
        Assert.AreEqual("1,240", Gold.Words(1240));
        Assert.AreEqual("999,999", Gold.Words(999999));
        Assert.AreEqual("3.2M", Gold.Words(3200000));
        Assert.AreEqual("1.9M", Gold.Words(1999999));
    }
}
