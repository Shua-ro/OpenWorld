using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>What a dead enemy leaves: rolls a table of <see cref="LootRules"/>. Putting it on the ground is ItemDropper.Scatter.</summary>
public static class Loot
{
    public struct Found { public Item item; public int count; }

    /// <summary>One kill, the best item first. <paramref name="uniqueNow"/>: this time the Unique is certain.
    /// <paramref name="stoneFind"/>: 0.1 = every chance of a mana stone is a tenth higher, so 50% becomes 55%.</summary>
    public static List<Found> Roll(LootRules.Table table, string zone, bool uniqueNow = false, float stoneFind = 0f)
    {
        var found = new List<Found>();
        void Add(Item item, int count = 1) { if (item != null) found.Add(new Found { item = item, count = count }); }

        foreach (var drop in table.items)
            if ((drop.onlyIn == null || drop.onlyIn == zone) && Chance(IsStone(drop.item) ? drop.chance * (1f + stoneFind) : drop.chance)) Add(Find(drop.item), drop.count);
        if (Chance(table.stone * (1f + stoneFind))) Add(Find(AnyStone()));

        if (table.unique != null && (uniqueNow || Chance(table.uniqueChance))) Add(Gear.Roll(Find(table.unique), Rarity.Unique));
        else if (Chance(table.gear))
        {
            Grade grade = table.grade ?? LootRules.GradeOf(zone);
            List<Item> bases = ItemLookup.GearOf(grade);
            if (bases.Count > 0) Add(Gear.Roll(Gear.RollElement(bases[Random.Range(0, bases.Count)]), table.rarity));
            else Debug.LogError($"[Loot] The Item Database has no gear of grade {grade}.");
        }
        return found.OrderByDescending(f => f.item.IsGear ? 1 + (int)f.item.Rarity : 0).ToList();
    }

    static Item Find(string itemName)
    {
        Item item = ItemLookup.FindItem(itemName);
        if (item == null) Debug.LogError($"[Loot] '{itemName}' isn't in the hotbar's Item Database.");
        return item;
    }

    static bool IsStone(string item) => LootRules.Stones.Any(s => s.item == item);

    static string AnyStone()
    {
        float roll = Random.value * LootRules.Stones.Sum(s => s.share);
        foreach (var (item, share) in LootRules.Stones)
            if ((roll -= share) < 0f) return item;
        return LootRules.Stones[0].item;
    }

    static bool Chance(float percent) => percent >= 100f || Random.value * 100f < percent;
}
