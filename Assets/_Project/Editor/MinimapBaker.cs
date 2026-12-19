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
                            .Where(t => t.gameObject.activeInHierarchy).ToList();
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
