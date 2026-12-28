using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Nine Days Late: the cap in the boss room (GuardCap), the guard at the gate (CapGuardScene), the boots in Elda's shop
/// (BootsScene), the empty tray (BreadTable) and the doors of the shops in town. Only these are replaced. The big builders call the same methods, so a rebuilt
/// place keeps them. The art is cut by Tools/Redesign/Nine_Days_Late/cut.py. The quest itself: Quests > Build Quests.
/// </summary>
public static class NineDaysBuilder
{
    const string Art = "Assets/_Project/Art/World/", Scenes = "Assets/_Project/Scenes/", Name = "NineDays";

    [MenuItem("Tools/OpenWorld/Ashford/Build Nine Days Late")]
    static void Build()
    {
        MapSorting.InScene(Scenes + "DungeonScene/DGrade.unity", scene => InDungeon(scene.GetRootGameObjects().First(g => g.name == "AshfordStory").transform, In<BossRoom>(scene)));
        MapSorting.InScene(Scenes + "Village.unity", scene =>
        {
            var town = scene.GetRootGameObjects().First(g => g.name == "Ashford").transform;
            InTown(town, town.Find("Story"), In<CrowdNoise>(scene));
            TownBuilder.ShopDoor(town);
        });
        string shop = AssetDatabase.FindAssets("t:Scene " + Town.Shop).Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/" + Town.Shop + ".unity"));
        MapSorting.InScene(shop, scene =>
        {
            var s = In<EldaShopScene>(scene);
            InShop(s, s.pot.transform.parent);
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Nine Days Late built.");
    }

    static T In<T>(UnityEngine.SceneManagement.Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).First();

    static Transform Fresh(Transform parent, string name)
    {
        var old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        return TownBuilder.Group(parent, name);
    }

    static Sprite Load(string name)
    {
        string path = Art + name + ".png";
        var t = new Texture2D(2, 2);
        t.LoadImage(System.IO.File.ReadAllBytes(path));
        EldaArtBuilder.Slice(path, new List<(string, Rect)> { (System.IO.Path.GetFileNameWithoutExtension(path), new Rect(0, 0, t.width, t.height)) }, SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f), ppu: 32);
        Object.DestroyImmediate(t);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }

    static void Target(Transform on, string id, Vector2 offset)
    {
        var t = on.gameObject.AddComponent<QuestTarget>();
        t.id = id;
        t.offset = offset;
    }

    internal static void InDungeon(Transform story, BossRoom room)
    {
        var root = Fresh(story, Name);
        var s = root.gameObject.AddComponent<GuardCap>();
        s.room = room;
        var cap = TownBuilder.Picture(root, "Cap", Load("Ashford/Guard_Cap"), room.floor.center, "Players", 0);
        cap.tag = "Item"; // the minimap leaves items out
        Target(cap.transform, "GuardCap", new Vector2(0f, 0.75f));
        s.cap = cap.gameObject;
        s.cap.SetActive(false);
    }

    internal static void InTown(Transform town, Transform story, CrowdNoise crowd)
    {
        var root = Fresh(story, Name);
        var s = root.gameObject.AddComponent<CapGuardScene>();
        const string Who = "Guard1_Moustache";
        s.guard = town.Find("People/" + Who).GetComponent<GuardIdle>();
        s.turned = TownBuilder.Cells("People/" + Who).Skip(6).Take(3).ToArray(); // rows of 3: down, left, right, up
        s.crowd = crowd;
        Vector2 his = s.guard.transform.position; // the root, cut like the hero's
        s.heStands = his + new Vector2(1.45f, 0f);
        root.position = his;
        Target(root, "CapGuard", new Vector2(0f, 1.35f));

        var old = s.guard.transform.Find("Cap_InHands");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        float size = s.guard.transform.localScale.x;
        s.capInHands = TownBuilder.Picture(s.guard.transform, "Cap_InHands", Load("Ashford/Guard_Cap"), s.guard.transform.position + new Vector3(0.14f, -0.3f, 0f), "Players", 2);
        s.capInHands.transform.localScale = new Vector3(1f / size, 1f / size, 1f);
        s.capInHands.enabled = false;

        var table = town.Find("Things/Bread_Table");
        if (!table.TryGetComponent(out BreadTable bread)) bread = table.gameObject.AddComponent<BreadTable>();
        bread.body = table.GetComponentsInChildren<SpriteRenderer>().First(r => r.sprite != null && r.sprite.name.StartsWith("Bread_Table"));
        bread.empty = Load("Ashford/Bread_Table_Empty");
    }

    internal static void InShop(EldaShopScene shop, Transform counter)
    {
        var root = Fresh(shop.transform, Name);
        var s = root.gameObject.AddComponent<BootsScene>();
        s.shop = shop;
        var old = counter.Find("Boots");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        s.boots = TownBuilder.Picture(counter, "Boots", Load("EldaShop/Boots"), EldaShopBuilder.At(13.188f, 4.6f), "Players", 6);
        s.boots.enabled = false;
    }
}
