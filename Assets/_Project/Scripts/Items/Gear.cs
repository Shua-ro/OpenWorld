using System;
using System.Collections.Generic;
using System.Globalization;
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

    /// <summary>A new piece of gear of this rarity with random lines. Its element stays. Uniques are hand-made: their base always gives the same one.</summary>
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
        var lines = new List<ItemLine>();
        AddLines(lines, from.equipSlot, count);
        return from.With(rarity, rarity == Rarity.Rare ? RareName(from.equipSlot) : "", lines);
    }

    /// <summary>Adds random lines of kinds that aren't there yet, picked by their weight. <paramref name="never"/>: not this kind either.</summary>
    public static void AddLines(List<ItemLine> lines, EquipSlot slot, int count, LineKind? never = null)
    {
        for (; count > 0; count--)
        {
            var kinds = LootRules.LinesFor(slot).Where(k => k != never && lines.All(l => l.kind != k)).ToList();
            if (kinds.Count == 0) return;
            float roll = Random.value * kinds.Sum(k => Rule(k).weight);
            LineKind pick = kinds[kinds.Count - 1];
            foreach (LineKind kind in kinds)
                if ((roll -= Rule(kind).weight) < 0f) { pick = kind; break; }
            lines.Add(RollLine(pick));
        }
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
        var (min, max) = RangeOf(rule, strength);
        return new ItemLine { kind = kind, strength = strength, value = Random.Range(min, max + 1) };
    }

    /// <summary>A weapon as it drops: with a random element. Other gear comes back as it is.</summary>
    public static Item RollElement(Item from)
    {
        if (from == null || from.equipSlot != EquipSlot.Weapon || from.Rarity == Rarity.Unique) return from;
        float roll = Random.value * LootRules.WeaponElements.Sum(e => e.share);
        foreach (var (element, share) in LootRules.WeaponElements)
            if ((roll -= share) < 0f) return from.WithElement(element);
        return from;
    }

    public static string RareName(EquipSlot slot) =>
        Any(LootRules.RareFirst) + " " + Any(slot == EquipSlot.Weapon ? LootRules.RareLast : LootRules.RareLastArmour);

    /// <summary>"+7% damage"</summary>
    public static string Words(ItemLine line)
    {
        var rule = Rule(line.kind);
        return rule == null ? "?" : rule.sign + Number(line.value, rule) + rule.words;
    }

    /// <summary>How good the roll is: "Good (7-9), best 10"</summary>
    public static string StrengthWords(ItemLine line)
    {
        var rule = Rule(line.kind);
        if (rule == null) return "";
        int best = rule.perfect.max;
        if (line.value >= best) return line.strength + ", the best";
        var (min, max) = RangeOf(rule, line.strength);
        string range = min == max ? Number(min, rule) : Number(min, rule) + "-" + Number(max, rule);
        return $"{line.strength} ({range}), best {Number(best, rule)}";
    }

    /// <summary>What a line of this kind does, in one short sentence.</summary>
    public static string Does(LineKind kind) => Rule(kind)?.does ?? "";

    static string Number(int value, LootRules.Line rule) => (value * rule.unit).ToString("0.#", CultureInfo.InvariantCulture);

    static (int min, int max) RangeOf(LootRules.Line rule, LineStrength strength) =>
        strength == LineStrength.Perfect ? rule.perfect : strength == LineStrength.Good ? rule.good : rule.weak;

    /// <summary>The damage type a line needs to do anything. Null = it always counts.</summary>
    public static Element? Needs(LineKind kind) =>
        kind == LineKind.Fire ? Element.Fire : kind == LineKind.Ice ? Element.Ice :
        kind == LineKind.Wind ? Element.Wind : kind == LineKind.Lightning ? Element.Lightning : (Element?)null;

    /// <summary>What one line gives: a share (0.07 = 7%), or points of life.</summary>
    public static float Amount(ItemLine line)
    {
        bool points = line.kind == LineKind.Life || line.kind == LineKind.LifeOnKill;
        return line.value * (Rule(line.kind)?.unit ?? 1f) / (points ? 1f : 100f);
    }

    static LootRules.Line Rule(LineKind kind) => Array.Find(LootRules.Lines, l => l.kind == kind);
    static bool Chance(float percent) => Random.value * 100f < percent;
    static string Any(string[] words) => words[Random.Range(0, words.Length)];
}

/// <summary>What everything worn adds up to, before caps. Shares: 0.07 = 7%.</summary>
public struct GearBonus
{
    public float damage, attackSpeed, crit, life, critDamage, lifeSteal, lifeOnKill, bossDamage, moveSpeed, dodge, stoneFind;
    public float lessDamage; // the lines
    public float armour;     // less damage too: from the pieces themselves
    public float fire, ice, wind, lightning;
    public Element element;  // the weapon's

    /// <summary>What the lines for this damage type add. Physical has none.</summary>
    public float Matching(Element hit) =>
        hit == Element.Fire ? fire : hit == Element.Ice ? ice : hit == Element.Wind ? wind : hit == Element.Lightning ? lightning : 0f;

    public static GearBonus Of(IEnumerable<Item> worn)
    {
        var sum = new GearBonus();
        foreach (Item item in worn)
        {
            if (item == null) continue;
            if (item.equipSlot == EquipSlot.Weapon) sum.element = item.Element;
            sum.armour += LootRules.ArmourOf(item) / 100f;
            foreach (ItemLine line in item.Lines)
            {
                float by = Gear.Amount(line);
                switch (line.kind)
                {
                    case LineKind.Damage: sum.damage += by; break;
                    case LineKind.AttackSpeed: sum.attackSpeed += by; break;
                    case LineKind.Crit: sum.crit += by; break;
                    case LineKind.Life: sum.life += by; break;
                    case LineKind.CritDamage: sum.critDamage += by; break;
                    case LineKind.LifeSteal: sum.lifeSteal += by; break;
                    case LineKind.LifeOnKill: sum.lifeOnKill += by; break;
                    case LineKind.BossDamage: sum.bossDamage += by; break;
                    case LineKind.MoveSpeed: sum.moveSpeed += by; break;
                    case LineKind.Dodge: sum.dodge += by; break;
                    case LineKind.StoneFind: sum.stoneFind += by; break;
                    case LineKind.LessDamage: sum.lessDamage += by; break;
                    case LineKind.Fire: sum.fire += by; break;
                    case LineKind.Ice: sum.ice += by; break;
                    case LineKind.Wind: sum.wind += by; break;
                    case LineKind.Lightning: sum.lightning += by; break;
                }
            }
        }
        return sum;
    }
}
