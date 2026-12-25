using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Map > 4. Dress Ground
/// Makes the grass of WorldMap less plain: soft darker and lighter patches, tufts near trees and paths, flowers in groups,
/// pebbles, bare earth beside the path, and bushes and stones along the edge of the forest. Nothing here is solid, and bushes
/// only stand where the hero can't walk, so they hide nothing. Safe to run again: it paints its own two tilemaps
/// (GroundPatches, GroundDecor) and WorldProps/Nature.
/// </summary>
public static class MapGround
{
    const string Art = "Assets/_Project/Art/World/Map/", Tiles = "Assets/_Project/Tiles/WorldKit/", Nature = "Assets/_Project/Prefabs/Nature/";
    const int Tuft = 0, Flower = 1, Pebble = 2, Earth = 3;

    static readonly BoundsInt CarvedWords = new(16, 33, 0, 9, 4, 1); // stays plain, so they can be read

    [MenuItem("Tools/OpenWorld/Map/4. Dress Ground")]
    static void Run()
    {
        EdgeTile dark = MapWater.Tile("GrassDark", "GrassDark", 4, 0f), light = MapWater.Tile("GrassLight", "GrassLight", 4, 0f);
        var decor = Decor();
        var plants = Prefabs();
        MapSorting.InScene("Assets/_Project/Scenes/WorldMap.unity", scene => { Paint(scene, dark, light, decor, plants); ForestPainter.OpenGaps(scene); });
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ chance that is the same every time

    static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000;
        }
    }

    // Soft hills and valleys, about `size` cells wide.
    static float Noise(float x, float y, float size, int salt)
    {
        x /= size; y /= size;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = Mathf.SmoothStep(0f, 1f, x - ix), fy = Mathf.SmoothStep(0f, 1f, y - iy);
        return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy, salt), Hash(ix + 1, iy, salt), fx), Mathf.Lerp(Hash(ix, iy + 1, salt), Hash(ix + 1, iy + 1, salt), fx), fy);
    }

    // ------------------------------------------------------------ painting

    static void Paint(Scene scene, EdgeTile dark, EdgeTile light, Tile[] decor, GameObject[] plants)
    {
        Tilemap ground = MapWater.Map(scene, "Ground"), detail = MapWater.Map(scene, "GroundDetail");
        Tilemap[] solid = { MapWater.Map(scene, "Collision"), MapWater.Map(scene, "ForestCollision") };
        Tilemap patches = Layer(ground, "GroundPatches", -95), small = Layer(ground, "GroundDecor", -85);

        bool Grass(Vector3Int c) => ground.HasTile(c) && !detail.HasTile(c);
        bool Water(Vector3Int c) => detail.GetTile(c) is EdgeTile;
        bool Path(Vector3Int c) => detail.HasTile(c) && !Water(c);
        bool Blocked(Vector3Int c) => solid.Any(m => m.HasTile(c));
        bool Near(Vector3Int c, int far, System.Func<Vector3Int, bool> what)
        {
            for (int x = -far; x <= far; x++) for (int y = -far; y <= far; y++) if (what(c + new Vector3Int(x, y))) return true;
            return false;
        }

        // Only what can be seen from where the hero can walk.
        var seen = new List<Vector3Int>();
        foreach (var c in ground.cellBounds.allPositionsWithin)
            if (Grass(c) && !CarvedWords.Contains(c) && Near(c, 3, n => ground.HasTile(n) && !Blocked(n))) seen.Add(c);

        // ---- patches, 3 to 8 cells wide; thin bits are left out
        foreach (var (tile, salt, limit) in new[] { (dark, 11, 0.60f), (light, 23, 0.70f) })
        {
            var want = new HashSet<Vector3Int>(seen.Where(c => !patches.HasTile(c) && Noise(c.x, c.y * 1.4f, 5f, salt) * 0.75f + Noise(c.x, c.y, 2.3f, salt + 1) * 0.25f > limit));
            bool In(Vector3Int c, int x, int y) => want.Contains(c + new Vector3Int(x, y));
            foreach (var c in want)
                if (new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }.Any(q => In(c, q.Item1, 0) && In(c, 0, q.Item2) && In(c, q.Item1, q.Item2))) patches.SetTile(c, tile);
        }
        patches.RefreshAllTiles();

        // ---- small things
        int things = 0;
        foreach (var c in seen)
        {
            float chance = Hash(c.x, c.y, 5);
            bool path = Near(c, 1, Path), edge = Near(c, 1, Blocked), bank = Near(c, 1, Water);
            int kind =
                path && chance < 0.05f ? Earth
                : (bank && chance < 0.22f) || (path && chance < 0.11f) ? Pebble
                : Noise(c.x, c.y, 4f, 41) > 0.6f && chance > 0.5f ? Flower
                : chance > (edge || path || bank ? 0.72f : 0.93f) ? Tuft : -1;
            if (kind < 0) continue;
            small.SetTile(c, decor[kind * 8 + Mathf.FloorToInt(Hash(c.x, c.y, 6) * 8f)]);
            things++;
        }

        // ---- grass that grows into the path
        foreach (var c in detail.cellBounds.allPositionsWithin)
            if (Path(c) && Hash(c.x, c.y, 7) < 0.16f && Near(c, 1, Grass)) small.SetTile(c, decor[Tuft * 8 + Mathf.FloorToInt(Hash(c.x, c.y, 6) * 8f)]);

        // ---- bushes and stones in groups along the forest, on cells he can't walk on
        var props = scene.GetRootGameObjects().First(g => g.name == "WorldProps").transform;
        var old = props.Find("Nature");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var nature = new GameObject("Nature").transform;
        nature.SetParent(props, false);
        var trunks = MapSorting.All(scene).Where(t => t.name == "Tree" || t.name == "Spawn_Tree").Select(t => new Vector2(t.position.x, t.position.y + t.position.z)).ToList();
        var standing = new List<Vector2>();
        foreach (var c in seen)
        {
            if (!Blocked(c) || !Near(c, 1, n => ground.HasTile(n) && !Blocked(n)) || Hash(c.x, c.y, 71) > 0.34f) continue;
            int count = 2 + Mathf.FloorToInt(Hash(c.x, c.y, 72) * 2.5f);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = new Vector2(c.x + 0.5f, c.y + 0.3f) + new Vector2((Hash(c.x, c.y, 80 + i) - 0.5f) * 2.6f, (Hash(c.x, c.y, 90 + i) - 0.5f) * 1.2f);
                at = new Vector2(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f); // whole pixels
                var cell = ground.WorldToCell(at);
                if (!Blocked(cell) || !Grass(cell) || CarvedWords.Contains(cell) || !Blocked(cell + Vector3Int.left) || !Blocked(cell + Vector3Int.right)) continue;
                bool behindIsFree = !Blocked(cell + Vector3Int.up);
                if (trunks.Any(t => Mathf.Abs(t.x - at.x) < 0.5f && Mathf.Abs(t.y - at.y) < 0.3f) || standing.Any(s => Mathf.Abs(s.x - at.x) < 0.65f && Mathf.Abs(s.y - at.y) < 0.35f)) continue;
                // the first is the big one; low plants and stones where something could lie behind them
                int which = behindIsFree || i == 2 ? (Hash(c.x, c.y, 100 + i) < 0.5f ? 0 : 1) : i == 0 ? 2 + Mathf.FloorToInt(Hash(c.x, c.y, 101) * 4f) : Hash(c.x, c.y, 100 + i) < 0.45f ? 6 + Mathf.FloorToInt(Hash(c.x, c.y, 102 + i) * 4f) : 0;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(plants[which], nature);
                go.transform.position = at;
                standing.Add(at);
            }
        }
        Debug.Log($"[Map] {patches.GetUsedTilesCount()} kinds of patches, {things} small things, {standing.Count} bushes and stones.");
    }

    static Tilemap Layer(Tilemap ground, string name, int order)
    {
        var t = ground.transform.parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)).transform;
            t.SetParent(ground.transform.parent, false);
        }
        var from = ground.GetComponent<TilemapRenderer>();
        var r = t.GetComponent<TilemapRenderer>();
        r.sortingLayerID = from.sortingLayerID;
        r.sortingOrder = order;
        r.sharedMaterial = from.sharedMaterial;
        var map = t.GetComponent<Tilemap>();
        map.ClearAllTiles();
        return map;
    }

    // ------------------------------------------------------------ tiles and prefabs

    static Tile[] Decor()
    {
        var frames = Enumerable.Range(0, 32).Select(i => ($"Decor_{i:00}", new Rect(i % 8 * 32, (3 - i / 8) * 32, 32, 32))).ToList();
        EldaArtBuilder.Slice(Art + "Decor.png", frames, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        Directory.CreateDirectory(Tiles + "Decor");
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAllAssetsAtPath(Art + "Decor.png").OfType<Sprite>().OrderBy(s => s.name).Select(s =>
        {
            string path = Tiles + "Decor/" + s.name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
            tile.sprite = s;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }).ToArray();
    }

    // 0, 1 low plants; 2 to 5 bushes; 6 to 9 stones.
    static GameObject[] Prefabs()
    {
        Directory.CreateDirectory(Nature);
        AssetDatabase.Refresh();
        return new[] { "TX Plant_3", "TX Plant_4", "TX Plant_5", "TX Plant_6", "TX Plant_7", "TX Plant_8", "TX Props_45", "TX Props_46", "TX Props_47", "TX Props_48" }.Select(name =>
        {
            var sprite = RouteBuilder.FindSprite(name);
            var root = new GameObject(name.Replace("TX Plant", "Bush").Replace("TX Props", "Stone"));
            root.AddComponent<SortingGroup>().sortingLayerName = "Players";
            var r = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            r.transform.SetParent(root.transform, false);
            r.transform.localPosition = new Vector3(-sprite.bounds.center.x, -sprite.bounds.min.y);
            r.sprite = sprite;
            r.sortingLayerName = "Players";
            MapShadows.Add(r, root.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Nature + root.name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }).ToArray();
    }
}
