using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Tools > OpenWorld > Check Content: looks for missing and wrong data in items and loot. One Console line for each problem;
/// clicking it selects the file. Run it after adding something. The test ContentTests runs it too.
/// </summary>
public static class ContentCheck
{
    [MenuItem("Tools/OpenWorld/Check Content")]
    static void Check()
    {
        var problems = Find();
        foreach (var (words, file) in problems) Debug.LogError("[Content] " + words, file);
        Debug.Log(problems.Count == 0 ? "[Content] All fine." : $"[Content] {problems.Count} problem(s), listed above.");
    }

    /// <summary>What is wrong, and the file to open for it.</summary>
    public static List<(string words, Object file)> Find()
    {
        var problems = new List<(string, Object)>();
        ItemLookup.Reload();
        Items((words, file) => problems.Add((words, file)));
        Loots((words, file) => problems.Add((words, file)));
        return problems;
    }

    static void Items(Action<string, Object> wrong)
    {
        var names = new Dictionary<string, string>();
        foreach (var prefab in Resources.LoadAll<GameObject>("Items"))
        {
            string at = "Item " + prefab.name + ": ";
            var pickup = prefab.GetComponentInChildren<ItemPickup>(true);
            if (pickup == null) { wrong(at + "no ItemPickup on it", prefab); continue; }
            Item item = pickup.item;
            if (string.IsNullOrWhiteSpace(item.itemName)) wrong(at + "no Item Name", prefab);
            else if (!names.TryAdd(item.itemName, prefab.name)) wrong(at + $"its Item Name '{item.itemName}' is also {names[item.itemName]}'s", prefab);
            if (item.icon == null) wrong(at + "no Icon", prefab);
            if (string.IsNullOrEmpty(item.itemType)) wrong(at + "no Item Type (the word under its name)", prefab);

            prefab.TryGetComponent(out Weapon weapon);
            bool isWeapon = item.equipSlot == EquipSlot.Weapon;
            if (isWeapon && (weapon == null || weapon.weapon.Total <= 0)) wrong(at + "goes in the weapon slot, but has no Weapon with damage", prefab);
            if (!isWeapon && weapon != null) wrong(at + "has a Weapon, but its Equip Slot isn't Weapon", prefab);
            if (item.IsArmour && item.lessDamage <= 0f) wrong(at + "armour without Less Damage", prefab);
            if (!item.IsArmour && item.lessDamage != 0f) wrong(at + "has Less Damage, but isn't armour", prefab);

            if (item.isTome != (SkillTomes.Of(item) != null)) wrong(at + "is a tome without a skill of the same name in SkillTomes", prefab);
        }
        foreach (var skill in SkillTomes.All)
            if (ItemLookup.FindItem(skill.item) is not { isTome: true }) wrong($"Skill {skill.item}: no item of this name with Is Tome on", null);
    }

    static void Loots(Action<string, Object> wrong)
    {
        foreach (var (at, table) in new[] { ("Loot Slime: ", LootRules.Slime), ("Loot OldGulper: ", LootRules.OldGulper) })
        {
            foreach (var drop in table.items) if (ItemLookup.FindItem(drop.item) == null) wrong(at + $"there is no item '{drop.item}'", null);
            if (table.unique != null && ItemLookup.FindItem(table.unique) is not { Rarity: Rarity.Unique }) wrong(at + $"there is no Unique '{table.unique}'", null);
            if (table.grade is { } own && ItemLookup.GearOf(own).Count == 0) wrong(at + "there is no gear of grade " + own, null);
        }
        foreach (var (grade, _) in LootRules.Stones)
            if (ItemLookup.FindItem(ManaStones.NameOf(grade)) == null) wrong("LootRules.Stones: there is no item " + ManaStones.NameOf(grade), null);
    }
}
