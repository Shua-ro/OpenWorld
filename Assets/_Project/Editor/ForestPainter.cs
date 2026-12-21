using System.Collections.Generic;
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
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tree, forest.transform);
                t.name = "Tree";
                t.transform.position = area.GetCellCenterWorld(cell) + new Vector3(R(rng) * Jitter, R(rng) * Jitter, 0f);
                float s = 0.9f + (float)rng.NextDouble() * 0.2f;
                t.transform.localScale = new Vector3(rng.Next(2) == 0 ? s : -s, s, 1f);
                if (Surrounded(cells, cell, 2, 1))
                    foreach (var c2 in t.GetComponentsInChildren<Collider2D>()) Object.DestroyImmediate(c2);
                count++;
            }

        EditorSceneManager.MarkSceneDirty(forest.scene);
        Debug.Log($"[Forest] Placed {count} trees, {cells.Count} forest cells.");
        return count;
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
