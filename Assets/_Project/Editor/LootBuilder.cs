using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the hand-made Uniques: their prefabs, and their rows in the hotbar's Item Database. Safe to run again.
/// Gulper's Tooth borrows a picture of the sword set until it has its own.
/// </summary>
public static class LootBuilder
{
    const string Weapons = "Assets/_Project/Prefabs/Items/Weapons/", UI = "Assets/_Project/Scenes/UI.unity";
    const string Swords = "Assets/_Project/Art/Items/SwordSet.png";

    [MenuItem("Tools/OpenWorld/Build Uniques")]
    static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Loot] Stop Play first."); return; }

        string path = Weapons + "GulpersTooth.prefab";
        var picture = AssetDatabase.LoadAllAssetsAtPath(Swords).OfType<Sprite>().First(s => s.name == "SwordSet_10");
        var go = PrefabUtility.LoadPrefabContents(Weapons + "sword_lvl3.prefab"); // same parts as the other swords
        go.name = "GulpersTooth";
        go.GetComponent<SpriteRenderer>().sprite = picture;
        go.GetComponent<ItemPickup>().item = new Item
        {
            itemName = "GulpersTooth", // in save files
            displayName = "Gulper's Tooth",
            icon = picture,
            itemType = "Weapon",
            equipSlot = EquipSlot.Weapon,
            grade = Grade.D,
            effect = "Every 5th hit bursts\nin slime: double damage",
            flavour = "He never chewed.",
        }.With(Rarity.Unique, "", null);
        go.GetComponent<Weapon>().weapon = new WeaponData
        {
            weaponClass = "Long Sword",
            meleeAttack = 38,
            attackRange = 15f,
            slashColor = new Color32(44, 232, 245, 255),
            burstEvery = 5,
            burstDamage = 2f,
            handSprites = HeroArtBuilder.Frames("GulpersTooth"),
        };
        PrefabUtility.SaveAsPrefabAsset(go, path);
        PrefabUtility.UnloadPrefabContents(go);

        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        saved.GetComponent<ItemPickup>().item.worldPrefab = saved; // like the others
        EditorUtility.SetDirty(saved);
        AssetDatabase.SaveAssets();
        AddToItemDatabase("GulpersTooth", "Weapon", saved);
        Debug.Log("[Loot] Built Gulper's Tooth.");
    }

    static void AddToItemDatabase(string itemName, string type, GameObject prefab)
    {
        var ui = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(UI);
        bool wasOpen = ui.isLoaded;
        if (!wasOpen) ui = EditorSceneManager.OpenScene(UI, OpenSceneMode.Additive);
        var hotbar = ui.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HotbarManager>(true)).First();
        if (hotbar.itemDatabase.All(e => e.itemName != itemName))
        {
            hotbar.itemDatabase = hotbar.itemDatabase.Append(new HotbarManager.ItemPrefabEntry { itemName = itemName, itemType = type, prefab = prefab }).ToArray();
            EditorUtility.SetDirty(hotbar);
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
        }
        if (!wasOpen) EditorSceneManager.CloseScene(ui, true);
    }
}
