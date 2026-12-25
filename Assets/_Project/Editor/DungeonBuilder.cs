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
/// The walls draw themselves around the rooms: to change the layout, edit Rooms / Ways and build again.
/// It replaces World, DungeonProps, DungeonThings and DungeonLights in that scene; anything else you put there stays.
/// Also makes the Chest, HealthPotion and FloatingText prefabs, and adds the altar and the camp chest to the forest road.
/// </summary>
public static class DungeonBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/DungeonScene/DGrade.unity";
    // Our own art. What each cell of dungeon_tiles.png is for: Tools/Redesign/Dungeon/art/INSTALL.md.
    const string Art = "Assets/_Project/Art/World/Dungeon/", Tiles = "Assets/_Project/Tiles/WorldKit/DungeonStone/";
    const string Kit = "Assets/_Project/Tiles/WorldKit";
    const string ChestPath = "Assets/_Project/Prefabs/Chest.prefab";
    const string PotionPath = "Assets/_Project/Prefabs/Items/HealthPotion.prefab";
    const string TextPath = "Assets/_Project/Resources/FloatingText.prefab";
    const string PotionArt = "Assets/_Project/Art/Items/HealthPotion.png";
    const string PotionName = "Health Potion";

    // Layout "A2, the bends": the drawing and its checks are in Tools/Redesign/Dungeon/layouts.py.
    // Floor cells, both corners included. y goes up. Every room and every way is one piece of the map.
    static readonly RectInt Entrance = Area(0, 0, 8, 5), Corner1 = Area(1, 9, 8, 14), Hall = Area(14, 8, 24, 15), SideWest = Area(-7, 18, -2, 21),
        SideNorth = Area(12, 21, 17, 24), SideEast = Area(32, 8, 36, 11), Corner3 = Area(20, 20, 27, 25), Safe = Area(32, 20, 39, 24), Boss = Area(27, 32, 44, 41);
    static readonly RectInt[] Rooms = { Entrance, Corner1, Hall, SideWest, SideNorth, SideEast, Corner3, Safe, Boss };

    // The ways between them. Above a way in a side wall there must be room for a wall 2 tiles high.
    static readonly RectInt ToCorner1 = Area(3, 6, 5, 8), West1 = Area(-4, 10, 0, 12), West2 = Area(-4, 13, -2, 17), ToHall = Area(9, 10, 13, 12),
        ToNorth = Area(15, 16, 17, 20), ToCorner3 = Area(21, 16, 23, 19), ToEast = Area(25, 9, 31, 11), ToSafe = Area(28, 21, 31, 23),
        ToBoss = Area(34, 25, 37, 29), BossDoor = Area(34, 30, 37, 31);
    static readonly RectInt[] Ways = { ToCorner1, West1, West2, ToHall, ToNorth, ToCorner3, ToEast, ToSafe, ToBoss, BossDoor };

    static readonly Vector2 Altar = new(4.5f, 1.8f), Spawn = new(4.5f, 3.6f);

    static readonly Color StoneLight = new Color(0.34f, 0.41f, 0.51f), ThingLight = new Color(0.80f, 0.85f, 0.93f);
    static readonly Color Torchlight = new Color(1f, 0.62f, 0.34f), AltarLight = new Color(0.35f, 0.8f, 0.9f);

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
            if (old.name is "Grid" or "World" or "DungeonProps" or "DungeonThings" or "DungeonMap" or "DungeonLights" or "Global Light 2D") Object.DestroyImmediate(old);

        BuildPlan();
        BuildWalls();
        BuildProps(new GameObject("DungeonProps").transform);
        BuildThings(new GameObject("DungeonThings").transform);
        BuildLights(new GameObject("DungeonLights").transform);

        var spawn = scene.GetRootGameObjects().FirstOrDefault(g => g.CompareTag("RespawnPoint"));
        if (spawn == null) spawn = new GameObject("SpawnPoint") { tag = "RespawnPoint" };
        spawn.transform.position = Spawn;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene); // this also bakes its minimap
        Debug.Log("[Dungeon] Built.");
    }

    // The rooms and ways as data: fog of war on the minimap, and what is floor.
    static void BuildPlan()
    {
        var plan = new GameObject("DungeonMap").AddComponent<DungeonMap>();
        plan.areas = Rooms.Concat(Ways).ToArray();
        plan.bossDoor = System.Array.IndexOf(plan.areas, BossDoor);
        plan.lostThings = Spawn;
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
        foreach (var area in Rooms.Concat(Ways)) foreach (var p in area.allPositionsWithin) floor.Add(p);
        var low = new HashSet<Vector2Int>(floor.Select(p => p + Vector2Int.up).Where(p => !floor.Contains(p)));                      // brick, on the floor
        var high = new HashSet<Vector2Int>(low.Select(p => p + Vector2Int.up).Where(p => !floor.Contains(p) && !low.Contains(p)));    // brick with the wall's top edge
        bool Floor(int x, int y) => floor.Contains(new Vector2Int(x, y));
        bool Open(int x, int y) { var p = new Vector2Int(x, y); return floor.Contains(p) || low.Contains(p) || high.Contains(p); }

        foreach (var p in floor) ground.SetTile((Vector3Int)p, FloorTile(p, floor));
        foreach (var at in BrokenFloor)
            for (int i = 0; i < 4; i++) ground.SetTile(new Vector3Int(at.x + i % 2, at.y + i / 2), Sheet((2 + i % 2, 5 - i / 2)));

        var around = new HashSet<Vector2Int>();
        foreach (var p in floor.Concat(low).Concat(high))
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) around.Add(p + new Vector2Int(dx, dy));
        around.ExceptWith(floor);

        var blocker = WorldKit.BlockerTile();
        foreach (var p in around)
        {
            int x = p.x, y = p.y;
            bool left = Floor(x - 1, y), right = Floor(x + 1, y), above = Floor(x, y + 1);
            if (low.Contains(p) || high.Contains(p)) // the front of a wall, with an end piece where floor is beside it
            {
                int down = low.Contains(p) ? 1 : 0;
                walls.SetTile((Vector3Int)p, Sheet((Mod(x, 16), down)));
                if (left || right) edges.SetTile((Vector3Int)p, Sheet((left && right ? 7 : left ? 5 : 6, 4 + down)));
            }
            else if (WallTop(above, Side(x - 1, y, above), Side(x + 1, y, above), Mod(x, 4)) is { } top) walls.SetTile((Vector3Int)p, Sheet(top));
            collision.SetTile((Vector3Int)p, blocker);
        }

        // What is beside a wall's top: 1 = a room, 2 = only the corner of one, 0 = nothing.
        int Side(int x, int y, bool above) => Open(x, y) ? 1 : !above && Floor(x, y + 1) ? 2 : 0;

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
        Dark(world, new Vector2(18f, 20f), new Vector2(120f, 100f), -200);
    }

    static void Dark(Transform world, Vector2 at, Vector2 size, int order)
    {
        var back = new GameObject("Darkness").AddComponent<SpriteRenderer>();
        back.transform.SetParent(world, false);
        back.transform.position = at;
        back.transform.localScale = new Vector3(size.x, size.y, 1f);
        back.sprite = WhiteSprite();
        back.color = new Color32(7, 10, 16, 255);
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

    // The cell for the top of a wall. Null = only darkness there.
    static (int col, int row)? WallTop(bool above, int left, int right, int turn) =>
        above ? (turn + (left == 1 ? 4 : 0) + (right == 1 ? 8 : 0), 6) : (left, right) switch
        {
            (1, 0) => (0, 7), (2, 0) => (1, 7), (0, 1) => (2, 7), (0, 2) => (3, 7),
            (1, 1) => (4, 7), (1, 2) => (5, 7), (2, 1) => (6, 7), (2, 2) => (7, 7),
            _ => null,
        };

    static int Mod(int a, int b) => (a % b + b) % b;

    // Looks random, but is the same at every build.
    static int Hash(int x, int y, int k) => unchecked((x * 73856093) ^ (y * 19349663) ^ (k * 83492791)) & 0x7fffffff;

    // Mostly plain slabs, some wide ones (2 tiles), a few damp or cracked: no pattern to see.
    static TileBase FloorTile(Vector2Int p, HashSet<Vector2Int> floor)
    {
        int x0 = p.x - ((p.x + p.y) & 1), i = p.x - x0, h = Hash(x0, p.y, 1) % 100;
        bool pair = floor.Contains(new(x0, p.y)) && floor.Contains(new(x0 + 1, p.y));
        if (pair && h < 14) return Sheet((Hash(x0, p.y, 2) % 4 * 2 + i, 3));
        if (pair && h < 18) return Sheet((8 + Hash(x0, p.y, 2) % 4 * 2 + i, 3));
        h = Hash(p.x, p.y, 3) % 100;
        return Sheet(h < 14 ? (9 + h % 5, 2) : (Hash(p.x, p.y, 4) % 9, 2));
    }

    // Holes worn into the floor, 2 x 2 tiles, from the lower left one. He can walk over them.
    static readonly Vector2Int[] BrokenFloor = { new(6, 4), new(25, 20) };

    static readonly Dictionary<(int, int), TileBase> sheet = new();

    /// <summary>The tile asset at this column and row (from the top) of dungeon_tiles.png, made when it is first needed.</summary>
    static TileBase Sheet((int col, int row) at)
    {
        if (sheet.TryGetValue(at, out var tile) && tile != null) return tile;
        Sprite sprite = Picture("dungeon_tiles", 16, 8, at.row * 16 + at.col, SpriteAlignment.Center);
        if (sprite != null)
        {
            string path = Tiles + sprite.name + ".asset";
            tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (tile == null)
            {
                System.IO.Directory.CreateDirectory(Tiles);
                var made = ScriptableObject.CreateInstance<Tile>();
                made.sprite = sprite;
                AssetDatabase.CreateAsset(made, path);
                tile = made;
            }
        }
        if (tile == null) Debug.LogError($"[Dungeon] No tile at column {at.col}, row {at.row} of dungeon_tiles.png.");
        return sheet[at] = tile;
    }

    static readonly Dictionary<string, Sprite[]> pictures = new();

    /// <summary>One picture of a file in our dungeon art, cut into columns and rows; they are counted from the top left.</summary>
    static Sprite Picture(string file, int columns = 1, int rows = 1, int index = 0, SpriteAlignment stands = SpriteAlignment.BottomCenter) =>
        Pictures(file, columns, rows, stands)[index];

    static Sprite[] Pictures(string file, int columns = 1, int rows = 1, SpriteAlignment stands = SpriteAlignment.BottomCenter)
    {
        if (pictures.TryGetValue(file, out var made) && made.All(m => m != null)) return made;
        string path = Art + file + ".png";
        var size = new Texture2D(2, 2);
        size.LoadImage(System.IO.File.ReadAllBytes(path));
        int w = size.width / columns, h = size.height / rows;
        Object.DestroyImmediate(size);
        string Name(int i) => columns * rows == 1 ? file : file + "_" + i.ToString("00");
        var cells = Enumerable.Range(0, columns * rows).Select(i => (Name(i), new Rect(i % columns * w, (rows - 1 - i / columns) * h, w, h))).ToList();
        EldaArtBuilder.Slice(path, cells, stands, new Vector2(0.5f, stands == SpriteAlignment.Center ? 0.5f : 0f));
        var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(p => p.name);
        return pictures[file] = Enumerable.Range(0, columns * rows).Select(i => all[Name(i)]).ToArray();
    }

    // ------------------------------------------------------------ what stands in the rooms

    // Things stand along the walls: the middle is for fighting, a way 3 tiles wide stays free, and the boss rushes from wall to wall.
    static void BuildProps(Transform parent)
    {
        foreach (var at in Torches) Burning(Flat(parent, "Torch", Picture("wall_torch", 8), at + Vector2.down * 0.6f, -60), "wall_torch");
        foreach (var at in Bowls) Burning(Solid(parent, "FireBowl", Picture("fire_bowl", 8), at, new Vector2(1f, 0.45f)), "fire_bowl");
        foreach (var at in new Vector2[] { new(31.5f, 42.15f), new(40.5f, 42.15f) }) Flat(parent, "Banner", Picture("banner_wall"), at, -60);

        void Stand(string art, float x, float y, float width, float deep) => Solid(parent, art, Picture(art), new Vector2(x, y), new Vector2(width, deep));
        Stand("statue", 4.5f, 14.2f, 1.1f, 0.5f);          // the first corner: between its two torches
        Stand("pillar", 17f, 9.4f, 0.8f, 0.4f);            // the hall
        Stand("pillar_broken", 22f, 9.4f, 1f, 0.45f);
        Stand("rubble", 14.95f, 8.2f, 1.5f, 0.5f);
        Stand("crystals", Crystals.x, Crystals.y, 0.7f, 0.35f);
        Stand("bowl_unlit", -1.8f, 20.9f, 1f, 0.45f);      // west side room
        Stand("bars_broken", 34.5f, 11.3f, 3.6f, 0.4f);    // east side room: once a cell
        Flat(parent, "Chain", Picture("chain"), new Vector2(33.6f, 9.2f), -60);
        Stand("banner_stand", 20.9f, 24.8f, 0.6f, 0.3f);   // the third corner
    }

    static readonly Vector2[] Bowls = { new(33f, 20.4f), new(39f, 20.4f) }; // the safe room
    static readonly Vector2 Crystals = new(24.4f, 14.9f);

    // Each fire starts at its own picture, or they would all move alike.
    static void Burning(SpriteRenderer fire, string art)
    {
        var loop = fire.gameObject.AddComponent<SpriteLoop>();
        loop.frames = Pictures(art, 8);
        loop.pace = 1.25f;
        loop.anyStart = true;
    }

    // The wall behind each torch starts 2 tiles above the floor's top row.
    static readonly Vector2[] Torches =
    {
        new(1.5f, 6.8f), new(7f, 6.8f), new(2.5f, 15.8f), new(6.5f, 15.8f), new(19.5f, 16.8f), new(-4.5f, 22.8f), new(14.5f, 25.8f), new(34.5f, 12.8f),
        new(22f, 26.8f), new(26f, 26.8f), new(33f, 25.8f), new(39f, 25.8f),
        new(29.5f, 42.8f), new(33.5f, 42.8f), new(38.5f, 42.8f), new(42.5f, 42.8f),
    };

    static SpriteRenderer Flat(Transform parent, string name, Sprite sprite, Vector2 at, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.position = at;
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }

    // The root sits at the prop's feet, so the hero walks behind and in front of it.
    static SpriteRenderer Solid(Transform parent, string name, Sprite sprite, Vector2 feet, Vector2 collider)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = feet;
        var box = root.AddComponent<BoxCollider2D>();
        box.size = collider;
        box.offset = new Vector2(0f, collider.y / 2f);
        return Standing(root, sprite);
    }

    /// <summary>A sprite standing on this object's position, sorted by it.</summary>
    static SpriteRenderer Standing(GameObject root, Sprite sprite)
    {
        var group = root.AddComponent<SortingGroup>();
        group.sortingLayerName = "Players";
        var r = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        r.transform.SetParent(root.transform, false);
        r.transform.localPosition = new Vector3(-sprite.bounds.center.x, -sprite.bounds.min.y, 0f);
        r.sprite = sprite;
        r.sortingLayerName = "Players";
        return r;
    }

    static void BuildThings(Transform parent)
    {
        WaypointBuilder.Place(parent, "Waypoint_ToRoad", Altar, "the forest road", "WorldMap", "Waypoint_ToDungeon");
        PlaceChest(parent, new Vector2(13.5f, 23.8f), "Dungeon1", "Assets/_Project/Prefabs/Items/Weapons/sword_lvl2.prefab");
        foreach (var at in new Vector2[] { new(-5.5f, 20.5f), new(38.5f, 22.5f) }) Put(parent, PotionPath, at);
        // Corners to clear: their slimes, the floor before their bars, and bars on EVERY way ahead, so they don't show the right one.
        RectInt[] first = { Entrance, ToCorner1, Corner1 },
                  second = { Entrance, ToCorner1, Corner1, West1, West2, SideWest, ToHall, Hall },
                  third = second.Concat(new[] { ToNorth, SideNorth, ToEast, SideEast, ToCorner3, Corner3 }).ToArray();
        Corner(parent, "Corner 1", Slimes(parent, new(6.5f, 11.5f), new(4.5f, 13.5f)), first, Area(9, 10, 9, 12), Area(0, 10, 0, 12));
        Corner(parent, "Hall", Slimes(parent, new(17.5f, 13.5f), new(21.5f, 12.5f)), second, Area(21, 16, 23, 16), Area(15, 16, 17, 16), Area(25, 9, 25, 11));
        Corner(parent, "Corner 3", Slimes(parent, new(22.5f, 23.5f), new(25.5f, 22.5f)), third, Area(28, 21, 28, 23));
        Slimes(parent, new(-3.5f, 20.5f), new(15.5f, 22.5f)); // the side rooms
        BossRoom boss = BossBuilder.Place(parent, new Rect(Boss.x, Boss.y, Boss.width, Boss.height), new Vector2(BossDoor.center.x, Boss.y), BossDoor.width);

        // The great door. It stands at the lower end of the doorway, so its top doesn't hide him when he fights at the room's lower edge.
        var door = new GameObject("BossDoor");
        door.transform.SetParent(parent, false);
        door.transform.position = new Vector3(BossDoor.center.x, BossDoor.y - 1f);
        boss.doorOpen = Picture("boss_door_open");
        boss.doorShut = Picture("boss_door_closed");
        boss.doorOpening = Enumerable.Range(1, 4).Select(i => Picture("boss_door_opening_" + i)).ToArray();
        boss.door = Standing(door, boss.doorOpen);
    }

    static Health[] Slimes(Transform parent, params Vector2[] places) =>
        places.Select(at => Put(parent, "Assets/_Project/Prefabs/Enemy/slime.prefab", at).GetComponentInChildren<Health>()).ToArray();

    static void Corner(Transform parent, string name, Health[] guards, RectInt[] before, params RectInt[] gates)
    {
        var corner = new GameObject("Bars of " + name).AddComponent<DungeonCorner>();
        corner.transform.SetParent(parent, false);
        corner.guards = guards;
        corner.before = before.Concat(gates).Select(ToRect).ToArray();
        corner.gates = gates.Select(g => Bars(corner.transform, g)).ToArray();
    }

    static Rect ToRect(RectInt r) => new Rect(r.x, r.y, r.width, r.height);

    // Wide = seen from the front, 3 tiles in one picture. Tall = seen from the side: a slanted row of single bars, near end left, far end right,
    // or they would hide each other in one line.
    // The stone posts beside them stay when the iron sinks into the floor.
    static DungeonCorner.Gate Bars(Transform parent, RectInt tiles)
    {
        bool front = tiles.width > tiles.height;
        var gate = new DungeonCorner.Gate { frames = Pictures(front ? "gate_front" : "gate_side", 6) };
        var root = new GameObject(front ? "Bars" : "Bars (side)");
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(tiles.center.x, tiles.y + (front ? 0.2f : 0f));
        const float StepX = 6f / 32f, StepY = 14f / 32f, Foot = 3f / 32f; // the bar's foot is left of the picture's middle
        int count = front ? 1 : (tiles.height * 32 - 12) / 14 + 1;
        Vector2 first = front ? Vector2.zero : new Vector2(2f / 32f - (count - 1) * StepX / 2f, 3f / 32f);
        var parts = new List<SpriteRenderer>();
        for (int i = 0; i < count; i++)
        {
            var part = new GameObject("Iron");
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = first + new Vector2(i * StepX + (front ? 0f : Foot), i * StepY);
            parts.Add(Standing(part, gate.frames[0]));
        }
        gate.parts = parts.ToArray();
        var box = root.AddComponent<BoxCollider2D>();
        box.size = front ? new Vector2(tiles.width, 0.6f) : new Vector2(0.9f, tiles.height); // nearly the whole tile: his feet must not reach it, or the map shows what is behind
        box.offset = new Vector2(0f, box.size.y / 2f);
        gate.solid = box;

        if (front)
        {
            Post(parent, "gate_post", new Vector2(tiles.x - 0.1875f, tiles.y + 0.1f), false);
            Post(parent, "gate_post", new Vector2(tiles.xMax + 0.1875f, tiles.y + 0.1f), true);
        }
        else
        {
            Vector2 near = (Vector2)root.transform.position + first;
            Post(parent, "gate_post", near + new Vector2(count * StepX, count * StepY - 1f / 32f), false);
            Post(parent, "gate_post_low", new Vector2(near.x - 4f / 32f, tiles.y - 0.05f), false); // low: it must not hide the bars
        }
        return gate;
    }

    static void Post(Transform parent, string art, Vector2 at, bool turned)
    {
        var post = new GameObject("Post");
        post.transform.SetParent(parent, false);
        post.transform.position = at;
        Standing(post, Picture(art)).flipX = turned;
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
        // How bright they are is set by DungeonLook: figures get the same light as the floor, only a little more.
        var look = new GameObject("DungeonLook").AddComponent<DungeonLook>();
        look.transform.SetParent(parent, false);
        look.stone = Global(parent, "Stone light", StoneLight, SortingLayer.layers.Where(l => stone.Contains(l.name)));
        look.things = Global(parent, "Things light", ThingLight, SortingLayer.layers.Where(l => !stone.Contains(l.name)));
        // In front of the wall, so the pool lies on the floor.
        look.torches = Torches.Select(at => at + Vector2.down * 0.9f).Concat(Bowls.Select(at => at + Vector2.up * 0.6f))
            .Select(at => Point(parent, "Torchlight", at, Torchlight, 1.2f, 5.5f)).ToArray();
        look.coldLamps = new[]
        {
            Point(parent, "Altar light", Altar, AltarLight, 0.55f, 4.5f),
            Point(parent, "Boss door light", new Vector2(BossDoor.center.x, BossDoor.y + 0.5f), AltarLight, 0.4f, 5f), // faint: something is behind it
            Point(parent, "Crystal light", Crystals + Vector2.up * 0.4f, AltarLight, 0.8f, 1.8f),
        };
        look.dust = Torches.Select(at => Dust(parent, at + Vector2.down * 1.2f)).ToArray();

        var scene = parent.gameObject.scene.GetRootGameObjects().Where(g => g.name is "DungeonProps" or "DungeonThings").ToList();
        bool Burns(SpriteRenderer r) => r.GetComponent<SpriteLoop>() != null && r.GetComponentInParent<ItemPickup>() == null;
        look.flames = scene.SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>()).Where(Burns).ToArray();
        // Everything that stands: all of DungeonProps and the chests. Not the gates and the great door: thin iron would be all edge and glow.
        look.props = scene.SelectMany(g => g.GetComponentsInChildren<SortingGroup>())
            .Where(g => g.transform.parent.name == "DungeonProps" || g.name == "Body")
            .Select(g => g.transform.Find("Sprite")).Where(t => t != null).Select(t => t.GetComponent<SpriteRenderer>()).Except(look.flames).ToArray();
        look.inTheDark = Mat("InTheDark", "OpenWorld/In The Dark");
        look.contact = Mat("DungeonShadow", "OpenWorld/Ground Shadow");
        look.contact.SetColor("_Dim", Color.white); // black, not tinted: a dark tint turns purple on this floor
        foreach (var r in look.props.Concat(look.flames.Where(f => f.GetComponentInParent<SortingGroup>() != null))) FootShadow(parent, r, look.contact);
        look.plain = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
    }

    /// <summary>The dark spot under a thing that stands, shaped after its own base: it lies under it and looks out a few pixels all round.</summary>
    static void FootShadow(Transform parent, SpriteRenderer thing, Material material)
    {
        const int Base = 15, Pad = 6; // how much of the picture's lower end is the base, how far the shadow may reach out
        Sprite sprite = thing.sprite;
        string file = "Shadows/" + sprite.name, path = Art + file + ".png";
        int w = (int)sprite.rect.width, wide = w + 2 * Pad, tall = Base + Pad;
        var source = new Texture2D(2, 2);
        source.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
        var solid = new List<Vector2Int>();
        for (int y = 0; y < Base; y++)
        {
            var row = Enumerable.Range(0, w).Where(x => source.GetPixel((int)sprite.rect.x + x, (int)sprite.rect.y + y).a > 0.5f).ToList();
            if (row.Count > 0) for (int x = row[0]; x <= row[^1]; x++) solid.Add(new Vector2Int(x + Pad, y + Pad - 1)); // gaps between its legs are dark too
        }
        var shadow = new Texture2D(wide, tall, TextureFormat.RGBA32, false);
        for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
            {
                float far = solid.Min(s => (s - new Vector2Int(x, y)).magnitude) + Mathf.Max(0f, (y - Pad - 4) * 0.35f); // narrower towards the back
                shadow.SetPixel(x, y, new Color(0f, 0f, 0f, far > 4.5f ? 0f : far > 3f ? 0.3f : far > 1.5f ? 0.55f : 0.8f));
            }
        System.IO.Directory.CreateDirectory(Art + "Shadows");
        System.IO.File.WriteAllBytes(path, shadow.EncodeToPNG());
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(shadow);

        var r = new GameObject("Shadow of " + thing.transform.parent.name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.sprite = Picture(file);
        r.sharedMaterial = material;
        r.sortingLayerName = "FrontObjects"; // over the ground, under everything that stands
        Vector3 size = thing.transform.lossyScale;
        r.transform.localScale = size;
        r.transform.position = new Vector3(thing.bounds.center.x, thing.bounds.min.y - Pad / 32f * size.y);
    }

    static Material Mat(string name, string shader)
    {
        string path = "Assets/_Project/Art/VFX/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
        return m;
    }

    // Specks that float in the torchlight.
    static ParticleSystem Dust(Transform parent, Vector2 at)
    {
        var p = new GameObject("Dust").AddComponent<ParticleSystem>();
        p.transform.SetParent(parent, false);
        p.transform.position = at;
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.loop = main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f);
        main.startSpeed = 0f;
        main.startSize = 1.5f / 32f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.4f, 0.75f), new Color(1f, 0.6f, 0.3f, 0.35f));
        main.maxParticles = 12;
        var emission = p.emission;
        emission.rateOverTime = 2f;
        var shape = p.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(1.8f, 2.4f, 0f);
        var move = p.velocityOverLifetime;
        move.enabled = true;
        move.space = ParticleSystemSimulationSpace.World;
        move.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        move.y = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        move.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var look = p.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = Mat("Dust", "OpenWorld/Bit");
        look.sortingLayerName = "Players";
        look.sortingOrder = 150;
        return p;
    }

    static Light2D Global(Transform parent, string name, Color color, IEnumerable<SortingLayer> layers)
    {
        var light = NewLight(parent, name, Vector2.zero, color, 1f, Light2D.LightType.Global);
        SetLayers(light, layers);
        return light;
    }

    static Light2D Point(Transform parent, string name, Vector2 at, Color color, float intensity, float radius)
    {
        var light = NewLight(parent, name, at, color, intensity, Light2D.LightType.Point);
        light.pointLightInnerRadius = 0f;
        light.pointLightOuterRadius = radius;
        light.falloffIntensity = 0.6f;
        SetLayers(light, SortingLayer.layers);
        return light;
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
