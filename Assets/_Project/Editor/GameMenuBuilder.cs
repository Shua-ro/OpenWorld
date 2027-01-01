using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Game Menu: rebuilds the title pages, pause menu and settings (the GameMenu
/// canvas) in the Bootstrap scene, in 640x360 art pixels. Safe to run again.
/// </summary>
public static class GameMenuBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Bootstrap.unity";
    const string FontPath = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset";
    const string HardFontPath = "Assets/_Project/Fonts/Pixel/monogram (Hard).asset"; // real square pixels, also when big; only whole multiples of 16
    const string Art = "Assets/_Project/Art/UI/Title/"; // its small soft pictures: Tools/Redesign/Main_Menu/ui_bits.py

    static readonly Color32 Night = new Color32(14, 18, 34, 255), Plate = new Color32(38, 36, 46, 255), Grey = new Color32(112, 96, 84, 255);
    static readonly Color32 Light = new Color32(226, 214, 200, 255), Dim = new Color32(150, 146, 150, 255), Hot = new Color32(214, 250, 255, 255);
    static TMP_FontAsset font, hardFont;

    [MenuItem("Tools/OpenWorld/Build Game Menu")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Menu] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        hardFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HardFontPath);
        var classes = AssetDatabase.LoadAssetAtPath<HeroClasses>(Art + "HeroClasses.asset");
        if (font == null || hardFont == null || classes == null || Pictures.Any(p => Load(p) == null))
        {
            Debug.LogError("[Menu] Missing: a pixel font, or something in " + Art);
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

        menu.title = Title(root, menu, classes);

        // ---- pause
        var pause = Panel(root, "Pause", new Color32(14, 18, 34, 200));
        menu.pausePanel = pause.gameObject;
        Text("Name", pause, "PAUSED", 160, 80, 320, 48, 48, Light, TextAlignmentOptions.Center);
        string[] rows = { "Resume", "Settings", "Save and go to menu", "Save and quit" };
        menu.pauseRows = rows.Select((r, i) => PlateRow(r, pause, 222, 150 + i * 30, 196, 22, r)).ToArray();
        menu.pauseNote = Text("Note", pause, "", 120, 278, 400, 16, 16, Dim, TextAlignmentOptions.Center);

        // ---- settings (see-through: over the title and over the game)
        var settings = Panel(root, "Settings", new Color32(14, 18, 34, 200));
        menu.settingsPanel = settings.gameObject;
        Text("Name", settings, "SETTINGS", 160, 80, 320, 48, 48, Light, TextAlignmentOptions.Center);
        var sound = VolumeRow("Sound", settings, 120, out menu.volumePips);
        var music = VolumeRow("Music", settings, 150, out menu.musicPips);
        var screen = SettingRow("Screen", settings, 180);
        screen.action = Text("Value", screen.box, "", 116, 0, 117, 22, 16, Dim, TextAlignmentOptions.Center);
        menu.settingsRows = new[] { sound, music, screen, PlateRow("Back", settings, 222, 216, 196, 22, "Back") };
        Text("Hint", settings, "W S  Choose      A D  Change      Esc  Back", 120, 250, 400, 16, 16, Dim, TextAlignmentOptions.Center);

        menu.title.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Menu] Built the title screen and pause menu in the Bootstrap scene.");
    }

    // ------------------------------------------------------------ title

    static readonly string[] Pictures = { "World_Sunset", "Cloud_1", "Cloud_2", "Cloud_3", "Cloud_4", "Cloud_5", "Cloud_6", "Shade_Main", "Shade_Load",
                                          "Glow_Row", "Glow_Card", "Glow_Slot", "Card_Shadow", "Corner_1", "Corner_2" };

    // Cloud picture, start x, y, pixels a second. In the world's pixels (320x180), the last one is in front.
    static readonly (int cloud, float x, float y, float speed)[] Sky =
    {
        (1, 176, 84, 0.7f), (2, 24, 86, 0.8f), (3, 262, 102, 1.2f), (5, -22, 100, 1.4f), (4, 96, 158, 2.2f), (6, 212, 137, 2.6f), (5, -38, 146, 2.4f),
    };
    static readonly Vector2Int[] Glitter = Points("225,109 213,119 224,111 224,116 229,113 226,114 229,111 220,116 230,111 231,112 224,108 214,118 225,116 " +
                                                  "222,116 227,114 230,113 227,112 230,141 225,111 229,112 228,112 218,118 221,116 217,107 223,109 222,108");
    static readonly RectInt[] Windows = // of the town
    {
        new(196, 144, 1, 2), new(210, 129, 1, 3), new(210, 140, 1, 1), new(213, 162, 1, 1), new(220, 149, 1, 1), new(222, 148, 1, 1), new(229, 140, 1, 2), new(231, 140, 2, 1),
    };

    static readonly Color32 Ink = new Color32(24, 14, 34, 255), LoadInk = new Color32(8, 10, 22, 255);
    static readonly Color32 Cream = new Color32(250, 236, 214, 255), Soft = new Color32(214, 196, 206, 255), Gold = new Color32(255, 206, 122, 255);

    static Vector2Int[] Points(string list) =>
        list.Split(' ').Select(p => p.Split(',')).Select(p => new Vector2Int(int.Parse(p[0]), int.Parse(p[1]))).ToArray();

    static Sprite Load(string picture) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + picture + ".png");

    static TitleScreen Title(GameObject root, GameMenu menu, HeroClasses classes)
    {
        var panel = Panel(root, "Title", Night);
        var title = panel.gameObject.AddComponent<TitleScreen>();
        title.classes = classes;
        title.backdrop = Backdrop(panel, menu.scaler);

        var main = Page("Main", panel);
        title.mainPage = main.gameObject;
        Shade(main, "Shade_Main");
        MainWords(title, Page("Words", main));

        var heroes = Page("Heroes", panel);
        title.heroesPage = heroes.gameObject;
        HeroCards(title, heroes, classes.entries.Length);

        var load = Page("Load", panel);
        title.loadPage = load.gameObject;
        Shade(load, "Shade_Load");
        SavedGames(title, load);

        var credits = Page("Credits", panel);
        title.creditsPage = credits.gameObject;
        CreditsPage(title, credits);
        return title;
    }

    static TitleBackdrop Backdrop(RectTransform panel, CanvasScaler scaler)
    {
        var all = Page("Backdrop", panel);
        var backdrop = all.gameObject.AddComponent<TitleBackdrop>();
        backdrop.scaler = scaler;

        var world = Picture("World", all, Load("World_Sunset"), 0, 0, 320, 180).rectTransform;
        world.anchorMin = world.anchorMax = new Vector2(0f, 1f); // TitleBackdrop places and scales it
        world.anchoredPosition = Vector2.zero;
        backdrop.world = world;
        backdrop.glitter = Glitter.Select((p, i) => Plain("Glitter" + i, world, p.x, p.y, 1, 1, new Color32(255, 226, 170, 255))).ToArray();
        backdrop.windows = Windows.Select((w, i) => Plain("Window" + i, world, w.x, w.y, w.width, w.height, new Color32(88, 0, 0, 199))).ToArray(); // red x 0.6, the rest x 0.5
        backdrop.clouds = Sky.Select(s =>
        {
            Sprite cloud = Load("Cloud_" + s.cloud);
            var box = Picture("Cloud" + s.cloud, world, cloud, s.x, s.y, cloud.rect.width, cloud.rect.height).rectTransform;
            return new TitleBackdrop.Cloud { box = box, start = s.x, speed = s.speed };
        }).ToArray();

        backdrop.pictures = new[] { "PictureA", "PictureB" }.Select(name =>
        {
            var image = Picture(name, all, null, 0, 0, 640, 360);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = Vector2.zero;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.enabled = false;
            return image;
        }).ToArray();
        return backdrop;
    }

    static void MainWords(TitleScreen title, RectTransform words)
    {
        title.mainWords = words.gameObject;
        Words("Name", words, "OPEN WORLD", 44, 52, 320, 48, Cream, TextAlignmentOptions.Left, Ink); // the working title: a logo can take its place

        var marker = Rect("Marker", words, 43, 134, 140, 36);
        Glow(marker, "Glow_Row", -23, -12);
        Plain("BarShadow", marker, 2, 8, 4, 22, Ink);
        Plain("Bar", marker, 0, 6, 4, 22, Gold);
        title.marker = marker;

        string[] rows = { "New game", "Load game", "Settings", "Quit" };
        title.mainRows = rows.Select((r, i) => Rect("Row " + r, words, 40, 134 + i * 36, 150, 34)).ToArray();
        title.mainLabels = rows.Select((r, i) => Words(r, words, r, 44, 134 + i * 36, 140, 32, Soft, TextAlignmentOptions.Left, Ink)).ToArray();
        // Small, under the others.
        title.mainRows = title.mainRows.Append(Rect("Row Credits", words, 40, 134 + 4 * 36, 150, 34)).ToArray();
        title.mainLabels = title.mainLabels.Append(Words("Credits", words, "Credits", 44, 134 + 4 * 36 + 8, 140, 16, Soft, TextAlignmentOptions.Left, Ink)).ToArray();
        Words("Hint", words, "W S  Choose     F  Confirm", 44, 328, 320, 16, Soft, TextAlignmentOptions.Left, Ink);
    }

    // Who made the music. TitleScreen puts the words in.
    static void CreditsPage(TitleScreen title, RectTransform page)
    {
        Cover(page, new Color32(24, 0, 48, 210));
        Words("Name", page, "CREDITS", 80, 40, 480, 48, Cream, TextAlignmentOptions.Center, Ink);
        title.credits = Text("Text", page, "", 60, 108, 520, 200, 16, Soft, TextAlignmentOptions.Top);
        title.credits.textWrappingMode = TextWrappingModes.Normal;
        Words("Hint", page, "Esc  Back", 160, 330, 320, 16, Soft, TextAlignmentOptions.Center, Ink);
        title.creditsBack = Rect("Back", page, 276, 326, 88, 24);
    }

    static void HeroCards(TitleScreen title, RectTransform page, int count)
    {
        const float w = 112, h = 176, gap = 22;
        float left = (640 - count * w - (count - 1) * gap) / 2f;
        Cover(page, new Color32(24, 0, 48, 167)); // on screen the same as 24,16,46 at half strength
        Words("Name", page, "CHOOSE YOUR HERO", 80, 14, 480, 48, Cream, TextAlignmentOptions.Center, Ink);

        // All shadows first: they stay in place, under every card.
        var shadows = Enumerable.Range(0, count).Select(i => Picture("Shadow" + (i + 1), page, Load("Card_Shadow"), left + i * (w + gap) + 3, 273, 105, 31)).ToArray();
        title.cards = shadows.Select((shadow, i) =>
        {
            var box = Rect("Card" + (i + 1), page, left + i * (w + gap), 0, w, h); // TitleScreen moves it up and down
            var card = new TitleScreen.Card { box = box, shadow = shadow, glow = Glow(box, "Glow_Card", -23, -23) };
            Round("Ink", box, 0, 0, w, h, Ink, 1);
            card.edge = Plain("Edge", box, 1, 1, w - 2, h - 2, Gold);
            Plain("InkInside", box, 3, 3, w - 6, h - 6, Ink);
            card.fill = Plain("Fill", box, 4, 4, w - 8, h - 8, Night);

            var window = Rect("Window", box, 4, 4, 104, 118);
            window.gameObject.AddComponent<RectMask2D>();
            Picture("Sky", window, Load("World_Sunset"), -377, -57, 640, 360); // a piece of the same sunset
            card.portrait = Picture("Portrait", window, null, -2, 10, 108, 108);
            card.window = window.gameObject;
            card.line = Plain("Line", box, 4, 122, w - 8, 2, Gold);

            card.mark = Words("Mark", box, "?", 2, 16, w, 96, new Color32(150, 134, 170, 255), TextAlignmentOptions.Center, Ink);
            card.title = Words("Title", box, "", 0, 130, w, 16, Soft, TextAlignmentOptions.Center, Ink);
            card.weapon = Words("Weapon", box, "", 0, 148, w, 16, Soft, TextAlignmentOptions.Center, Ink);
            return card;
        }).ToArray();

        title.sentence = Words("Sentence", page, "", 80, 300, 480, 16, Cream, TextAlignmentOptions.Center, Ink);
        Words("Hint", page, "A D  Choose     F  Begin     Esc  Back", 160, 330, 320, 16, Soft, TextAlignmentOptions.Center, Ink);
        title.heroesBack = Rect("Back", page, 376, 326, 64, 24);
    }

    static void SavedGames(TitleScreen title, RectTransform page)
    {
        Words("Name", page, "LOAD GAME", 36, 38, 320, 48, new Color32(226, 228, 232, 255), TextAlignmentOptions.Left, LoadInk);
        title.full = Words("Full", page, "", 36, 98, 320, 16, Gold, TextAlignmentOptions.Left, LoadInk);
        title.slots = Enumerable.Range(0, SaveFiles.Slots).Select(i =>
        {
            const float w = 244, h = 34;
            var box = Rect("Slot" + (i + 1), page, 36, 122 + i * 40, w, h);
            TitleScreen.Label Line(string name, float x, float y, float width, TextAlignmentOptions align) => Words(name, box, "", x, y, width, 16, Soft, align, LoadInk);
            return new TitleScreen.Slot
            {
                box = box,
                glow = Glow(box, "Glow_Slot", -16, -16),
                edge = Round("Edge", box, 0, 0, w, h, Grey, 2),
                fill = Round("Fill", box, 1, 1, w - 2, h - 2, Plate, 1),
                top = Line("Top", 12, 1, 150, TextAlignmentOptions.Left),
                bottom = Line("Bottom", 12, 15, 150, TextAlignmentOptions.Left),
                middle = Line("Middle", 12, 8, 170, TextAlignmentOptions.Left),
                action = Line("Action", 132, 1, 100, TextAlignmentOptions.Right),
                delete = Line("Delete", 184, 15, 48, TextAlignmentOptions.Right),
            };
        }).ToArray();
        Words("Hint", page, "W S  Choose   F  Confirm   Esc  Back", 36, 328, 320, 16, new Color32(160, 170, 196, 255), TextAlignmentOptions.Left, LoadInk);
        title.loadBack = Rect("Back", page, 194, 324, 64, 24);
    }

    /// <summary>An empty layer over the whole window.</summary>
    static RectTransform Page(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    static void Cover(RectTransform page, Color32 color)
    {
        var image = Page("Dark", page).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    // Dark behind the words, measured from the board; its left edge goes on for windows wider than the board.
    static void Shade(RectTransform page, string picture)
    {
        var image = Page("Shade", page).gameObject.AddComponent<RawImage>();
        image.texture = Load(picture).texture;
        image.raycastTarget = false;
        image.uvRect = new UnityEngine.Rect(-2f, 0f, 3f, 1f);
        var r = image.rectTransform;
        r.anchorMin = new Vector2(0.5f, 0f); r.anchorMax = new Vector2(0.5f, 1f);
        r.offsetMin = new Vector2(-320f - 1280f, 0f); r.offsetMax = new Vector2(320f, 0f);
    }

    static Image Plain(string name, RectTransform parent, float x, float y, float w, float h, Color32 color)
    {
        var image = Picture(name, parent, null, x, y, w, h);
        image.color = color;
        return image;
    }

    /// <summary>A box with its corners cut off by 1 or 2.</summary>
    static Image Round(string name, RectTransform parent, float x, float y, float w, float h, Color32 color, int cut)
    {
        var image = Plain(name, parent, x, y, w, h, color);
        image.sprite = Load("Corner_" + cut);
        image.type = Image.Type.Sliced;
        return image;
    }

    /// <summary>Light added to what is behind.</summary>
    static Image Glow(RectTransform parent, string picture, float x, float y)
    {
        const string path = Art + "Glow.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Legacy Shaders/Particles/Additive (Soft)")), path);
        Sprite sprite = Load(picture);
        var image = Picture("Glow", parent, sprite, x, y, sprite.rect.width, sprite.rect.height);
        image.material = material;
        return image;
    }

    /// <summary>A text with a hard shadow, 1 to the right and down for every 16 of its size.</summary>
    static TitleScreen.Label Words(string name, RectTransform parent, string text, float x, float y, float w, float size, Color32 color, TextAlignmentOptions align, Color32 shadow)
    {
        var box = Rect(name, parent, x, y, w, size);
        float off = Mathf.Floor(size / 16f), up = Mathf.Floor(size / 48f); // up: as high as in the design
        var label = new TitleScreen.Label
        {
            shadow = Text("Shadow", box, text, off, off - up, w, size, size, shadow, align),
            text = Text("Text", box, text, 0, -up, w, size, size, color, align),
        };
        foreach (var t in new[] { label.shadow, label.text }) { t.font = hardFont; t.fontSharedMaterial = hardFont.material; }
        return label;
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

    // A setting with ten pips, each with its own box for the mouse.
    static GameMenu.Row VolumeRow(string name, RectTransform parent, float y, out Image[] pips)
    {
        var row = SettingRow(name, parent, y);
        row.action = Text("Value", row.box, "", 246, 0, 38, 22, 16, Dim, TextAlignmentOptions.Right);
        pips = new Image[GameSettings.MaxVolume];
        for (int i = 0; i < pips.Length; i++)
        {
            var take = Rect("Step" + (i + 1), row.box, 114 + i * 12, 0, 12, 22);
            pips[i] = Rect("Pip", take, 2, 6, 9, 10).gameObject.AddComponent<Image>();
            pips[i].raycastTarget = false;
        }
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
