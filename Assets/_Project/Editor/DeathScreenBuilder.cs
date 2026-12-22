using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Death Screen: rebuilds the DeathScreen canvas in the UI scene
/// (640x360 art pixels) and hands RespawnManager its art. Safe to run again.
/// </summary>
public static class DeathScreenBuilder
{
    const string PoolPath = "Assets/_Project/Art/VFX/Death/death_pool.png";
    const string BeamPath = "Assets/_Project/Art/World/Waypoint/waypoint_air_";
    const string FontPath = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset";
    const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    const string SilhouettePath = "Assets/_Project/Art/VFX/Silhouette.mat";

    static readonly Color Cyan = new Color32(108, 207, 227, 255);
    static TMP_FontAsset font;

    [MenuItem("Tools/OpenWorld/Build Death Screen")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Death] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Sprite pool = ImportPool();
        var beam = Enumerable.Range(8, 4).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{BeamPath}{i:00}.png")).ToArray();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        var silhouette = AssetDatabase.LoadAssetAtPath<Material>(SilhouettePath);
        if (pool == null || beam.Any(s => s == null) || font == null || unlit == null || silhouette == null)
        {
            Debug.LogError("[Death] Missing art: pool, waypoint beam frames, pixel font or material.");
            return;
        }

        string path = AssetDatabase.FindAssets("t:Scene UI").Select(AssetDatabase.GUIDToAssetPath)
                                   .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == "UI");
        if (path == null) { Debug.LogError("[Death] UI scene not found."); return; }
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        var manager = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RespawnManager>(true)).FirstOrDefault();
        var canvas = manager != null ? manager.GetComponentInParent<Canvas>(true) : null;
        if (canvas == null || canvas.name != "DeathScreen")
        {
            Debug.LogError("[Death] Expected RespawnManager under the DeathScreen canvas in the UI scene.");
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
            return;
        }

        // ---- the canvas: its own root, so the HUD can hide without it
        var root = canvas.gameObject;
        root.transform.SetParent(null, false);
        root.SetActive(true);
        manager.gameObject.SetActive(true);
        foreach (var old in root.transform.Cast<Transform>().Where(t => t.name == "YouDiedHolder" || t.name == "RespawnBtn" || t.name == "Screen").ToList())
            Object.DestroyImmediate(old.gameObject);
        foreach (var graphic in root.GetComponents<Graphic>()) Object.DestroyImmediate(graphic);
        root.transform.localScale = Vector3.one;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;
        canvas.pixelPerfect = true;
        var scaler = root.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // RespawnManager picks a whole number
        scaler.scaleFactor = 2f;
        scaler.referencePixelsPerUnit = 100;
        if (root.GetComponent<GraphicRaycaster>() == null) root.AddComponent<GraphicRaycaster>();

        // ---- contents. Positions are from the centre of the 640x360 mockup.
        var screen = Rect("Screen", root.transform);
        screen.anchorMin = Vector2.zero; screen.anchorMax = Vector2.one;
        screen.offsetMin = screen.offsetMax = Vector2.zero;
        screen.gameObject.AddComponent<Image>().color = Color.clear; // blocks clicks to anything underneath

        var title = Text("Title", screen, "NOT YET", 80, 48, new Color32(226, 214, 200, 255));
        var subtitle = Text("Subtitle", screen, "You fell in battle", 112, 16, new Color32(200, 194, 184, 255));
        var note = Text("Note", screen, "Nothing was lost", 300, 16, new Color32(200, 194, 184, 255));

        var plate = Rect("Prompt", screen);
        Centre(plate, 275, 196, 22);
        var border = plate.gameObject.AddComponent<Image>();
        border.color = Cyan;
        var button = plate.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var fill = Rect("Fill", plate);
        Centre(fill, 180, 194, 20);
        var fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.color = new Color32(28, 30, 38, 255);
        fillImage.raycastTarget = false;
        Text("Text", plate, "F  Return to the altar", 180, 16, new Color32(214, 250, 255, 255));

        // ---- wire up
        manager.respawnScreen = screen.gameObject;
        manager.scaler = scaler;
        manager.title = title.gameObject;
        manager.subtitle = subtitle.gameObject;
        manager.subtitleText = subtitle;
        manager.prompt = plate.gameObject;
        manager.promptButton = button;
        manager.firstDeathNote = note.gameObject;
        manager.hud = HudGroups(scene);
        manager.pool = pool;
        manager.poolEdgeAlpha = EdgeAlpha();
        manager.beamFrames = beam;
        manager.unlit = unlit;
        manager.silhouette = silhouette;
        EditorUtility.SetDirty(manager);

        screen.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log($"[Death] Built the death screen in the UI scene ({manager.hud.Length} HUD groups hidden while dead).");
    }

    /// <summary>The HUD canvas, plus the old canvas' bottom gradient if it is still there.</summary>
    static CanvasGroup[] HudGroups(Scene scene)
    {
        var found = new List<GameObject>();
        foreach (var g in scene.GetRootGameObjects())
        {
            if (g.name == "InventoryUI") found.Add(g);
            var gradient = g.transform.Find("gradientbot");
            if (gradient != null) found.Add(gradient.gameObject);
        }
        return found.Select(go =>
        {
            var group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            return group;
        }).ToArray();
    }

    static Sprite ImportPool()
    {
        var ti = AssetImporter.GetAtPath(PoolPath) as TextureImporter;
        if (ti == null) { AssetDatabase.ImportAsset(PoolPath); ti = AssetImporter.GetAtPath(PoolPath) as TextureImporter; }
        if (ti == null) return null;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 8; // 1 texel = 4 art pixels
        ti.filterMode = FilterMode.Point;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = false;
        ti.sRGBTexture = true;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(PoolPath);
    }

    /// <summary>Alpha of the pool's edge, read from the PNG, for the solid surround.</summary>
    static float EdgeAlpha()
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(PoolPath));
        float alpha = tex.GetPixel(0, 0).a;
        Object.DestroyImmediate(tex);
        return alpha;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>Centre of the box at mockup height y (from the top of 360), horizontally centred.</summary>
    static void Centre(RectTransform r, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0f, 180f - y);
        r.sizeDelta = new Vector2(w, h);
    }

    static TMP_Text Text(string name, Transform parent, string text, float y, float size, Color color)
    {
        var r = Rect(name, parent);
        Centre(r, y, 400, size);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSharedMaterial = font.material; // no outline: it eats the thin strokes, and the screen is dark
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
