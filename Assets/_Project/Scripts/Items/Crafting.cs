using System.Collections.Generic;
using UnityEngine;

public enum CraftAction { None, Awaken, Reshape, Ascend }

/// <summary>What the mana stones do to gear. The numbers are in <see cref="LootRules"/>; no UI in here:
/// ask <see cref="PlanFor(Item,Item,ItemSlots[])"/> what to show, then call <see cref="Craft"/> or <see cref="BreakDown"/>.</summary>
public static class Crafting
{
    /// <summary>What would happen with this gear and these stones.</summary>
    public struct Plan
    {
        public CraftAction action;
        public string stone;    // "E"
        public int cost;
        public int have;        // stones there are
        public Rarity becomes;
        public int minLines, maxLines; // how many it will have
        public float risk;      // chance in percent that old lines are lost: 100 for Reshape
        public string why;      // why it can't be done. Null = it can
        public bool Can => why == null;
    }

    /// <summary>What a craft did. Refused: made is null, why says it, and nothing was spent.</summary>
    public class Result
    {
        public Item before, made;
        public string why;
        public List<ItemLine> kept = new(), added = new(), lost = new();
        public bool swapped;    // Ascend turned an old line into another one
    }

    public static bool IsStone(Item item) => item != null && item.itemName.StartsWith("ManaStone");

    public static Plan PlanFor(Item gear, Item stone, int stones)
    {
        var plan = new Plan { have = stones };
        if (stone != null)
        {
            if (stone.itemName == "ManaStoneFGrade") { plan.action = CraftAction.Awaken; plan.stone = "F"; }
            else if (stone.itemName == "ManaStoneEGrade") { plan.action = CraftAction.Reshape; plan.stone = "E"; }
            else if (stone.itemName == "ManaStoneDGrade") { plan.action = CraftAction.Ascend; plan.stone = "D"; }
        }

        Rarity now = gear != null ? gear.Rarity : Rarity.Common;
        switch (plan.action)
        {
            case CraftAction.Awaken: plan.cost = LootRules.AwakenCost; plan.becomes = Rarity.Magic; plan.minLines = 1; plan.maxLines = 2; break;
            case CraftAction.Reshape: plan.cost = now == Rarity.Rare ? LootRules.ReshapeRareCost : LootRules.ReshapeMagicCost; plan.becomes = now; plan.minLines = plan.maxLines = gear != null ? Mathf.Max(1, gear.Lines.Count) : 0; plan.risk = 100f; break;
            case CraftAction.Ascend: plan.cost = LootRules.AscendCost; plan.becomes = Rarity.Rare; plan.minLines = plan.maxLines = LootRules.RareLines; plan.risk = LootRules.AscendRisk; break;
        }

        if (gear != null && now == Rarity.Unique) plan.why = "Uniques can't be crafted";
        else if (stone != null && plan.action == CraftAction.None) plan.why = "This stone can't be used yet";
        else if (gear == null) plan.why = "Choose a piece of gear";
        else if (stone == null) plan.why = "Choose a mana stone";
        else if (plan.action == CraftAction.Awaken && now != Rarity.Common) plan.why = "F stones only work on Common gear";
        else if (plan.action == CraftAction.Reshape && now == Rarity.Common) plan.why = "E stones only work on Magic and Rare gear";
        else if (plan.action == CraftAction.Ascend && now != Rarity.Magic) plan.why = "D stones only work on Magic gear";
        else if (stones < plan.cost) plan.why = $"Needs {plan.cost} {plan.stone} stones, you have {stones}";
        return plan;
    }

    /// <summary>Which gear this stone works on, with the plan for each. Empty = it can't be used yet.</summary>
    public static List<(Rarity on, Plan plan)> Uses(Item stone)
    {
        var uses = new List<(Rarity, Plan)>();
        foreach (Rarity rarity in System.Enum.GetValues(typeof(Rarity)))
        {
            Plan plan = PlanFor(new Item { equipSlot = EquipSlot.Weapon }.With(rarity, "", null), stone, int.MaxValue);
            if (plan.Can) uses.Add((rarity, plan));
        }
        return uses;
    }

    /// <summary>The new item. Its base and element stay. <paramref name="swapped"/>: Ascend turned an old line into another one.</summary>
    public static Item Make(Item gear, CraftAction action, out bool swapped)
    {
        swapped = false;
        if (action == CraftAction.Awaken) return Gear.Roll(gear, Rarity.Magic);

        var lines = new List<ItemLine>();
        if (action == CraftAction.Reshape)
        {
            Gear.AddLines(lines, gear.equipSlot, Mathf.Max(1, gear.Lines.Count));
            return gear.With(gear.Rarity, gear.Title, lines);
        }

        lines.AddRange(gear.Lines);
        swapped = lines.Count > 0 && Random.value * 100f < LootRules.AscendRisk;
        if (swapped)
        {
            int at = Random.Range(0, lines.Count);
            LineKind old = lines[at].kind;
            lines.RemoveAt(at);
            Gear.AddLines(lines, gear.equipSlot, 1, never: old);
        }
        Gear.AddLines(lines, gear.equipSlot, LootRules.RareLines - lines.Count);
        return gear.With(Rarity.Rare, Gear.RareName(gear.equipSlot), lines);
    }

    /// <summary>The stone that breaking this down gives, or null with the reason.</summary>
    public static Item BreaksInto(Item gear, out string why)
    {
        why = gear == null ? "Choose a piece of gear"
            : gear.Rarity == Rarity.Unique ? "Uniques can't be broken down"
            : gear.Rarity == Rarity.Common ? "Common gear gives nothing" : null;
        return why != null ? null : ItemLookup.FindItem(gear.Rarity == Rarity.Rare ? LootRules.RareBreaksInto : LootRules.MagicBreaksInto);
    }

    // ------------------------------------------------------------ for the player's own things

    /// <summary>How many of this stone there are in all of these together.</summary>
    public static int Count(Item stone, params ItemSlots[] stones)
    {
        int count = 0;
        foreach (ItemSlots slots in stones)
            for (int i = 0; i < slots.Count; i++)
                if (ItemSlots.SameItem(slots.GetItem(i), stone)) count += slots.GetCount(i);
        return count;
    }

    public static Plan PlanFor(Item gear, Item stone, params ItemSlots[] stones) => PlanFor(gear, stone, Count(stone, stones));

    /// <summary>Does what the plan says, or nothing at all. The stones are taken and the item changed in the same step, then the game is saved.</summary>
    /// <param name="put">Puts the new item where the old one is: a bag slot, a hotbar slot or worn.</param>
    /// <param name="stones">Where stones are taken from, in this order.</param>
    public static Result Craft(Item gear, Item stone, System.Action<Item> put, params ItemSlots[] stones)
    {
        Plan plan = PlanFor(gear, stone, stones);
        var result = new Result { before = gear, why = plan.why };
        if (!plan.Can) return result;

        result.made = Make(gear, plan.action, out result.swapped);
        var old = new List<ItemLine>(gear.Lines);
        foreach (ItemLine line in result.made.Lines)
            // After a Reshape a line that happens to be the same is still a new one.
            if (plan.action == CraftAction.Ascend && old.Remove(line)) result.kept.Add(line);
            else result.added.Add(line);
        result.lost = old;

        int left = plan.cost;
        foreach (ItemSlots slots in stones)
            for (int i = 0; i < slots.Count && left > 0; i++)
            {
                if (!ItemSlots.SameItem(slots.GetItem(i), stone)) continue;
                int take = Mathf.Min(left, slots.GetCount(i));
                slots.Set(i, slots.GetItem(i), slots.GetCount(i) - take);
                left -= take;
            }
        put(result.made);
        SaveNow();
        return result;
    }

    /// <summary>The gear is gone and its stone goes to the first of these with room. Ask the player first. Null with the reason if nothing happened.</summary>
    /// <param name="put">Called with null to take the gear away, and with the gear to put it back if the stone has no room.</param>
    public static Item BreakDown(Item gear, System.Action<Item> put, out string why, params ItemSlots[] stoneGoesTo)
    {
        Item stone = BreaksInto(gear, out why);
        if (stone == null) return null;
        put(null); // first: its own slot may be the only free one
        if (!System.Array.Exists(stoneGoesTo, slots => slots.TryAdd(stone)))
        {
            put(gear);
            why = "No room for the stone";
            return null;
        }
        SaveNow();
        return stone;
    }

    // At once: quitting right after can't bring back the stones or the old item.
    static void SaveNow()
    {
        SaveGame save = SaveGame.Instance;
        if (save != null && !save.Save()) save.Soon();
    }
}
