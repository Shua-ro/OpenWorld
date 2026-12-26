using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the teleport altar prefab. The altars in the scenes are instances of it, so they follow.
/// </summary>
public static class WaypointBuilder
{
    const string Art = "Assets/_Project/Art/World/Waypoint/";
    const string PrefabPath = "Assets/_Project/Prefabs/Waypoint.prefab";

    [MenuItem("Tools/OpenWorld/World Kit/9. Build Waypoints")]
    static void Build()
    {
        BuildPrefab();
        Debug.Log("[Waypoints] Built the prefab.");
    }

    /// <summary>(Re)places an altar that leads to one in another zone. arrivalOnly: no altar, only the spot to arrive on.</summary>
    internal static void Place(Transform parent, string name, Vector3 pos, string destinationName, string scene, string arriveAt, bool arrivalOnly = false)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) BuildPrefab();
        var old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), parent);
        go.name = name;
        go.transform.position = pos;
        var w = go.GetComponent<Waypoint>();
        w.destinationName = destinationName;
        w.destinationScene = scene;
        w.arriveAt = arriveAt;
        w.arrivalOnly = w.plain = arrivalOnly;
        if (arrivalOnly) go.transform.Find("Altar").GetComponent<SpriteRenderer>().enabled = false;
    }

    static void BuildPrefab()
    {
        var root = new GameObject("Waypoint");
        var w = root.AddComponent<Waypoint>();
        w.floorFrames = Enumerable.Range(0, 7).Select(i => Import($"waypoint_floor_{i:00}", true)).ToArray();
        w.airFrames = Enumerable.Range(0, 12).Select(i => Import($"waypoint_air_{i:00}", true)).ToArray();

        // Stone and its glow are flat: always under the player. Motes and beam are over them.
        var stone = RouteBuilder.FindSprite("TX Props_37");
        var altar = Renderer(root, "Altar", stone, "Ground2", 0);
        altar.transform.localPosition = (stone.pivot - stone.rect.size / 2f) / stone.pixelsPerUnit; // its pivot is off-centre
        w.glow = Renderer(root, "Glow", w.floorFrames[0], "Ground2", 1);
        w.air = Renderer(root, "Air", w.airFrames[0], "Players", 200);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }

    static SpriteRenderer Renderer(GameObject parent, string name, Sprite sprite, string layer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite; r.sortingLayerName = layer; r.sortingOrder = order;
        return r;
    }

    static Sprite Import(string name, bool altarFrame)
    {
        string path = Art + name + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = altarFrame ? new Vector2(0.5f, 41f / 154f) : new Vector2(0.5f, 0.5f); // 41px up = altar centre
        s.spriteBorder = altarFrame ? Vector4.zero : new Vector4(3, 3, 3, 3);
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
