using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > OpenWorld > Map > 1. Fix Layers
/// Draw order comes from y + z of a thing's root. Everything whose root is not at its foot gets the difference as z
/// (standing things here, characters with SortAtFeet), so what stands lower on the screen is always in front.
/// Small things you can walk over lie flat under everybody. Stones from about knee height up get a solid base as deep as
/// they look, so the hero stops behind them instead of inside them.
/// </summary>
public static class MapSorting
{
    public const string Flat = "FrontObjects"; // over the ground, under everything that stands
    public const string ShadowName = "Shadow"; // MapShadows makes them
    const float HeroFeet = 0.44f, SlimeFeet = 0.16f;

    [MenuItem("Tools/OpenWorld/Map/1. Fix Layers")]
    static void Run()
    {
        Axis();
        // Characters
        Feet("Assets/_Project/Prefabs/Enemy/slime.prefab", SlimeFeet);
        InScene("Assets/_Project/Scenes/Bootstrap.unity", s => Feet(s, "Player"));
        InScene("Assets/_Project/Scenes/Village.unity", s => Feet(s, "Elda"));
        InScene("Assets/_Project/Scenes/WorldMap.unity", Sort);
        Debug.Log("[Map] Layers done.");
    }

    static void Axis()
    {
        var axis = new Vector3(0f, 1f, 1f);
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = axis;
        foreach (var guid in AssetDatabase.FindAssets("t:Renderer2DData"))
        {
            var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
            so.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
            so.FindProperty("m_TransparencySortAxis").vector3Value = axis;
            so.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets();
    }

    static void Feet(string prefab, float feet)
    {
        var root = PrefabUtility.LoadPrefabContents(prefab);
        Feet(root, feet);
        PrefabUtility.SaveAsPrefabAsset(root, prefab);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static void Feet(Scene scene, string name)
    {
        var t = All(scene).FirstOrDefault(x => x.name == name);
        if (t != null) Feet(t.gameObject, HeroFeet); else Debug.LogWarning("[Map] No " + name + " in " + scene.name);
    }

    static void Feet(GameObject go, float feet)
    {
        if (!go.TryGetComponent(out SortAtFeet s)) s = go.AddComponent<SortAtFeet>();
        s.feet = feet;
        EditorUtility.SetDirty(go);
    }

    /// <summary>Trees and props of a scene.</summary>
    public static void Sort(Scene scene)
    {
        Stones(scene);
        int raised = 0, flat = 0;
        foreach (var group in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SortingGroup>(true)))
        {
            if (group.sortAtRoot || group.GetComponentInParent<Health>(true) != null || group.GetComponentInParent<ItemPickup>(true) != null) continue;
            var t = group.transform;
            var r = group.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x => x.name != ShadowName && x.sprite != null);
            float foot;
            if (group.name == "WakingHero") foot = HeroFeet;
            else if (r == null) continue;
            else if (r.sprite.name.StartsWith("TX Plant_") && t.name.Contains("Tree")) foot = t.position.y - r.bounds.min.y;
            else foot = 0f; // props stand on their root already
            if (foot != 0f) raised++;
            if (!Mathf.Approximately(t.position.z, -foot)) t.position = new Vector3(t.position.x, t.position.y, -foot);

            bool small = r != null && r.sprite.name.StartsWith("TX Props_") && r.bounds.size.y < 0.6f && group.GetComponentInChildren<Collider2D>(true) == null;
            if (small) { group.sortingLayerName = Flat; group.sortingOrder = 3; flat++; }
        }
        Debug.Log($"[Map] {scene.name}: {raised} sorted by their foot, {flat} lie flat.");
    }

    // The pack's stones, except the pebble (44).
    static readonly string[] SolidStones = { "TX Props_43", "TX Props_45", "TX Props_46", "TX Props_47", "TX Props_48", "TX Props_49", "TX Props_50", "TX Props_51" };

    // They are seen from above: most of a low stone's picture is its top, so its base is nearly as deep as the picture is high.
    static void Stones(Scene scene)
    {
        int n = 0;
        foreach (var t in All(scene).Where(t => SolidStones.Contains(t.name) && t.GetComponent<SortingGroup>() != null))
        {
            var r = t.Find("Sprite").GetComponent<SpriteRenderer>();
            if (!t.TryGetComponent(out BoxCollider2D box)) box = t.gameObject.AddComponent<BoxCollider2D>();
            Vector2 size = r.sprite.bounds.size;
            box.size = new Vector2(size.x * 0.8f, size.y * (size.y < 1f ? 0.7f : 0.5f));
            box.offset = new Vector2(r.transform.localPosition.x + r.sprite.bounds.center.x, box.size.y * 0.5f + 0.03f);
            var group = t.GetComponent<SortingGroup>();
            group.sortingLayerName = "Players";
            group.sortingOrder = 0;
            n++;
        }
        Debug.Log($"[Map] {scene.name}: {n} solid stones.");
    }

    // ------------------------------------------------------------ used by the other map steps

    public static System.Collections.Generic.IEnumerable<Transform> All(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true));

    /// <summary>Opens a scene next to the others if it isn't open, changes and saves it.</summary>
    public static void InScene(string path, System.Action<Scene> change)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        change(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
    }
}
