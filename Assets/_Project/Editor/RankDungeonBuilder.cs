using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > World Kit > 11. Build E Rank Dungeon: the dungeon behind the second gate (zone ERankGate, card 69), with skeletons (card 70,
/// SkeletonBuilder) and the necromancer in its boss room (card 72, NecromancerBuilder), without chests or story. The floor plan is Tools/Redesign/Dungeon2/areas.txt, made by plan.py there: change the plan, run it, build again.
/// Walls, light and pictures come from DungeonBuilder; here it is colder, with fewer torches and more crystals.
/// It replaces the whole scene. It also opens the gate in AshfordGate (WayIn).
/// </summary>
public static class RankDungeonBuilder
{
    public const string Zone = "ERankGate";
    const string ScenePath = "Assets/_Project/Scenes/DungeonScene/" + Zone + ".unity", PlacePath = "Assets/_Project/Resources/Places/" + Zone + ".asset",
        PlanPath = "Tools/Redesign/Dungeon2/areas.txt";

    static readonly Vector2 Gate = new(38f, 3.6f), Spawn = new(38f, 2.4f);

    static DungeonPlan plan;

    [MenuItem("Tools/OpenWorld/World Kit/11. Build E Rank Dungeon")]
    static void Build()
    {
        plan = DungeonPlan.Read(PlanPath, Gate, Spawn);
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
        way.sets = zone == Zone ? RankStory.Entered : "";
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

    /// <summary>The magic gate, seen from inside a dungeon.</summary>
    internal static void GateInside(Transform gate)
    {
        var aura = TownBuilder.Aura(gate, null);
        aura.joints = new SpriteRenderer[0]; // no paving here for them to run through
        aura.mistBy = 0.25f; // or it lies on the walls
        aura.watchers = new GateAura.Watcher[0];
    }

    // The voices heard while he clears it (card 75): each section from its room on. All before the boss, after him comes RankAfterScene (card 95).
    static RectInt[] TalkRooms(DungeonPlan of) => new[] { "Entrance", "Bend SW", "Long W", "North 3", "East", "Bend SE", "Inner SE" }.Select(of.Room).ToArray();

    /// <summary>Only the scene after the boss and the rooms of the voices, in the dungeon as it stands (card 95).</summary>
    internal static void BuildAfterBoss() => MapSorting.InScene(ScenePath, scene =>
    {
        var roots = scene.GetRootGameObjects();
        RankBuilder.AfterBoss(roots.First(g => g.name == "DungeonThings").transform, roots.SelectMany(g => g.GetComponentsInChildren<BossRoom>(true)).First());
        var talk = roots.SelectMany(g => g.GetComponentsInChildren<RankGateTalk>(true)).First();
        talk.from = TalkRooms(DungeonPlan.Read(PlanPath, Gate, Spawn));
        EditorUtility.SetDirty(talk);
    });

    static void Fill()
    {
        var areas = plan.Areas;
        var map = new GameObject("DungeonMap").AddComponent<DungeonMap>();
        map.areas = areas;
        map.bossDoor = plan.Door;
        map.lostThings = Spawn;
        RectInt door = areas[map.bossDoor], boss = plan.Room("BOSS");

        DungeonBuilder.BuildWalls(areas, new Vector2Int[]
        {
            plan.Inside("Fork", 5, 1), plan.Inside("Long W", 2, 4), plan.Inside("North 1", 2, 2), plan.Inside("Hall E", 4, 3), plan.Inside("Inner SE", 2, 2), plan.Inside("Inner N", 3, 2), plan.Inside("Corner SE", 5, 1),
        });

        var props = new GameObject("DungeonProps").transform;
        var torches = new List<Vector2>();
        var bowls = new List<Vector2>();
        var cold = new List<(string, Vector2, float, float)> { ("Boss door light", new Vector2(door.center.x, door.y + 0.5f), 0.4f, 5f) };

        // The boss room: four torches and two banners.
        foreach (float x in new[] { 2.5f, 6.5f, boss.width - 6.5f, boss.width - 2.5f }) torches.Add(new Vector2(boss.x + x, boss.yMax + 0.8f));
        foreach (float x in new[] { 4.5f, boss.width - 4.5f }) DungeonBuilder.Flat(props, "Banner", DungeonBuilder.Picture("banner_wall"), new Vector2(boss.x + x, boss.yMax + 0.15f), -60);

        plan.Dress(props, torches, bowls, cold, true);

        // The gate he came through, and the great door, which stands open.
        var things = new GameObject("DungeonThings").transform;
        var gate = new GameObject("Gate").transform;
        gate.SetParent(things, false);
        gate.position = Gate;
        GateInside(gate);
        Way(things, "WayOut", Gate, "Leave Gate", RankBuilder.Zone);
        var great = new GameObject("BossDoor");
        great.transform.SetParent(things, false);
        great.transform.position = new Vector3(door.center.x, door.y - 1f);
        SpriteRenderer leaf = DungeonBuilder.Standing(great, DungeonBuilder.Picture("boss_door_open"));

        SkeletonBuilder.Place(things, plan);
        var fight = NecromancerBuilder.Place(things, new Rect(boss.x, boss.y, boss.width, boss.height), door, leaf); // after the skeletons: he uses them
        RankBuilder.AfterBoss(things, fight);

        var look = DungeonBuilder.BuildLights(new GameObject("DungeonLights").transform, torches.ToArray(), bowls.ToArray(), cold.ToArray());
        look.tint = new Color(0.75f, 1.05f, 1.3f);
        look.torchBy = 0.75f;

        new GameObject("GateTalk").AddComponent<RankGateTalk>().from = TalkRooms(plan);

        new GameObject("SpawnPoint") { tag = "RespawnPoint" }.transform.position = Spawn;
        Debug.Log($"[Dungeon] {torches.Count} torches, {cold.Count} cold lights, {props.childCount} props.");
    }
}
