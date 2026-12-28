using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Who trades in Ashford. The prices were decided by the user: Elda's in Tools/Redesign/Elda_Trade/BRIEF.md, Bertram's in
/// Tools/Redesign/Armour_Shop/BRIEF.md. Always the same for each one, no matter how many. What they do is in <see cref="Merchant"/>.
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

/// <summary>One who buys and sells: what, and for how much gold.</summary>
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
    public int Pays(Item item) => item == null ? 0 : paysFor != null ? paysFor(item) : Array.Find(prices, p => p.item == item.itemName).pays;

    /// <summary>What one of these costs. 0 = he doesn't sell it.</summary>
    public int Asks(Item item) => item != null ? Array.Find(prices, p => p.item == item.itemName).asks : 0;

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

    /// <summary>Sells this many from the slot to him. False = nothing happened.</summary>
    public bool Sell(ItemSlots from, int slot, int count)
    {
        Item item = from.GetItem(slot);
        int each = Pays(item);
        if (each <= 0 || count <= 0 || count > from.GetCount(slot)) return false;
        from.Set(slot, item, from.GetCount(slot) - count);
        Gold.Add((long)each * count);
        return true;
    }

    /// <summary>Buys this many from him into the slots. False = too little gold or room, nothing happened.</summary>
    public bool Buy(Item item, int count, ItemSlots into)
    {
        long cost = (long)Asks(item) * count;
        if (cost <= 0 || cost > Gold.Amount || into.RoomFor(item) < count) return false;
        if (!item.IsGear) into.TryAdd(item, count);
        else for (int i = 0; i < count; i++) into.TryAdd(item.Copy()); // every piece of gear is its own
        Gold.Add(-cost);
        return true;
    }

    /// <summary>How many of these he can pay for and carry.</summary>
    public int MostOf(Item item, ItemSlots into)
    {
        int each = Asks(item);
        return each <= 0 ? 0 : (int)Math.Min(Gold.Amount / each, into.RoomFor(item));
    }
}

/// <summary>His gold. Whole pieces only, and only from selling: enemies drop none. In the save file.</summary>
public static class Gold
{
    public static long Amount { get; private set; }
    public static event Action Changed;

    public static void Add(long gold) => Set(Amount + gold);

    public static void Set(long gold)
    {
        Amount = Math.Max(0, gold);
        Changed?.Invoke();
    }

    /// <summary>"1,240", and from a million on "3.2M". Rounded down, so it never shows more than he has.</summary>
    public static string Words(long gold) => gold < 1000000
        ? gold.ToString("N0", CultureInfo.InvariantCulture)
        : (gold / 100000 / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "M";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Amount = 0; Changed = null; }
}
