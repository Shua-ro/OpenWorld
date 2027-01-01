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
/// Builds the DGrade scene from its floor plan (Tools/Redesign/Dungeon_Large): floor, walls, collision, torches, slimes, chest, potions and the boss (BossBuilder).
/// The walls draw themselves around the rooms: to change the layout, change plan.py there, run it and build again, then Ashford/Build Dungeon Story.
/// It replaces World, DungeonProps, DungeonThings and DungeonLights in that scene; anything else you put there stays.
/// Also makes the Chest and FloatingText prefabs, and adds the altar and the camp chest to the forest road.
/// </summary>
public static class DungeonBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/DungeonScene/DGrade.unity";
    // Our own art. What each cell of dungeon_tiles.png is for: Tools/Redesign/Dungeon/art/INSTALL.md.
    const string Art = "Assets/_Project/Art/World/Dungeon/", Tiles = "Assets/_Project/Tiles/WorldKit/DungeonStone/";
    const string Kit = "Assets/_Project/Tiles/WorldKit";
    const string ChestPath = "Assets/_Project/Prefabs/Chest.prefab";
    const string PotionPath = "Assets/_Project/Resources/Items/HealthPotion.prefab";
    const string TextPath = "Assets/_Project/Resources/FloatingText.prefab";

    // The floor plan: Tools/Redesign/Dungeon_Large/plan.py draws and checks it. Change it there, run it, build again.
    const string PlanPath = "Tools/Redesign/Dungeon_Large/areas.txt";
    static readonly Vector2 Gate = new(4.5f, 3.9f), Spawn = new(4.5f, 2.4f);
    static DungeonPlan plan;
    internal static DungeonPlan ReadPlan() => DungeonPlan.Read(PlanPath, Gate, Spawn);

    static readonly Color StoneLight = new Color(0.34f, 0.41f, 0.51f), ThingLight = new Color(0.80f, 0.85f, 0.93f);
    static readonly Color Torchlight = new Color(1f, 0.62f, 0.34f), AltarLight = new Color(0.35f, 0.8f, 0.9f);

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
        TownBuilder.Materials(); // the gate's
        plan = DungeonPlan.Read(PlanPath, Gate, Spawn);

        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (var old in scene.GetRootGameObjects())
            if (old.name is "Grid" or "World" or "DungeonProps" or "DungeonThings" or "DungeonMap" or "DungeonLights" or "Global Light 2D") Object.DestroyImmediate(old);

        BuildPlan();
        BuildWalls(plan.Areas, new[] { plan.Inside("Entrance", 6, 0), plan.Inside("South 3", 3, 2), plan.Inside("Middle 2", 2, 1), plan.Inside("Turn W", 3, 3), plan.Inside("North 2", 6, 1), plan.Inside("Cell N2", 2, 2) });
        List<Vector2> torches = new(), bowls = new();
        RectInt door = plan.Areas[plan.Door];
        var cold = new List<(string, Vector2, float, float)> { ("Boss door light", new Vector2(door.center.x, door.y + 0.5f), 0.4f, 5f) }; // faint: something is behind it
        BuildProps(new GameObject("DungeonProps").transform, torches, bowls, cold);
        BuildThings(new GameObject("DungeonThings").transform);
        BuildLights(new GameObject("DungeonLights").transform, torches.ToArray(), bowls.ToArray(), cold.ToArray());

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
        var map = new GameObject("DungeonMap").AddComponent<DungeonMap>();
        map.areas = plan.Areas;
        map.bossDoor = plan.Door;
        map.lostThings = Spawn;
    }

    // ------------------------------------------------------------ floor and walls

    /// <summary>Ground, walls and collision of any floor plan. broken: worn holes in the floor, 2 x 2 tiles. RankDungeonBuilder uses it too.</summary>
    internal static void BuildWalls(RectInt[] areas, Vector2Int[] broken)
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
        foreach (var area in areas) foreach (var p in area.allPositionsWithin) floor.Add(p);
        var low = new HashSet<Vector2Int>(floor.Select(p => p + Vector2Int.up).Where(p => !floor.Contains(p)));                      // brick, on the floor
        var high = new HashSet<Vector2Int>(low.Select(p => p + Vector2Int.up).Where(p => !floor.Contains(p) && !low.Contains(p)));    // brick with the wall's top edge
        bool Floor(int x, int y) => floor.Contains(new Vector2Int(x, y));
        bool Open(int x, int y) { var p = new Vector2Int(x, y); return floor.Contains(p) || low.Contains(p) || high.Contains(p); }

        foreach (var p in floor) ground.SetTile((Vector3Int)p, FloorTile(p, floor));
        foreach (var at in broken)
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
        Vector2 low0 = new(areas.Min(a => a.xMin), areas.Min(a => a.yMin)), high0 = new(areas.Max(a => a.xMax), areas.Max(a => a.yMax));
        Dark(world, (low0 + high0) / 2f, high0 - low0 + new Vector2(66f, 56f), -200);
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
    internal static Sprite Picture(string file, int columns = 1, int rows = 1, int index = 0, SpriteAlignment stands = SpriteAlignment.BottomCenter) =>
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

    // Things stand along the walls: the middle is for fighting, and the boss rushes from wall to wall.
    static void BuildProps(Transform parent, List<Vector2> torches, List<Vector2> bowls, List<(string, Vector2, float, float)> cold)
    {
        plan.taken.AddRange(new[] { ChestAt, PotionAt("Hole W2"), PotionAt("Cell SE") });
        RectInt boss = plan.Room("BOSS");
        foreach (float x in new[] { 2.5f, 6.5f, 11.5f, 15.5f }) torches.Add(new Vector2(boss.x + x, boss.yMax + 0.8f));
        foreach (float x in new[] { 4.5f, 13.5f }) Flat(parent, "Banner", Picture("banner_wall"), new Vector2(boss.x + x, boss.yMax + 0.15f), -60);
        plan.Dress(parent, torches, bowls, cold, false);
    }

    static Vector2 ChestAt => plan.Room("Cell N2b").center + Vector2.up * 0.5f;
    static Vector2 PotionAt(string room) => plan.Room(room).center;

    // Each fire starts at its own picture, or they would all move alike.
    internal static void Burning(SpriteRenderer fire, string art)
    {
        var loop = fire.gameObject.AddComponent<SpriteLoop>();
        loop.frames = Pictures(art, 8);
        loop.pace = 1.25f;
        loop.anyStart = true;
    }

    internal static SpriteRenderer Flat(Transform parent, string name, Sprite sprite, Vector2 at, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.position = at;
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }

    // The root sits at the prop's feet, so the hero walks behind and in front of it.
    internal static SpriteRenderer Solid(Transform parent, string name, Sprite sprite, Vector2 feet, Vector2 collider)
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
    internal static SpriteRenderer Standing(GameObject root, Sprite sprite)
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
        // The magic gate he came through. The world map still arrives here, but there is no stone any more.
        WaypointBuilder.Place(parent, "Waypoint_ToRoad", Spawn, "the forest road", "WorldMap", "Waypoint_ToVillage", arrivalOnly: true);
        var gate = new GameObject("Gate").transform;
        gate.SetParent(parent, false);
        gate.position = Gate;
        RankDungeonBuilder.GateInside(gate);
        var way = new GameObject("WayOut").AddComponent<ClosedGate>();
        way.transform.SetParent(parent, false);
        way.transform.position = Gate;
        (way.prompt, way.zone, way.opensWith, way.sets) = ("Leave Gate", TownPortal.Town, "Place_" + Zones.Dungeon, ""); // that flag is set by coming in
        way.arriveSpot = (Vector2)TownBuilder.At(TownBuilder.Gate.x, TownBuilder.Gate.y) + Vector2.down * 1.3f;

        PlaceChest(parent, ChestAt, "Dungeon1", "Assets/_Project/Resources/Items/Weapons/sword_lvl2.prefab");
        int potion = 0; // for the story: once picked up, each is gone for good
        foreach (string room in new[] { "Hole W2", "Cell SE" })
        {
            var pickup = Put(parent, PotionPath, PotionAt(room)).GetComponent<ItemPickup>();
            pickup.onceId = "Dungeon1_Potion" + ++potion;
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
        }

        // Packs as in Path of Exile: two in every room of the way, one in every side room, a few in the ways. None at the entrance, in the safe room or on the way to the boss.
        int all = 0, fives = 0;
        foreach (var (at, count) in Packs(plan)) all += Pack(parent, at.x, at.y, count, count == 5 ? fives++ : -1).Length;
        var asleep = new GameObject("FarAsleep").AddComponent<FarAsleep>();
        asleep.transform.SetParent(parent, false);
        asleep.monsters = parent.GetComponentsInChildren<Enemy>(); // the boss is not here yet
        Debug.Log($"[Dungeon] {all} slimes.");
        RectInt hall = plan.Room("BOSS"), BossDoor = plan.Areas[plan.Door];
        BossRoom boss = BossBuilder.Place(parent, new Rect(hall.x, hall.y, hall.width, hall.height), new Vector2(BossDoor.center.x, hall.y), BossDoor.width);

        // The great door. It stands at the lower end of the doorway, so its top doesn't hide him when he fights at the room's lower edge.
        var door = new GameObject("BossDoor");
        door.transform.SetParent(parent, false);
        door.transform.position = new Vector3(BossDoor.center.x, BossDoor.y - 1f);
        boss.doorOpen = Picture("boss_door_open");
        boss.doorShut = Picture("boss_door_closed");
        boss.doorOpening = Enumerable.Range(1, 4).Select(i => Picture("boss_door_opening_" + i)).ToArray();
        boss.door = Standing(door, boss.doorOpen);
    }

    /// <summary>Where the packs are and how many each has, in the order they are built.</summary>
    internal static IEnumerable<(Vector2 at, int count)> Packs(DungeonPlan plan)
    {
        foreach (var s in plan.spots.Where(s => s.kind == "side")) yield return (s.area.center, 5);
        foreach (var s in plan.spots.Where(s => s.kind == "way" && s.name is "South 1 > South 2" or "South 3 > Turn SE" or "Turn E > Middle 3" or "Middle 2 > Middle 1" or "Turn W > Turn NW" or "North 1 > North 2" or "North 3 > Turn NE")
            .GroupBy(s => s.name).Select(g => g.OrderByDescending(s => s.area.width * s.area.height).First())) yield return (s.area.center, 3);
        foreach (var s in plan.spots.Where(s => s.kind == "room" && s.name is not ("Entrance" or "Safe" or "BOSS")))
        {
            RectInt r = s.area;
            yield return (new Vector2(r.x + r.width * 0.28f, r.y + r.height * 0.6f), 5);
            yield return (new Vector2(r.x + r.width * 0.72f, r.y + r.height * 0.4f), 5);
        }
    }

    // A pack: slimes in a tight spiral round its middle. A place too near a wall is passed over for the next one out.
    // five = the number of this pack among the packs of five (its special slimes, card 79), else -1.
    static Health[] Pack(Transform parent, float x, float y, int count, int five)
    {
        var slimes = new List<Health>();
        for (int i = 0; slimes.Count < count && i < count * 6; i++)
        {
            float angle = i * 2.39996f, radius = 0.6f * Mathf.Sqrt(i);
            var at = new Vector2(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle));
            if (!OnFloor(at, 0.45f) || plan.taken.Any(t => (t + Vector2.up * 0.2f - at).magnitude < 0.95f)) continue;
            var one = Put(parent, "Assets/_Project/Prefabs/Enemy/slime_farm.prefab", at); // as slime, 20 EXP (the farm packs' data)
            one.name = "slime"; // the name the death screen shows
            PrefabUtility.RecordPrefabInstancePropertyModifications(one);
            slimes.Add(one.GetComponentInChildren<Health>());
        }
        if (five >= 0) SlimeTypesBuilder.Special(slimes, new Vector2(x, y), five);
        if (slimes.Count < count) Debug.LogWarning($"[Dungeon] The pack at {x}, {y} got {slimes.Count} of {count} slimes.");
        return slimes.ToArray();
    }

    static bool OnFloor(Vector2 at, float margin)
    {
        for (int i = 0; i < 4; i++)
        {
            var corner = Vector2Int.FloorToInt(at + new Vector2(i % 2 == 0 ? -margin : margin, i < 2 ? -margin : margin));
            if (!plan.IsFloor(corner)) return false;
        }
        return true;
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

    internal static DungeonLook BuildLights(Transform parent, Vector2[] torches, Vector2[] bowls, params (string name, Vector2 at, float intensity, float radius)[] cold)
    {
        // Stone is dim; the hero, enemies and items get more light so they stand out from it.
        string[] stone = { "Default", "Ground", "Ground2" };
        // How bright they are is set by DungeonLook: figures get the same light as the floor, only a little more.
        var look = new GameObject("DungeonLook").AddComponent<DungeonLook>();
        look.transform.SetParent(parent, false);
        look.stone = Global(parent, "Stone light", StoneLight, SortingLayer.layers.Where(l => stone.Contains(l.name)));
        look.things = Global(parent, "Things light", ThingLight, SortingLayer.layers.Where(l => !stone.Contains(l.name)));
        // In front of the wall, so the pool lies on the floor.
        look.torches = torches.Select(at => at + Vector2.down * 0.9f).Concat(bowls.Select(at => at + Vector2.up * 0.6f))
            .Select(at => Point(parent, "Torchlight", at, Torchlight, 1.2f, 5.5f)).ToArray();
        look.coldLamps = cold.Select(c => Point(parent, c.name, c.at, AltarLight, c.intensity, c.radius)).ToArray();
        look.dust = torches.Select(at => Dust(parent, at + Vector2.down * 1.2f)).ToArray();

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
        return look;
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

    /// <summary>The camp's chest, which was only decoration.
    /// parent = WorldProps/Route. RouteBuilder calls this too, so rebuilding the road keeps them.</summary>
    internal static void AddToForest(Transform parent)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ChestPath) == null) BuildPrefabs();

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
}
