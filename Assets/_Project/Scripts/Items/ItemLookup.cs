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

    /// <summary>The item itself, taken from its world prefab. Null if it isn't in the Item Database.</summary>
    public static Item FindItem(string itemName)
    {
        GameObject prefab = FindPrefab(itemName);
        var pickup = prefab != null ? prefab.GetComponentInChildren<ItemPickup>(true) : null;
        return pickup != null ? pickup.item : null;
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
