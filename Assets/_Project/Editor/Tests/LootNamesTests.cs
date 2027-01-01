using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Loot names on the ground: which names make one list, which share a line, and in what order.</summary>
public class LootNamesTests
{
    static Item Find(string name) => ItemLookup.FindItem(name);
    static Item Stone => Find("ManaStoneFGrade");
    static Item Cap => Find("WornLeatherCap");

    static List<LootNames.Line> Lines(params (Item, int)[] pile) => LootNames.Lines(pile);

    // Names 2.5 tiles wide, each just under its item.
    static List<List<int>> Piles(params Vector2[] homes) =>
        LootNames.Piles(homes, homes.Select(h => new Rect(h.x - 1.25f, h.y - 0.7f, 2.5f, 0.4f)).ToList());

    [Test]
    public void EqualPlainThingsShareALine()
    {
        var lines = Lines((Stone, 2), (Stone, 1));
        Assert.AreEqual(1, lines.Count);
        Assert.AreEqual("3x " + Stone.Label, lines[0].Words);
        Assert.AreEqual(Stone.Label, Lines((Stone, 1))[0].Words);
        Assert.AreEqual("2x " + Cap.Label, Lines((Cap, 1), (Cap, 1))[0].Words);
    }

    [Test]
    public void ColouredGearKeepsItsOwnLine() =>
        Assert.AreEqual(2, Lines((Cap.With(Rarity.Magic, "", null), 1), (Cap.With(Rarity.Magic, "", null), 1)).Count);

    [Test]
    public void FarApartMakesTwoPiles()
    {
        Assert.AreEqual(1, Piles(Vector2.zero, new Vector2(0.5f, 0f), new Vector2(1f, 0.1f)).Count);
        Assert.AreEqual(2, Piles(Vector2.zero, new Vector2(6f, 0f)).Count);
    }

    [Test]
    public void ALongChainIsCut()
    {
        var homes = Enumerable.Range(0, 12).Select(i => new Vector2(i, 0f)).ToArray();
        var piles = Piles(homes);
        Assert.Greater(piles.Count, 1);
        foreach (var pile in piles) Assert.LessOrEqual(homes[pile.Max()].x - homes[pile.Min()].x, 5f);
        Assert.AreEqual(12, piles.Sum(p => p.Count));
    }

    [Test]
    public void BestFirst()
    {
        Item unique = Cap.With(Rarity.Unique, "Test", null), rare = Cap.With(Rarity.Rare, "Test", null), magic = Cap.With(Rarity.Magic, "", null);
        var lines = Lines((Cap, 1), (Stone, 1), (magic, 1), (Find("ManaStoneCGrade"), 1), (rare, 1), (unique, 1), (Find("ManaStoneDGrade"), 1));
        CollectionAssert.AreEqual(new[] { 1, 5, 6, 7, 8, 11, 13 }, lines.Select(l => l.order).ToArray());
    }
}
