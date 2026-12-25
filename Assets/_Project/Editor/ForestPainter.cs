using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > World Kit > Forest:
///  6. Add Forest Area: a hidden World/ForestArea tilemap + green marker tile. Paint where the forest goes.
///  7. Scatter Trees: fills the painted area with Tree prefabs under WorldProps/Forest.
///     Edge trees keep their trunk collider; inner trees drop it and ForestCollision blocks the inside.
///     Run again after repainting: it clears and rebuilds.
/// </summary>
public static class ForestPainter
{
    const string KitFolder = "Assets/_Project/Tiles/WorldKit";
    const string TreePath = "Assets/_Project/Prefabs/Tree.prefab";
    const float StepX = 2f, StepY = 1.5f, Jitter = 0.4f;

    [MenuItem("Tools/OpenWorld/World Kit/6. Add Forest Area")]
    static void AddForestArea()
    {
        var area = ChildTilemap("ForestArea", 50, false);
        MarkerTile();
        area.GetComponent<TilemapRenderer>().enabled = true;
        Selection.activeObject = area.gameObject;
        EditorUtility.DisplayDialog("Forest", "Paint the green ForestMarker tile (" + KitFolder + "/ForestMarker.asset) on World/ForestArea where trees should go.\nThen Tools > OpenWorld > World Kit > 7. Scatter Trees.\nGreen shows in the editor only.", "OK");
    }

    [MenuItem("Tools/OpenWorld/World Kit/7. Scatter Trees")]
    static void Scatter() => Scatter(StepX, StepY);

    internal static int Scatter(float stepX, float stepY)
    {
        var area = Find("ForestArea");
        var tree = AssetDatabase.LoadAssetAtPath<GameObject>(TreePath);
        if (area == null || tree == null) { EditorUtility.DisplayDialog("Forest", "Run 6. Add Forest Area and paint it first.", "OK"); return 0; }

        var cells = new HashSet<Vector3Int>();
        foreach (var p in area.cellBounds.allPositionsWithin) if (area.HasTile(p)) cells.Add(p);
        if (cells.Count == 0) { EditorUtility.DisplayDialog("Forest", "ForestArea is empty: paint it first.", "OK"); return 0; }

        // Fresh parent every run.
        var props = GameObject.Find("WorldProps") ?? new GameObject("WorldProps");
        var old = props.transform.Find("Forest");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var forest = new GameObject("Forest");
        Undo.RegisterCreatedObjectUndo(forest, "Scatter Trees");
        forest.transform.SetParent(props.transform, false);

        // Every forest cell blocks: the player walks along the forest, never into it.
        var col = ChildTilemap("ForestCollision", 0, true);
        Undo.RegisterCompleteObjectUndo(col, "Scatter Trees");
        col.ClearAllTiles();
        var blocker = WorldKit.BlockerTile();
        foreach (var c in cells) col.SetTile(c, blocker); // the whole forest is solid

        var rng = new System.Random(1234);
        var b = area.cellBounds;
        int count = 0, row = 0;
        for (float y = b.yMin; y < b.yMax; y += stepY, row++)
            for (float x = b.xMin + (row % 2) * stepX * 0.5f; x < b.xMax; x += stepX)
            {
                var pos = new Vector3(x + R(rng) * Jitter, y + R(rng) * Jitter, 0f);
                var cell = area.WorldToCell(area.transform.TransformPoint(pos));
                if (!cells.Contains(cell)) continue;
                float s = 0.9f + (float)rng.NextDouble() * 0.2f;
                Vector3 at = area.GetCellCenterWorld(cell) + new Vector3(R(rng) * Jitter, R(rng) * Jitter - 2.17f * s, 0f);
                MapShadows.Place(MapShadows.Tree(rng.Next(3), Surrounded(cells, cell, 2, 1)), forest.transform, "Tree", at, s);
                count++;
            }

        EditorSceneManager.MarkSceneDirty(forest.scene);
        Debug.Log($"[Forest] Placed {count} trees, {cells.Count} forest cells.");
        return count;
    }

    // ------------------------------------------------------------ no walls of nothing

    const float Leaves = 0.5f; // a forest square with less than this under leaves or bushes looks like open ground
    const int Ppu = 16;

    /// <summary>The forest is solid by whole squares. This opens the ones he can reach that nothing is drawn over,
    /// and makes every trunk he can then walk up to solid. Run after the trees or bushes changed.</summary>
    internal static void OpenGaps(UnityEngine.SceneManagement.Scene scene)
    {
        var all = MapSorting.All(scene).ToList();
        var forest = all.First(t => t.name == "ForestCollision").GetComponent<Tilemap>();
        var other = all.First(t => t.name == "Collision").GetComponent<Tilemap>();
        var trees = all.Where(t => (t.name == "Tree" || t.name == "Spawn_Tree") && t.GetComponent<SpriteRenderer>() != null).ToList();
        var nature = all.FirstOrDefault(t => t.name == "Nature");

        // A picture of the leaves and bushes alone, on a colour nothing else has.
        var drawn = new HashSet<Renderer>(trees.Select(t => (Renderer)t.GetComponent<SpriteRenderer>()));
        var stones = new List<Bounds>();
        if (nature != null)
            foreach (var r in nature.GetComponentsInChildren<SpriteRenderer>())
            {
                drawn.Add(r);
                if (r.sprite.name.StartsWith("TX Props_")) stones.Add(r.bounds); // stones are never walked through
            }
        var area = new RectInt(-6, -114, 52, 160);
        var hidden = Object.FindObjectsByType<Renderer>().Where(r => r.enabled && !drawn.Contains(r)).ToList();
        foreach (var r in hidden) r.enabled = false;
        var camera = new GameObject("GapCamera").AddComponent<Camera>();
        var target = new RenderTexture(area.width * Ppu, area.height * Ppu, 24);
        var picture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
        try
        {
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            camera.orthographicSize = area.height / 2f;
            camera.aspect = (float)area.width / area.height;
            camera.transform.position = new Vector3(area.center.x, area.center.y, -100f);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            foreach (var r in hidden) r.enabled = true;
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(target);
        }
        var pixels = picture.GetPixels32();
        int wide = picture.width;
        Object.DestroyImmediate(picture);

        bool Covered(Vector3Int c)
        {
            int n = 0;
            for (int x = 0; x < Ppu; x++)
                for (int y = 0; y < Ppu; y++)
                {
                    var p = pixels[(c.y - area.yMin) * Ppu * wide + y * wide + (c.x - area.xMin) * Ppu + x];
                    if (!(p.r > 250 && p.g < 5 && p.b > 250)) n++;
                }
            return n >= Leaves * Ppu * Ppu || stones.Any(s => Mathf.Min(s.max.x, c.x + 1) - Mathf.Max(s.min.x, c.x) > 0.5f && s.min.y > c.y - 0.2f && s.min.y < c.y + 0.8f);
        }

        var sides = new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
        var start = all.First(t => t.name == "Waypoint_ToVillage").position;
        var reached = new HashSet<Vector3Int> { forest.WorldToCell(start) };
        var queue = new Queue<Vector3Int>(reached);
        var opened = new List<Vector3Int>();
        var inside = new RectInt(area.x + 1, area.y + 1, area.width - 2, area.height - 2);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var side in sides)
            {
                var c = at + side;
                if (!inside.Contains((Vector2Int)c) || reached.Contains(c) || other.HasTile(c)) continue;
                if (forest.HasTile(c))
                {
                    if (Covered(c)) continue;
                    opened.Add(c);
                }
                reached.Add(c);
                queue.Enqueue(c);
            }
        }
        foreach (var c in opened) forest.SetTile(c, null);
        if (forest.TryGetComponent(out TilemapCollider2D tiles))
        {
            tiles.enabled = false; tiles.enabled = true;
            tiles.ProcessTilemapChanges();
        }
        if (forest.TryGetComponent(out CompositeCollider2D shape)) shape.GenerateGeometry();

        // Trees deep in the forest have no trunk collider. Where he can now get to one, it needs it.
        int trunks = 0;
        foreach (var t in trees)
        {
            var body = t.GetComponent<SpriteRenderer>();
            if (t.GetComponent<Collider2D>() != null || body.sprite == null || !int.TryParse(body.sprite.name.Substring(body.sprite.name.Length - 1), out int which) || which > 2) continue;
            var foot = forest.WorldToCell(new Vector3(t.position.x, t.position.y + t.position.z + 0.2f));
            bool near = false;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) near |= reached.Contains(foot + new Vector3Int(x, y, 0));
            if (!near) continue;
            MapShadows.TrunkOnly(t.gameObject.AddComponent<BoxCollider2D>(), body.sprite, which);
            trunks++;
        }

        int minX = reached.Min(c => c.x), maxX = reached.Max(c => c.x), minY = reached.Min(c => c.y), maxY = reached.Max(c => c.y);
        Debug.Log($"[Forest] Opened {opened.Count} squares, {trunks} more trunks solid. He can reach x {minX}..{maxX}, y {minY}..{maxY}.");
    }

    static float R(System.Random r) => (float)r.NextDouble() * 2f - 1f;

    static bool Surrounded(HashSet<Vector3Int> cells, Vector3Int c, int rx, int ry)
    {
        for (int dx = -rx; dx <= rx; dx++)
            for (int dy = -ry; dy <= ry; dy++)
                if (!cells.Contains(new Vector3Int(c.x + dx, c.y + dy, 0))) return false;
        return true;
    }

    static Tilemap Find(string name)
    {
        var world = GameObject.Find("World");
        var t = world != null ? world.transform.Find(name) : null;
        return t != null ? t.GetComponent<Tilemap>() : null;
    }

    internal static Tilemap ChildTilemap(string name, int order, bool collider)
    {
        var existing = Find(name);
        if (existing != null) return existing;
        var world = GameObject.Find("World");
        if (world == null) { world = new GameObject("World", typeof(Grid)); Undo.RegisterCreatedObjectUndo(world, "Forest"); }
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, "Forest");
        go.transform.SetParent(world.transform, false);
        var r = go.GetComponent<TilemapRenderer>();
        r.sortingLayerName = "Default";
        r.sortingOrder = order;
        go.AddComponent<HideInPlay>();
        if (collider) go.AddComponent<TilemapCollider2D>();
        return go.GetComponent<Tilemap>();
    }

    internal static Tile MarkerTile()
    {
        string tilePath = KitFolder + "/ForestMarker.asset", pngPath = KitFolder + "/ForestMarker.png";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile != null) return tile;
        WorldKit.BlockerTile(); // makes sure the folder exists
        var tex = new Texture2D(16, 16);
        var px = new Color[256];
        for (int i = 0; i < 256; i++) px[i] = new Color(0.1f, 0.8f, 0.2f, 0.5f);
        for (int i = 0; i < 16; i++) px[i] = px[i * 16] = px[240 + i] = px[i * 16 + 15] = new Color(0f, 0.5f, 0.1f, 1f);
        tex.SetPixels(px);
        System.IO.File.WriteAllBytes(pngPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(pngPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = 16;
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
