using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Armour Shop: the zone ArmourShop, Bertram's shop from the inside, from the approved art in
/// Art/World/ArmourShop and Art/Npc/Bertram, and its door in town. Safe to run again: it replaces everything in the scene.
/// All numbers are those of Tools/Redesign/Armour_Shop/BRIEF.md, in tiles, x right and y DOWN from the top left, a position is the foot
/// of the piece. Made like <see cref="EldaShopBuilder"/>, whose At() turns them into the world.
/// </summary>
public static class ArmourShopBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/ArmourShop.unity", Art = "Assets/_Project/Art/World/ArmourShop/", Man = "Assets/_Project/Art/Npc/Bertram/";
    internal const string Face = Man + "Bertram_Portrait.png";
    const float W = 20f, H = 11.25f, People = EldaShopBuilder.People;
    const string Standing = "Players", Flat = "FrontObjects";

    static readonly (string name, float x, float y)[] OnWall =
        { ("Cabinet", 6.375f, 3.469f), ("Swords", 10f, 2.969f), ("Lamp", 8f, 2.25f), ("Lamp", 12.062f, 2.25f), ("Window", 13.625f, 2.969f) };
    // Sorted with the people. solid: left, top, right, bottom in the room.
    static readonly (string name, float x, float y, Vector4 solid)[] Things =
    {
        ("Suit", 5.812f, 5.5f, new(5.438f, 4.25f, 6.188f, 5.5f)), ("Vest", 5.812f, 8f, new(5.438f, 6.75f, 6.188f, 8f)),
        ("Mirror", 14.312f, 5.5f, new(13.875f, 4.375f, 14.75f, 5.5f)), ("Stool", 14.062f, 6.438f, new(13.531f, 5.938f, 14.594f, 6.438f)),
        ("Rack", 14.125f, 8.812f, new(13.5f, 7.562f, 14.75f, 8.812f)),
    };
    static readonly Vector2 CounterFoot = new(10f, 5.219f), Talk = new(10f, 6.156f), Bertram = new(10f, 4.094f);
    static readonly Vector4 CounterSolid = new(8.125f, 4.094f, 11.875f, 5.219f);
    static readonly (string name, float x, float y)[] Counter = { ("Counter", 10f, 5.219f), ("Ledger", 10.812f, 4.469f), ("Dagger", 9f, 4.594f) };

    // The approved pictures multiply the art in sRGB, Unity in linear colours. So these are the brief's lights, fitted to the pictures in linear
    // colours: red, green, blue by day and in the evening. Reach in tiles.
    const float Falloff = 0.3f;
    static readonly (string name, float x, float y, float reach, Vector3 day, Vector3 evening)[] Lights =
    {
        ("Lamp_Left", 8.062f, 1.562f, 3.2f, new(0.674f, 0.574f, 0.392f), new(1.254f, 0.896f, 0.638f)),
        ("Lamp_Right", 12.125f, 1.562f, 3.2f, new(0.674f, 0.574f, 0.392f), new(1.254f, 0.896f, 0.638f)),
        ("Middle", 10f, 5.938f, 6f, new(0.328f, 0.282f, 0.192f), new(0.563f, 0.408f, 0.306f)),
        ("Side_Left", 6.25f, 5.938f, 4.5f, new(0.212f, 0.186f, 0.124f), new(0.328f, 0.242f, 0.19f)),
        ("Side_Right", 13.75f, 6.25f, 4.5f, new(0.212f, 0.186f, 0.124f), new(0.328f, 0.242f, 0.19f)),
    };
    static readonly Vector3 RoomDay = new(0.852f, 0.832f, 0.852f), RoomEvening = new(0.218f, 0.208f, 0.401f), Sun = new(0.32f, 0.29f, 0.22f);
    // Smaller than in the brief: its soft edge reaches out from here.
    static readonly Vector2[] SunPatch = { new(12.85f, 3.55f), new(13.95f, 3.55f), new(12.95f, 7.2f), new(11.25f, 7.2f) };

    static Vector3 At(float x, float y) => EldaShopBuilder.At(x, y);
    static Vector3 At(Vector2 v) => At(v.x, v.y);

    [MenuItem("Tools/OpenWorld/Ashford/Build Armour Shop")]
    static void Build()
    {
        Import();
        EldaArtBuilder.RefreshTalkFaces();
        if (!File.Exists(ScenePath))
        {
            var fresh = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(fresh, ScenePath);
            EditorSceneManager.CloseScene(fresh, true);
        }
        if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();

        MapSorting.InScene(ScenePath, scene =>
        {
            foreach (var old in scene.GetRootGameObjects()) Object.DestroyImmediate(old);
            var root = new GameObject("ArmourShop").transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            Room(root);
        });
        MapSorting.InScene("Assets/_Project/Scenes/Village.unity", scene => TownBuilder.ShopDoor(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] The armour shop built.");
    }

    static void Room(Transform root)
    {
        var edges = root.gameObject.AddComponent<ZoneLimits>();
        edges.area = new Rect(0f, 0f, W, H); // one view: the camera stands still
        edges.lostThings = At(10f, 7.5f);
        edges.heroSize = People;
        var room = root.gameObject.AddComponent<ArmourShop>();

        var back = TownBuilder.Group(root, "Pictures");
        Pic(back, "Room_Back", At(0f, 0f), "Default", -100);
        Pic(back, "Rug", At(10f, 8.188f), "Default", -95);
        Pic(back, "Shadows_Room", At(0f, 0f), "Default", -90);
        foreach (var (name, x, y) in OnWall) Pic(back, name, At(x, y), Flat, 0);
        Pic(back, "Room_Front", At(0f, 0f), Standing, 100);
        room.doorClosed = Pic(back, "Door_Closed", At(10f, 10f), Standing, 101).gameObject;
        room.doorOpen = Pic(back, "Door_Open", At(10f, 10f), Standing, 101).gameObject;
        room.doorOpen.SetActive(false);

        var things = TownBuilder.Group(root, "Things");
        foreach (var (name, x, y, solid) in Things)
            TownBuilder.Stand(things, name, Load(Art + name), At(x, y), FromFoot(solid, new Vector2(x, y)));
        var counter = TownBuilder.Group(things, "Counter");
        counter.position = At(CounterFoot);
        counter.gameObject.AddComponent<SortingGroup>().sortingLayerName = Standing;
        TownBuilder.Box(counter.gameObject, FromFoot(CounterSolid, CounterFoot));
        for (int i = 0; i < Counter.Length; i++) Pic(counter, Counter[i].name, At(Counter[i].x, Counter[i].y), Standing, i);

        // The hero's collider reaches 0.75 over his feet at this size, so they stop at 3.78 under the back wall and at 9.19 at the front.
        var walls = TownBuilder.Group(root, "Walls").gameObject;
        foreach (var (x0, y0, x1, y1) in new[] { (-2f, -2f, W + 2f, 3.03f), (-2f, 3.03f, 5f, H + 2f), (15f, 3.03f, W + 2f, H + 2f), (5f, 9.2f, 15f, H + 2f) })
        {
            var box = walls.AddComponent<BoxCollider2D>();
            box.size = new Vector2(x1 - x0, y1 - y0);
            box.offset = At((x0 + x1) / 2f, (y0 + y1) / 2f);
        }

        Merchant(root);
        Light(TownBuilder.Group(root, "Lights"), room);

        var spawn = TownBuilder.Group(root, "SpawnPoint"); // just inside the door
        spawn.tag = "RespawnPoint";
        spawn.position = At(10f, 8.5f - TownBuilder.HeroRoot * People);
        var door = TownBuilder.Group(root, "Door_Street").gameObject.AddComponent<Door>();
        door.transform.position = At(10f, 9.2f);
        door.zone = "Village";
        door.arriveAt = "Door_" + Town.ArmourShop;
        door.step = new Rect(At(9.5f, 9.25f), new Vector2(1f, 0.35f));
        door.way = Vector2.down;
        door.arriveSpot = spawn.position;
        door.room = room;
    }

    static void Merchant(Transform root)
    {
        var cells = AssetDatabase.LoadAllAssetsAtPath(Man + "Bertram.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
        var man = TownBuilder.Stand(root, "Bertram", cells[0], At(Bertram), new(-0.3f, -0.3f, 0.3f, 0f));
        man.localScale = new Vector3(People, People, 1f);
        var idle = man.gameObject.AddComponent<GuardIdle>();
        idle.body = man.Find("Sprite").GetComponent<SpriteRenderer>();
        (idle.stand, idle.breath, idle.blink) = (cells[0], cells[1], cells[2]);

        // From in front of the counter, or from beside him behind it.
        var trade = man.gameObject.AddComponent<TownMerchant>();
        trade.merchant = Trade.Bertram.name;
        Vector2 his = At(Bertram), hero = At(Talk);
        trade.Set(Rect.MinMaxRect(his.x - 1.2f, hero.y - 0.3f, his.x + 1.2f, his.y + 1f), hero, his, People);
        // Said once (Talks/Bertram/Bertram_1.txt); from then on the window opens directly.
        trade.talkId = "Bertram_1_Hello";
        trade.greeted = "Bertram_Greeted";
    }

    static void Light(Transform parent, ArmourShop room)
    {
        ArmourShop.Lamp Lamp(Light2D light, Vector3 day, Vector3 evening)
        {
            DungeonBuilder.SetLayers(light, SortingLayer.layers);
            ArmourShop.Set(light, day); // the editor shows it by day
            return new ArmourShop.Lamp { light = light, day = day, evening = evening };
        }

        var sun = DungeonBuilder.NewLight(parent, "Sun", Vector2.zero, Color.white, 1f, Light2D.LightType.Freeform);
        sun.SetShapePath(SunPatch.Select(p => At(p)).ToArray());
        sun.shapeLightFalloffSize = 0.6f;
        var all = Lights.Select(l =>
        {
            var light = DungeonBuilder.NewLight(parent, l.name, At(l.x, l.y), Color.white, 1f, Light2D.LightType.Point);
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = l.reach;
            light.falloffIntensity = Falloff;
            return Lamp(light, l.day, l.evening);
        }).ToList();
        all.Add(Lamp(DungeonBuilder.NewLight(parent, "Room", At(W / 2f, H / 2f), Color.white, 1f, Light2D.LightType.Global), RoomDay, RoomEvening));
        all.Add(Lamp(sun, Sun, Vector3.zero));
        room.lamps = all.ToArray();
    }

    static Vector4 FromFoot(Vector4 solid, Vector2 foot) => new(solid.x - foot.x, solid.y - foot.y, solid.z - foot.x, solid.w - foot.y);

    static SpriteRenderer Pic(Transform parent, string name, Vector3 at, string layer, int order) => TownBuilder.Picture(parent, name, Load(Art + name), at, layer, order);

    static Sprite Load(string path) => AssetDatabase.LoadAllAssetsAtPath(path + ".png").OfType<Sprite>().First();

    // ------------------------------------------------------------ art

    /// <summary>His face in the trade window and in his talk. He has only this one.</summary>
    internal static Sprite Portrait()
    {
        EldaArtBuilder.Slice(Face, new() { ("Bertram_calm", new Rect(0, 0, 576, 576)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f), smooth: true, maxSize: 2048);
        return Load(Man + "Bertram_Portrait");
    }

    static void Import()
    {
        foreach (var path in Directory.GetFiles(Art, "*.png").Select(p => p.Replace('\\', '/')))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            bool whole = name is "Room_Back" or "Room_Front" or "Shadows_Room";
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            EldaArtBuilder.Slice(path, new() { (name, new Rect(0, 0, t.width, t.height)) }, whole ? SpriteAlignment.TopLeft : SpriteAlignment.BottomCenter,
                whole ? new Vector2(0f, 1f) : new Vector2(0.5f, 0f));
            Object.DestroyImmediate(t);
        }
        Portrait();
        EldaShopBuilder.Grid(Man + "Bertram.png", 3, 1, new Vector2(0.5f, 20f / 96f));
    }
}
