using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > OpenWorld > Build Level Up Effect: makes the prefab and puts it on the Player.</summary>
public static class LevelUpEffectBuilder
{
    const string Art = "Assets/_Project/Art/VFX/";
    const string PrefabPath = "Assets/_Project/Prefabs/LevelUpEffect.prefab";

    [MenuItem("Tools/OpenWorld/Build Level Up Effect")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var player = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Player>(true)).FirstOrDefault();
        if (player == null) { Debug.LogError("[LevelUp] Open the scene with the Player (Bootstrap)."); return; }
        var hero = player.GetComponent<SpriteRenderer>();

        var root = new GameObject("LevelUpEffect");
        var fx = root.AddComponent<LevelUpEffect>();
        fx.lightSheet = Sheet("LevelUp/levelup_back.png", false);
        fx.emberSheet = Sheet("LevelUp/levelup_front.png", true);
        Material glow = Mat("SpriteGlow", "OpenWorld/SpriteGlow"), solid = Mat("Silhouette", "OpenWorld/Silhouette");

        fx.lightRenderer = Rend(root, "Light", glow, "Ground2", 50);
        // These join the Player's Sorting Group in game, so orders are relative to the hero sprite.
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        fx.body = body.transform;
        fx.outline = Enumerable.Range(0, 4).Select(i => Rend(body, "Outline" + i, solid, hero.sortingLayerName, hero.sortingOrder - 1)).ToArray();
        fx.flash = Rend(body, "Flash", solid, hero.sortingLayerName, hero.sortingOrder + 1);
        fx.embers = Rend(body, "Embers", null, hero.sortingLayerName, hero.sortingOrder + 2);

        fx.label = new GameObject("Label").transform;
        fx.label.SetParent(root.transform, false);
        fx.label.localPosition = new Vector3(0f, 44f / 32f, 0f);
        const float px = 1f / 32f;
        var dark = new Color32(58, 36, 16, 255);
        fx.labelTexts = new TMP_Text[]
        {
            Text(fx.label, new Vector2(-px, 0), dark, 210), Text(fx.label, new Vector2(px, 0), dark, 210),
            Text(fx.label, new Vector2(0, -px), dark, 210), Text(fx.label, new Vector2(0, px), dark, 210),
            Text(fx.label, Vector2.zero, fx.gold, 211),
        };

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        foreach (var old in player.GetComponentsInChildren<LevelUpEffect>(true)) Object.DestroyImmediate(old.gameObject);
        PrefabUtility.InstantiatePrefab(prefab, player.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[LevelUp] Built the prefab and added it to the Player.");
    }

    static SpriteRenderer Rend(GameObject parent, string name, Material mat, string layer, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        if (mat != null) r.sharedMaterial = mat;
        r.sortingLayerName = layer; r.sortingOrder = order;
        return r;
    }

    static TMP_Text Text(Transform parent, Vector2 pos, Color color, int order)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshPro>();
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Pixel/monogram (Pixel).asset");
        t.fontSize = 5f; // 16px font at 32 px per unit
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.color = color;
        t.rectTransform.sizeDelta = new Vector2(6f, 0.6f);
        go.transform.localPosition = pos;
        t.text = "LEVEL 2";
        t.sortingLayerID = SortingLayer.NameToID("Players");
        t.sortingOrder = order;
        return t;
    }

    static Material Mat(string name, string shader)
    {
        string path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static Texture2D Sheet(string file, bool srgb)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = srgb; // light is added as raw values, see SpriteGlow.shader
        ti.filterMode = FilterMode.Point;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }
}
