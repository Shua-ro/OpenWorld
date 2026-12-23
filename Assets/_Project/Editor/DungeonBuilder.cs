using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > World Kit > 10. Build First Dungeon
/// Builds the DGrade scene from the room list below: floor, walls, collision, torches, slimes, chest, potions and the boss (BossBuilder).
/// The walls draw themselves around the rooms: to change the layout, edit Rooms / Doors and build again.
/// It replaces World, DungeonProps, DungeonThings and DungeonLights in that scene; anything else you put there stays.
/// Also makes the Chest, HealthPotion and FloatingText prefabs, and adds the altar and the camp chest to the forest road.
/// </summary>
public static class DungeonBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/DungeonScene/DGrade.unity";
    const string Tiles = "Assets/_Project/Art/Tiles/Dungeon/shi/free D_";
    const string Kit = "Assets/_Project/Tiles/WorldKit";
    const string ChestPath = "Assets/_Project/Prefabs/Chest.prefab";
    const string PotionPath = "Assets/_Project/Prefabs/Items/HealthPotion.prefab";
    const string TextPath = "Assets/_Project/Resources/FloatingText.prefab";
    const string PotionArt = "Assets/_Project/Art/Items/HealthPotion.png";
    const string PotionName = "Health Potion";

    // Floor cells, both corners included. y goes up.
    static readonly RectInt[] Rooms =
    {
        Area(15, 0, 24, 6),    // entrance
        Area(13, 9, 26, 17),   // hall
        Area(5, 10, 11, 15),   // store
        Area(28, 10, 35, 15),  // treasure
        Area(16, 20, 23, 24),  // safe room
        Area(11, 27, 28, 36),  // boss room
    };
    // Above a doorway in a side wall there must be room for a wall 2 tiles high.
    static readonly RectInt[] Doors =
    {
        Area(19, 7, 20, 8), Area(12, 12, 12, 13), Area(27, 12, 27, 13), Area(22, 18, 23, 19), Area(19, 25, 20, 26),
    };

    static readonly Color StoneLight = new Color(0.60f, 0.58f, 0.66f), ThingLight = new Color(0.88f, 0.86f, 0.92f);
    static readonly Color Torchlight = new Color(1f, 0.62f, 0.34f), AltarLight = new Color(0.35f, 0.8f, 0.9f);
    static readonly Color DimProp = new Color(0.7f, 0.68f, 0.74f); // stone props share the hero's brighter light

    static RectInt Area(int x0, int y0, int x1, int y1) => new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);

    [MenuItem("Tools/OpenWorld/World Kit/10. Build First Dungeon")]
    static void BuildFromMenu()
    {
        if (!EditorUtility.DisplayDialog("First dungeon", "Rebuild the dungeon scene?\n\nHand-made changes to its tiles, props, enemies and lights are replaced.", "Rebuild", "Cancel")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    /// <summary>Opens the dungeon scene, rebuilds it and saves it.</summary>
    internal static void Build()
    {
        BuildPrefabs();
        AddToItemDatabase();

        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var old in scene.GetRootGameObjects())
            if (old.name is "Grid" or "World" or "DungeonProps" or "DungeonThings" or "DungeonLights" or "Global Light 2D") Object.DestroyImmediate(old);

        BuildWalls();
        BuildProps(new GameObject("DungeonProps").transform);
        BuildThings(new GameObject("DungeonThings").transform);
        BuildLights(new GameObject("DungeonLights").transform);

        var spawn = scene.GetRootGameObjects().FirstOrDefault(g => g.CompareTag("RespawnPoint"));
        if (spawn == null) spawn = new GameObject("SpawnPoint") { tag = "RespawnPoint" };
        spawn.transform.position = new Vector3(20f, 4.2f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene); // this also bakes its minimap
        Debug.Log("[Dungeon] Built.");
    }

    // ------------------------------------------------------------ floor and walls

    static void BuildWalls()
    {
        var world = new GameObject("World", typeof(Grid)).transform;
        Tilemap ground = Layer(world, "Ground", -100), walls = Layer(world, "Walls", -80), edges = Layer(world, "WallEdges", -79);
        Layer(world, "GroundDetail", -90);
        Layer(world, "Above", 100);
        Tilemap collision = Layer(world, "Collision", 1000);
        collision.color = new Color(1f, 1f, 1f, 0.5f);
        collision.gameObject.AddComponent<HideInPlay>();
        collision.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

        var floor = new HashSet<Vector2Int>();
        foreach (var area in Rooms.Concat(Doors)) foreach (var p in area.allPositionsWithin) floor.Add(p);
        var low = new HashSet<Vector2Int>(floor.Select(p => p + Vector2Int.up).Where(p => !floor.Contains(p)));                      // brick, on the floor
        var high = new HashSet<Vector2Int>(low.Select(p => p + Vector2Int.up).Where(p => !floor.Contains(p) && !low.Contains(p)));    // brick with the wall's top edge
        bool Floor(int x, int y) => floor.Contains(new Vector2Int(x, y));
        bool Open(int x, int y) { var p = new Vector2Int(x, y); return floor.Contains(p) || low.Contains(p) || high.Contains(p); }

        foreach (var p in floor) ground.SetTile((Vector3Int)p, FloorTile(p));

        var around = new HashSet<Vector2Int>();
        foreach (var p in floor.Concat(low).Concat(high))
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) around.Add(p + new Vector2Int(dx, dy));
        around.ExceptWith(floor);

        var blocker = WorldKit.BlockerTile();
        foreach (var p in around)
        {
            int x = p.x, y = p.y, third = 1 + (x % 3 + 3) % 3;
            bool left = Floor(x - 1, y), right = Floor(x + 1, y), above = Floor(x, y + 1);
            var draw = new List<(int col, int row)>(); // tiles in the sheet, bottom one first
            if (low.Contains(p) || high.Contains(p))
            {
                bool top = high.Contains(p);
                if (above || left || right) ground.SetTile((Vector3Int)p, FloorTile(p)); // the floor shows behind the wall's edge and corners
                if (top && !above) // a narrower room above: its side runs down to this wall's edge
                {
                    if (Floor(x + 1, y + 1)) draw.Add((0, 1));
                    if (Floor(x - 1, y + 1)) draw.Add((4, 1));
                }
                if (top && left && right && !above) Dark(world, new Vector2(x + 0.5f, y + 27f / 32f), new Vector2(8f, 10f) / 32f, -78);
                draw.Add(left && right ? (5, top ? 7 : 8) : right ? (1, top ? 11 : 12) : left ? (3, top ? 11 : 12) : (third, top ? 0 : 1));
            }
            else
            {
                bool openLeft = Open(x - 1, y), openRight = Open(x + 1, y);
                if (openLeft && openRight && above)
                {
                    draw.Add((5, 5));
                    Dark(world, new Vector2(x + 0.5f, y + 7f / 32f), new Vector2(8f, 14f) / 32f, -78);
                }
                else
                {
                    if (above) draw.Add((third, 4));
                    else
                    {
                        if (Floor(x + 1, y + 1) && !openRight) draw.Add((0, 4));
                        if (Floor(x - 1, y + 1) && !openLeft) draw.Add((4, 4));
                    }
                    if (openRight) draw.Add((0, Open(x + 1, y + 1) || Open(x, y + 1) ? 1 : 0));
                    if (openLeft) draw.Add((4, Open(x - 1, y + 1) || Open(x, y + 1) ? 1 : 0));
                }
            }
            if (draw.Count > 0) walls.SetTile((Vector3Int)p, Sheet(draw[0]));
            if (draw.Count > 1) edges.SetTile((Vector3Int)p, Sheet(draw[1]));
            if (draw.Count > 2) Debug.LogWarning($"[Dungeon] Three wall pieces meet at {p}: one isn't drawn.");
            collision.SetTile((Vector3Int)p, blocker);
        }

        // The scene stores the finished collision shape, so it must be up to date before saving.
        // The colliders are added after the tiles: added before, the first tiles were left out of the shape.
        var solid = collision.gameObject.AddComponent<TilemapCollider2D>();
        var shape = collision.gameObject.AddComponent<CompositeCollider2D>();
        solid.compositeOperation = Collider2D.CompositeOperation.Merge;
        solid.ProcessTilemapChanges();
        shape.GenerateGeometry();
        Physics2D.SyncTransforms();
        int holes = 0;
        foreach (var p in floor)
            foreach (var side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (!floor.Contains(p + side) && !Physics2D.Linecast(p + Vector2.one / 2f, p + side + Vector2.one / 2f)) holes++;
        if (holes > 0) Debug.LogError($"[Dungeon] The collision has {holes} holes.");

        // Black behind everything, not touched by torchlight.
        Dark(world, new Vector2(20f, 19f), new Vector2(120f, 100f), -200);
    }

    static void Dark(Transform world, Vector2 at, Vector2 size, int order)
    {
        var back = new GameObject("Darkness").AddComponent<SpriteRenderer>();
        back.transform.SetParent(world, false);
        back.transform.position = at;
        back.transform.localScale = new Vector3(size.x, size.y, 1f);
        back.sprite = WhiteSprite();
        back.color = new Color32(12, 9, 16, 255);
        back.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        back.sortingOrder = order;
    }

    static Tilemap Layer(Transform world, string name, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(world, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    static TileBase FloorTile(Vector2Int p) => Sheet((1 + (p.x % 3 + 3) % 3, p.y % 2 == 0 ? 3 : 2));

    static readonly Dictionary<(int, int), TileBase> sheet = new();

    /// <summary>The tile asset at this column and row (from the top) of "free D.png".</summary>
    static TileBase Sheet((int col, int row) at)
    {
        if (sheet.TryGetValue(at, out var tile) && tile != null) return tile;
        Sprite sprite = SheetSprite(at.col, at.row);
        tile = sprite == null ? null : AssetDatabase.LoadAssetAtPath<TileBase>(Tiles + sprite.name.Substring("free D_".Length) + ".asset");
        if (tile == null) Debug.LogError($"[Dungeon] No tile at column {at.col}, row {at.row} of free D.png.");
        return sheet[at] = tile;
    }

    static Sprite SheetSprite(int col, int row) => AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tiles/Dungeon/free D.png").OfType<Sprite>()
        .FirstOrDefault(s => (int)s.rect.x == col * 32 && (int)s.rect.y == 448 - 32 - row * 32);

    // ------------------------------------------------------------ what stands in the rooms

    static void BuildProps(Transform parent)
    {
        Sprite torch = SheetSprite(10, 8), banner = SheetSprite(10, 7), barrel = SheetSprite(10, 6), pot = SheetSprite(8, 7),
               skull = SheetSprite(9, 7), bone = SheetSprite(9, 6), pillar = SheetSprite(7, 8);

        foreach (var at in Torches) Flat(parent, "Torch", torch, at + new Vector2(0f, 0.4f), -60);
        foreach (var at in new Vector2[] { new(18.4f, 25.9f), new(21.6f, 25.9f), new(15.2f, 37.9f), new(24.8f, 37.9f) }) Flat(parent, "Banner", banner, at, -60);
        foreach (var at in new Vector2[] { new(22.6f, 24.2f), new(12f, 28.7f) }) Flat(parent, "Skull", skull, at, -60);
        foreach (var at in new Vector2[] { new(22f, 20.8f), new(27.5f, 36f) }) Flat(parent, "Bone", bone, at, -60);

        foreach (var at in new Vector2[] { new(15, 11), new(25, 11), new(15, 15), new(25, 15) }) // none in the boss room: it rushes from wall to wall
            Solid(parent, "Pillar", pillar, at, new Vector2(0.95f, 0.45f), DimProp);
        foreach (var at in new Vector2[] { new(5.6f, 15.1f), new(6.5f, 15.2f), new(5.6f, 14.2f) }) Solid(parent, "Barrel", barrel, at, new Vector2(0.45f, 0.3f), DimProp);
        Solid(parent, "Pot", pot, new Vector2(7.5f, 15.3f), new Vector2(0.4f, 0.25f), DimProp);
    }

    // The wall behind each torch starts 2 tiles above the floor's top row.
    static readonly Vector2[] Torches =
    {
        new(17.5f, 7.8f), new(22.5f, 7.8f), new(15.5f, 18.8f), new(20.5f, 18.8f), new(25.5f, 18.8f), new(8.5f, 16.8f),
        new(30.5f, 16.8f), new(33.5f, 16.8f), new(17.5f, 25.8f), new(22.5f, 25.8f),
        new(13.5f, 37.8f), new(17f, 37.8f), new(23f, 37.8f), new(26.5f, 37.8f),
    };

    static void Flat(Transform parent, string name, Sprite sprite, Vector2 at, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.position = at;
        r.sprite = sprite;
        r.sortingOrder = order;
    }

    // The root sits at the prop's feet, so the hero walks behind and in front of it.
    static void Solid(Transform parent, string name, Sprite sprite, Vector2 feet, Vector2 collider, Color tint)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = feet;
        Standing(root, sprite).color = tint;
        var box = root.AddComponent<BoxCollider2D>();
        box.size = collider;
        box.offset = new Vector2(0f, collider.y / 2f);
    }

    /// <summary>A sprite standing on this object's position, sorted by it.</summary>
    static SpriteRenderer Standing(GameObject root, Sprite sprite)
    {
        var group = root.AddComponent<SortingGroup>();
        group.sortingLayerName = "Players";
        var r = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        r.transform.SetParent(root.transform, false);
        r.transform.localPosition = new Vector3(-sprite.bounds.center.x, -Bottom(sprite), 0f);
        r.sprite = sprite;
        r.sortingLayerName = "Players";
        return r;
    }

    // Barrel (57) and pot (62) have empty space under the picture: stand on the picture itself.
    static float Bottom(Sprite sprite)
    {
        float gap = sprite.name switch { "free D_57" => 3f / 32f, "free D_62" => 7f / 32f, _ => 0f };
        return sprite.bounds.min.y + gap;
    }

    static void BuildThings(Transform parent)
    {
        WaypointBuilder.Place(parent, "Waypoint_ToRoad", new Vector3(20f, 2.25f), "the forest road", "WorldMap", "Waypoint_ToDungeon");
        PlaceChest(parent, new Vector2(32f, 14.8f), "Dungeon1", "Assets/_Project/Prefabs/Items/Weapons/sword_lvl2.prefab");
        foreach (var at in new Vector2[] { new(6.6f, 11.8f), new(17f, 23.8f) }) Put(parent, PotionPath, at);
        foreach (var at in new Vector2[] { new(17, 13.3f), new(23, 14.3f), new(20, 14.3f), new(8.5f, 13.3f), new(32, 12.8f), new(33.5f, 12.3f) })
            Put(parent, "Assets/_Project/Prefabs/Enemy/slime.prefab", at);
        RectInt boss = Rooms[^1];
        BossBuilder.Place(parent, new Rect(boss.x, boss.y, boss.width, boss.height), new Vector2(20f, boss.y));
    }

    static GameObject Put(Transform parent, string prefab, Vector2 at)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), parent);
        go.transform.position = at;
        return go;
    }

    static void PlaceChest(Transform parent, Vector2 feet, string id, string itemPrefab)
    {
        var go = Put(parent, ChestPath, feet);
        go.name = "Chest_" + id;
        var chest = go.GetComponent<Chest>();
        chest.onceId = id;
        chest.itemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(itemPrefab);
    }

    // ------------------------------------------------------------ light

    static void BuildLights(Transform parent)
    {
        // Stone is dim; the hero, enemies and items get more light so they stand out from it.
        string[] stone = { "Default", "Ground", "Ground2" };
        Global(parent, "Stone light", StoneLight, SortingLayer.layers.Where(l => stone.Contains(l.name)));
        Global(parent, "Things light", ThingLight, SortingLayer.layers.Where(l => !stone.Contains(l.name)));
        foreach (var at in Torches) Point(parent, "Torchlight", at + new Vector2(0f, 0.3f), Torchlight, 0.8f, 5f);
        Point(parent, "Altar light", new Vector2(20f, 2.25f), AltarLight, 0.55f, 4.5f);
    }

    static void Global(Transform parent, string name, Color color, IEnumerable<SortingLayer> layers)
    {
        var light = NewLight(parent, name, Vector2.zero, color, 1f, Light2D.LightType.Global);
        SetLayers(light, layers);
    }

    static void Point(Transform parent, string name, Vector2 at, Color color, float intensity, float radius)
    {
        var light = NewLight(parent, name, at, color, intensity, Light2D.LightType.Point);
        light.pointLightInnerRadius = 0f;
        light.pointLightOuterRadius = radius;
        light.falloffIntensity = 0.6f;
        SetLayers(light, SortingLayer.layers);
    }

    internal static Light2D NewLight(Transform parent, string name, Vector2 at, Color color, float intensity, Light2D.LightType type)
    {
        var light = new GameObject(name).AddComponent<Light2D>();
        light.transform.SetParent(parent, false);
        light.transform.position = at;
        light.lightType = type;
        light.color = color;
        light.intensity = intensity;
        return light;
    }

    internal static void SetLayers(Light2D light, IEnumerable<SortingLayer> layers)
    {
        var ids = layers.Select(l => l.id).ToArray();
        var data = new SerializedObject(light);
        var list = data.FindProperty("m_ApplyToSortingLayers");
        list.arraySize = ids.Length;
        for (int i = 0; i < ids.Length; i++) list.GetArrayElementAtIndex(i).intValue = ids[i];
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------ the forest road

    /// <summary>Where the hero stands after leaving the dungeon: the side road, before the rockslide. The altar that stood here
    /// was removed; the dungeon will open from Ashford later. The spot stays for leaving the dungeon and for older saves.</summary>
    internal static void RoadArrival(Transform parent) =>
        WaypointBuilder.Place(parent, "Waypoint_ToDungeon", new Vector3(28f, -30f), "the dungeon", "DGrade", "Waypoint_ToRoad", arrivalOnly: true);

    /// <summary>The spot to arrive on from the dungeon, and the camp's chest, which was only decoration.
    /// parent = WorldProps/Route. RouteBuilder calls this too, so rebuilding the road keeps them.</summary>
    internal static void AddToForest(Transform parent)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ChestPath) == null) BuildPrefabs();
        RoadArrival(parent);

        foreach (string name in new[] { "TX Props_1", "Chest_Camp" })
        {
            Transform old = parent.Find(name);
            if (old == null) continue;
            Vector3 at = old.position;
            Object.DestroyImmediate(old.gameObject);
            PlaceChest(parent, at, "Camp", PotionPath);
            return;
        }
        Debug.LogWarning("[Dungeon] No chest found at the forest camp.");
    }

    // ------------------------------------------------------------ prefabs

    static void BuildPrefabs()
    {
        BuildFloatingText();
        BuildPotion();
        BuildChest();
        AssetDatabase.SaveAssets();
    }

    static TextMeshPro Text(GameObject go, float size)
    {
        var text = go.AddComponent<TextMeshPro>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Pixel/monogram (Pixel).asset");
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(8f, 0.5625f);
        text.sortingLayerID = SortingLayer.NameToID("Players");
        text.sortingOrder = 210;
        return text;
    }

    static void BuildFloatingText()
    {
        var go = new GameObject("FloatingText");
        var text = Text(go, 5f);
        text.fontSharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Fonts/monogram (Pixel) Outlined.mat");
        go.AddComponent<FloatingText>().text = text;
        Save(go, TextPath);
    }

    static void BuildPotion()
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(PotionArt);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PotionArt);

        var go = new GameObject("HealthPotion") { tag = "Item" };
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = "Players";
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.6f, 0.7f);
        go.AddComponent<ItemSpin>();
        go.AddComponent<ItemPickup>().item = new Item { itemName = PotionName, icon = sprite, itemType = "Potion", heals = 60f };
        Save(go, PotionPath);
        // The item points at its own prefab, like the others.
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPath);
        saved.GetComponent<ItemPickup>().item.worldPrefab = saved;
        EditorUtility.SetDirty(saved);
    }

    static void BuildChest()
    {
        var root = new GameObject("Chest");
        var chest = root.AddComponent<Chest>();
        chest.closed = RouteBuilder.FindSprite("TX Props_1");
        chest.open = RouteBuilder.FindSprite("TX Props_10");
        var box = root.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1f, 0.5f);
        box.offset = new Vector2(0f, 0.25f);

        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        chest.body = Standing(body, chest.closed);

        chest.loot = new GameObject("Loot").AddComponent<SpriteRenderer>();
        chest.loot.transform.SetParent(root.transform, false);
        chest.loot.sortingLayerName = "Players";
        chest.loot.sortingOrder = 199;

        chest.label = new GameObject("Label");
        chest.label.transform.SetParent(root.transform, false);
        chest.label.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        chest.labelPlate = new GameObject("Plate").AddComponent<SpriteRenderer>();
        chest.labelPlate.transform.SetParent(chest.label.transform, false);
        chest.labelPlate.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/World/Waypoint/waypoint_plate.png");
        chest.labelPlate.sortingLayerName = "Players";
        chest.labelPlate.sortingOrder = 201;
        chest.labelPlate.drawMode = SpriteDrawMode.Sliced;
        chest.labelPlate.size = new Vector2(2f, 0.5625f);
        var words = new GameObject("Text");
        words.transform.SetParent(chest.label.transform, false);
        var text = Text(words, 5f);
        text.color = new Color32(214, 250, 255, 255);
        text.text = "F  Open";
        text.sortingOrder = 202;
        chest.labelText = text;
        Save(root, ChestPath);
    }

    static void Save(GameObject go, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static Sprite WhiteSprite()
    {
        string path = Kit + "/White.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;
        var tex = new Texture2D(4, 4);
        tex.SetPixels(Enumerable.Repeat(Color.white, 16).ToArray());
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 4;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Without its row in the hotbar's Item Database an item can't be dropped or saved.</summary>
    static void AddToItemDatabase()
    {
        Scene ui = EditorSceneManager.OpenScene("Assets/_Project/Scenes/UI.unity");
        var hotbar = ui.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HotbarManager>(true)).First();
        if (hotbar.itemDatabase.Any(e => e.itemName == PotionName)) return;
        hotbar.itemDatabase = hotbar.itemDatabase.Append(new HotbarManager.ItemPrefabEntry
            { itemName = PotionName, itemType = "Potion", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPath) }).ToArray();
        EditorUtility.SetDirty(hotbar);
        EditorSceneManager.MarkSceneDirty(ui);
        EditorSceneManager.SaveScene(ui);
    }
}
