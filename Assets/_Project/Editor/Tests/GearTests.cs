using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Random = UnityEngine.Random;

/// <summary>Rolling and crafting gear. Rules, not numbers: changing a number in LootRules breaks nothing here.</summary>
public class GearTests
{
    const int Times = 2000;
    Random.State before;

    [SetUp]
    public void SameDice() { before = Random.state; Random.InitState(1); ItemLookup.Reload(); }

    [TearDown]
    public void PutBack() => Random.state = before;

    static Item Sword => ItemLookup.All.Select(p => p.item).First(i => i.equipSlot == EquipSlot.Weapon && i.Rarity == Rarity.Common);
    static Item Unique => ItemLookup.All.Select(p => p.item).First(i => i.Rarity == Rarity.Unique);
    static Item Stone(Grade grade) => ItemLookup.FindItem(ManaStones.NameOf(grade));

    static void LinesAreRight(Item item)
    {
        Assert.AreEqual(item.Lines.Count, item.Lines.Select(l => l.kind).Distinct().Count(), "a kind twice");
        foreach (var line in item.Lines)
        {
            CollectionAssert.Contains(LootRules.LinesFor(item.equipSlot), line.kind);
            var rule = Array.Find(LootRules.Lines, l => l.kind == line.kind);
            var (min, max) = line.strength == LineStrength.Perfect ? rule.perfect : line.strength == LineStrength.Good ? rule.good : rule.weak;
            Assert.That(line.value, Is.InRange(min, max), line.kind + " " + line.strength);
        }
    }

    [Test]
    public void RolledGearFollowsTheRules()
    {
        foreach (Item from in ItemLookup.All.Select(p => p.item).Where(i => i.IsGear && i.Rarity != Rarity.Unique).ToList())
            for (int i = 0; i < Times / 4; i++)
            {
                Assert.AreEqual(0, Gear.Roll(from, Rarity.Common).Lines.Count);
                Item magic = Gear.Roll(from, Rarity.Magic), rare = Gear.Roll(from, Rarity.Rare);
                Assert.That(magic.Lines.Count, Is.InRange(1, 2));
                Assert.AreEqual(LootRules.RareLines, rare.Lines.Count);
                Assert.IsNotEmpty(rare.Title);
                LinesAreRight(magic);
                LinesAreRight(rare);
            }
    }

    [Test]
    public void RollingNeverChangesTheItemItself()
    {
        int lines = Sword.Lines.Count;
        Assert.AreNotSame(Sword, Gear.Roll(Sword, Rarity.Rare));
        Assert.AreEqual(lines, Sword.Lines.Count);
        Assert.AreEqual(Rarity.Common, Sword.Rarity);
    }

    [Test]
    public void EachStoneWorksOnItsOwnRarity()
    {
        void Works(Grade stone, params Rarity[] on) => CollectionAssert.AreEquivalent(on, Crafting.Uses(Stone(stone)).Select(u => u.on));
        Works(Grade.F, Rarity.Common);
        Works(Grade.E, Rarity.Magic, Rarity.Rare);
        Works(Grade.D, Rarity.Magic);
        foreach (Grade later in new[] { Grade.C, Grade.B, Grade.A, Grade.S }) Works(later);
    }

    [Test]
    public void UniquesAndTooFewStonesAreRefused()
    {
        foreach (Grade grade in new[] { Grade.F, Grade.E, Grade.D }) Assert.IsFalse(Crafting.PlanFor(Unique, Stone(grade), 99).Can);
        Assert.IsNull(Crafting.BreaksInto(Unique, out string why));
        Assert.IsNotNull(why);
        Assert.IsTrue(Crafting.PlanFor(Sword, Stone(Grade.F), LootRules.AwakenCost).Can);
        Assert.IsFalse(Crafting.PlanFor(Sword, Stone(Grade.F), LootRules.AwakenCost - 1).Can);
    }

    [Test]
    public void CraftingTakesTheCostAndKeepsTheBase()
    {
        var bag = new ItemSlots(3, 99);
        Item stone = Stone(Grade.F), worn = Sword;
        bag.Set(1, stone, LootRules.AwakenCost + 2);
        Crafting.Result result = Crafting.Craft(Sword, stone, made => worn = made, bag);
        Assert.IsNull(result.why);
        Assert.AreEqual(2, bag.GetCount(1));
        Assert.AreEqual(Rarity.Magic, worn.Rarity);
        Assert.AreEqual(Sword.itemName, worn.itemName);

        result = Crafting.Craft(worn, stone, made => Assert.Fail("F stones only work on Common gear"), bag);
        Assert.IsNotNull(result.why);
        Assert.AreEqual(2, bag.GetCount(1), "refused, but paid");
    }

    [Test]
    public void ReshapeKeepsTheNumberOfLinesAndAscendAtLeastAllButOne()
    {
        int swaps = 0;
        for (int i = 0; i < Times; i++)
        {
            Item magic = Gear.Roll(Sword, Rarity.Magic);
            Item reshaped = Crafting.Make(magic, CraftAction.Reshape, out _);
            Assert.AreEqual(magic.Lines.Count, reshaped.Lines.Count);
            LinesAreRight(reshaped);

            Item risen = Crafting.Make(magic, CraftAction.Ascend, out bool swapped);
            Assert.AreEqual(Rarity.Rare, risen.Rarity);
            Assert.AreEqual(LootRules.RareLines, risen.Lines.Count);
            // The new third line may happen to be the lost one again.
            Assert.That(magic.Lines.Count(l => risen.Lines.Contains(l)), Is.InRange(magic.Lines.Count - (swapped ? 1 : 0), magic.Lines.Count));
            LinesAreRight(risen);
            if (swapped) swaps++;
        }
        Assert.That(100f * swaps / Times, Is.EqualTo(LootRules.AscendRisk).Within(4f));
    }

    [Test]
    public void BreakingDownGivesAStoneOrNothingAtAll()
    {
        var bag = new ItemSlots(1, 99);
        Item gear = Gear.Roll(Sword, Rarity.Rare), there = gear;
        Item stone = Crafting.BreakDown(gear, now => there = now, out string why, bag);
        Assert.IsNull(why);
        Assert.IsNull(there);
        Assert.AreEqual(ManaStones.NameOf(LootRules.RareBreaksInto), stone.itemName);

        var full = new ItemSlots(1, 99);
        full.Set(0, Sword, 1);
        there = gear;
        Assert.IsNull(Crafting.BreakDown(gear, now => there = now, out why, full));
        Assert.AreSame(gear, there, "no room: he keeps it");
    }
}
