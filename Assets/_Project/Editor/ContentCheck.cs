using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Tools > OpenWorld > Check Content: looks for missing and wrong data in items and enemies. One Console line for each problem;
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
        Enemies((words, file) => problems.Add((words, file)));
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

    static void Enemies(Action<string, Object> wrong)
    {
        var used = new HashSet<EnemyData>();
        foreach (var prefab in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }).Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))))
        {
            if (!prefab.CompareTag("Enemy") || !prefab.TryGetComponent(out Health _)) continue;
            if (prefab.TryGetComponent(out Enemy enemy) && enemy.data != null) used.Add(enemy.data);
            else wrong($"Enemy {prefab.name}: no data file in its Enemy component", prefab);
        }

        var places = EditorBuildSettings.scenes.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToList();
        foreach (var data in AssetDatabase.FindAssets("t:EnemyData").Select(g => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))))
        {
            string at = "Enemy data " + data.name + ": ";
            if (!used.Contains(data)) wrong(at + "no enemy uses it", data);
            if (data.life <= 0f) wrong(at + "no Life", data);
            if (data.touchDamage > 0f && data.touchEvery <= 0f) wrong(at + "Touch Every is 0: it would hit every frame", data);
            if (data.dropsNothing) continue;

            LootTable loot = data.loot;
            if (loot.items.Length == 0 && loot.stone <= 0f && loot.gear <= 0f) wrong(at + "its loot is empty. Meant so? Tick Drops Nothing", data);
            foreach (var drop in loot.items)
            {
                if (ItemLookup.FindItem(drop.item) == null) wrong(at + $"there is no item '{drop.item}'", data);
                if (drop.chance <= 0f || drop.count <= 0) wrong(at + $"'{drop.item}' never drops: its Chance or Count is 0", data);
                if (!string.IsNullOrEmpty(drop.onlyIn) && !places.Contains(drop.onlyIn)) wrong(at + $"'{drop.item}' only drops in '{drop.onlyIn}', and there is no such scene", data);
            }
            if (loot.gear > 0f && loot.ownGrade && ItemLookup.GearOf(loot.grade).Count == 0) wrong(at + "there is no gear of grade " + loot.grade, data);
            if (loot.HasUnique && ItemLookup.FindItem(loot.unique) is not { Rarity: Rarity.Unique }) wrong(at + $"there is no Unique '{loot.unique}'", data);
        }
        foreach (var (grade, _) in LootRules.Stones)
            if (ItemLookup.FindItem(ManaStones.NameOf(grade)) == null) wrong("LootRules.Stones: there is no item " + ManaStones.NameOf(grade), null);
    }
}
