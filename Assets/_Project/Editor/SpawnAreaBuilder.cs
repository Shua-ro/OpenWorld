using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > World Kit > Build Swordsman Spawn Area
/// Paints the summoning clearing + village (see the design doc) into the clean layout:
/// dark grass, auto-edged dirt clearing and paths, a tree wall, houses copied from the
/// old world, the old stone shrine around the spawn, NPC in the square, collision.
/// Safe to run again: it clears and repaints its own layers.
/// </summary>
public static class SpawnAreaBuilder
{
    const int W = 40, H = 40;                 // map size in cells (0,0 = bottom-left)
    static readonly Vector2Int Spawn = new Vector2Int(20, 31);
    const string Tag = "Spawn_";              // prefix of everything this builds

    static Tile T(string name) => AssetDatabase.FindAssets(name + " t:TileBase").Select(AssetDatabase.GUIDToAssetPath)
        .Select(AssetDatabase.LoadAssetAtPath<Tile>).FirstOrDefault(t => t != null && t.name == name);
    static Tile Dirt(int i) => T("Ground tiles sample_" + i);

    [MenuItem("Tools/OpenWorld/World Kit/5. Build Swordsman Spawn Area")]
    [MenuItem("Tools/OpenWorld/Build Spawn Area")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WorldMap")
        {
            string path = AssetDatabase.FindAssets("t:Scene WorldMap").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/WorldMap.unity"));
            if (path == null) return;
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
        var world = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "World");
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "_OldWorld");
        if (world == null) { EditorUtility.DisplayDialog("Spawn Area", "Run 0. Setup Clean World Layout first.", "OK"); return; }
        Tilemap ground = Map(world, "Ground"), detail = Map(world, "GroundDetail"), collision = Map(world, "Collision");
        if (ground == null || detail == null || collision == null) { EditorUtility.DisplayDialog("Spawn Area", "World is missing Ground / GroundDetail / Collision.", "OK"); return; }
        Tile grass = Dirt(48);
        if (grass == null) { EditorUtility.DisplayDialog("Spawn Area", "Couldn't find the 'Ground tiles sample' tiles.", "OK"); return; }
        Tile blocker = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Tiles/WorldKit/Blocker.asset");

        Undo.RegisterFullObjectHierarchyUndo(world, "Build spawn area");
        ground.ClearAllTiles(); detail.ClearAllTiles(); collision.ClearAllTiles();
        foreach (Transform c in world.transform.Cast<Transform>().ToList()) if (c.name.StartsWith(Tag)) Object.DestroyImmediate(c.gameObject);
        var props = Root(scene, "WorldProps");
        foreach (Transform c in props.transform.Cast<Transform>().ToList()) if (c.name.StartsWith(Tag)) Object.DestroyImmediate(c.gameObject);

        // ---- shape of the area
        var dirt = new HashSet<Vector2Int>();
        bool Clearing(int x, int y) => Ell(x, y, Spawn.x, Spawn.y, 14f, 5.5f);
        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                if (Ell(x, y, Spawn.x, Spawn.y, 6f, 2.6f)) dirt.Add(new Vector2Int(x, y));     // clearing floor
                if ((x == 19 || x == 20) && y <= Spawn.y) dirt.Add(new Vector2Int(x, y));       // road south
                if (y >= 10 && y <= 11 && x >= 4 && x <= 35) dirt.Add(new Vector2Int(x, y));     // village street
                if (x >= 15 && x <= 24 && y >= 6 && y <= 14) dirt.Add(new Vector2Int(x, y));   // village square
            }

        // ---- ground: grass everywhere (with margin so the camera never sees void)
        for (int x = -12; x < W + 12; x++) for (int y = -10; y < H + 10; y++) ground.SetTile(new Vector3Int(x, y, 0), grass);

        // ---- dirt with edges picked from its neighbours (9-slice autotile)
        int[] centers = { 10, 11, 19, 20 };
        foreach (var p in dirt)
        {
            bool n = dirt.Contains(p + Vector2Int.up), s = dirt.Contains(p + Vector2Int.down);
            bool e = dirt.Contains(p + Vector2Int.right), w = dirt.Contains(p + Vector2Int.left);
            int i = !n && !w ? 0 : !n && !e ? 3 : !s && !w ? 27 : !s && !e ? 30
                  : !n ? 1 : !s ? 28 : !w ? 9 : !e ? 12 : centers[(p.x * 7 + p.y * 13) & 3];
            detail.SetTile(new Vector3Int(p.x, p.y, 0), Dirt(i));
        }

        // ---- tree wall around the clearing (+ collision), road gap kept open
        var tree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Tree.prefab");
        int trees = 0;
        for (int x = -4; x < W + 4; x++)
            for (int y = 21; y < H + 4; y++)
            {
                bool road = (x >= 17 && x <= 22) && y < Spawn.y;
                if (Clearing(x, y) || road || y < 23 && !(x < 2 || x > W - 3)) continue;
                if (blocker != null) collision.SetTile(new Vector3Int(x, y, 0), blocker);
                if (tree != null && (x % 3 == 0) && ((y + (x / 3) % 2 * 2) % 3 == 0))
                {
                    var t = (GameObject)PrefabUtility.InstantiatePrefab(tree, props.transform);
                    t.name = Tag + "Tree";
                    t.transform.position = ground.GetCellCenterWorld(new Vector3Int(x, y, 0));
                    trees++;
                }
            }

        // ---- map border (keeps the player in this area for now)
        if (blocker != null)
            for (int x = -1; x <= W; x++) for (int y = -1; y <= H; y++)
                if (x == -1 || x == W || y == -1 || y == H) collision.SetTile(new Vector3Int(x, y, 0), blocker);

        // ---- houses and shrine copied from the old world
        int houses = 0; bool shrine = false;
        if (old != null)
        {
            var oldMaps = old.GetComponentsInChildren<Tilemap>(true);
            var buildingMaps = oldMaps.Where(m => m.name.StartsWith("Buildings")).ToArray();
            var house = FirstHouse(buildingMaps);
            if (false && house.HasValue) // houses are painted by hand on World/Buildings
            {
                var anchors = new[] { new Vector2Int(9, 13), new Vector2Int(30, 13), new Vector2Int(9, 0), new Vector2Int(30, 0) };
                foreach (var src in buildingMaps)
                {
                    var dst = Clone(src, world, Tag + "Houses_" + src.name);
                    foreach (var a in anchors) Stamp(src, dst, house.Value, a);
                }
                if (blocker != null)
                    foreach (var a in anchors) Block(collision, blocker, house.Value, a);
                houses = anchors.Length;
            }

            var spawnObj = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "SpawnPoint");
            if (false && spawnObj != null)
            {
                foreach (var src in oldMaps.Where(m => !m.name.StartsWith("Buildings") && !m.name.StartsWith("Ground")))
                {
                    var from = src.WorldToCell(spawnObj.position);
                    var box = new BoundsInt(from.x - 3, from.y - 3, 0, 7, 7, 1);
                    if (!src.GetTilesBlock(box).Any(t => t != null)) continue;
                    var dst = Clone(src, world, Tag + "Shrine_" + src.name);
                    foreach (var c in box.allPositionsWithin)
                    {
                        var tile = src.GetTile(c);
                        if (tile != null) dst.SetTile(new Vector3Int(Spawn.x + c.x - from.x, Spawn.y + c.y - from.y, 0), tile);
                    }
                    shrine = true;
                }
            }
        }

        // ---- a Buildings tilemap to paint houses on (House palette); sorts per tile so you walk behind roofs
        if (world.transform.Find("Buildings") == null)
        {
            var b = new GameObject("Buildings", typeof(Tilemap), typeof(TilemapRenderer));
            b.transform.SetParent(world.transform, false);
            b.GetComponent<TilemapRenderer>().mode = TilemapRenderer.Mode.Individual;
        }

        // ---- spawn point + player on the circle, NPC in the square
        Vector3 spawnPos = ground.GetCellCenterWorld(new Vector3Int(Spawn.x, Spawn.y, 0));
        foreach (var name in new[] { "SpawnPoint", "Player" })
        {
            var t = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == name);
            if (t != null) { Undo.RecordObject(t, "Build spawn area"); t.position = spawnPos; }
        }
        var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Npc.prefab");
        if (false && npcPrefab != null) // Elda is placed by Build Arrival Scene
        {
            var npc = (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab, props.transform);
            npc.name = Tag + "Npc";
            npc.transform.position = ground.GetCellCenterWorld(new Vector3Int(22, 8, 0));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var view = SceneView.lastActiveSceneView;
        if (view != null) { view.in2DMode = true; view.LookAtDirect(ground.GetCellCenterWorld(new Vector3Int(W / 2, H / 2, 0)), Quaternion.identity, H * 0.6f); view.Repaint(); }
        Debug.Log("Spawn Area built (" + W + "x" + H + "): trees " + trees + ", houses " + houses);
        if (Application.isBatchMode || true) return;
        EditorUtility.DisplayDialog("Spawn Area",
            $"Built the Swordsman spawn area ({W}x{H}).\nTrees: {trees}  Houses: {houses}  Shrine copied: {(shrine ? "yes" : "no")}\n\n" +
            "Press Play to walk around, then Ctrl+S. Re-bake the minimap after.", "OK");
    }

    // ------------------------------------------------------------ helpers

    static bool Ell(int x, int y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx, dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    static Tilemap Map(GameObject world, string name) => world.transform.Find(name)?.GetComponent<Tilemap>();

    static GameObject Root(UnityEngine.SceneManagement.Scene scene, string name)
    {
        var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
        return go != null ? go : new GameObject(name);
    }

    static Tilemap Clone(Tilemap src, GameObject world, string name)
    {
        var go = Object.Instantiate(src.gameObject, world.transform);
        go.name = name;
        go.SetActive(true);
        go.transform.localPosition = Vector3.zero;
        var map = go.GetComponent<Tilemap>();
        map.ClearAllTiles();
        return map;
    }

    /// <summary>First house in the old building tilemaps: a connected group of 12-200 cells.</summary>
    static BoundsInt? FirstHouse(Tilemap[] maps)
    {
        var cells = new HashSet<Vector2Int>();
        foreach (var m in maps)
            foreach (var c in m.cellBounds.allPositionsWithin)
                if (m.HasTile(c)) cells.Add(new Vector2Int(c.x, c.y));
        var seen = new HashSet<Vector2Int>();
        var found = new List<BoundsInt>();
        foreach (var start in cells.OrderBy(c => c.x).ThenBy(c => c.y))
        {
            if (seen.Contains(start)) continue;
            var group = new List<Vector2Int>(); var stack = new Stack<Vector2Int>(); stack.Push(start);
            while (stack.Count > 0)
            {
                var c = stack.Pop();
                if (!cells.Contains(c) || !seen.Add(c)) continue;
                group.Add(c);
                stack.Push(c + Vector2Int.up); stack.Push(c + Vector2Int.down); stack.Push(c + Vector2Int.left); stack.Push(c + Vector2Int.right);
            }
            if (group.Count < 30 || group.Count > 80) continue;
            int minX = group.Min(g => g.x), minY = group.Min(g => g.y);
            found.Add(new BoundsInt(minX, minY, 0, group.Max(g => g.x) - minX + 1, group.Max(g => g.y) - minY + 1, 1));
        }
        // The house size that appears most often = a standalone house.
        var best = found.GroupBy(b => b.size).OrderByDescending(g => g.Count()).FirstOrDefault();
        return best != null ? best.First() : (BoundsInt?)null;
    }

    // Anchor = bottom-centre of the house.
    static void Stamp(Tilemap src, Tilemap dst, BoundsInt house, Vector2Int anchor)
    {
        int ox = anchor.x - house.xMin - house.size.x / 2, oy = anchor.y - house.yMin;
        foreach (var c in house.allPositionsWithin)
        {
            var t = src.GetTile(c);
            if (t != null) dst.SetTile(new Vector3Int(c.x + ox, c.y + oy, 0), t);
        }
    }

    // Lower 60% of the house blocks; the roof top stays walk-behind.
    static void Block(Tilemap collision, Tile blocker, BoundsInt house, Vector2Int anchor)
    {
        int x0 = anchor.x - house.size.x / 2, h = Mathf.CeilToInt(house.size.y * 0.6f);
        for (int x = x0; x < x0 + house.size.x; x++)
            for (int y = anchor.y; y < anchor.y + h; y++)
                collision.SetTile(new Vector3Int(x, y, 0), blocker);
    }
}
