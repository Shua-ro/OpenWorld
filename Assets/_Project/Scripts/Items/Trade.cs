using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>What Elda buys and sells, and for how much gold. The prices were decided by the user (Tools/Redesign/Elda_Trade/BRIEF.md): always the same for each one, no matter how many.</summary>
public static class Trade
{
    /// <summary>Pays: what she gives for one, 0 = she doesn't want it. Asks: what she wants for one, 0 = she doesn't sell it.</summary>
    public readonly struct Price
    {
        public readonly string item;
        public readonly int pays, asks;
        public Price(string item, int pays, int asks) => (this.item, this.pays, this.asks) = (item, pays, asks);
    }

    // In the order of her window. S stones are never for sale; C, B and A wait until they drop.
    public static readonly Price[] Prices =
    {
        new(ManaStones.NameOf(Grade.F), 1, 2),
        new(ManaStones.NameOf(Grade.E), 10, 20),
        new(ManaStones.NameOf(Grade.D), 200, 400),
        new("Health Potion", 0, 10), // no more than he may carry: see TradeWindow
        new("TomeCrescentWave", 0, 400),
        new("TomeWhirlwind", 0, 400),
        new("SlimeCore", 5, 0),
        new("SwallowedIron", 50, 0),
    };

    /// <summary>What she gives for one of these. 0 = she doesn't buy it.</summary>
    public static int Pays(Item item) => item != null ? Array.Find(Prices, p => p.item == item.itemName).pays : 0;

    /// <summary>What one of these costs. 0 = she doesn't sell it.</summary>
    public static int Asks(Item item) => item != null ? Array.Find(Prices, p => p.item == item.itemName).asks : 0;

    /// <summary>Everything she sells.</summary>
    public static List<Item> Wares()
    {
        var wares = new List<Item>();
        foreach (Price p in Prices)
        {
            if (p.asks <= 0) continue;
            Item item = ItemLookup.FindItem(p.item);
            if (item != null) wares.Add(item);
            else Debug.LogError($"[Trade] No item '{p.item}' in Resources/Items.");
        }
        return wares;
    }

    /// <summary>Sells this many from the slot. False = nothing happened.</summary>
    public static bool Sell(ItemSlots from, int slot, int count)
    {
        Item item = from.GetItem(slot);
        int each = Pays(item);
        if (each <= 0 || count <= 0 || count > from.GetCount(slot)) return false;
        from.Set(slot, item, from.GetCount(slot) - count);
        Gold.Add((long)each * count);
        return true;
    }

    /// <summary>Buys this many into the slots. False = too little gold or room, nothing happened.</summary>
    public static bool Buy(Item item, int count, ItemSlots into)
    {
        long cost = (long)Asks(item) * count;
        if (cost <= 0 || cost > Gold.Amount || !into.TryAdd(item, count)) return false;
        Gold.Add(-cost);
        return true;
    }

    /// <summary>How many of these he can pay for and carry.</summary>
    public static int MostOf(Item item, ItemSlots into)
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
