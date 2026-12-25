using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Elda Shop: the zone EldaShop, her shop from the inside, from the approved art in
/// Art/World/EldaShop, and parts 5 to 8 of the story in it (AshfordStoryBuilder.PlaceInShop). It also puts the door into town.
/// Safe to run again: it replaces everything in the scene. All numbers are those of Tools/Redesign/Elda_Shop/LAYOUT.md, in tiles,
/// x right and y DOWN from the top left; At() turns them into the world. A position is the foot of the piece.
/// </summary>
public static class EldaShopBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/EldaShop.unity", Art = "Assets/_Project/Art/World/EldaShop/", Places = "Assets/_Project/Resources/WorldPlaces.asset";
    const float W = 20f, H = 11.25f;
    /// <summary>How big people are in here: 1.5 makes a pixel of theirs as big as one of the furniture. Everything about them in this room
    /// goes by it: the hero, Elda, her poses, how far they stand from each other in those, and their speed. In town it is 1.</summary>
    internal const float People = 1.5f;
    const float LightStrength = 2.8f; // the light pictures hold their values divided by this (light.py)
    const string Standing = "Players", Flat = "FrontObjects";

    static readonly (string name, float x, float y)[] Rugs = { ("Rug_Oval", 6.453f, 7.875f), ("Rug", 13.203f, 8.062f) };
    static readonly (string name, float x, float y)[] OnWall =
    {
        ("Cabinet_Boxes", 4.531f, 3.281f), ("Window", 6.672f, 2.844f), ("Cabinet_Stones", 8.812f, 3.281f), ("Panel", 13.188f, 3.438f),
        ("Cabinet_Parcels", 15.75f, 3.281f), ("Chandelier", 10.781f, 1.406f),
    };
    // Sorted with the people. solid: left, top, right, bottom in the room.
    static readonly (string name, float x, float y, Vector4 solid)[] Things =
    {
        ("Safe", 10.781f, 3.531f, new(10.25f, 3.094f, 11.312f, 3.531f)), ("Vase", 8.438f, 9.406f, new(8.031f, 8.469f, 8.844f, 9.406f)),
        ("Case", 3.688f, 6.406f, new(3.281f, 3.844f, 4.094f, 6.406f)), ("Case", 16.312f, 9.062f, new(15.906f, 6.5f, 16.719f, 9.062f)),
        ("Chair", 4.938f, 6.688f, new(4.375f, 5.875f, 5.5f, 6.688f)), ("Chair_2", 7.938f, 6.688f, new(7.375f, 5.875f, 8.5f, 6.688f)),
        ("Table", 6.453f, 7.438f, new(5.719f, 6.875f, 7.156f, 7.438f)),
        ("Plant", 3.797f, 9.375f, new(3.312f, 8.562f, 4.25f, 9.375f)), ("Plant", 12.016f, 9.438f, new(11.531f, 8.625f, 12.469f, 9.438f)),
    };
    static readonly Vector2 CounterFoot = new(13.188f, 5.219f);
    // Its back edge is further down than in the layout (4.094): people of this size got stuck between it and the safe.
    static readonly Vector4 CounterSolid = new(11.094f, 4.4f, 15.281f, 5.219f);
    static readonly (string name, float x, float y)[] Counter = // in this order, the last on top
        { ("Counter_Front", 13.188f, 5.219f), ("Counter_Top", 13.188f, 4.531f), ("Scale", 11.781f, 4.375f), ("Lamp", 14.875f, 4.375f) };

    // To half a pixel: the layout's numbers are rounded, and a hair too little moves a picture by a whole pixel on the screen.
    internal static Vector3 At(float x, float y) => new(Mathf.Round(x * 64f) / 64f, H - Mathf.Round(y * 64f) / 64f);

    [MenuItem("Tools/OpenWorld/Ashford/Build Elda Shop")]
    static void Build()
    {
        Import();
        if (!File.Exists(ScenePath))
        {
            var fresh = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(fresh, ScenePath);
            EditorSceneManager.CloseScene(fresh, true);
        }
        if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        var places = AssetDatabase.LoadAssetAtPath<WorldPlaces>(Places);
        places.rooms = places.rooms.Where(r => r.scene != Town.Shop).Append(new WorldPlaces.Place { scene = Town.Shop, name = "Elda's Shop", stoneFloor = true }).ToArray();
        EditorUtility.SetDirty(places);

        MapSorting.InScene(ScenePath, scene =>
        {
            foreach (var old in scene.GetRootGameObjects()) Object.DestroyImmediate(old);
            var root = new GameObject("EldaShop").transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            Room(root);
        });
        MapSorting.InScene("Assets/_Project/Scenes/Village.unity", scene => TownBuilder.ShopDoor(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] Elda's shop built.");
    }

    static void Room(Transform root)
    {
        var edges = root.gameObject.AddComponent<ZoneLimits>();
        edges.area = new Rect(0f, 0f, W, H); // one view: the camera stands still
        edges.lostThings = At(10f, 7.5f);
        edges.heroSize = People;
        var room = root.gameObject.AddComponent<ShopRoom>();

        var back = TownBuilder.Group(root, "Pictures");
        Pic(back, "Room_Back", At(0f, 0f), "Default", -100);
        foreach (var (name, x, y) in Rugs) Pic(back, name, At(x, y), "Default", -95);
        Pic(back, "Shadows_Room", At(0f, 0f), "Default", -90);
        foreach (var (name, x, y) in OnWall) Pic(back, name, At(x, y), Flat, 0);
        Pic(back, "Room_Front", At(0f, 0f), Standing, 100);
        room.doorClosed = Pic(back, "Door_Closed", At(10f, 10.25f), Standing, 101).gameObject;
        room.doorOpen = Pic(back, "Door_Open", At(10f, 10.25f), Standing, 101).gameObject;
        room.doorOpen.SetActive(false);

        var things = TownBuilder.Group(root, "Things");
        foreach (var (name, x, y, solid) in Things)
            TownBuilder.Stand(things, name, Load(name), At(x, y), FromFoot(solid, new Vector2(x, y)));

        var counter = TownBuilder.Group(things, "Counter");
        counter.position = At(CounterFoot.x, CounterFoot.y);
        counter.gameObject.AddComponent<SortingGroup>().sortingLayerName = Standing;
        TownBuilder.Box(counter.gameObject, FromFoot(CounterSolid, CounterFoot));
        for (int i = 0; i < Counter.Length; i++) Pic(counter, Counter[i].name, At(Counter[i].x, Counter[i].y), Standing, i);

        // The hero's collider reaches 0.75 over his feet at this size: with the back wall solid down to here they stop at 4.03,
        // and he just fits behind the counter.
        var walls = TownBuilder.Group(root, "Walls").gameObject;
        foreach (var (x0, y0, x1, y1) in new[] { (-2f, -2f, W + 2f, 3.27f), (-2f, 3.27f, 3.19f, H + 2f), (16.81f, 3.27f, W + 2f, H + 2f), (3.19f, 9.45f, 16.81f, H + 2f) })
        {
            var box = walls.AddComponent<BoxCollider2D>();
            box.size = new Vector2(x1 - x0, y1 - y0);
            box.offset = At((x0 + x1) / 2f, (y0 + y1) / 2f);
        }

        var lights = TownBuilder.Group(root, "Lights");
        room.day = Glow(lights, "Light_Day");
        room.dayLamp = Glow(lights, "Light_Day_Lamp");
        room.evening = Glow(lights, "Light_Evening");
        room.eveningLamp = Glow(lights, "Light_Evening_Lamp");
        room.night = Glow(lights, "Light_Night");
        room.lamps = new[] { Glow(lights, "Light_Night_1"), Glow(lights, "Light_Night_2"), Glow(lights, "Light_Night_3") };
        room.moon = Glow(lights, "Light_Moon");
        room.window = Glow(lights, "Light_Window");
        foreach (var l in room.lamps.Concat(new[] { room.evening, room.eveningLamp, room.night, room.moon, room.window })) l.intensity = 0f; // the editor shows it by day

        var spawn = TownBuilder.Group(root, "SpawnPoint"); // just inside the door
        spawn.tag = "RespawnPoint";
        spawn.position = At(10f, 8.688f - TownBuilder.HeroRoot * People);
        var door = TownBuilder.Group(root, "Door_Street").gameObject.AddComponent<Door>();
        door.transform.position = At(10f, 9.5f);
        door.zone = "Village";
        door.arriveAt = "Door_EldaShop";
        door.step = new Rect(At(9.5f, 9.5f), new Vector2(1f, 0.3f));
        door.way = Vector2.down;
        door.arriveSpot = spawn.position;
        door.room = room;
        door.opensWith = EldaShopScene.LeftForGate; // she has locked it until she goes herself

        AshfordStoryBuilder.PlaceInShop(root, room, counter);
    }

    static Vector4 FromFoot(Vector4 solid, Vector2 foot) => new(solid.x - foot.x, solid.y - foot.y, solid.z - foot.x, solid.w - foot.y);

    // A light in the shape and colours of a picture. Pictures of light add up.
    static Light2D Glow(Transform parent, string name)
    {
        var light = DungeonBuilder.NewLight(parent, name, At(W / 2f, H / 2f), Color.white, LightStrength, Light2D.LightType.Sprite);
        light.lightCookieSprite = Load(name);
        DungeonBuilder.SetLayers(light, SortingLayer.layers);
        return light;
    }

    /// <summary>The ground shadow under a pose. row = how far the feet are below the top of the picture, in pixels.</summary>
    internal static Transform Shadow(Transform parent, string name, Vector2 at, int row)
    {
        var r = Pic(parent, name, parent.position + (Vector3)at + Vector3.up * (row / 48f), Standing, -1);
        return r.transform;
    }

    static SpriteRenderer Pic(Transform parent, string name, Vector3 at, string layer, int order) => TownBuilder.Picture(parent, name, Load(name), at, layer, order);

    static Sprite Load(string name) => AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png").OfType<Sprite>().First();

    // ------------------------------------------------------------ art

    static void Import()
    {
        foreach (var path in Directory.GetFiles(Art, "*.png").Select(p => p.Replace('\\', '/')))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            bool light = name.StartsWith("Light_"), shadow = name.StartsWith("Shadow_"), whole = name is "Room_Back" or "Room_Front" or "Shadows_Room";
            var (align, pivot) = light ? (SpriteAlignment.Center, new Vector2(0.5f, 0.5f)) : whole ? (SpriteAlignment.TopLeft, new Vector2(0f, 1f))
                : shadow ? (SpriteAlignment.TopCenter, new Vector2(0.5f, 1f)) : (SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            if (name.StartsWith("Blanket")) continue; // cut like the lying hero, by PlaceInShop
            var size = Size(path);
            EldaArtBuilder.Slice(path, new() { (name, new Rect(0, 0, size.x, size.y)) }, align, pivot, ppu: light ? 8 : shadow ? 48 : 32);
            if (!light) continue;
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.filterMode = FilterMode.Bilinear; // soft, not pixels
            ti.SaveAndReimport();
        }
    }

    /// <summary>Cuts a sheet into equal cells at 48 pixels a tile and gives them back, row by row from the top.</summary>
    internal static Sprite[] Grid(string path, int columns, int rows, Vector2 pivot)
    {
        var size = Size(path);
        int w = size.x / columns, h = size.y / rows;
        string name = Path.GetFileNameWithoutExtension(path);
        var cells = Enumerable.Range(0, columns * rows).Select(i => ($"{name}_{i:00}", new Rect(i % columns * w, size.y - (i / columns + 1) * h, w, h))).ToList();
        EldaArtBuilder.Slice(path, cells, SpriteAlignment.Custom, pivot, ppu: 48);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }

    static Vector2Int Size(string path)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(path));
        var size = new Vector2Int(t.width, t.height);
        Object.DestroyImmediate(t);
        return size;
    }
}
