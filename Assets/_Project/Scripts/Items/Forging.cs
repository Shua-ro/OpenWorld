using System;

/// <summary>The smith puts an element on a sword, for money only (card 92). No UI: the Forge tab of <see cref="TradeWindow"/> shows it.
/// The element does nothing by itself: it only makes the "+% fire damage" (ice, wind, lightning) lines count.</summary>
public static class Forging
{
    public struct Plan
    {
        public int price;  // in bronze, 0 = he can't do this one
        public string why; // null = it can be done
        public bool Can => why == null;
    }

    public static Plan PlanFor(Item sword, Element to)
    {
        var plan = new Plan { price = sword != null && sword.equipSlot == EquipSlot.Weapon ? LootRules.ForgeCost(sword.grade) : 0 };
        plan.why = sword == null ? "Choose a sword"
            : sword.equipSlot != EquipSlot.Weapon ? "Only a sword can be forged"
            : sword.Rarity == Rarity.Unique ? "Uniques can't be forged"
            : to == Element.Physical ? "Choose an element"
            : sword.Element == to ? $"Already {to}"
            : plan.price <= 0 ? "He can't work this Rank"
            : Money.Amount < plan.price ? "Too expensive"
            : null;
        return plan;
    }

    /// <summary>Takes the money, puts the new sword where the old one was and saves at once. Null = refused, nothing spent.</summary>
    public static Item Forge(Item sword, Element to, Action<Item> put)
    {
        Plan plan = PlanFor(sword, to);
        if (!plan.Can) return null;
        Item made = sword.WithElement(to); // rarity, name and lines stay
        Money.Add(-plan.price);
        put(made);
        Crafting.SaveNow();
        return made;
    }
}
