using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Game Menu: rebuilds the title screen, pause menu and settings (the GameMenu
/// canvas) in the Bootstrap scene, in 640x360 art pixels. Safe to run again.
/// </summary>
public static class GameMenuBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Bootstrap.unity";
    const string FontPath = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset";
    const string HeroPath = "Assets/_Project/Art/Character/idle shadow/Swordsman_lvl3_Idle_with_shadow.png";
    const string AltarPath = "Assets/_Project/Art/World/Waypoint/waypoint_";
    const int HeroFrames = 12; // facing the camera: the sheet's first row

    static readonly Color32 Night = new Color32(14, 18, 34, 255), Plate = new Color32(28, 30, 38, 255), Grey = new Color32(62, 60, 75, 255);
    static readonly Color32 Light = new Color32(226, 214, 200, 255), Dim = new Color32(150, 146, 150, 255), Hot = new Color32(214, 250, 255, 255);
    static TMP_FontAsset font;

    [MenuItem("Tools/OpenWorld/Build Game Menu")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Menu] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        var stone = RouteBuilder.FindSprite("TX Props_37");
        var glow = AssetDatabase.LoadAssetAtPath<Sprite>(AltarPath + "floor_01.png");
        var air = Enumerable.Range(0, 8).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{AltarPath}air_{i:00}.png")).ToArray();
        var sheet = AssetDatabase.LoadAllAssetsAtPath(HeroPath).OfType<Sprite>().ToDictionary(s => s.name);
        var hero = Enumerable.Range(0, HeroFrames).Select(i => sheet.TryGetValue($"Swordsman_lvl3_Idle_with_shadow_{i}", out var s) ? s : null).ToArray();
        if (font == null || stone == null || glow == null || air.Any(s => s == null) || hero.Any(s => s == null))
        {
            Debug.LogError("[Menu] Missing art: pixel font, altar or hero sprites.");
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == "GameMenu")) Object.DestroyImmediate(old);

        var root = new GameObject("GameMenu", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000; // above the black of ScreenFade
        canvas.pixelPerfect = true;
        var menu = root.AddComponent<GameMenu>();
        menu.scaler = root.AddComponent<CanvasScaler>(); // constant pixel size: GameMenu picks a whole number
        root.AddComponent<GraphicRaycaster>();

        // ---- title
        var title = Panel(root, "Title", Night);
        menu.titlePanel = title.gameObject;
        Pool(title);
        Text("Name", title, "OPEN WORLD", 160, 18, 320, 48, 48, Light, TextAlignmentOptions.Center);
        Picture("Altar", title, stone, 272, 73, 96, 82);
        menu.glow = Picture("Glow", title, glow, 272, 1, 96, 154);
        menu.hero = Picture("Hero", title, hero[0], 288, 72, 64, 64);
        menu.heroCell = menu.hero.rectTransform.anchoredPosition;
        menu.hero.sprite = null; // GameMenu places it with its first frame
        menu.air = Picture("Air", title, air[0], 272, 1, 96, 154);
        menu.airFrames = air;
        menu.heroFrames = hero;

        menu.titleRows = new GameMenu.Row[SaveFiles.Slots + 2];
        for (int i = 0; i < SaveFiles.Slots; i++)
        {
            var row = PlateRow("Slot" + (i + 1), title, 160, 174 + i * 40, 320, 34, "New game");
            row.top = Text("Top", row.box, "", 12, 2, 200, 16, 16, Light, TextAlignmentOptions.Left);
            row.bottom = Text("Bottom", row.box, "", 12, 15, 220, 16, 16, Dim, TextAlignmentOptions.Left);
            row.action = Text("Action", row.box, "", 150, 9, 104, 16, 16, Hot, TextAlignmentOptions.Right);
            row.delete = Text("Delete", row.box, "", 262, 4, 52, 26, 16, Dim, TextAlignmentOptions.Center);
            menu.titleRows[i] = row;
        }
        string[] under = { "Settings", "Quit" };
        for (int i = 0; i < under.Length; i++)
        {
            var box = Rect(under[i], title, 280, 296 + i * 20, 80, 20);
            menu.titleRows[SaveFiles.Slots + i] = new GameMenu.Row { box = box, middle = Text("Text", box, under[i], 0, 2, 80, 16, 16, Dim, TextAlignmentOptions.Center) };
        }

        Text("Hint", title, "W S  Choose      F  Confirm", 160, 340, 320, 16, 16, Dim, TextAlignmentOptions.Center);

        // ---- pause
        var pause = Panel(root, "Pause", new Color32(14, 18, 34, 200));
        menu.pausePanel = pause.gameObject;
        Text("Name", pause, "PAUSED", 160, 80, 320, 48, 48, Light, TextAlignmentOptions.Center);
        string[] rows = { "Resume", "Settings", "Save and go to menu", "Save and quit" };
        menu.pauseRows = rows.Select((r, i) => PlateRow(r, pause, 222, 150 + i * 30, 196, 22, r)).ToArray();
        menu.pauseNote = Text("Note", pause, "", 120, 278, 400, 16, 16, Dim, TextAlignmentOptions.Center);

        // ---- settings (GameMenu colours it: solid over the title, see-through over the game)
        var settings = Panel(root, "Settings", Night);
        menu.settingsPanel = settings.gameObject;
        Text("Name", settings, "SETTINGS", 160, 80, 320, 48, 48, Light, TextAlignmentOptions.Center);
        var sound = SettingRow("Sound", settings, 150);
        sound.action = Text("Value", sound.box, "", 246, 0, 38, 22, 16, Dim, TextAlignmentOptions.Right);
        menu.volumePips = new Image[GameSettings.MaxVolume];
        for (int i = 0; i < menu.volumePips.Length; i++)
        {
            var take = Rect("Step" + (i + 1), sound.box, 114 + i * 12, 0, 12, 22);
            menu.volumePips[i] = Rect("Pip", take, 2, 6, 9, 10).gameObject.AddComponent<Image>();
            menu.volumePips[i].raycastTarget = false;
        }
        var screen = SettingRow("Screen", settings, 180);
        screen.action = Text("Value", screen.box, "", 116, 0, 117, 22, 16, Dim, TextAlignmentOptions.Center);
        menu.settingsRows = new[] { sound, screen, PlateRow("Back", settings, 222, 216, 196, 22, "Back") };
        Text("Hint", settings, "W S  Choose      A D  Change      Esc  Back", 120, 250, 400, 16, 16, Dim, TextAlignmentOptions.Center);

        title.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Menu] Built the title screen and pause menu in the Bootstrap scene.");
    }

    // A light pool behind the altar, in steps like the death screen's.
    static void Pool(RectTransform parent)
    {
        var steps = new (int r, Color32 c)[] { (150, new Color32(18, 26, 48, 255)), (112, new Color32(22, 34, 60, 255)), (76, new Color32(28, 44, 74, 255)) };
        foreach (var (r, c) in steps)
        {
            var ring = Rect("Pool" + r, parent, 0, 0, 640, 360);
            int half = r * 6 / 10;
            for (int y = -half; y < half; y += 4)
            {
                float across = y / (r * 0.6f);
                int w = Mathf.Max(4, (int)(r * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across))) / 4 * 4);
                var line = Rect("Line", ring, 320 - w, 114 + y, w * 2, 4).gameObject.AddComponent<Image>();
                line.color = c;
                line.raycastTarget = false;
            }
        }
    }

    // The name on the left, and a < and > (with room to click them) around where the value goes.
    static GameMenu.Row SettingRow(string name, RectTransform parent, float y)
    {
        var row = PlateRow(name, parent, 172, y, 296, 22, name);
        row.middle.alignment = TextAlignmentOptions.Left;
        row.middle.rectTransform.anchoredPosition = new Vector2(12f, 0f);
        row.top = Text("Less", row.box, "<", 97, 0, 16, 22, 16, new Color32(108, 207, 227, 255), TextAlignmentOptions.Center);
        row.bottom = Text("More", row.box, ">", 234, 0, 16, 22, 16, new Color32(108, 207, 227, 255), TextAlignmentOptions.Center);
        return row;
    }

    static GameMenu.Row PlateRow(string name, RectTransform parent, float x, float y, float w, float h, string text)
    {
        var box = Rect(name, parent, x, y, w, h);
        var border = box.gameObject.AddComponent<Image>();
        border.color = Grey;
        border.raycastTarget = false;
        var fill = Rect("Fill", box, 1, 1, w - 2, h - 2).gameObject.AddComponent<Image>();
        fill.color = Plate;
        fill.raycastTarget = false;
        return new GameMenu.Row { box = box, border = border, middle = Text("Text", box, text, 0, 0, w, h, 16, Dim, TextAlignmentOptions.Center) };
    }

    /// <summary>Covers the screen (and takes every click); its child is the 640x360 board in the middle.</summary>
    static RectTransform Panel(GameObject root, string name, Color32 color)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = root.layer };
        var r = (RectTransform)go.transform;
        r.SetParent(root.transform, false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = color;
        return r;
    }

    /// <summary>A box at mockup position x, y (from the top left of its 640x360 board or its parent box).</summary>
    static RectTransform Rect(string name, RectTransform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        bool screen = parent.anchorMin != parent.anchorMax; // a panel stretches: measure from its middle
        r.anchorMin = r.anchorMax = screen ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = screen ? new Vector2(x - 320f, 180f - y) : new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static Image Picture(string name, RectTransform parent, Sprite sprite, float x, float y, float w, float h)
    {
        var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Text(string name, RectTransform parent, string text, float x, float y, float w, float h, float size, Color32 color, TextAlignmentOptions align)
    {
        var t = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSharedMaterial = font.material;
        t.text = text;
        t.fontSize = size;
        t.lineSpacing = 0f;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
