using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds an item's world prefab (and weapon stats) by item name, using the
/// Item Database list on the HotbarManager in the UI scene.
///
/// Phase 2 idea: replace name lookups with ScriptableObject item assets, so a
/// typo in a name can't silently break things.
/// </summary>
public static class ItemLookup
{
    public static GameObject FindPrefab(string itemName)
    {
        var hotbar = HotbarManager.Instance;
        if (hotbar == null || hotbar.itemDatabase == null) return null;

        foreach (var entry in hotbar.itemDatabase)
        {
            if (entry.itemName == itemName)
                return entry.prefab;
        }
        return null;
    }

    /// <summary>The item on its world prefab, shared by everyone who asks: gear needs Make or Gear.Roll. Null if it isn't in the Item Database.</summary>
    public static Item FindItem(string itemName)
    {
        GameObject prefab = FindPrefab(itemName);
        var pickup = prefab != null ? prefab.GetComponentInChildren<ItemPickup>(true) : null;
        return pickup != null ? pickup.item : null;
    }

    /// <summary>The bases of this grade that enemies can drop: weapons except Uniques, never armour (merchants will sell that). Shared, like FindItem.</summary>
    public static List<Item> GearOf(Grade grade)
    {
        var found = new List<Item>();
        var hotbar = HotbarManager.Instance;
        if (hotbar == null || hotbar.itemDatabase == null) return found;
        foreach (var entry in hotbar.itemDatabase)
        {
            Item item = FindItem(entry.itemName);
            if (item != null && item.IsGear && !item.IsArmour && item.grade == grade && item.Rarity != Rarity.Unique && item.icon != null) found.Add(item);
        }
        return found;
    }

    /// <summary>An item from a save file or from the ground: gear is its own copy with what it had rolled.
    /// Nothing rolled (also in old saves) = Common and physical. Null if it isn't in the Item Database.</summary>
    public static Item Make(string itemName, SaveData.Roll roll)
    {
        Item item = FindItem(itemName);
        if (item == null || !item.IsGear) return item;
        return item.Rarity == Rarity.Unique ? item.Copy() : item.With((Rarity)roll.rarity, roll.title, roll.lines).WithElement((Element)roll.element);
    }

    /// <summary>Weapon stats for an item, or null if it isn't a weapon.</summary>
    public static WeaponData FindWeaponData(string itemName)
    {
        GameObject prefab = FindPrefab(itemName);
        if (prefab == null) return null;

        Weapon weapon = prefab.GetComponent<Weapon>();
        return weapon != null ? weapon.weapon : null;
    }
}
