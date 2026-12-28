using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>What a dead enemy leaves: rolls the <see cref="LootTable"/> of its EnemyData. Putting it on the ground is ItemDropper.Scatter.</summary>
public static class Loot
{
    public struct Found { public Item item; public int count; }

    /// <summary>One kill, the best item first. <paramref name="uniqueNow"/>: this time the Unique is certain.
    /// <paramref name="stoneFind"/>: 0.1 = every chance of a mana stone is a tenth higher, so 50% becomes 55%.
    /// <paramref name="boss"/>: never comes out empty.</summary>
    public static List<Found> Roll(LootTable table, string zone, bool uniqueNow = false, float stoneFind = 0f, bool boss = false)
    {
        var found = new List<Found>();
        void Add(Item item, int count = 1) { if (item != null) found.Add(new Found { item = item, count = count }); }

        foreach (var drop in table.items)
            if (Chance(LootTable.ChanceOf(drop, zone, stoneFind))) Add(Find(drop.item), drop.count);
        if (Chance(table.stone * (1f + stoneFind))) Add(Find(AnyStone()));

        if (table.HasUnique && (uniqueNow || Chance(table.uniqueChance))) Add(Gear.Roll(Find(table.unique), Rarity.Unique));
        else if (Chance(table.gear))
        {
            Grade grade = table.GradeIn(zone);
            List<Item> bases = ItemLookup.GearOf(grade);
            if (bases.Count > 0) Add(Gear.Roll(Gear.RollElement(bases[Random.Range(0, bases.Count)]), table.rarity));
            else Debug.LogError($"[Loot] There is no gear of grade {grade}.");
        }

        // Nothing: an F stone instead, just often enough. All the chances above stay as they are.
        if (found.Count == 0 && Chance(boss ? 100f : FillChance(table, zone) * (1f + stoneFind))) Add(Find(ManaStones.NameOf(Grade.F)));
        return found.OrderByDescending(f => f.item.IsGear ? 1 + (int)f.item.Rarity : 0).ToList();
    }

    /// <summary>How often an empty roll gets an F stone, in percent, so that <see cref="LootRules.Nothing"/> stay empty. Stone find comes on top:
    /// with it fewer stay empty.</summary>
    public static float FillChance(LootTable table, string zone)
    {
        float empty = table.EmptyIn(zone);
        return empty > LootRules.Nothing ? 100f * (1f - LootRules.Nothing / empty) : 0f;
    }

    static Item Find(string itemName)
    {
        Item item = ItemLookup.FindItem(itemName);
        if (item == null) Debug.LogError($"[Loot] '{itemName}' isn't in Resources/Items.");
        return item;
    }

    static string AnyStone()
    {
        float roll = Random.value * LootRules.Stones.Sum(s => s.share);
        foreach (var (grade, share) in LootRules.Stones)
            if ((roll -= share) < 0f) return ManaStones.NameOf(grade);
        return ManaStones.NameOf(LootRules.Stones[0].grade);
    }

    static bool Chance(float percent) => percent >= 100f || Random.value * 100f < percent;
}
