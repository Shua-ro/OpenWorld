using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Bake Minimap (also runs by itself whenever a zone is saved).
///
/// Draws a clean map: 2 pixels per tile, flat colours for grass, dirt and water, and
/// the forest as one dark mass. Anything the player can't walk to counts as forest.
/// Buildings and solid props keep their own colour.
/// A zone without a "ForestArea" tilemap is indoors (a dungeon): one flat floor colour where "Ground" has a tile
/// and no "Wall..." tilemap does, and a dark stone mass everywhere else (the "forest" below).
/// A zone = a scene in the build's list with a "World" grid (WorldMap, Village...).
/// Saves Art/UI/Minimap/&lt;Scene&gt;_map.png and Resources/Minimaps/&lt;Scene&gt;.asset, which MinimapUI loads.
/// </summary>
[InitializeOnLoad]
public static class MinimapBaker
{
    const string Folder = "Assets/_Project/Art/UI/Minimap/";
    const string DataFolder = "Assets/_Project/Resources/Minimaps/";
    const int Ppu = 2; // map pixels per tile

    static readonly Color32 Grass = new Color32(134, 160, 78, 255), Dirt = new Color32(217, 176, 119, 255),
        Water = new Color32(70, 112, 168, 255), Forest = new Color32(52, 78, 44, 255), ForestEdge = new Color32(32, 50, 32, 255),
        Rock = new Color32(44, 36, 50, 255), RockEdge = new Color32(84, 72, 92, 255), Floor = new Color32(150, 142, 164, 255);

    enum Kind : byte { Forest, Grass, Dirt, Water, Thing }

    static MinimapBaker()
    {
        // Keeps the map up to date: no need to remember to bake.
        EditorSceneManager.sceneSaved += scene =>
        {
            if (Application.isPlaying || !IsZone(scene)) return;
            // Remembered in SessionState: it survives the reload when Play is pressed right after saving.
            var waiting = Waiting();
            if (!waiting.Contains(scene.name)) waiting.Add(scene.name);
            SessionState.SetString(Pending, string.Join("|", waiting));
            EditorApplication.delayCall += BakePending;
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) BakePending();
        };
    }

    const string Pending = "MinimapBakeWaiting";

    static List<string> Waiting() => SessionState.GetString(Pending, "").Split('|').Where(s => s != "").ToList();

    static bool IsZone(Scene scene) =>
        EditorBuildSettings.scenes.Any(s => s.enabled && s.path == scene.path) && scene.GetRootGameObjects().Any(g => g.name == "World" && g.GetComponent<Grid>() != null);

    static void BakePending()
    {
        // Scenes can't be opened during Play: then it bakes once Play stops.
        if (EditorApplication.isPlayingOrWillChangePlaymode || Waiting().Count == 0) return;
        var waiting = Waiting();
        SessionState.SetString(Pending, "");
        foreach (string zone in waiting) Bake(zone);
    }

    [MenuItem("Tools/OpenWorld/Bake Minimap")]
    static void BakeFromMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        string zone = IsZone(scene) ? scene.name : "WorldMap"; // the open zone
        MinimapData data = Bake(zone);
        if (data != null) Debug.Log($"[Minimap] Baked {data.map.width}x{data.map.height} map of {zone}.");
        else Debug.LogError($"[Minimap] Couldn't bake {zone} (scene or tilemaps not found).");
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
        var readable = new Dictionary<Texture2D, Texture2D>();
        try
        {
            var roots = scene.GetRootGameObjects();
            var all = roots.SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).Where(t => t.gameObject.activeInHierarchy).ToList();
            // Draw order = the game's: sorting layer, then order in layer.
            var maps = all.Where(t => t.GetComponent<HideInPlay>() == null)
                          .OrderBy(t => SortingLayer.GetLayerValueFromID(t.GetComponent<TilemapRenderer>()?.sortingLayerID ?? 0))
                          .ThenBy(t => t.GetComponent<TilemapRenderer>()?.sortingOrder ?? 0).ToList();
            if (maps.Count == 0) return null;
            Tilemap forestArea = all.FirstOrDefault(t => t.name == "ForestArea");
            bool indoors = forestArea == null;

            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            foreach (var t in maps)
            {
                t.CompressBounds();
                if (t.cellBounds.size.x == 0) continue;
                lo = Vector2.Min(lo, t.CellToWorld(t.cellBounds.min));
                hi = Vector2.Max(hi, t.CellToWorld(t.cellBounds.max));
            }
            var min = new Vector2Int(Mathf.FloorToInt(lo.x) - 1, Mathf.FloorToInt(lo.y) - 1);
            int w = (Mathf.CeilToInt(hi.x) + 1 - min.x) * Ppu, h = (Mathf.CeilToInt(hi.y) + 1 - min.y) * Ppu;

            var kind = new Kind[w * h];
            var own = new Color[w * h]; // colour of Kind.Thing pixels
            var quarter = new Dictionary<(Sprite, int), Color>();
            Vector3 World(int x, int y) => new Vector3(min.x + (x + 0.5f) / Ppu, min.y + (y + 0.5f) / Ppu, 0f);

            // ---- tiles: work out what each map pixel is
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector3 p = World(x, y);
                if (indoors)
                {
                    bool Has(Tilemap t) => t.HasTile(t.WorldToCell(p));
                    if (all.Any(t => t.name == "Ground" && Has(t)) && !all.Any(t => t.name.StartsWith("Wall") && Has(t)))
                    {
                        kind[y * w + x] = Kind.Thing;
                        own[y * w + x] = (Color)Floor;
                    }
                    continue;
                }
                Color c = Color.clear;
                bool water = false, building = false;
                foreach (var t in maps)
                {
                    Vector3Int cell = t.WorldToCell(p);
                    Sprite s = t.GetSprite(cell);
                    if (s == null) continue;
                    int part = (x & 1) + 2 * (y & 1); // the quarter of the tile under this pixel
                    if (!quarter.TryGetValue((s, part), out Color avg))
                    {
                        Rect r = s.textureRect;
                        int qw = Mathf.Max(1, (int)r.width / 2), qh = Mathf.Max(1, (int)r.height / 2);
                        quarter[(s, part)] = avg = BlockAverage(Readable(s.texture, readable), (int)r.x + (part & 1) * qw, (int)r.y + (part >> 1) * qh, qw, qh);
                    }
                    avg *= t.color * t.GetColor(cell);
                    if (avg.a < 0.3f) continue;
                    c = Color.Lerp(c, new Color(avg.r, avg.g, avg.b, 1f), avg.a);
                    water = s.name.StartsWith("Water");
                    building = !t.name.StartsWith("Ground");
                }
                int i = y * w + x;
                if (c.a <= 0f || (forestArea != null && forestArea.HasTile(forestArea.WorldToCell(p)))) continue; // Kind.Forest
                own[i] = c;
                kind[i] = building ? Kind.Thing
                        : water || c.b > c.r + 0.06f ? Kind.Water
                        : c.r > c.g + 0.05f ? Kind.Dirt
                        : c.g > c.b + 0.05f ? Kind.Grass
                        : Kind.Thing; // stone floors etc. keep their colour
            }

            // Smooth road edges: a grass pixel with dirt above and below is part of the road.
            var smooth = (Kind[])kind.Clone();
            for (int y = 1; y < h - 1; y++)
            for (int x = 0; x < w; x++)
                if (kind[y * w + x] == Kind.Grass && kind[(y - 1) * w + x] == Kind.Dirt && kind[(y + 1) * w + x] == Kind.Dirt) smooth[y * w + x] = Kind.Dirt;
            kind = smooth;

            // ---- trees join the forest mass; solid props are drawn as themselves
            foreach (var sr in roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(false)))
            {
                if (!sr.enabled || sr.sprite == null || !IsScenery(sr)) continue;
                Bounds b = sr.bounds;
                bool tree = IsTree(sr.transform);
                if (!tree && (Mathf.Max(b.size.x, b.size.y) < 0.9f || !HasCollider(sr.transform))) continue; // tufts, pebbles
                if (tree) b.SetMinMax(new Vector3(b.min.x, b.min.y + b.size.y * 0.35f), b.max); // canopy only
                Color avg = Color.clear;
                if (!tree)
                {
                    Rect r = sr.sprite.textureRect;
                    avg = BlockAverage(Readable(sr.sprite.texture, readable), (int)r.x, (int)r.y, (int)r.width, (int)r.height) * sr.color;
                }
                for (int y = Mathf.Max(0, (int)((b.min.y - min.y) * Ppu)); y < Mathf.Min(h, (b.max.y - min.y) * Ppu); y++)
                for (int x = Mathf.Max(0, (int)((b.min.x - min.x) * Ppu)); x < Mathf.Min(w, (b.max.x - min.x) * Ppu); x++)
                {
                    Vector3 p = World(x, y);
                    float dx = (p.x - b.center.x) / b.extents.x, dy = (p.y - b.center.y) / b.extents.y;
                    int i = y * w + x;
                    if (tree) { if (dx * dx + dy * dy <= 1f && kind[i] == Kind.Grass) kind[i] = Kind.Forest; }
                    else if (Mathf.Abs(dx) <= 1f && Mathf.Abs(dy) <= 1f && kind[i] != Kind.Forest) { kind[i] = Kind.Thing; own[i] = new Color(avg.r, avg.g, avg.b, 1f); }
                }
            }

            // ---- fill the little gaps between trees, then drop everything the player can't reach
            for (int pass = 0; pass < 2; pass++)
            {
                var next = (Kind[])kind.Clone();
                for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x, n = 0;
                    if (kind[i] != Kind.Grass) continue;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (kind[i + dy * w + dx] == Kind.Forest) n++;
                    if (n >= 5) next[i] = Kind.Forest;
                }
                kind = next;
            }

            // Slivers of grass (a stream bank, a gap behind the trees) are too narrow to walk: only keep
            // grass that is part of an open 1.5 x 1.5 tile square.
            var wide = new bool[w * h];
            for (int y = 0; y + 3 <= h; y++)
            for (int x = 0; x + 3 <= w; x++)
            {
                bool open = true;
                for (int k = 0; k < 9 && open; k++) { Kind at = kind[(y + k / 3) * w + x + k % 3]; open = at != Kind.Forest && at != Kind.Water; }
                if (open) for (int k = 0; k < 9; k++) wide[(y + k / 3) * w + x + k % 3] = true;
            }
            for (int i = 0; i < kind.Length; i++) if (kind[i] == Kind.Grass && !wide[i]) kind[i] = Kind.Forest;

            var reached = new bool[w * h];
            var queue = new Queue<int>();
            foreach (var start in roots.SelectMany(r => r.GetComponentsInChildren<Waypoint>(true)).Select(c => c.transform.position)
                         .Concat(roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(t => t.CompareTag("RespawnPoint")).Select(t => t.position)))
            {
                int x = (int)((start.x - min.x) * Ppu), y = (int)((start.y - min.y) * Ppu);
                if (x >= 0 && y >= 0 && x < w && y < h && !reached[y * w + x]) { reached[y * w + x] = true; queue.Enqueue(y * w + x); }
            }
            bool anyStart = queue.Count > 0;
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % w, y = i / w;
                void Visit(int nx, int ny)
                {
                    int j = ny * w + nx;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || reached[j] || kind[j] == Kind.Forest) return;
                    reached[j] = true;
                    if (kind[j] != Kind.Water) queue.Enqueue(j); // can't swim along the stream
                }
                Visit(x - 1, y); Visit(x + 1, y); Visit(x, y - 1); Visit(x, y + 1);
            }
            if (anyStart) for (int i = 0; i < kind.Length; i++) if (!reached[i] && kind[i] != Kind.Water) kind[i] = Kind.Forest;

            // ---- paint; the forest gets a darker rim where it meets open land (not water)
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                bool rim = false;
                if (kind[i] == Kind.Forest)
                    for (int dy = -1; dy <= 1 && !rim; dy++) for (int dx = -1; dx <= 1 && !rim; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        Kind k = kind[ny * w + nx];
                        rim = k == Kind.Grass || k == Kind.Dirt || k == Kind.Thing;
                    }
                pixels[i] = kind[i] switch { Kind.Forest => indoors ? (rim ? RockEdge : Rock) : rim ? ForestEdge : Forest, Kind.Grass => Grass, Kind.Dirt => Dirt, Kind.Water => Water, _ => (Color32)own[i] };
            }
            return Save(sceneName, pixels, w, h, min);
        }
        finally
        {
            foreach (var tex in readable.Values) Object.DestroyImmediate(tex);
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Also used by TownBuilder, whose zone has no tiles to bake.</summary>
    internal static MinimapData Save(string sceneName, Color32[] pixels, int w, int h, Vector2Int min)
    {
        var map = new Texture2D(w, h, TextureFormat.RGBA32, false);
        map.SetPixels32(pixels);
        map.Apply();
        byte[] png = map.EncodeToPNG();
        Object.DestroyImmediate(map);

        Directory.CreateDirectory(Folder);
        string pngPath = Folder + sceneName + "_map.png";
        if (!File.Exists(pngPath) || !File.ReadAllBytes(pngPath).SequenceEqual(png)) // unchanged map = nothing to commit
        {
            File.WriteAllBytes(pngPath, png);
            AssetDatabase.ImportAsset(pngPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp; // past the edge the forest just carries on
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }

        Directory.CreateDirectory(DataFolder);
        string dataPath = DataFolder + sceneName + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<MinimapData>(dataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<MinimapData>();
            AssetDatabase.CreateAsset(data, dataPath);
        }
        data.sceneName = sceneName;
        data.map = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
        data.worldMin = min;
        data.pixelsPerUnit = Ppu;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        return data;
    }

    static bool IsTree(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name.Contains("Tree")) return true;
        return false;
    }

    static bool HasCollider(Transform t) =>
        t.GetComponent<Collider2D>() != null || (t.parent != null && t.parent.GetComponent<Collider2D>() != null);

    /// <summary>Scenery = not a character, enemy, NPC, item, waypoint (it has a marker) or anything on the player.</summary>
    static bool IsScenery(SpriteRenderer sr)
    {
        if (sr.name is MapShadows.Name or "MoonRim") return false;
        if (sr.GetComponentInParent<Health>() != null) return false;          // player + enemies
        if (sr.GetComponentInParent<ItemPickup>() != null) return false;
        if (sr.GetComponentInParent<Player>() != null) return false;
        if (sr.GetComponentInParent<Waypoint>() != null) return false;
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

    /// <summary>Copies a texture through the GPU so it doesn't need Read/Write enabled.</summary>
    static Texture2D Readable(Texture2D src, Dictionary<Texture2D, Texture2D> cache)
    {
        if (cache.TryGetValue(src, out Texture2D copy)) return copy;
        var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        copy.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return cache[src] = copy;
    }
}
