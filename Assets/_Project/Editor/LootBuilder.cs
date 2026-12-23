using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the hand-made Uniques and the basic armour: their prefabs, and their rows in the hotbar's Item Database. Safe to run again.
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

    const string ArmourArt = "Assets/_Project/Art/Items/Armour/", ArmourPrefabs = "Assets/_Project/Prefabs/Items/Armour/";

    /// <summary>The pieces in LootRules.Armour. A piece without a picture (32 x 32, named like the item, e.g. Art/Items/Armour/WornLeatherCap.png)
    /// is made too, but never drops. Put the picture there and run this again: then it does.</summary>
    [MenuItem("Tools/OpenWorld/Build Basic Armour")]
    static void BuildArmour()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Loot] Stop Play first."); return; }
        if (!AssetDatabase.IsValidFolder(ArmourPrefabs.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Items", "Armour");

        foreach (var piece in LootRules.Armour)
        {
            string path = ArmourPrefabs + piece.item + ".prefab";
            bool ready = System.IO.File.Exists(ArmourArt + piece.item + ".png");
            Sprite picture = ready ? ManaStoneBuilder.Slice(ArmourArt, piece.item, 32, 32, new Vector2(0.5f, 0.5f))[0] : null;

            var go = PrefabUtility.LoadPrefabContents(Weapons + "sword_lvl3.prefab"); // same parts as the swords, except Weapon
            go.name = piece.item;
            Object.DestroyImmediate(go.GetComponent<Weapon>());
            go.GetComponent<SpriteRenderer>().sprite = picture;
            go.GetComponent<ItemPickup>().item = new Item
            {
                itemName = piece.item,
                displayName = piece.label,
                icon = picture,
                itemType = "Armour",
                equipSlot = piece.slot,
                grade = piece.grade,
            };
            PrefabUtility.SaveAsPrefabAsset(go, path);
            PrefabUtility.UnloadPrefabContents(go);

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            saved.GetComponent<ItemPickup>().item.worldPrefab = saved;
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssets();
            AddToItemDatabase(piece.item, "Armour", saved);
            Debug.Log($"[Loot] Built {piece.label}" + (ready ? ". It drops now." : $", without a picture: it doesn't drop until {ArmourArt}{piece.item}.png is there and this is run again."));
        }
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
