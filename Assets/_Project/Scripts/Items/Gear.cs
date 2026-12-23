using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>The only place that rolls gear. The numbers are in <see cref="LootRules"/>.</summary>
public static class Gear
{
    /// <summary>A new piece of gear with a random rarity. Anything that isn't gear comes back as it is.</summary>
    public static Item Roll(Item from, LootRules.Odds odds)
    {
        float roll = Random.value * 100f;
        return Roll(from, roll < odds.rare ? Rarity.Rare : roll < odds.rare + odds.magic ? Rarity.Magic : Rarity.Common);
    }

    /// <summary>A new piece of gear of this rarity with random lines. Uniques are hand-made: their base always gives the same one.</summary>
    public static Item Roll(Item from, Rarity rarity)
    {
        if (from == null || !from.IsGear) return from;
        if (from.Rarity == Rarity.Unique) return from.Copy();
        if (rarity == Rarity.Unique)
        {
            Debug.LogError($"[Gear] '{from.itemName}' isn't a Unique and can't be rolled into one.");
            rarity = Rarity.Common;
        }

        int count = rarity == Rarity.Rare ? LootRules.RareLines
                  : rarity == Rarity.Magic ? (Chance(LootRules.MagicSecondLine) ? 2 : 1) : 0;
        var kinds = LootRules.Lines.Select(l => l.kind).ToList();
        var lines = new List<ItemLine>();
        for (; count > 0 && kinds.Count > 0; count--)
        {
            int pick = Random.Range(0, kinds.Count);
            lines.Add(RollLine(kinds[pick]));
            kinds.RemoveAt(pick);
        }
        return from.With(rarity, rarity == Rarity.Rare ? RareName() : "", lines);
    }

    public static ItemLine RollLine(LineKind kind)
    {
        float roll = Random.value * 100f;
        return RollLine(kind, roll < LootRules.Perfect ? LineStrength.Perfect
                            : roll < LootRules.Perfect + LootRules.Good ? LineStrength.Good : LineStrength.Weak);
    }

    public static ItemLine RollLine(LineKind kind, LineStrength strength)
    {
        var rule = Rule(kind);
        var (min, max) = strength == LineStrength.Perfect ? rule.perfect : strength == LineStrength.Good ? rule.good : rule.weak;
        return new ItemLine { kind = kind, strength = strength, value = Random.Range(min, max + 1) };
    }

    public static string RareName() => Any(LootRules.RareFirst) + " " + Any(LootRules.RareLast);

    /// <summary>"+7% damage"</summary>
    public static string Words(ItemLine line) => "+" + line.value + Rule(line.kind)?.words;

    static LootRules.Line Rule(LineKind kind) => Array.Find(LootRules.Lines, l => l.kind == kind);
    static bool Chance(float percent) => Random.value * 100f < percent;
    static string Any(string[] words) => words[Random.Range(0, words.Length)];
}

/// <summary>What the lines of everything worn add up to. Shares: 0.07 = 7%.</summary>
public struct GearBonus
{
    public float damage, attackSpeed, crit, life;

    public static GearBonus Of(IEnumerable<Item> worn)
    {
        var sum = new GearBonus();
        foreach (Item item in worn)
        {
            if (item == null) continue;
            foreach (ItemLine line in item.Lines)
                switch (line.kind)
                {
                    case LineKind.Damage: sum.damage += line.value / 100f; break;
                    case LineKind.AttackSpeed: sum.attackSpeed += line.value / 100f; break;
                    case LineKind.Crit: sum.crit += line.value / 100f; break;
                    case LineKind.Life: sum.life += line.value; break;
                }
        }
        return sum;
    }
}
