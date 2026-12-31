using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Who trades in Ashford. The prices were decided by the user: Elda's in Tools/Redesign/Elda_Trade/BRIEF.md, Bertram's in
/// Tools/Redesign/Armour_Shop/BRIEF.md. In bronze, always the same for each one, no matter how many. What they do is in <see cref="Merchant"/>.
/// </summary>
public static class Trade
{
    // In the order of her window. S stones are never for sale; C, B and A wait until they drop.
    public static readonly Merchant Elda = new("Elda", new Merchant.Price[]
    {
        new(ManaStones.NameOf(Grade.F), 1, 2),
        new(ManaStones.NameOf(Grade.E), 10, 20),
        new(ManaStones.NameOf(Grade.D), 200, 400),
        new("Health Potion", 0, 10), // no more than he may carry: see TradeWindow
        new("TomeCrescentWave", 0, 400),
        new("TomeWhirlwind", 0, 400),
        new("SlimeCore", 5, 0),
        new("SwallowedIron", 50, 0),
    });

    /// <summary>The armour shop. The Iron Sword is not for sale: it belongs to Old Gulper.</summary>
    public static readonly Merchant Bertram = new("Bertram", new Merchant.Price[]
    {
        new("Sword Level 1", 0, 10), // Rusty Sword
        new("WornLeatherCap", 0, 60),
        new("WornLeatherTrousers", 0, 90),
        new("WornLeatherVest", 0, 120),
        new("Sword Level 2", 0, 150), // Steel Sword
    }, PaysForGear);

    public static readonly Merchant[] All = { Elda, Bertram };

    /// <summary>The story flag that opens both shops: he has put on the boots from Elda ("Nine Days Late").</summary>
    public const string OpensWith = BootsScene.BootsOn;
    /// <summary>Elda and Bertram trade with him.</summary>
    public static bool IsOpen => StoryFlags.Has(OpensWith);

    public static Merchant Find(string name) => Array.Find(All, m => m.name == name);

    // Common, Magic, Rare. Uniques never; grades above D wait until they drop.
    static int PaysForGear(Item item)
    {
        if (!item.IsGear || item.Rarity > Rarity.Rare) return 0;
        int[] pays = item.grade switch
        {
            Grade.F => new[] { 1, 2, 10 },
            Grade.E => new[] { 1, 3, 15 },
            Grade.D => new[] { 5, 12, 60 },
            _ => null,
        };
        return pays != null ? pays[(int)item.Rarity] : 0;
    }
}

/// <summary>One who buys and sells: what, and for how much, in bronze (see <see cref="Money"/>).</summary>
public class Merchant
{
    /// <summary>Pays: what the merchant gives for one, 0 = not wanted. Asks: what one costs, 0 = not for sale.</summary>
    public readonly struct Price
    {
        public readonly string item;
        public readonly int pays, asks;
        public Price(string item, int pays, int asks) => (this.item, this.pays, this.asks) = (item, pays, asks);
    }

    public readonly string name;
    public readonly Price[] prices;
    readonly Func<Item, int> paysFor;

    /// <param name="paysFor">What he gives, when that doesn't go by the item's name. Null = as in the prices.</param>
    public Merchant(string name, Price[] prices, Func<Item, int> paysFor = null) => (this.name, this.prices, this.paysFor) = (name, prices, paysFor);

    /// <summary>What he gives for one of these. 0 = he doesn't buy it.</summary>
    public int Pays(Item item) => PaysMore(PaysEverybody(item), Affinity.Prices(name).paysMore);
    int PaysEverybody(Item item) => item == null ? 0 : paysFor != null ? paysFor(item) : Array.Find(prices, p => p.item == item.itemName).pays;

    /// <summary>What one of these costs. 0 = he doesn't sell it.</summary>
    public int Asks(Item item) => AsksLess(AsksEverybody(item), Affinity.Prices(name).asksLess);
    int AsksEverybody(Item item) => item != null ? Array.Find(prices, p => p.item == item.itemName).asks : 0;

    // Whole bronze for each piece, so the cheapest things stay as they are. Never so much that buying and selling again pays.
    public static int PaysMore(int price, int percent) => price * (100 + percent) / 100;
    public static int AsksLess(int price, int percent) => (price * (100 - percent) + 50) / 100;

    /// <summary>What affinity changes in this price, in words. Empty = nothing.</summary>
    public string ForYou(Item item, bool buying)
    {
        var (less, more) = Affinity.Prices(name);
        return buying ? Asks(item) != AsksEverybody(item) ? less + "% less" : "" : Pays(item) != PaysEverybody(item) ? more + "% more" : "";
    }

    /// <summary>Everything he sells.</summary>
    public List<Item> Wares()
    {
        var wares = new List<Item>();
        foreach (Price p in prices)
        {
            if (p.asks <= 0) continue;
            Item item = ItemLookup.FindItem(p.item);
            if (item != null) wares.Add(item);
            else Debug.LogError($"[Trade] No item '{p.item}' in Resources/Items.");
        }
        return wares;
    }

    /// <summary>One of a kind with no difference between them: a stack's item, or Common gear. Rolled gear is only itself.</summary>
    static bool Alike(Item a, Item b) => ItemSlots.SameItem(a, b) || a != null && b != null && a.IsGear && b.IsGear &&
        a.Rarity == Rarity.Common && b.Rarity == Rarity.Common && a.itemName == b.itemName && a.grade == b.grade && a.Element == b.Element;

    /// <summary>How many like the one in this slot there are in all the slots, that one included.</summary>
    public static int Held(ItemSlots from, int slot)
    {
        int held = from.GetCount(slot);
        for (int i = 0; i < from.Count; i++)
            if (i != slot && Alike(from.GetItem(slot), from.GetItem(i))) held += from.GetCount(i);
        return held;
    }

    /// <summary>Sells this many to him: from the slot first, then from the others that hold the same. False = nothing happened.</summary>
    public bool Sell(ItemSlots from, int slot, int count)
    {
        Item item = from.GetItem(slot);
        int each = Pays(item);
        if (each <= 0 || count <= 0 || count > Held(from, slot)) return false;
        long paid = (long)each * count;
        int take = Math.Min(count, from.GetCount(slot));
        // The clicked slot is emptied last, so there is still something to compare the others with.
        for (int i = from.Count - 1, rest = count - take; i >= 0 && rest > 0; i--)
        {
            if (i == slot || !Alike(item, from.GetItem(i))) continue;
            int some = Math.Min(rest, from.GetCount(i));
            from.Set(i, from.GetItem(i), from.GetCount(i) - some);
            rest -= some;
        }
        from.Set(slot, item, from.GetCount(slot) - take);
        Money.Add(paid);
        return true;
    }

    /// <summary>Buys this many from him into the slots. False = too little money or room, nothing happened.</summary>
    public bool Buy(Item item, int count, ItemSlots into)
    {
        long cost = (long)Asks(item) * count;
        if (cost <= 0 || cost > InnStay.Spendable || into.RoomFor(item) < count) return false;
        if (!item.IsGear) into.TryAdd(item, count);
        else for (int i = 0; i < count; i++) into.TryAdd(item.Copy()); // every piece of gear is its own
        Money.Add(-cost);
        return true;
    }

    /// <summary>How many of these he can pay for and carry.</summary>
    public int MostOf(Item item, ItemSlots into)
    {
        int each = Asks(item);
        return each <= 0 ? 0 : (int)Math.Min(InnStay.Spendable / each, into.RoomFor(item));
    }
}
