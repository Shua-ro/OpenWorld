using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > World Kit > 8. Build Route To Village
/// Extends the map south of the spawn clearing (rows below y=21 are rebuilt, the clearing is kept):
/// winding road, meadow, stream + crossing, signpost fork with a rockslide, abandoned camp,
/// swamp, fenced village with a square. Forest is filled with ForestPainter. Safe to run again.
/// </summary>
public static class RouteBuilder
{
    const int W = 40, Top = 20, Y0 = -112;          // rebuilt rows: Y0..Top
    const string Kit = "Assets/_Project/Tiles/WorldKit";
    const int StreamY = -17;                        // middle row of the 3-row stream

    static Tile T(string name) => AssetDatabase.FindAssets(name + " t:TileBase").Select(AssetDatabase.GUIDToAssetPath)
        .Select(AssetDatabase.LoadAssetAtPath<Tile>).FirstOrDefault(t => t != null && t.name == name);

    static readonly Vector2[] MainRoad =
    {
        new(20, 21), new(20, 16), new(15, 11), new(13, 4), new(17, -3), new(23, -8), new(23, -14),
        new(23, -21), new(20, -26), new(13, -33), new(11, -42), new(14, -48), new(14, -52), new(22, -60),
        new(26, -68), new(24, -78), new(20, -86), new(20, -98)
    };
    static readonly Vector2[] Branch = { new(20, -26), new(28, -30), new(42, -30) };
    static readonly Vector2[] ToMeadow = { new(15, 9), new(27, 8) };   // side path into the meadow
    static readonly Vector2[] ToSwamp = { new(25, -72), new(15, -72) }; // side path into the swamp

    [MenuItem("Tools/OpenWorld/World Kit/8. Build Route To Village")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var world = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "World");
        Tilemap ground = Map(world, "Ground"), detail = Map(world, "GroundDetail"), collision = Map(world, "Collision");
        if (ground == null || detail == null || collision == null) { Debug.LogError("[Route] Open WorldMap with World/Ground, GroundDetail, Collision."); return; }
        Tile grass = T("Ground tiles sample_48"), blocker = WorldKit.BlockerTile();
        Tile wTop = WaterTile("WaterTop"), wMid = WaterTile("Water"), wBot = WaterTile("WaterBottom");

        Undo.RegisterFullObjectHierarchyUndo(world, "Build route");
        // Clear only the rebuilt rows (keeps the spawn clearing above).
        for (int x = -14; x < W + 14; x++)
            for (int y = Y0 - 14; y <= Top; y++)
            {
                var c = new Vector3Int(x, y, 0);
                ground.SetTile(c, grass); detail.SetTile(c, null); collision.SetTile(c, null);
            }

        var rng = new System.Random(7);
        var road = new HashSet<Vector2Int>();
        Stroke(road, MainRoad); Stroke(road, Branch); Stroke(road, ToMeadow); Stroke(road, ToSwamp);
        road.RemoveWhere(p => p.y > Top + 1);

        var open = new HashSet<Vector2Int>();
        foreach (var p in road) for (int dx = -2; dx <= 2; dx++) for (int dy = -1; dy <= 1; dy++) open.Add(p + new Vector2Int(dx, dy));
        var dirt = new HashSet<Vector2Int>(road);
        var water = new HashSet<Vector2Int>();

        for (int x = -12; x < W + 12; x++)
            for (int y = Y0 - 10; y <= Top; y++)
            {
                var p = new Vector2Int(x, y);
                if (Ell(x, y, 28, 9, 7, 4)) open.Add(p);                           // meadow
                if (Ell(x, y, 29, 8, 3, 1.6f)) dirt.Add(p);
                if (Mathf.Abs(y - StreamY) <= 2) open.Add(p);                      // stream + banks
                if (Ell(x, y, 17, -49, 6, 4)) open.Add(p);                         // camp
                if (Ell(x, y, 17, -49, 4, 2.4f)) dirt.Add(p);
                if (Ell(x, y, 11, -72, 7, 6)) open.Add(p);                         // swamp
                if (y < -90 && y >= Y0 && x >= 2 && x <= 37) open.Add(p);                     // village
                if (x >= 13 && x <= 26 && y >= -105 && y <= -97) dirt.Add(p);      // village square
            }
        // Swamp puddles: small blobs of water.
        foreach (var c in new[] { new Vector2Int(8, -70), new Vector2Int(13, -75), new Vector2Int(9, -76), new Vector2Int(15, -69) })
            for (int dx = -1; dx <= 1; dx++) for (int dy = 0; dy <= 1; dy++)
                if (rng.Next(4) > 0) water.Add(c + new Vector2Int(dx, dy));
        // Stream rows, minus the crossing.
        for (int x = -14; x < W + 14; x++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var p = new Vector2Int(x, StreamY + dy);
                if (!road.Contains(p)) water.Add(p);
            }
        dirt.ExceptWith(water);

        // ---- paint
        int[] centers = { 10, 11, 19, 20 };
        foreach (var p in dirt)
        {
            bool n = dirt.Contains(p + Vector2Int.up), s = dirt.Contains(p + Vector2Int.down);
            bool e = dirt.Contains(p + Vector2Int.right), w = dirt.Contains(p + Vector2Int.left);
            int i = !n && !w ? 0 : !n && !e ? 3 : !s && !w ? 27 : !s && !e ? 30
                  : !n ? 1 : !s ? 28 : !w ? 9 : !e ? 12 : centers[(p.x * 7 + p.y * 13) & 3];
            detail.SetTile(new Vector3Int(p.x, p.y, 0), T("Ground tiles sample_" + i));
        }
        foreach (var p in water)
        {
            var tile = p.y == StreamY + 1 ? wTop : p.y == StreamY - 1 ? wBot : wMid;
            detail.SetTile(new Vector3Int(p.x, p.y, 0), tile);
            collision.SetTile(new Vector3Int(p.x, p.y, 0), blocker);
        }
        // Rockslide on the branch road + village fence (gate gap at the road).
        for (int y = -32; y <= -28; y++) for (int x = 31; x <= 33; x++) collision.SetTile(new Vector3Int(x, y, 0), blocker);
        for (int x = -1; x <= W; x++) if (x < 18 || x > 21) collision.SetTile(new Vector3Int(x, -92, 0), blocker);
        // Map border.
        for (int y = Y0 - 1; y <= Top; y++) { collision.SetTile(new Vector3Int(-1, y, 0), blocker); collision.SetTile(new Vector3Int(W, y, 0), blocker); }
        for (int x = -1; x <= W; x++) collision.SetTile(new Vector3Int(x, Y0 - 1, 0), blocker);

        // ---- props
        var props = Root(scene, "WorldProps");
        var oldRoute = props.transform.Find("Route");
        if (oldRoute != null) Object.DestroyImmediate(oldRoute.gameObject);
        var route = new GameObject("Route"); route.transform.SetParent(props.transform, false);
        Vector3 At(float x, float y) => ground.GetCellCenterWorld(new Vector3Int(Mathf.FloorToInt(x), Mathf.FloorToInt(y), 0));

        Prop(route, "TX Props_24", At(22, -24) + new Vector3(0.4f, 0), true);              // signpost at the fork
        // Rockslide: a tight pile sitting on the two road rows (-31, -30), nothing in the trees.
        foreach (var (x, y, s, ox) in new[] { (31, -30, 47, 0f), (32, -30, 43, 0.3f), (33, -30, 46, 0.4f),
                                              (31, -31, 48, 0.2f), (33, -31, 49, -0.1f), (34, -31, 45, 0f), (30, -31, 51, 0.3f) })
            Prop(route, "TX Props_" + s, At(x, y) + new Vector3(ox, 0), s != 51);
        foreach (var x in new[] { 21, 24 })                                                // stones at the crossing
        { Prop(route, "TX Props_46", At(x, StreamY + 2), true); Prop(route, "TX Props_48", At(x, StreamY - 2), true); }
        foreach (var (x, y, s) in new[] { (15, -48, 1), (16, -48, 25), (19, -50, 2), (14, -50, 6), (20, -48, 25), (18, -51, 38) })
            Prop(route, "TX Props_" + s, At(x, y), true);                                  // abandoned camp
        foreach (var (x, y, s) in new[] { (25, 10, 43), (31, 7, 47), (27, 6, 45) })
            Prop(route, "TX Props_" + s, At(x, y), true);                                  // meadow rocks
        // Wooden rail fence (Pipoya base set): 186 = left end, 184 = middle, 187 = right end. Gate gap x 18..21.
        const string Fence = "[Base]BaseChip_pipo_";
        for (int x = 0; x < W; x++)
        {
            if (x >= 18 && x <= 21) continue;
            bool leftEnd = x == 0 || x == 22, rightEnd = x == 17 || x == W - 1;
            Prop(route, Fence + (leftEnd ? 186 : rightEnd ? 187 : 184), At(x, -92), false);
        }
        Prop(route, "TX Props_33", At(18, -92), true); Prop(route, "TX Props_33", At(21, -92), true); // gate pillars
        // Waypoint in the clearing -> the village plot (a 4x4 grass patch far east, made once; design it by hand).
        var plot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "VillagePlot");
        if (plot == null)
        {
            plot = new GameObject("VillagePlot");
            for (int x = 100; x <= 103; x++) for (int y = 0; y <= 3; y++) ground.SetTile(new Vector3Int(x, y, 0), grass);
            for (int x = 99; x <= 104; x++) for (int y = -1; y <= 4; y++)
                if (x == 99 || x == 104 || y == -1 || y == 4) collision.SetTile(new Vector3Int(x, y, 0), blocker);
            var arrive = new GameObject("VillageArrival"); arrive.transform.SetParent(plot.transform, false);
            arrive.transform.position = new Vector3(102f, 2f, 0f);
        }
        var roadArrival = new GameObject("RoadArrival"); roadArrival.transform.SetParent(route.transform, false);
        roadArrival.transform.position = At(20, -98);
        MakeWaypoint(route, "Waypoint_ToVillage", At(20, -101), plot.transform.Find("VillageArrival"));
        var back = plot.transform.Find("Waypoint_ToRoad");
        if (back == null) MakeWaypoint(plot, "Waypoint_ToRoad", new Vector3(102f, 2f, 0f), roadArrival.transform);
        else back.GetComponent<Waypoint>().destination = roadArrival.transform;

        // Plants on open grass (no collider): tufts, bushes, pebbles.
        string[] deco = { "TX Plant_9", "TX Plant_11", "TX Plant_14", "TX Plant_17", "TX Plant_20", "TX Plant_3", "TX Plant_5", "TX Props_44", "TX Props_50" };
        foreach (var p in open.OrderBy(p => p.x).ThenBy(p => p.y))
            if (!dirt.Contains(p) && !water.Contains(p) && p.x >= 0 && p.x < W && rng.Next(100) < 5)
                Prop(route, deco[rng.Next(deco.Length)], At(p.x, p.y) + new Vector3((float)rng.NextDouble() - 0.5f, 0), false);

        // Slimes in the meadow and swamp.
        var slime = AssetDatabase.FindAssets("slime t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/slime.prefab"));
        if (slime != null)
            foreach (var (x, y) in new[] { (27, 10), (30, 9), (10, -68), (14, -72), (7, -73) })
            {
                var s = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(slime), route.transform);
                s.transform.position = At(x, y);
            }

        // ---- forest: everything not open in the rebuilt rows
        var area = ForestPainter.ChildTilemap("ForestArea", 50, false);
        var marker = ForestPainter.MarkerTile();
        area.ClearAllTiles();
        for (int x = -12; x < W + 12; x++)
            for (int y = Y0 - 10; y <= Top; y++)
                if (!open.Contains(new Vector2Int(x, y))) area.SetTile(new Vector3Int(x, y, 0), marker);
        // Margins around the spawn clearing (its own tree wall ends at x -4..43, y 43).
        for (int x = -12; x < W + 12; x++)
            for (int y = Top + 1; y <= 49; y++)
                if (x < -4 || x > W + 3 || y > 43) area.SetTile(new Vector3Int(x, y, 0), marker);
        int trees = ForestPainter.Scatter(2.2f, 1.7f);
        area.GetComponent<TilemapRenderer>().enabled = false; // green markers: turn the renderer on to repaint by hand

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Route] Built route to village: {road.Count} road cells, {trees} trees, {route.transform.childCount} props.");
    }

    // ------------------------------------------------------------ helpers

    // 2-wide road along a polyline.
    static void Stroke(HashSet<Vector2Int> set, Vector2[] pts)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            float len = Vector2.Distance(pts[i], pts[i + 1]);
            for (float t = 0; t <= len; t += 0.25f)
            {
                var p = Vector2.Lerp(pts[i], pts[i + 1], t / len);
                int cx = Mathf.RoundToInt(p.x), cy = Mathf.RoundToInt(p.y);
                for (int dx = -1; dx <= 0; dx++) for (int dy = -1; dy <= 0; dy++) set.Add(new Vector2Int(cx + dx, cy + dy));
            }
        }
    }

    static bool Ell(int x, int y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx, dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    static Tilemap Map(GameObject world, string name) => world == null ? null : world.transform.Find(name)?.GetComponent<Tilemap>();

    static GameObject Root(UnityEngine.SceneManagement.Scene scene, string name)
    {
        var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
        return go != null ? go : new GameObject(name);
    }

    static readonly Dictionary<string, Sprite> spriteCache = new();
    static Sprite FindSprite(string name)
    {
        if (spriteCache.TryGetValue(name, out var s)) return s;
        string sheet = name.Substring(0, name.LastIndexOf('_'));
        var path = AssetDatabase.FindAssets(sheet.Replace("[", " ").Replace("]", " ") + " t:Texture2D").Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == sheet);
        s = path == null ? null : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(x => x.name == name);
        spriteCache[name] = s;
        return s;
    }

    // Root sits at the sprite's base (y-sorts like the trees); optional collider at the base.
    static void MakeWaypoint(GameObject parent, string name, Vector3 pos, Transform destination)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent.transform, false);
        root.transform.position = pos;
        var pad = new GameObject("Pedestal"); pad.transform.SetParent(root.transform, false);
        var pr = pad.AddComponent<SpriteRenderer>(); pr.sprite = FindSprite("TX Props_37"); pr.sortingLayerName = "Ground2"; // flat: always under the player
        var crystal = new GameObject("Crystal"); crystal.transform.SetParent(root.transform, false);
        crystal.transform.localPosition = new Vector3(0, 0.45f, 0);
        crystal.transform.localScale = Vector3.one * 1.6f;
        var cr = crystal.AddComponent<SpriteRenderer>();
        cr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Items/ManaStone_F.png");
        cr.sortingLayerName = "Players";
        var trigger = root.AddComponent<CircleCollider2D>(); trigger.isTrigger = true; trigger.radius = 1f;
        var wp = root.AddComponent<Waypoint>(); wp.destination = destination; wp.crystal = crystal.transform;
    }

    static void Prop(GameObject parent, string sprite, Vector3 pos, bool collider)
    {
        var sp = FindSprite(sprite);
        if (sp == null) { Debug.LogWarning("[Route] Missing sprite " + sprite); return; }
        var root = new GameObject(sprite);
        root.transform.SetParent(parent.transform, false);
        root.transform.position = pos + new Vector3(0, -0.4f, 0);
        var sg = root.AddComponent<SortingGroup>(); sg.sortingLayerName = "Players"; sg.sortingOrder = 0;
        var art = new GameObject("Sprite");
        art.transform.SetParent(root.transform, false);
        art.transform.localPosition = new Vector3(0, -sp.bounds.min.y, 0);
        var sr = art.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingLayerName = "Players";
        if (collider)
        {
            var b = root.AddComponent<BoxCollider2D>();
            b.size = new Vector2(sp.bounds.size.x * 0.7f, sp.bounds.size.y * 0.25f);
            b.offset = new Vector2(sp.bounds.center.x, b.size.y * 0.5f);
        }
    }

    static Tile WaterTile(string name)
    {
        string tilePath = Kit + "/" + name + ".asset", pngPath = Kit + "/" + name + ".png";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile != null) return tile;
        AssetDatabase.ImportAsset(pngPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        tile.colliderType = Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, tilePath);
        return tile;
    }
}
