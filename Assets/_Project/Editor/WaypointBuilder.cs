using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the teleport altar prefab and swaps the scene's waypoints for it.
/// Touches nothing else in the scene, so it's safe to run after painting by hand.
/// </summary>
public static class WaypointBuilder
{
    const string Art = "Assets/_Project/Art/World/Waypoint/";
    const string PrefabPath = "Assets/_Project/Prefabs/Waypoint.prefab";

    [MenuItem("Tools/OpenWorld/World Kit/9. Build Waypoints")]
    static void Build()
    {
        BuildPrefab();
        var scene = EditorSceneManager.GetActiveScene();
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Waypoint>(true)).ToList();
        var road = all.FirstOrDefault(w => w.name == "Waypoint_ToVillage");
        var village = all.FirstOrDefault(w => w.name == "Waypoint_ToRoad");
        if (road == null || village == null) { Debug.LogWarning("[Waypoints] Prefab built, but this scene has no road/village pair (open WorldMap)."); return; }
        Pair(road.transform.parent, road.transform.position, village.transform.parent, village.transform.position);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Waypoints] Built prefab and linked road <-> village.");
    }

    /// <summary>(Re)places the road and village altars and points them at each other.</summary>
    internal static void Pair(Transform roadParent, Vector3 roadPos, Transform villageParent, Vector3 villagePos)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) BuildPrefab();
        var a = Place(roadParent, "Waypoint_ToVillage", roadPos, "the village");
        var b = Place(villageParent, "Waypoint_ToRoad", villagePos, "the forest road");
        a.destination = b.transform;
        b.destination = a.transform;
        // Old landing markers: you now arrive on the other altar.
        foreach (var t in new[] { roadParent.Find("RoadArrival"), villageParent.Find("VillageArrival") })
            if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    static Waypoint Place(Transform parent, string name, Vector3 pos, string destinationName)
    {
        var old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), parent);
        go.name = name;
        go.transform.position = pos;
        var w = go.GetComponent<Waypoint>();
        w.destinationName = destinationName;
        return w;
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

        w.label = new GameObject("Label");
        w.label.transform.SetParent(root.transform, false);
        w.label.transform.localPosition = new Vector3(0f, -1.6875f, 0f);
        w.labelPlate = Renderer(w.label, "Plate", Import("waypoint_plate", false), "Players", 201);
        w.labelPlate.drawMode = SpriteDrawMode.Sliced;
        w.labelPlate.size = new Vector2(4f, 0.5625f);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(w.label.transform, false);
        var text = textGo.AddComponent<TextMeshPro>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Pixel/monogram (Pixel).asset");
        text.fontSize = 5f; // 16px font at 32 px per unit
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = new Color32(214, 250, 255, 255);
        text.rectTransform.sizeDelta = new Vector2(8f, 0.5625f);
        text.text = "F  Travel to the village";
        text.sortingLayerID = SortingLayer.NameToID("Players");
        text.sortingOrder = 202;
        w.labelText = text;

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
