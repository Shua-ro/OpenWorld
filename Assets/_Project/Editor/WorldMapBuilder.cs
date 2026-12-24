using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build World Map: rebuilds the map screen (the WorldMapScreen canvas) in the UI
/// scene, in 640x360 art pixels. Safe to run again. The places are in Resources/WorldPlaces: rows
/// already there are never changed, so edit them by hand.
/// </summary>
public static class WorldMapBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/UI.unity", CanvasName = "WorldMapScreen";
    const string Art = "Assets/_Project/Art/UI/WorldMap/", LiteUI = "Assets/_Project/Art/UI/LiteUI/";
    const string PlacesPath = "Assets/_Project/Resources/WorldPlaces.asset";
    const string FontPath = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset";

    static readonly Color32 Night = new Color32(24, 23, 32, 255), Ink = new Color32(62, 46, 38, 255), Gold = new Color32(228, 174, 81, 255);
    static readonly Color32 Cream = new Color32(245, 236, 226, 255), Dim = new Color32(150, 146, 150, 255), LockedInk = new Color32(74, 50, 38, 255);
    static TMP_FontAsset font;

    [MenuItem("Tools/OpenWorld/Build World Map")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Map] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) { Debug.LogError("[Map] Missing the pixel font."); return; }
        AddPlaces();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == CanvasName)) Object.DestroyImmediate(old);

        var root = new GameObject(CanvasName, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55; // over the bag and HUD, under dialogue and the death screen
        canvas.pixelPerfect = true;
        var map = root.AddComponent<WorldMapScreen>();
        map.scaler = root.AddComponent<CanvasScaler>(); // constant pixel size: the map picks a whole number
        root.AddComponent<GraphicRaycaster>();

        var panel = Rect("Panel", root.transform, 0, 0, 0, 0);
        panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = Night; // covers the screen and takes every click
        map.panel = panel.gameObject;

        var board = Rect("Board", panel, 0, 0, 640, 360);
        board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
        board.anchoredPosition = new Vector2(-320f, 180f);

        Picture("Sheet", board, Import("map_sheet"), 24, 32, 592, 288);
        map.trails = Rect("Trails", board, 0, 0, 640, 360);
        map.placeRoot = Rect("Places", board, 0, 0, 640, 360);
        map.template = Template(map.placeRoot);

        Sliced("Title", board, "Title_Panel_1", 250, 0, 140, 34);
        Text("TitleText", board, "WORLD MAP", 250, 10, 140, 16, Cream, TextAlignmentOptions.Center);
        map.closeBox = Sliced("Close", board, "Btn_Frame", 608, 8, 24, 24);
        Picture("X", map.closeBox, Lite("Cross_Icon"), 4, 4, 16, 16);

        map.chooseHint = Text("Choose", board, "WASD  Choose", 90, 336, 120, 16, Dim, TextAlignmentOptions.Center);
        map.action = Text("Action", board, "", 210, 336, 220, 16, Cream, TextAlignmentOptions.Center);
        Text("CloseHint", board, "Esc  Close", 430, 336, 120, 16, Dim, TextAlignmentOptions.Center);

        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Map] Built the world map in the UI scene.");
    }

    // Everything is placed around the middle of the picture (0, 0).
    static WorldMapPlace Template(RectTransform parent)
    {
        var root = Rect("PlaceTemplate", parent, 0, 0, 0, 0);
        var view = root.gameObject.AddComponent<WorldMapPlace>();

        var locked = Rect("Locked", root, 0, 0, 0, 0);
        view.locked = locked.gameObject;
        Picture("Smudge", locked, Import("place_unknown"), -22, -12, 44, 24);
        Text("Text", locked, "???", -22, -8, 44, 16, LockedInk, TextAlignmentOptions.Center);
        view.lockedArea = Rect("Area", locked, -26, -14, 52, 28);

        var found = Rect("Found", root, 0, 0, 0, 0);
        view.found = found.gameObject;
        view.picture = Picture("Picture", found, null, -38, -34, 76, 58);
        view.altarFound = Import("altar_found");
        view.altarChosen = Import("altar_chosen");
        view.altar = Picture("Altar", found, view.altarFound, -15, 10, 31, 19);

        var border = Rect("Name", found, 0, 26, 80, 17);
        border.pivot = new Vector2(0.5f, 1f); // grows both ways with the name
        view.border = Fill(border, Color.white);
        var plate = Rect("Plate", border, 0, 0, 0, 0);
        plate.anchorMin = Vector2.zero; plate.anchorMax = Vector2.one;
        plate.offsetMin = Vector2.one; plate.offsetMax = -Vector2.one;
        view.plate = Fill(plate, Color.white);
        view.label = Text("Text", plate, "", 0, 0, 0, 16, Cream, TextAlignmentOptions.Center);
        var label = view.label.rectTransform;
        label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
        view.area = Rect("Area", found, -40, -36, 80, 79);

        var here = Rect("Here", found, 0, 0, 0, 0);
        view.here = here.gameObject;
        Fill(Rect("Edge", here, -42, -54, 85, 15), Ink);
        Fill(Rect("Fill", here, -41, -53, 83, 13), Gold);
        Text("Text", here, "You are here", -42, -55, 85, 16, Ink, TextAlignmentOptions.Center);
        Picture("Pointer", here, Import("here_pointer"), -4, -39, 9, 5);
        return view;
    }

    // ------------------------------------------------------------ data

    /// <summary>Adds the rows that are missing. Rows that exist are the user's.</summary>
    static void AddPlaces()
    {
        var asset = AssetDatabase.LoadAssetAtPath<WorldPlaces>(PlacesPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<WorldPlaces>();
            AssetDatabase.CreateAsset(asset, PlacesPath);
        }
        var rows = new List<WorldPlaces.Place>(asset.places);
        void Add(string scene, string name, float x, float y, string picture, string altar, string trailFrom, bool startsFound = false, bool stoneFloor = false)
        {
            if (rows.Any(r => r.scene == scene)) return;
            rows.Add(new WorldPlaces.Place { scene = scene, name = name, at = new Vector2(x, y), picture = Import(picture), altar = altar, trailFrom = trailFrom, startsFound = startsFound, stoneFloor = stoneFloor });
        }
        Add("WorldMap", "Forest Road", 292, 124, "place_road", "Waypoint_ToVillage", "", true);
        Add("Village", "Ashford", 260, 240, "place_village", "Waypoint_ToRoad", "WorldMap", false, true);
        Add("DGrade", "The Dungeon", 448, 178, "place_dungeon", "Waypoint_ToRoad", "WorldMap", false, true);
        asset.places = rows.ToArray();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
    }

    static Sprite Import(string name)
    {
        string path = Art + name + ".png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogError("[Map] Missing art: " + path); return null; }
        if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.filterMode != FilterMode.Point)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ------------------------------------------------------------ pieces

    static Sprite Lite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(LiteUI + name + ".png");

    /// <summary>x, y from the parent's top left, y going down.</summary>
    static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Image Picture(string name, RectTransform parent, Sprite sprite, float x, float y, float w, float h)
    {
        var image = Fill(Rect(name, parent, x, y, w, h), Color.white);
        image.sprite = sprite;
        return image;
    }

    static RectTransform Sliced(string name, RectTransform parent, string sprite, float x, float y, float w, float h)
    {
        var image = Picture(name, parent, Lite(sprite), x, y, w, h);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 0.5f; // 1 art pixel = 2 units, like the other windows
        return image.rectTransform;
    }

    static TMP_Text Text(string name, RectTransform parent, string text, float x, float y, float w, float h, Color32 color, TextAlignmentOptions align)
    {
        var t = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSharedMaterial = font.material;
        t.text = text;
        t.fontSize = 16f;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
