using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Tools > OpenWorld > Check Content: looks for missing and wrong data in items, enemies, places and the skill tree. One Console line for each problem;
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
        WorldPlaces.Reload();
        Items((words, file) => problems.Add((words, file)));
        Enemies((words, file) => problems.Add((words, file)));
        Places((words, file) => problems.Add((words, file)));
        Tree((words, file) => problems.Add((words, file)));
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

            if (item.isTome != (Tome.Of(item) != null)) wrong(at + "is a tome, but no class in Player/Tomes has its name (or it isn't in Tome.Make)", prefab);
        }
        foreach (var tome in Tome.All)
            if (ItemLookup.FindItem(tome.item) is not { isTome: true }) wrong($"Tome {tome.label}: no item '{tome.item}' with Is Tome on", null);
        foreach (var support in Support.All)
            if (ItemLookup.FindItem(support.item) is not { isTome: false }) wrong($"Support tome {support.label}: no item '{support.item}' with Is Tome off", null);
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

        foreach (var data in AssetDatabase.FindAssets("t:EnemyData").Select(g => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))))
        {
            string at = "Enemy data " + data.name + ": ";
            if (!used.Contains(data)) wrong(at + "no enemy uses it", data);
            if (data.life <= 0f) wrong(at + "no Life", data);
            if (data.level <= 0) wrong(at + "no Level: its EXP would never shrink", data);
            if (data.weakTo != Element.Physical && data.weakTo == data.resists) wrong(at + "weak to what it resists", data);
            if (data.touchDamage > 0f && data.touchEvery <= 0f) wrong(at + "Touch Every is 0: it would hit every frame", data);
            if (data.dropsNothing) continue;
            if (!data.isBoss && (data.bodySize.x <= 0f || data.bodySize.y <= 0f)) wrong(at + "no Body Size: it can be an elite", data);

            LootTable loot = data.loot;
            if (loot.items.Length == 0 && loot.stone <= 0f) wrong(at + "its loot is empty. Meant so? Tick Drops Nothing", data);
            foreach (var drop in loot.items)
            {
                if (ItemLookup.FindItem(drop.item) == null) wrong(at + $"there is no item '{drop.item}'", data);
                if (drop.chance <= 0f || drop.count <= 0) wrong(at + $"'{drop.item}' never drops: its Chance or Count is 0", data);
                if (!string.IsNullOrEmpty(drop.onlyIn) && WorldPlaces.Find(drop.onlyIn) == null) wrong(at + $"'{drop.item}' only drops in '{drop.onlyIn}', and there is no such place", data);
            }
            if (!data.isBoss)
                foreach (var place in WorldPlaces.Files)
                    if (loot.EmptyIn(place.Scene) < LootRules.Nothing - 0.01f) wrong(at + $"drops something too often in '{place.Scene}': {LootRules.Nothing}% of kills must give nothing, and its own chances leave only {loot.EmptyIn(place.Scene):0.0}%", data);
            if (loot.HasUnique && ItemLookup.FindItem(loot.unique) is not { Rarity: Rarity.Unique }) wrong(at + $"there is no Unique '{loot.unique}'", data);
        }
        foreach (var (grade, _) in LootRules.Stones)
            if (ItemLookup.FindItem(ManaStones.NameOf(grade)) == null) wrong("LootRules.Stones: there is no item " + ManaStones.NameOf(grade), null);
    }

    static void Places(Action<string, Object> wrong)
    {
        // As text: opening every scene would take long.
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).ToDictionary(s => Path.GetFileNameWithoutExtension(s.path), s => File.ReadAllText(s.path));
        foreach (string scene in scenes.Keys)
            if (WorldPlaces.Find(scene) == null && !NotPlaces.Contains(scene)) wrong($"Place {scene}: the scene has no file in Resources/Places", null);

        foreach (var place in WorldPlaces.Files)
        {
            string at = "Place " + place.name + ": ";
            if (!scenes.TryGetValue(place.Scene, out string text)) { wrong(at + "there is no scene of this name in the build's scene list", place); continue; }
            if (string.IsNullOrWhiteSpace(place.label)) wrong(at + "no Label (its name for the player)", place);
            if (!text.Contains("m_TagString: RespawnPoint")) wrong(at + "its scene has no SpawnPoint (tag RespawnPoint)", place);
            if (place.isRoom || place.offMap) continue;
            if (place.picture == null) wrong(at + "no Picture for the map", place);
            if (string.IsNullOrEmpty(place.altar) || !Regex.IsMatch(text, @"(m_Name|value): " + Regex.Escape(place.altar) + @"\r?\n")) wrong(at + $"its scene has no altar '{place.altar}'", place);
            if (!string.IsNullOrEmpty(place.trailFrom) && WorldPlaces.Find(place.trailFrom) is not { isRoom: false, offMap: false }) wrong(at + $"its trail comes from '{place.trailFrom}', and there is no such place on the map", place);
        }
    }

    static readonly string[] NotPlaces = { "Bootstrap", "UI" };

    static void Tree(Action<string, Object> wrong)
    {
        var ids = new HashSet<string>();
        foreach (var node in SkillTreeMap.Nodes) if (!ids.Add(node.id)) wrong($"Skill tree: the id {node.id} is there twice in SkillTreeMap", null);
        foreach (var link in SkillTreeMap.Links)
            foreach (string end in new[] { link.a, link.b }) if (!ids.Contains(end)) wrong($"Skill tree: the link {link.a} - {link.b} goes to {end}, and there is no such node", null);
        foreach (var (id, gift) in SkillTree.Filled)
        {
            if (!ids.Contains(id)) wrong($"Skill {gift.name}: there is no node {id} in SkillTreeMap", null);
            if (string.IsNullOrEmpty(gift.name) || gift.lines.Length == 0) wrong($"Skill {id}: no name or no words", null);
        }
        foreach (Power power in Enum.GetValues(typeof(Power)))
            if (power != Power.None && SkillTree.Filled.Values.All(g => g.power != power)) wrong($"Power {power}: no skill gives it", null);
        foreach (Hero hero in Enum.GetValues(typeof(Hero)))
            if (hero != Hero.Between && SkillTree.StartOf(hero) < 0) wrong($"Skill tree: {hero} has no start node", null);
    }
}
