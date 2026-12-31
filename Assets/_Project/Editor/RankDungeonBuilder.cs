using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > World Kit > 11. Build E Rank Dungeon: the dungeon behind the second gate (zone ERankGate, card 69), without monsters,
/// loot or story. The floor plan is Tools/Redesign/Dungeon2/areas.txt, made by plan.py there: change the plan, run it, build again.
/// Walls, light and pictures come from DungeonBuilder; here it is colder, with fewer torches and more crystals.
/// It replaces the whole scene. It also opens the gate in AshfordGate (WayIn).
/// </summary>
public static class RankDungeonBuilder
{
    public const string Zone = "ERankGate";
    const string ScenePath = "Assets/_Project/Scenes/DungeonScene/" + Zone + ".unity", PlacePath = "Assets/_Project/Resources/Places/" + Zone + ".asset",
        PlanPath = "Tools/Redesign/Dungeon2/areas.txt";

    static readonly Vector2 Gate = new(38f, 3.6f), Spawn = new(38f, 2.4f);

    class Spot { public string kind, name; public RectInt area; }

    static List<Spot> plan;
    static HashSet<Vector2Int> floor;
    static List<Vector2> taken;

    [MenuItem("Tools/OpenWorld/World Kit/11. Build E Rank Dungeon")]
    static void Build()
    {
        Read();
        Place();
        TownBuilder.Materials();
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
            Scene before = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene); // new objects go into the active scene
            try { Fill(); }
            finally { SceneManager.SetActiveScene(before); }
        });
        MapSorting.InScene("Assets/_Project/Scenes/" + RankBuilder.Zone + ".unity", scene => WayIn(scene.GetRootGameObjects().First(g => g.name == RankBuilder.Zone).transform));
        AssetDatabase.SaveAssets();
        Debug.Log("[Dungeon] E Rank dungeon built.");
    }

    /// <summary>The prompt at the E Rank gate. root: that of the scene AshfordGate.</summary>
    internal static void WayIn(Transform root)
    {
        var old = root.Find("WayIn");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Way(root, "WayIn", root.Find("Gate").position, "Enter Gate", Zone);
    }

    static void Way(Transform parent, string name, Vector3 at, string prompt, string zone)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        var way = go.AddComponent<ClosedGate>();
        (way.prompt, way.zone, way.opensWith) = (prompt, zone, RankStory.Arrived);
        way.sets = ""; // the quest's step "Enter the gate" belongs to the story part that comes later
    }

    static void Read()
    {
        plan = File.ReadAllLines(PlanPath).Where(l => l != "" && l[0] != '#').Select(l =>
        {
            var part = l.Split('|');
            var n = part[2].Split(' ').Select(int.Parse).ToArray();
            return new Spot { kind = part[0], name = part[1], area = new RectInt(n[0], n[1], n[2] - n[0] + 1, n[3] - n[1] + 1) };
        }).ToList();
        floor = new HashSet<Vector2Int>();
        foreach (var s in plan) foreach (var p in s.area.allPositionsWithin) floor.Add(p);
        taken = new List<Vector2> { Gate, Spawn };
    }

    static void Place()
    {
        var place = AssetDatabase.LoadAssetAtPath<PlaceData>(PlacePath);
        bool fresh = place == null;
        if (fresh) place = ScriptableObject.CreateInstance<PlaceData>();
        (place.label, place.lootGrade, place.stoneFloor, place.offMap) = ("E Rank Gate", Grade.E, true, true);
        if (fresh) AssetDatabase.CreateAsset(place, PlacePath);
        else EditorUtility.SetDirty(place);
    }

    static RectInt Room(string name) => plan.First(s => s.name == name).area;

    static void Fill()
    {
        var areas = plan.Select(s => s.area).ToArray();
        var map = new GameObject("DungeonMap").AddComponent<DungeonMap>();
        map.areas = areas;
        map.bossDoor = plan.FindIndex(s => s.kind == "door");
        map.lostThings = Spawn;
        RectInt door = areas[map.bossDoor], boss = Room("BOSS");

        DungeonBuilder.BuildWalls(areas, new Vector2Int[]
        {
            Inside("Fork", 5, 1), Inside("Long W", 2, 4), Inside("North 1", 2, 2), Inside("Hall E", 4, 3), Inside("Inner SE", 2, 2), Inside("Inner N", 3, 2), Inside("Corner SE", 5, 1),
        });

        var props = new GameObject("DungeonProps").transform;
        var torches = new List<Vector2>();
        var bowls = new List<Vector2>();
        var cold = new List<(string, Vector2, float, float)> { ("Boss door light", new Vector2(door.center.x, door.y + 0.5f), 0.4f, 5f) };

        // The boss room: four torches and two banners, nobody in it.
        foreach (float x in new[] { 2.5f, 6.5f, boss.width - 6.5f, boss.width - 2.5f }) torches.Add(new Vector2(boss.x + x, boss.yMax + 0.8f));
        foreach (float x in new[] { 4.5f, boss.width - 4.5f }) DungeonBuilder.Flat(props, "Banner", DungeonBuilder.Picture("banner_wall"), new Vector2(boss.x + x, boss.yMax + 0.15f), -60);

        // Torches mark the way on: one or two in each of its rooms. The side rooms have none, only the crystals' cold light.
        foreach (var s in plan.Where(s => s.kind == "room" && s.name != "BOSS"))
        {
            var wall = Enumerable.Range(s.area.x, s.area.width - 1).Where(x => Wall(x, s.area.yMax, 2)).Select(x => x + 1f).ToList();
            if (wall.Count == 0) { Debug.LogWarning($"[Dungeon] No wall for a torch in {s.name}."); continue; }
            torches.Add(new Vector2(wall[0], s.area.yMax + 0.8f));
            if (s.area.width >= 9 && wall[^1] - wall[0] > 5f) torches.Add(new Vector2(wall[^1], s.area.yMax + 0.8f));
        }

        var safe = Room("Safe");
        foreach (float x in new[] { safe.x + 1f, safe.xMax - 1f })
        {
            var at = new Vector2(x, safe.y + 0.4f);
            if (Free(at)) { bowls.Add(at); taken.Add(at); }
        }

        // What stands in each room. Back = along the wall behind, corner = in front, low.
        int turn = 0;
        string[] back = { "statue", "pillar", "banner_stand", "pillar_broken", "bowl_unlit" };
        foreach (var s in plan.Where(s => s.kind is "room" or "side" && s.name is not ("BOSS" or "Safe" or "Entrance")))
        {
            bool side = s.kind == "side", crystals = side || turn % 2 == 0;
            if (crystals && Pick(s.area, true, turn) is { } gem)
            {
                Stand(props, "crystals", gem);
                cold.Add(("Crystal light", gem + Vector2.up * 0.4f, side ? 1.3f : 0.9f, side ? 4.5f : 2.5f));
            }
            if (s.area.width >= 5 && Pick(s.area, true, turn + 1) is { } at) Stand(props, back[turn % back.Length], at);
            if (s.area.width >= 7 && Pick(s.area, false, turn) is { } low) Stand(props, turn % 3 == 1 ? "pillar_broken" : "rubble", low);
            turn++;
        }

        foreach (var at in torches) DungeonBuilder.Burning(DungeonBuilder.Flat(props, "Torch", DungeonBuilder.Picture("wall_torch", 8), at + Vector2.down * 0.6f, -60), "wall_torch");
        foreach (var at in bowls) DungeonBuilder.Burning(DungeonBuilder.Solid(props, "FireBowl", DungeonBuilder.Picture("fire_bowl", 8), at, new Vector2(1f, 0.45f)), "fire_bowl");

        // The gate he came through, and the great door, which stands open.
        var things = new GameObject("DungeonThings").transform;
        var gate = new GameObject("Gate").transform;
        gate.SetParent(things, false);
        gate.position = Gate;
        var aura = TownBuilder.Aura(gate, null);
        aura.joints = new SpriteRenderer[0]; // no paving here for them to run through
        aura.mistBy = 0.25f; // or it lies on the walls
        aura.watchers = new GateAura.Watcher[0];
        Way(things, "WayOut", Gate, "Leave Gate", RankBuilder.Zone);
        var great = new GameObject("BossDoor");
        great.transform.SetParent(things, false);
        great.transform.position = new Vector3(door.center.x, door.y - 1f);
        DungeonBuilder.Standing(great, DungeonBuilder.Picture("boss_door_open"));

        var look = DungeonBuilder.BuildLights(new GameObject("DungeonLights").transform, torches.ToArray(), bowls.ToArray(), cold.ToArray());
        look.tint = new Color(0.75f, 1.05f, 1.3f);
        look.torchBy = 0.75f;

        new GameObject("SpawnPoint") { tag = "RespawnPoint" }.transform.position = Spawn;
        Debug.Log($"[Dungeon] {torches.Count} torches, {cold.Count} cold lights, {props.childCount} props.");
    }

    static Vector2Int Inside(string room, int x, int y) => Room(room).min + new Vector2Int(x, y);

    static bool Wall(int x, int y, int width) => Enumerable.Range(x, width).All(i => !floor.Contains(new Vector2Int(i, y)) && !floor.Contains(new Vector2Int(i, y + 1)));

    static void Stand(Transform parent, string art, Vector2 at)
    {
        var (width, deep) = art switch { "statue" => (1.1f, 0.5f), "pillar" => (0.8f, 0.4f), "pillar_broken" => (1f, 0.45f), "rubble" => (1.5f, 0.5f),
            "crystals" => (0.7f, 0.35f), "bowl_unlit" => (1f, 0.45f), _ => (0.6f, 0.3f) };
        DungeonBuilder.Solid(parent, art, DungeonBuilder.Picture(art), at, new Vector2(width, deep));
        taken.Add(at);
    }

    // A free spot along the wall behind, or in a front corner. turn: which end it starts from.
    static Vector2? Pick(RectInt room, bool back, int turn)
    {
        var spots = back
            ? Enumerable.Range(0, room.width - 1).Select(i => new Vector2(room.x + 1f + i, room.yMax - 0.8f)).Where(p => Wall(Mathf.FloorToInt(p.x) - 1, room.yMax, 2)).ToList()
            : new List<Vector2> { new(room.x + 1f, room.y + 0.2f), new(room.xMax - 1f, room.y + 0.2f) };
        if (turn % 2 == 1) spots.Reverse();
        foreach (var p in spots) if (Free(p)) return p;
        return null;
    }

    // Not beside the mouth of a way, and not on top of something else.
    static bool Free(Vector2 at) =>
        taken.All(t => (t - at).magnitude > 1.9f)
        && !plan.Any(s => s.kind is "way" or "door" && at.x > s.area.xMin - 1.1f && at.x < s.area.xMax + 1.1f && at.y > s.area.yMin - 1.3f && at.y < s.area.yMax + 1.1f);
}
