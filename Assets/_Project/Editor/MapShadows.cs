using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Map > 2. Add Shadows
/// Gives everything that stands in WorldMap a shadow: a dark spot where it touches the ground and its shape falling to the
/// lower right (light from the upper left, as in the art pack). Trees come in three shapes; those deep in the forest are a
/// step darker and have no shadow of their own. Safe to run again. Pictures: Tools/Redesign/Map_Pass/make_map_art.py.
/// </summary>
public static class MapShadows
{
    public const string Name = MapSorting.ShadowName;
    const string Art = "Assets/_Project/Art/World/Map/", Lists = "Tools/Redesign/Map_Pass/", TreePath = "Assets/_Project/Prefabs/Tree.prefab", Trees = "Assets/_Project/Prefabs/Trees/";
    const string MaterialPath = "Assets/_Project/Art/VFX/GroundShadow.mat";

    static Dictionary<string, Sprite> shapes;
    static Material material;

    [MenuItem("Tools/OpenWorld/Map/2. Add Shadows")]
    static void Run()
    {
        Load(true);
        MakeTrees();
        Slime();
        MapSorting.InScene("Assets/_Project/Scenes/WorldMap.unity", scene => { ReplaceTrees(scene); MapSorting.Sort(scene); Props(scene); });
        AssetDatabase.SaveAssets();
        Debug.Log("[Map] Shadows done.");
    }

    static void Load(bool import)
    {
        if (import)
            foreach (var (sheet, ppu) in new[] { ("Shadows", 32), ("Shadows48", 48) })
                EldaArtBuilder.Slice(Art + sheet + ".png", File.ReadAllLines(Lists + sheet + ".txt").Select(l => l.Split('|'))
                    .Select(p => ("Shadow " + p[0], new Rect(int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]), int.Parse(p[4])))).ToList(), SpriteAlignment.Center, new Vector2(0.5f, 0.5f), ppu: ppu);
        shapes = new[] { "Shadows", "Shadows48" }.SelectMany(s => AssetDatabase.LoadAllAssetsAtPath(Art + s + ".png")).OfType<Sprite>().ToDictionary(s => s.name.Substring(7));
        material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null) { material = new Material(Shader.Find("OpenWorld/Ground Shadow")); AssetDatabase.CreateAsset(material, MaterialPath); }
    }

    /// <summary>The shadow is a group of its own, sorted with the ground and not with the thing it belongs to.</summary>
    public static void Add(SpriteRenderer thing, Transform parent)
    {
        if (shapes == null || material == null) Load(false);
        var old = parent.Find(Name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        if (thing.sprite == null || !shapes.TryGetValue(thing.sprite.name.StartsWith("Slime_") ? "Slime" : thing.sprite.name, out var shape)) return;
        var go = new GameObject(Name);
        go.transform.SetParent(parent, false);
        go.transform.position = thing.transform.TransformPoint(thing.sprite.bounds.center);
        var group = go.AddComponent<SortingGroup>();
        group.sortAtRoot = true;
        group.sortingLayerName = MapSorting.Flat;
        group.sortingOrder = 5;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = shape;
        r.sharedMaterial = material;
        r.sortingLayerName = MapSorting.Flat;
    }

    /// <summary>Everything in the scene with a drawn shadow that isn't a tree or an enemy.</summary>
    public static void Props(Scene scene)
    {
        foreach (var group in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SortingGroup>(true)).ToList())
        {
            if (group == null || group.sortAtRoot || PrefabUtility.IsPartOfPrefabInstance(group.gameObject)) continue;
            var r = group.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x => x.name == "Sprite");
            if (r != null) Add(r, group.transform);
        }
    }

    static void Slime()
    {
        const string path = "Assets/_Project/Prefabs/Enemy/slime.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        Add(root.GetComponent<SpriteRenderer>(), root.transform);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ------------------------------------------------------------ trees

    static readonly string[] Shape = { "TX Plant_0", "TX Plant_1", "TX Plant_2" };

    /// <summary>which: any number, picks one of the three shapes. back: deep in the forest.</summary>
    public static GameObject Tree(int which, bool back)
    {
        which = Mathf.Abs(which) % Shape.Length;
        return AssetDatabase.LoadAssetAtPath<GameObject>(back ? Trees + "Tree_Back_" + which + ".prefab" : which == 0 ? TreePath : Trees + "Tree_" + which + ".prefab");
    }

    static void MakeTrees()
    {
        Directory.CreateDirectory(Trees);
        for (int i = 0; i < Shape.Length; i++)
            foreach (bool back in new[] { false, true })
            {
                var root = PrefabUtility.LoadPrefabContents(TreePath);
                var r = root.GetComponent<SpriteRenderer>();
                r.sprite = RouteBuilder.FindSprite(Shape[i]);
                root.name = "Tree";
                var box = root.GetComponent<BoxCollider2D>();
                if (box != null) TrunkOnly(box, r.sprite, i);
                if (back)
                {
                    foreach (var c in root.GetComponentsInChildren<Collider2D>()) Object.DestroyImmediate(c);
                    r.color = new Color(0.8f, 0.86f, 0.88f);
                    var shadow = root.transform.Find(Name);
                    if (shadow != null) Object.DestroyImmediate(shadow.gameObject);
                }
                else Add(r, root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, back ? Trees + "Tree_Back_" + i + ".prefab" : i == 0 ? TreePath : Trees + "Tree_" + i + ".prefab");
                PrefabUtility.UnloadPrefabContents(root);
            }
    }

    // Only the trunk is solid. Per shape, in pixels of its picture: the trunk's middle from the picture's middle, and its foot above the bottom edge.
    static readonly Vector2[] Trunks = { new(-1f, 0f), new(-2.5f, 16f), new(1f, 0f) };
    static readonly Vector2 TrunkSize = new(0.4f, 0.35f);

    internal static void TrunkOnly(BoxCollider2D box, Sprite picture, int which)
    {
        box.size = TrunkSize;
        box.offset = new Vector2(Trunks[which].x / 32f, picture.bounds.min.y + Trunks[which].y / 32f + TrunkSize.y / 2f);
    }

    // The same trees, with their trunks where they were.
    static void ReplaceTrees(Scene scene)
    {
        int n = 0;
        foreach (var t in MapSorting.All(scene).Where(t => t != null && (t.name == "Tree" || t.name == "Spawn_Tree") && t.GetComponent<SortingGroup>() != null).ToList())
        {
            var r = t.GetComponent<SpriteRenderer>();
            if (r == null || r.sprite == null) continue;
            var foot = new Vector2(t.position.x, r.bounds.min.y);
            bool back = t.GetComponentInChildren<Collider2D>(true) == null;
            float size = Mathf.Abs(t.localScale.y);
            int which = Mathf.FloorToInt(foot.x * 1.7f) * 7 + Mathf.FloorToInt(foot.y * 1.3f) * 13;
            Place(Tree(which, back), t.parent, t.name, foot, size, t.GetSiblingIndex());
            Object.DestroyImmediate(t.gameObject);
            n++;
        }
        Debug.Log($"[Map] {n} trees.");
    }

    /// <summary>Puts a tree with its trunk at this spot, sorted by it.</summary>
    public static GameObject Place(GameObject prefab, Transform parent, string name, Vector2 foot, float size, int index = -1)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        float below = -prefab.GetComponent<SpriteRenderer>().sprite.bounds.min.y * size;
        go.transform.localScale = new Vector3(size, size, 1f);
        go.transform.position = new Vector3(foot.x, foot.y + below, -below);
        if (index >= 0) go.transform.SetSiblingIndex(index);
        return go;
    }
}
