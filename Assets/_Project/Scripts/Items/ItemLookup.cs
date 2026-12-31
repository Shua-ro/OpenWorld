using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Every item in the game: the prefabs in Resources/Items, found by their item name. A new item is only a new prefab there.
/// Tools > OpenWorld > Check Content finds double names and typos.
/// </summary>
public static class ItemLookup
{
    static Dictionary<string, ItemPickup> byName;

    /// <summary>In the order of their names.</summary>
    public static IReadOnlyCollection<ItemPickup> All => Loaded.Values;

    static Dictionary<string, ItemPickup> Loaded
    {
        get
        {
            if (byName != null) return byName;
            byName = new Dictionary<string, ItemPickup>();
            foreach (var pickup in Resources.LoadAll<GameObject>("Items").Select(p => p.GetComponentInChildren<ItemPickup>(true)).Where(p => p != null).OrderBy(p => p.item.itemName, StringComparer.Ordinal))
                if (!byName.TryAdd(pickup.item.itemName, pickup)) Debug.LogError($"[Items] Two items are called '{pickup.item.itemName}': {byName[pickup.item.itemName].name} counts, {pickup.name} doesn't.", pickup);
            return byName;
        }
    }

    /// <summary>Look into the folder again (statics outlive Play; tests and tools in the editor).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reload() => byName = null;

    /// <summary>What lies on the ground. Null if there is no such item.</summary>
    public static GameObject FindPrefab(string itemName) => Find(itemName)?.transform.root.gameObject;

    static ItemPickup Find(string itemName) => itemName != null && Loaded.TryGetValue(itemName, out var pickup) ? pickup : null;

    /// <summary>The item on its prefab, shared by everyone who asks: gear needs Make or Gear.Roll. Null if there is no such item.</summary>
    public static Item FindItem(string itemName) => Find(itemName)?.item;

    /// <summary>The bases of this grade that enemies can drop: weapons except Uniques, never armour (merchants will sell that) and never rings (a boss has his own, see BossRoom.gift). Shared, like FindItem.</summary>
    public static List<Item> GearOf(Grade grade) =>
        All.Select(p => p.item).Where(i => i.equipSlot == EquipSlot.Weapon && i.grade == grade && i.Rarity != Rarity.Unique && i.icon != null).ToList();

    /// <summary>An item from a save file or from the ground: gear is its own copy with what it had rolled.
    /// Nothing rolled (also in old saves) = Common and physical. Null if there is no such item.</summary>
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
        return prefab != null && prefab.TryGetComponent(out Weapon weapon) ? weapon.weapon : null;
    }
}
