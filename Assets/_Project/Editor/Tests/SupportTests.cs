using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Support tomes: what Heavy does to each skill, putting it in and taking it out, and that it is kept.</summary>
public class SupportTests
{
    static Item Find(string name) => ItemLookup.FindItem(name);
    static Item Heavy => Find("SupportHeavy");

    [TestCase("TomeChargedSlash", 5.6f, 7.8f)]
    [TestCase("TomeCrescentWave", 2.52f, 6.5f)]
    [TestCase("TomeWhirlwind", 1.12f, 10.4f)]
    public void HeavyIsStrongerAndSlower(string name, float damage, float wait)
    {
        Item tome = Find(name).WithSupports(new[] { "SupportHeavy" });
        Assert.AreEqual(damage, Tome.Of(tome).damage * Support.PowerOf(tome), 0.001f);
        Assert.AreEqual(wait, Tome.Of(tome).cooldown * Support.WaitOf(tome), 0.001f);
        Assert.AreEqual(1f, Support.PowerOf(Find(name)));
        Assert.AreEqual(1f, Support.WaitOf(Find(name)));
    }

    [Test]
    public void PuttingInTakesOneFromTheStackAndLeavesTheSharedTomeEmpty()
    {
        var slots = new ItemSlots(1, 32);
        slots.Set(0, Find("TomeWhirlwind"), 1);
        var hand = new HeldItem();
        hand.Set(Heavy, 2);
        Assert.IsTrue(slots.ClickWithHand(0, hand));
        Assert.AreEqual(1, hand.Count);
        CollectionAssert.AreEqual(new[] { "SupportHeavy" }, slots.GetItem(0).Supports);
        Assert.IsEmpty(Find("TomeWhirlwind").Supports);

        Assert.IsFalse(slots.ClickWithHand(0, hand), "full");
        Assert.AreEqual(1, hand.Count);
        Assert.AreEqual(1, slots.GetItem(0).Supports.Count);
    }

    [Test]
    public void TakingOutNeedsRoom()
    {
        var bag = new ItemSlots(1, 32);
        bag.Set(0, Find("TomeWhirlwind").WithSupports(new[] { "SupportHeavy" }), 1);
        Assert.IsFalse(Support.TakeOut(bag, 0, bag), "no room");
        Assert.AreEqual(1, bag.GetItem(0).Supports.Count);

        var bigger = new ItemSlots(1, 32);
        Assert.IsTrue(Support.TakeOut(bag, 0, bigger));
        Assert.IsEmpty(bag.GetItem(0).Supports);
        Assert.AreEqual("SupportHeavy", bigger.GetItem(0).itemName);
    }

    [Test]
    public void ASaveKeepsIt()
    {
        Item tome = Find("TomeChargedSlash").WithSupports(new[] { "SupportHeavy" });
        var roll = JsonUtility.FromJson<SaveData.Roll>(JsonUtility.ToJson(SaveData.Roll.Of(tome)));
        CollectionAssert.AreEqual(new[] { "SupportHeavy" }, ItemLookup.Make("TomeChargedSlash", roll).Supports.ToArray());
        var old = JsonUtility.FromJson<SaveData.Roll>("{\"rarity\":0}");
        Assert.IsEmpty(ItemLookup.Make("TomeChargedSlash", old).Supports);
    }
}
