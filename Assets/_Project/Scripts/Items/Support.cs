using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Support tomes: a loose page put into a skill tome, which makes that one copy of the skill stronger and slower to be ready.
/// A new kind is one more row in <see cref="All"/> and an item of the same name in Resources/Items/Tomes.
/// </summary>
public class Support
{
    public string item;   // the item's name: in save files, never rename
    public string label;
    public float damage;  // 0.4 = +40% damage
    public float wait;    // 0.3 = takes 30% longer to be ready

    public static readonly Support[] All = { new Support { item = "SupportHeavy", label = "Heavy", damage = 0.40f, wait = 0.30f } };

    /// <summary>How many one skill tome takes.</summary>
    public const int Places = 1;

    public static Support Of(string itemName) => System.Array.Find(All, s => s.item == itemName);
    public static Support Of(Item item) => item == null ? null : Of(item.itemName);

    /// <summary>The known kinds in this skill tome.</summary>
    public static IEnumerable<Support> In(Item tome) =>
        tome == null ? Enumerable.Empty<Support>() : tome.Supports.Select(name => Of(name)).Where(s => s != null);

    // Added together, not multiplied.
    public static float PowerOf(Item tome) => 1f + In(tome).Sum(s => s.damage);
    public static float WaitOf(Item tome) => 1f + In(tome).Sum(s => s.wait);

    public static bool CanTake(Item tome, Item support) =>
        Tome.Of(tome) != null && Of(support) != null && tome.Supports.Count < Places && !tome.Supports.Contains(support.itemName);

    /// <summary>Takes the support tome in this slot out into the bag. False = it holds none, or the bag is full: nothing moves.</summary>
    public static bool TakeOut(ItemSlots from, int index, ItemSlots bag)
    {
        Item tome = from.GetItem(index);
        Support held = In(tome).LastOrDefault();
        Item page = held != null ? ItemLookup.FindItem(held.item) : null;
        if (page == null || !bag.TryAdd(page)) return false;
        var rest = tome.Supports.ToList();
        rest.Remove(held.item);
        from.Set(index, tome.WithSupports(rest), from.GetCount(index));
        return true;
    }
}
