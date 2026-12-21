using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Bake Minimap
///
/// Draws a small pixel map of a scene's tilemaps: one pixel per world unit, each
/// pixel the average colour of the tiles drawn there (layered like the game draws
/// them). Tiles with colliders (walls, buildings) get a darker outline.
/// Saves Art/UI/Minimap/&lt;Scene&gt;_map.png and a MinimapData asset next to it.
/// Run again after editing the world.
/// </summary>
public static class MinimapBaker
{
    const string Folder = "Assets/_Project/Art/UI/Minimap/";
    public const string WorldScene = "WorldMap";

    [MenuItem("Tools/OpenWorld/Bake Minimap")]
    static void BakeFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        MinimapData data = Bake(WorldScene);
        EditorUtility.DisplayDialog("Bake Minimap", data != null
            ? $"Baked {data.map.width}x{data.map.height} map of {WorldScene}.\nRun Build Inventory UI if the minimap isn't showing it yet."
            : $"Couldn't bake {WorldScene} (scene or tilemaps not found).", "OK");
    }

    /// <summary>Bakes the scene's map and returns its data asset (or null).</summary>
    public static MinimapData Bake(string sceneName)
    {
        string path = AssetDatabase.FindAssets("t:Scene " + sceneName).Select(AssetDatabase.GUIDToAssetPath)
                                   .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == sceneName);
        if (path == null) return null;

        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var maps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Tilemap>(true))
                            .Where(t => t.gameObject.activeInHierarchy && t.GetComponent<HideInPlay>() == null).ToList();
            if (maps.Count == 0) return null;

            // Draw order = the game's: sorting layer, then order in layer.
            maps = maps.OrderBy(t => SortingLayer.GetLayerValueFromID(t.GetComponent<TilemapRenderer>()?.sortingLayerID ?? 0))
                       .ThenBy(t => t.GetComponent<TilemapRenderer>()?.sortingOrder ?? 0).ToList();

            Bounds world = new Bounds();
            bool first = true;
            foreach (var t in maps)
            {
                t.CompressBounds();
                if (t.cellBounds.size.x == 0) continue;
                Bounds b = new Bounds();
                b.SetMinMax(t.CellToWorld(t.cellBounds.min), t.CellToWorld(t.cellBounds.max));
                if (first) { world = b; first = false; } else world.Encapsulate(b);
            }

            Vector2Int min = new Vector2Int(Mathf.FloorToInt(world.min.x) - 1, Mathf.FloorToInt(world.min.y) - 1);
            Vector2Int max = new Vector2Int(Mathf.CeilToInt(world.max.x) + 1, Mathf.CeilToInt(world.max.y) + 1);
            int w = max.x - min.x, h = max.y - min.y;

            var colors = new Color[w * h];
            var solid = new bool[w * h];
            var tileColor = new Dictionary<Sprite, Color>();
            var readable = new Dictionary<Texture2D, Texture2D>();

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector3 p = new Vector3(min.x + x + 0.5f, min.y + y + 0.5f, 0f);
                Color c = Color.clear;
                foreach (var t in maps)
                {
                    Vector3Int cell = t.WorldToCell(p);
                    Sprite s = t.GetSprite(cell);
                    if (s == null) continue;
                    if (!tileColor.TryGetValue(s, out Color avg))
                        tileColor[s] = avg = Average(s, readable);
                    avg *= t.color * t.GetColor(cell);
                    // "over" blend, using how much of the tile is covered as its strength
                    c = Color.Lerp(c, new Color(avg.r, avg.g, avg.b, 1f), avg.a);
                    if (t.GetComponent<TilemapCollider2D>() != null && t.GetColliderType(cell) != Tile.ColliderType.None && avg.a > 0.3f)
                        solid[y * w + x] = true;
                }
                colors[y * w + x] = c;
            }

            // Placed objects (trees, houses, props): each shrunk to map pixels and drawn
            // over the tiles in the game's draw order. Characters, enemies and items are skipped.
            var props = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(false))
                .Where(sr => sr.enabled && sr.sprite != null && IsScenery(sr))
                .OrderBy(sr => SortingLayer.GetLayerValueFromID(sr.sortingLayerID))
                .ThenBy(sr => sr.sortingOrder)
                .ThenByDescending(sr => sr.bounds.center.y);
            foreach (var sr in props)
            {
                Bounds b = sr.bounds;
                Rect r = sr.sprite.textureRect;
                if (!readable.ContainsKey(sr.sprite.texture)) Average(sr.sprite, readable); // makes the readable copy
                Texture2D tex = readable[sr.sprite.texture];
                int x0 = Mathf.FloorToInt(b.min.x) - min.x, x1 = Mathf.CeilToInt(b.max.x) - min.x;
                int y0 = Mathf.FloorToInt(b.min.y) - min.y, y1 = Mathf.CeilToInt(b.max.y) - min.y;
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++)
                {
                    // The part of the sprite that falls inside this 1x1 map pixel.
                    float u0 = Mathf.Clamp01((min.x + x - b.min.x) / b.size.x), u1 = Mathf.Clamp01((min.x + x + 1 - b.min.x) / b.size.x);
                    float v0 = Mathf.Clamp01((min.y + y - b.min.y) / b.size.y), v1 = Mathf.Clamp01((min.y + y + 1 - b.min.y) / b.size.y);
                    if (sr.flipX) { float t = 1f - u0; u0 = 1f - u1; u1 = t; }
                    if (sr.flipY) { float t = 1f - v0; v0 = 1f - v1; v1 = t; }
                    int px0 = (int)(r.x + u0 * r.width), px1 = Mathf.Max(px0 + 1, (int)(r.x + u1 * r.width));
                    int py0 = (int)(r.y + v0 * r.height), py1 = Mathf.Max(py0 + 1, (int)(r.y + v1 * r.height));
                    Color avg = BlockAverage(tex, px0, py0, px1 - px0, py1 - py0) * sr.color;
                    if (avg.a < 0.35f) continue; // mostly empty here: let the ground show
                    int i = y * w + x;
                    colors[i] = Color.Lerp(colors[i], new Color(avg.r, avg.g, avg.b, 1f), Mathf.Clamp01(avg.a * 1.3f));
                    solid[i] = true; // outline props too, so they read as shapes
                }
            }

            // Darker outline where solid things meet open ground, so buildings read clearly.
            var outlined = (Color[])colors.Clone();
            for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int i = y * w + x;
                if (!solid[i]) continue;
                if (!solid[i - 1] || !solid[i + 1] || !solid[i - w] || !solid[i + w])
                    outlined[i] = Color.Lerp(colors[i], new Color(0.16f, 0.12f, 0.1f, colors[i].a), 0.45f);
            }

            foreach (var tex in readable.Values) Object.DestroyImmediate(tex);

            var map = new Texture2D(w, h, TextureFormat.RGBA32, false);
            map.SetPixels(outlined);
            map.Apply();
            Directory.CreateDirectory(Folder);
            string pngPath = Folder + sceneName + "_map.png";
            File.WriteAllBytes(pngPath, map.EncodeToPNG());
            Object.DestroyImmediate(map);

            AssetDatabase.ImportAsset(pngPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();

            string dataPath = Folder + sceneName + "_minimap.asset";
            var data = AssetDatabase.LoadAssetAtPath<MinimapData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<MinimapData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.sceneName = sceneName;
            data.map = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
            data.worldMin = min;
            data.pixelsPerUnit = 1f;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Scenery = not a character, enemy, NPC, item, or anything on the player.</summary>
    static bool IsScenery(SpriteRenderer sr)
    {
        if (sr.GetComponentInParent<Health>() != null) return false;          // player + enemies
        if (sr.GetComponentInParent<ItemPickup>() != null) return false;
        if (sr.GetComponentInParent<Player>() != null) return false;
        for (Transform t = sr.transform; t != null; t = t.parent)
            if (t.CompareTag("Npc") || t.CompareTag("Item") || t.CompareTag("Enemy") || t.CompareTag("Player")) return false;
        return true;
    }

    /// <summary>Alpha-weighted average colour of a block of pixels; alpha = coverage.</summary>
    static Color BlockAverage(Texture2D tex, int x, int y, int bw, int bh)
    {
        x = Mathf.Clamp(x, 0, tex.width - 1); y = Mathf.Clamp(y, 0, tex.height - 1);
        bw = Mathf.Clamp(bw, 1, tex.width - x); bh = Mathf.Clamp(bh, 1, tex.height - y);
        Color[] px = tex.GetPixels(x, y, bw, bh);
        float a = 0f; Vector3 sum = Vector3.zero;
        foreach (var c in px) { a += c.a; sum += new Vector3(c.r, c.g, c.b) * c.a; }
        if (a <= 0f) return Color.clear;
        sum /= a;
        return new Color(sum.x, sum.y, sum.z, a / px.Length);
    }

    /// <summary>Average colour of a sprite; alpha = how much of it is covered.</summary>
    static Color Average(Sprite s, Dictionary<Texture2D, Texture2D> readable)
    {
        Texture2D src = s.texture;
        if (!readable.TryGetValue(src, out Texture2D copy))
        {
            // Copy through the GPU so the texture doesn't need Read/Write enabled.
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            readable[src] = copy;
        }

        Rect r = s.textureRect;
        Color[] px = copy.GetPixels((int)r.x, (int)r.y, Mathf.Max(1, (int)r.width), Mathf.Max(1, (int)r.height));
        float a = 0f; Vector3 sum = Vector3.zero;
        foreach (var c in px) { a += c.a; sum += new Vector3(c.r, c.g, c.b) * c.a; }
        if (a <= 0f) return Color.clear;
        sum /= a;
        return new Color(sum.x, sum.y, sum.z, a / px.Length);
    }
}
