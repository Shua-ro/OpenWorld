using System;
using System.Linq;

/// <summary>
/// A fixed number of item slots with stack counts: the data behind the
/// inventory and the hotbar. It has no UI code at all;
/// the managers draw it with a SlotGridView and redraw when SlotChanged fires.
/// </summary>
public class ItemSlots
{
    readonly Item[] items;
    readonly int[] counts;
    readonly Func<Item, bool> takes;

    public int MaxStack { get; }
    public int Count => items.Length;

    /// <summary>Raised with the slot index whenever a slot's item or count changes.</summary>
    public event Action<int> SlotChanged;

    /// <param name="takes">What may lie here (the hotbar: only tomes). Null = everything.</param>
    public ItemSlots(int slotCount, int maxStack, Func<Item, bool> takes = null)
    {
        this.takes = takes;
        items = new Item[slotCount];
        counts = new int[slotCount];
        MaxStack = maxStack;
    }

    public Item GetItem(int index) => items[index];
    public int GetCount(int index) => counts[index];
    public bool IsEmpty(int index) => items[index] == null;

    public bool Takes(Item item) => item != null && (takes == null || takes(item));

    /// <summary>True if they can share a stack. Gear never can: every piece is its own. Nor can tomes.</summary>
    public static bool SameItem(Item a, Item b) => a != null && b != null && !a.IsGear && !b.IsGear && !a.isTome && a.itemName == b.itemName;

    /// <summary>How many of this item go in one slot.</summary>
    public int StackLimit(Item item) => item.IsGear || item.isTome ? 1 : MaxStack;

    public bool HasEmptySlot()
    {
        foreach (Item item in items)
            if (item == null) return true;
        return false;
    }

    /// <summary>How many of this item would still fit (in matching stacks and empty slots).</summary>
    public int RoomFor(Item item)
    {
        if (!Takes(item)) return 0;
        int room = 0;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] == null) room += StackLimit(item);
            else if (SameItem(items[i], item)) room += MaxStack - counts[i];
        }
        return room;
    }

    /// <summary>Adds all of them, or none if they don't all fit. Tops up existing stacks first.</summary>
    public bool TryAdd(Item item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        if (RoomFor(item) < amount) return false;

        // 1) fill existing stacks that still have room
        for (int i = 0; i < items.Length && amount > 0; i++)
        {
            if (SameItem(items[i], item) && counts[i] < MaxStack)
            {
                int add = Math.Min(MaxStack - counts[i], amount);
                counts[i] += add;
                amount -= add;
                SlotChanged?.Invoke(i);
            }
        }

        // 2) leftovers go into empty slots
        for (int i = 0; i < items.Length && amount > 0; i++)
        {
            if (items[i] == null)
            {
                int add = Math.Min(StackLimit(item), amount);
                items[i] = item;
                if (item.IsGear) item = item.Copy(); // two of them are two items
                counts[i] = add;
                amount -= add;
                SlotChanged?.Invoke(i);
            }
        }
        return true;
    }

    public void Set(int index, Item item, int count)
    {
        if (item == null || count <= 0)
        {
            item = null;
            count = 0;
        }
        items[index] = item;
        counts[index] = count;
        SlotChanged?.Invoke(index);
    }

    public void Clear(int index) => Set(index, null, 0);

    /// <summary>Takes one item out of a slot. Returns the item, or null if the slot was empty.</summary>
    public Item RemoveOne(int index)
    {
        Item item = items[index];
        if (item == null) return null;

        Set(index, item, counts[index] - 1);
        return item;
    }

    /// <summary>
    /// Moves the whole stack in this slot into another set of slots (Ctrl+click).
    /// Only empties this slot if the other side accepted everything.
    /// </summary>
    public bool MoveStackTo(int index, Func<Item, int, bool> tryAddElsewhere)
    {
        Item item = items[index];
        if (item == null) return false;

        if (!tryAddElsewhere(item, counts[index])) return false;
        Clear(index);
        return true;
    }

    /// <summary>
    /// What a normal click on a slot does while something may be held on the cursor:
    /// same item: put as much of the hand's stack as fits into the slot.
    /// otherwise: swap the slot and the hand (this also covers picking up and putting down).
    /// False, and nothing moves, if what he holds may not lie here.
    /// </summary>
    public bool ClickWithHand(int index, HeldItem hand)
    {
        Item slotItem = items[index];
        // A support tome onto a skill tome goes in, one of the stack.
        if (Support.Of(hand.Item) != null && Tome.Of(slotItem) != null)
        {
            if (!Support.CanTake(slotItem, hand.Item)) return false;
            Set(index, slotItem.WithSupports(slotItem.Supports.Append(hand.Item.itemName)), counts[index]);
            hand.Set(hand.Item, hand.Count - 1);
            return true;
        }
        if (!hand.IsEmpty && !Takes(hand.Item)) return false;

        if (!hand.IsEmpty && SameItem(slotItem, hand.Item))
        {
            int moved = Math.Min(MaxStack - counts[index], hand.Count);
            Set(index, slotItem, counts[index] + moved);
            hand.Set(hand.Item, hand.Count - moved);
            return true;
        }

        int slotCount = counts[index];
        Set(index, hand.Item, hand.Count);
        hand.Set(slotItem, slotCount);
        return true;
    }
}

/// <summary>The item stack currently picked up and following the mouse cursor.</summary>
public class HeldItem
{
    public Item Item { get; private set; }
    public int Count { get; private set; }
    public bool IsEmpty => Item == null;

    public event Action Changed;

    public void Set(Item item, int count)
    {
        if (item == null || count <= 0)
        {
            item = null;
            count = 0;
        }
        Item = item;
        Count = count;
        Changed?.Invoke();
    }

    public void Clear() => Set(null, 0);
}
