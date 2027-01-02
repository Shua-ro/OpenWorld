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
/// Tools > OpenWorld > Build Guild Map: rebuilds the Guild's map (the GuildMapScreen canvas) in the UI scene, in 640x360 art pixels, and the
/// looks of the gates in Resources/GuildGates. Safe to run again. Its pictures come from Tools/Redesign/World_Map/export.py.
/// The menus under Test > Guild open it without a clerk.
/// </summary>
public static class GuildMapBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/UI.unity", CanvasName = "GuildMapScreen";
    const string Art = "Assets/_Project/Art/UI/GuildMap/", Looks = "Assets/_Project/Resources/GuildGates";
    const string FontPath = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset";

    static readonly Color32 Night = new(24, 23, 32, 255), Ink = new(62, 46, 38, 255), Note = new(112, 88, 74, 255), Line = new(150, 122, 102, 255);
    static readonly Color32 Cream = new(245, 236, 226, 255), Dim = new(150, 146, 150, 255), Gold = new(228, 174, 81, 255);
    static TMP_FontAsset font;

    // Light on the ground, ink on paper. Above B nothing can be posted yet.
    static readonly (Grade rank, Color32 light, Color32 ink)[] Colours =
    {
        (Grade.F, new(206, 180, 148, 255), new(92, 74, 60, 255)), (Grade.E, new(176, 214, 232, 255), new(84, 98, 110, 255)),
        (Grade.D, new(140, 226, 158, 255), new(34, 104, 62, 255)), (Grade.C, new(132, 184, 246, 255), new(38, 74, 142, 255)),
        (Grade.B, new(250, 196, 116, 255), new(158, 88, 26, 255)),
    };

    [MenuItem("Tools/OpenWorld/Build Guild Map")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Guild] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) { Debug.LogError("[Guild] Missing the pixel font."); return; }
        MakeLooks();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == CanvasName)) Object.DestroyImmediate(old);

        var root = new GameObject(CanvasName, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55; // as the altar's map: over the bag and HUD, under dialogue and the death screen
        canvas.pixelPerfect = true;
        var screen = root.AddComponent<GuildMapScreen>();
        screen.scaler = root.AddComponent<CanvasScaler>();
        root.AddComponent<GraphicRaycaster>();

        var panel = Rect("Panel", root.transform, 0, 0, 0, 0);
        panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = Night; // covers the screen and takes every click
        screen.panel = panel.gameObject;
        var board = Rect("Board", panel, 0, 0, 640, 360);
        board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
        board.anchoredPosition = new Vector2(-320f, 180f);

        var view = Rect("View", board, 0, 0, 640, 360);
        view.gameObject.AddComponent<RectMask2D>();
        screen.stages = new[] { One("guild_map_1"), One("guild_map_2") };
        screen.land = Picture("Map", view, screen.stages[0], 0, 0, 1280, 960);
        screen.map = screen.land.rectTransform;
        screen.gateRoot = Rect("Gates", screen.map, 0, 0, 1280, 960);
        screen.icons = Icons();

        Sliced("Title", board, "Box_Dark", 250, 8, 140, 22);
        Text("TitleText", board, "GUILD MAP", 250, 11, 140, 16, Cream, TextAlignmentOptions.Center);
        screen.closeBox = Sliced("Close", board, "Box_Button", 614, 8, 18, 18);
        Picture("X", screen.closeBox, Box("Cross"), 5, 5, 8, 8);
        var foot = Sliced("Foot", board, "Box_Dark", 218, 334, 414, 20);
        screen.standing = Text("Standing", foot, "", 10, 2, 280, 16, Cream, TextAlignmentOptions.Left);
        Text("CloseHint", foot, "Esc  Back", 304, 2, 100, 16, Dim, TextAlignmentOptions.Right);

        screen.paidBox = Sliced("Paid", board, "Box_Dark", 425, 36, 200, 22);
        screen.paidBox.pivot = new Vector2(0.5f, 1f); // grows both ways with the words
        screen.paid = Text("Text", screen.paidBox, "", 0, 0, 0, 0, Cream, TextAlignmentOptions.Center);
        Stretch(screen.paid.rectTransform);

        Sheet(screen, board);

        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Guild] Built the Guild's map in the UI scene.");
    }

    static void Sheet(GuildMapScreen screen, RectTransform board)
    {
        var sheet = screen.sheet = Sliced("Sheet", board, "Box_Paper", 8, 36, 202, 318);
        var frame = Sliced("Frame", sheet, "Box_Dark_Deep", 8, 8, 186, 84);
        var window = Rect("Window", frame, 3, 3, 180, 78);
        window.gameObject.AddComponent<RectMask2D>();
        screen.portal = Picture("Portal", window, null, 18, -29, 144, 112); // its foot 8 above the cell's lower edge

        screen.title = Text("Name", sheet, "", 8, 97, 186, 16, Ink, TextAlignmentOptions.Center);
        Fill(Rect("Line", sheet, 10, 115, 182, 1), Line);
        float y = 120;
        TMP_Text Row(string label)
        {
            Text(label, sheet, label, 10, y, 90, 16, Note, TextAlignmentOptions.Left);
            var value = Text(label + "_Value", sheet, "", 92, y, 100, 16, Ink, TextAlignmentOptions.Right);
            y += 22;
            return value;
        }
        screen.rank = Row("Rank");
        screen.state = Row("State");
        screen.seen = Row("Seen inside");
        screen.party = Row("Last party");
        screen.stones = Row("Mana stones");
        screen.pay = Row("Guild pays");
        screen.yourRank = Text("YourRank", sheet, "", 8, 258, 186, 16, Note, TextAlignmentOptions.Center);

        screen.enter = Sliced("Enter", sheet, "Box_Dark", 8, 286, 110, 22);
        screen.enterText = Text("Text", screen.enter, "", 0, 3, 110, 16, Cream, TextAlignmentOptions.Center);
        screen.notNow = Sliced("NotNow", sheet, "Box_Button", 122, 286, 72, 22);
        Text("Text", screen.notNow, "Not now", 0, 3, 72, 16, Ink, TextAlignmentOptions.Center);
    }

    // ------------------------------------------------------------ pictures

    static void MakeLooks()
    {
        Directory.CreateDirectory(Looks);
        AssetDatabase.Refresh();
        foreach (var (rank, light, ink) in Colours)
        {
            if (rank != Grade.E) TownBuilder.Grid("Gate/Portal_" + rank, 24, 144, 112, 90, new Vector2(0.5f, 8f / 112f)); // as Portal_E
            string path = $"{Looks}/Gate_{rank}.asset";
            var look = AssetDatabase.LoadAssetAtPath<GuildGateLook>(path);
            bool fresh = look == null;
            if (fresh) look = ScriptableObject.CreateInstance<GuildGateLook>();
            (look.rank, look.light, look.ink) = (rank, light, ink);
            look.idle = TownBuilder.Cells("Gate/Portal_" + rank).Skip(28).Take(48).ToArray();
            if (look.idle.Length != 48) Debug.LogError("[Guild] Missing pictures of the gate of rank " + rank);
            if (fresh) AssetDatabase.CreateAsset(look, path);
            else EditorUtility.SetDirty(look);
        }
        AssetDatabase.SaveAssets();
    }

    static Sprite One(string name)
    {
        EldaArtBuilder.Slice(Art + name + ".png", new List<(string, Rect)> { (name, new Rect(0, 0, 1280, 960)) }, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        return AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png").OfType<Sprite>().Single();
    }

    static Sprite[] Icons()
    {
        string path = Art + "gate_icons.png";
        var cells = Enumerable.Range(0, 28).Select(i => ($"gate_icons_{i:00}", new Rect(i % 7 * 34, 126 - i / 7 * 42, 34, 42))).ToList();
        EldaArtBuilder.Slice(path, cells, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
    }

    // ------------------------------------------------------------ pieces, as in WorldMapBuilder

    static Sprite Box(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Box/" + name + ".png");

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

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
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
        var image = Picture(name, parent, Box(sprite), x, y, w, h);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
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

    // ------------------------------------------------------------ without a clerk

    const string Test = "Tools/OpenWorld/Test/Guild/";

    [MenuItem(Test + "Open the map (gives him his card)")]
    static void OpenMap()
    {
        if (!Playing()) return;
        foreach (string flag in new[] { GuildGates.Registered, RankStory.Arrived, RankStory.Entered }) StoryFlags.Set(flag);
        GuildMapScreen.Instance.Show();
    }

    [MenuItem(Test + "Clear the gate he is in")]
    static void Clear()
    {
        if (!Playing()) return;
        if (GuildGates.Inside == null) Debug.LogWarning("[Guild] He isn't in one of the Guild's gates.");
        else GuildGates.BossIsDead();
    }

    [MenuItem(Test + "A day later")]
    static void Later() { if (Playing()) DayClock.Pass(DayClock.WholeDay); }

    [MenuItem(Test + "Make him C Rank")]
    static void RankC() { if (Playing()) StoryFlags.Set(GuildGates.RankC); }

    static bool Playing()
    {
        if (Application.isPlaying && Player.Instance != null && GuildMapScreen.Instance != null) return true;
        Debug.LogWarning("[Guild] Press Play and load a game first.");
        return false;
    }
}
