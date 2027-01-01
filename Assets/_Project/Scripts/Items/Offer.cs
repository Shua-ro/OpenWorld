using System.Collections.Generic;
using System.Linq;

/// <summary>
/// What he offers a merchant: places of the bag and how many from each, in the order he clicked them. Nothing leaves the bag before
/// <see cref="Sell"/>. Used by <see cref="TradeWindow"/>.
/// </summary>
public class Offer
{
    readonly ItemSlots bag;
    readonly Merchant merchant;
    readonly List<int> places = new();
    readonly Dictionary<int, (Item item, int count)> held = new(); // the item too: another one there means the place leaves

    public Offer(ItemSlots bag, Merchant merchant) => (this.bag, this.merchant) = (bag, merchant);

    public IReadOnlyList<int> Places => places;
    public bool Has(int slot) => held.ContainsKey(slot);
    public int CountAt(int slot) => held.TryGetValue(slot, out var h) ? h.count : 0;

    bool Wanted(int slot) => !bag.IsEmpty(slot) && merchant.Pays(bag.GetItem(slot)) > 0;

    /// <summary>The whole stack joins the end, or leaves if it is in. False = the merchant doesn't buy it.</summary>
    public bool Toggle(int slot)
    {
        if (Has(slot)) Remove(slot);
        else if (Wanted(slot)) Add(slot);
        else return false;
        return true;
    }

    public void SetCount(int slot, int count)
    {
        if (!Has(slot)) return;
        held[slot] = (held[slot].item, System.Math.Max(1, System.Math.Min(count, bag.GetCount(slot))));
    }

    void Add(int slot)
    {
        places.Add(slot);
        held[slot] = (bag.GetItem(slot), bag.GetCount(slot));
    }

    void Remove(int slot)
    {
        places.Remove(slot);
        held.Remove(slot);
    }

    // No Magic or better gear: he has to click those himself.
    bool ForAddAll(int slot) => !Has(slot) && Wanted(slot) && !(bag.GetItem(slot).IsGear && bag.GetItem(slot).Rarity != Rarity.Common);

    public bool CanAddMore => Enumerable.Range(0, bag.Count).Any(ForAddAll);

    public void AddAll()
    {
        for (int i = 0; i < bag.Count; i++)
            if (ForAddAll(i)) Add(i);
    }

    public void Clear()
    {
        places.Clear();
        held.Clear();
    }

    public long Total => places.Sum(i => (long)merchant.Pays(bag.GetItem(i)) * held[i].count);

    bool Rare(int slot) => held[slot].item.IsGear && held[slot].item.Rarity == Rarity.Rare;
    public int Rares => places.Count(Rare);

    public void TakeOutRares()
    {
        foreach (int slot in places.Where(Rare).ToList()) Remove(slot);
    }

    /// <summary>Sells all of it. False = there was nothing to sell.</summary>
    public bool Sell()
    {
        Tidy();
        var sale = places.Select(i => (slot: i, held[i].count)).ToList();
        Clear(); // first: each sale changes the bag, and whoever listens must not find the offer half sold
        bool sold = false;
        foreach (var (slot, count) in sale) sold |= merchant.Sell(bag, slot, count);
        return sold;
    }

    /// <summary>Drops places that are empty or hold something else now, and lowers counts that are too high.</summary>
    public void Tidy()
    {
        foreach (int slot in places.ToList())
        {
            if (bag.GetItem(slot) != held[slot].item || !Wanted(slot)) Remove(slot);
            else SetCount(slot, held[slot].count);
        }
    }
}
