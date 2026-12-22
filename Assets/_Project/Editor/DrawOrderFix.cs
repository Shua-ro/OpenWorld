using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Fix Draw Order
/// Puts the player, every prefab with a sprite (trees, props, NPCs, enemies) and the
/// Buildings tilemap on ONE sorting layer ("Players", order 0), each sorted as a group
/// from its root. Then Y-sorting alone decides what's in front: no tree over your head.
/// </summary>
public static class DrawOrderFix
{
    const string Layer = "Players";

    [MenuItem("Tools/OpenWorld/Fix Draw Order")]
    static void Fix()
    {
        int prefabs = 0;
        foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            if (path.EndsWith("/Tree.prefab") || path.Contains("/Props/")) BaseAtRoot(root);
            if (root.GetComponentInChildren<SpriteRenderer>(true) != null) { Group(root); PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; }
            PrefabUtility.UnloadPrefabContents(root);
        }

        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in scene.GetRootGameObjects())
        {
            var player = go.name == "Player" ? go : go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Player")?.gameObject;
            if (player != null) Group(player);
            foreach (var map in go.GetComponentsInChildren<TilemapRenderer>(true).Where(m => m.name == "Buildings"))
            { map.sortingLayerName = Layer; map.sortingOrder = 0; }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Fix Draw Order: " + prefabs + " prefabs (and the player, if the Bootstrap scene is open) on '" + Layer + "' layer.");
    }

    /// <summary>
    /// Moves the sprite into a child so the root sits at the sprite's bottom (the trunk base).
    /// The sorting group sorts from the root, so you go behind a tree once your feet are above its base.
    /// </summary>
    static void BaseAtRoot(GameObject root)
    {
        var sr = root.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        var art = new GameObject("Sprite");
        art.transform.SetParent(root.transform, false);
        var copy = art.AddComponent<SpriteRenderer>();
        EditorUtility.CopySerialized(sr, copy);
        Vector2 shift = new Vector2(0, -sr.sprite.bounds.min.y);
        art.transform.localPosition = shift;
        Object.DestroyImmediate(sr);
        foreach (var c in root.GetComponents<Collider2D>()) c.offset += shift;
        foreach (Transform child in root.transform) if (child != art.transform) child.localPosition += (Vector3)shift;
    }

    static void Group(GameObject root)
    {
        var g = root.GetComponent<SortingGroup>();
        if (g == null) g = root.AddComponent<SortingGroup>();
        g.sortingLayerName = Layer;
        g.sortingOrder = 0;
        EditorUtility.SetDirty(root);
    }
}
