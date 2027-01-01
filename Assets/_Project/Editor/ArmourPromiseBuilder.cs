using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Armour Promise (card 102): Elda's vest, trousers and cape as items, the cape's slot in the bag window, the wide portraits,
/// and the scene in her shop (ArmourPromiseScene). Pictures: Tools/Redesign/Hero_Cape/armour. His new look: Build Hero Outfits. Safe to run again.
/// </summary>
public static class ArmourPromiseBuilder
{
    const string From = "Tools/Redesign/Hero_Cape/armour/", Shop = "Assets/_Project/Art/World/EldaShop/", Icons = "Assets/_Project/Art/Items/Armour/",
        Items = "Assets/_Project/Resources/Items/Armour/", Hints = "Assets/_Project/Art/UI/LiteUI/Hints/", DreamTo = "Assets/_Project/Art/World/Dream/Dream_Hood.png";

    static readonly (string item, string name, string icon, EquipSlot slot, float less)[] Pieces =
    {
        ("TravellersVest", "Traveller's Vest", "Icon_Vest", EquipSlot.Chest, 7f),
        ("TravellersTrousers", "Traveller's Trousers", "Icon_Trousers", EquipSlot.Legs, 5f),
        ("TravellersCape", "Traveller's Cape", "Icon_Cape", EquipSlot.Cape, 2f),
    };

    [MenuItem("Tools/OpenWorld/Ashford/Build Armour Promise")]
    static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DreamTo));
        File.Copy(From + "Armour_On_Counter.png", Shop + "Armour_On_Counter.png", true);
        File.Copy(From + "Dream_Hood.png", DreamTo, true);
        File.Copy(From + "hint_cape.png", Hints + "hint_cape.png", true);
        AssetDatabase.Refresh();
        EldaArtBuilder.Slice(Shop + "Armour_On_Counter.png", new() { ("Armour_On_Counter", new Rect(0, 0, 55, 15)) }, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
        EldaArtBuilder.Slice(DreamTo, Enumerable.Range(0, 24).Select(i => ($"Dream_Hood_{i:00}", new Rect(i % 6 * 320, (3 - i / 6) * 180, 320, 180))).ToList(), SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        RankBuilder.Quest();
        RankBuilder.ListenPoints(ArmourPromiseScene.Counts, "Listened to her at the counter");
        foreach (var piece in Pieces) MakeItem(piece);
        EldaArtBuilder.BuildWideFaces();
        MapSorting.InScene("Assets/_Project/Scenes/UI.unity", scene =>
        {
            var worn = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EquipmentManager>(true)).First();
            InventoryUIBuilder.CapeSlot(worn.equipment);
        });
        MapSorting.InScene("Assets/_Project/Scenes/EldaShop.unity", scene =>
            InShop(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EldaShopScene>(true)).First().transform.parent));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Armour promise built.");
    }

    static void MakeItem((string item, string name, string icon, EquipSlot slot, float less) piece)
    {
        string art = Icons + piece.item + ".png";
        File.Copy(From + piece.icon + ".png", art, true);
        EldaArtBuilder.Slice(art, new List<(string, Rect)> { (piece.item, new Rect(0, 0, 36, 36)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        var made = PrefabUtility.LoadPrefabContents(Items + "WornLeatherVest.prefab");
        made.name = piece.item;
        Item item = made.GetComponent<ItemPickup>().item;
        (item.itemName, item.displayName, item.equipSlot, item.grade, item.lessDamage, item.gift) = (piece.item, piece.name, piece.slot, Grade.E, piece.less, true);
        item.icon = made.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAllAssetsAtPath(art).OfType<Sprite>().First();
        PrefabUtility.SaveAsPrefabAsset(made, Items + piece.item + ".prefab");
        PrefabUtility.UnloadPrefabContents(made);
    }

    internal static void InShop(Transform shop)
    {
        var dream = AssetDatabase.LoadAllAssetsAtPath(DreamTo).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
        if (dream.Length == 0) return; // not built yet
        var counter = shop.Find("Things/Counter");
        foreach (var old in new[] { shop.Find("ArmourPromise"), counter.Find("Armour") }) if (old != null) Object.DestroyImmediate(old.gameObject);
        var story = shop.GetComponentInChildren<EldaShopScene>(true);
        var scene = TownBuilder.Group(shop, "ArmourPromise").gameObject.AddComponent<ArmourPromiseScene>();
        scene.shop = story;
        var picture = AssetDatabase.LoadAllAssetsAtPath(Shop + "Armour_On_Counter.png").OfType<Sprite>().First();
        scene.pieces = TownBuilder.Picture(counter, "Armour", picture, EldaShopBuilder.At(13.6f, 4.72f), "Players", 6);
        scene.pieces.enabled = false;
        scene.dream = dream;
        scene.atDoor = story.street.arriveSpot;
        scene.outside = story.street.arriveSpot + Vector2.down * 0.45f;
    }
}
