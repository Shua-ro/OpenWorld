using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Ashford > Build Guild Hall (card 103): the zone GuildHall, its clerk and people, the registration (GuildHallScene), its quest, the faces
/// and the Guild's door in town. Art: Tools/Redesign/Guild_Hall/final, made by export.py there and by ../Guild_Scene/art.py (card 107). Safe to run again: it replaces everything in the scene.
/// Positions are the room pixels of Tools/Redesign/Guild_Hall/hall.py (32 to a tile), x right and y DOWN, the foot of the piece. Made like <see cref="InnBuilder"/>.
/// </summary>
public static class GuildHallBuilder
{
    const string From = "Tools/Redesign/Guild_Hall/final/", Art = "Assets/_Project/Art/World/GuildHall/", Npc = "Assets/_Project/Art/Npc/Guild/",
        QuestPath = "Assets/_Project/Resources/Quests/Guild.asset", FontPath = "Assets/_Project/Fonts/Pixel/monogram (Pixel).asset";
    const string Standing = "Players", Flat = "FrontObjects";

    /// <summary>The faces of the talks (EldaArtBuilder.AllFaces). Once they are imported.</summary>
    internal static string[] Faces => Directory.Exists(Npc) ? Directory.GetFiles(Npc, "*.png").Select(p => p.Replace('\\', '/')).ToArray() : new string[0];

    static readonly (float x, float y)[] Bare = { (62, 196), (184, 196), (62, 262), (184, 262), (62, 328), (184, 328) };
    // The two tables by the fire. Who sits behind is drawn over the far edge of the table, hands on it; who sits in front is over the bench, a cape falls on below it.
    static readonly (string name, float x, float y, (string who, float x, float y)[] people)[] Taken =
    {
        ("Table_Upper", 540, 202, new[] { ("Man", 512f, 160f), ("Woman", 568f, 160f), ("Cloak_Red", 510f, 214f), ("Mail", 566f, 208f) }),
        ("Table_Lower", 540, 290, new[] { ("Man_Other", 566f, 248f), ("Mail_Left", 512f, 296f), ("Cloak_Blue", 566f, 302f) }),
    };

    static readonly (string name, float x, float y, float reach, float day, float evening)[] RoomLights =
    {
        ("Lamp_Left", 5.8f, 1.6f, 3.6f, 0.12f, 0.36f), ("Lamp_Right", 14.45f, 1.6f, 3.6f, 0.12f, 0.36f), ("Fire", 17.7f, 3f, 6f, 0.17f, 0.46f),
        ("Desk", 9.4f, 4.4f, 5.5f, 0.08f, 0.28f), ("Middle", 10f, 7f, 8f, 0.08f, 0.24f), ("Left", 3.8f, 7f, 6.5f, 0.05f, 0.18f), ("Right", 16.9f, 7.5f, 5.5f, 0.08f, 0.24f),
    };

    static Vector3 At(float x, float y) => EldaShopBuilder.At(x / 32f, y / 32f);

    [MenuItem("Tools/OpenWorld/Ashford/Build Guild Hall")]
    static void Build()
    {
        Import();
        EldaArtBuilder.RefreshTalkFaces();
        Quest();
        InnBuilder.Place(Town.Guild, "Adventurers Guild");
        InnBuilder.Zone(Town.Guild, Hall);
        MapSorting.InScene("Assets/_Project/Scenes/Village.unity", scene => TownBuilder.ShopDoor(scene.GetRootGameObjects().First(g => g.name == "Ashford").transform));
        AssetDatabase.SaveAssets();
        Debug.Log("[Ashford] The Guild hall built.");
    }

    static void Hall(Transform root)
    {
        root.GetComponent<ZoneLimits>().view = new Vector2Int(640, 360); // the whole hall, as in the approved picture
        var room = root.gameObject.AddComponent<InnRoom>();
        var back = TownBuilder.Group(root, "Pictures");
        Pic(back, "Hall_Back", At(0, 0), "Default", -100);
        Pic(back, "Board", At(100, 96), Flat, 0); // the bounties (card 81); does nothing yet
        Pic(back, "Hall_Front", At(0, 0), Standing, 100);
        room.doorClosed = Pic(back, "Door_Closed", At(320, 362), Standing, 101).gameObject;
        room.doorOpen = Pic(back, "Door_Open", At(320, 362), Standing, 101).gameObject;
        room.doorOpen.SetActive(false);

        var things = TownBuilder.Group(root, "Things");
        foreach (var (x, y) in Bare) TownBuilder.Stand(things, "Table", Load("Table_Bare"), At(x, y), new(-57f / 32f, -52f / 32f, 57f / 32f, 0f));
        SpriteRenderer man = null, woman = null;
        foreach (var (name, x, y, people) in Taken)
        {
            var table = Sorted(things, name, x, y + 5, new(-57f / 32f, -60f / 32f, 57f / 32f, 0f));
            Pic(table, "Table", At(x, y), Standing, 0);
            foreach (var (who, px, py) in people)
            {
                var one = Pic(table, who, At(px, py), Standing, py > y ? 2 : 1);
                if (who == "Man") man = one;
                if (who == "Woman") woman = one;
            }
        }

        var counter = Sorted(things, "Counter", 320, 124, new(-122f / 32f, -35f / 32f, 122f / 32f, 0f));
        Pic(counter, "Counter", At(320, 124), Standing, 0);
        var clerk = Pic(counter, "Clerk", At(300, 85), Standing, 1); // already cut to the window
        InnBuilder.Target(clerk.transform, "GuildClerk", new Vector2(0f, 1.5f));
        var serves = clerk.gameObject.AddComponent<GuildClerk>();
        serves.reach = InnBuilder.Area(8.1f, 4f, 10.9f, 5.8f);
        serves.stand = At(300, 154);
        serves.window = InnBuilder.Area(8.5f, 1.6f, 10.3f, 3.9f);

        // His collider reaches 0.76 over his feet and 0.31 to the left, 0.47 to the right.
        InnBuilder.Walls(root, (-2f, -2f, 22f, 2.9f), (-2f, 2.9f, 0f, 13f), (20f, 2.9f, 22f, 13f), (0f, 10.35f, 20f, 13f));
        InnBuilder.Lights(root, room, RoomLights, false);

        Scene(root, room, counter, man, woman);

        Vector2 inside = InnBuilder.Root(10f, 9.6f);
        InnBuilder.Spawn(root, inside);
        InnBuilder.Way(root, "Door_Street", new Rect(EldaShopBuilder.At(9.5f, 10.45f), new Vector2(1f, 0.3f)), Vector2.down, "Village", "Door_" + Town.Guild, inside).room = room;
    }

    static void Scene(Transform root, TownRoom room, Transform counter, SpriteRenderer man, SpriteRenderer woman)
    {
        var scene = TownBuilder.Group(root, "Story").gameObject.AddComponent<GuildHallScene>();
        scene.room = room;
        scene.atDoor = InnBuilder.Root(10f, 9.6f);
        scene.seen = InnBuilder.Root(10f, 7.4f); // over the talk box
        scene.atDesk = InnBuilder.Root(300f / 32f, 154f / 32f);
        scene.leaving = InnBuilder.Root(9.5f, 6.2f);
        (scene.man, scene.woman) = (man, woman);
        scene.crystal = Pic(counter, "Crystal", At(324, 93), Standing, 2);
        scene.crystal.enabled = false;
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        scene.glow = Pic(counter, "Glow", At(324, 99), Standing, 3); // its middle 77 down, on the stone
        scene.glow.sharedMaterial = unlit;
        scene.glow.enabled = false;
        scene.shine = DungeonBuilder.NewLight(counter, "Shine", At(324, 77), Color.white, 0f, Light2D.LightType.Point);
        scene.shine.pointLightInnerRadius = 0f;
        scene.shine.pointLightOuterRadius = 4f;
        scene.shine.falloffIntensity = 0.6f;
        DungeonBuilder.SetLayers(scene.shine, SortingLayer.layers);
        scene.shine.enabled = false;
        Card(root, scene);
        Close(root, scene);
        Bubble(root, scene);
    }

    // In 640x360 art pixels, as the Guild's map.
    static Canvas Screen(Transform root, string name, int order)
    {
        var canvas = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") }.AddComponent<Canvas>();
        canvas.transform.SetParent(root, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        canvas.pixelPerfect = true;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return canvas;
    }

    static T Whole<T>(T graphic, Color color) where T : Graphic
    {
        (graphic.rectTransform.anchorMin, graphic.rectTransform.anchorMax) = (Vector2.zero, Vector2.one);
        graphic.color = color;
        return graphic;
    }

    // The crystal close up (Tools/Redesign/Guild_Scene/art.py), twice as large as it is drawn.
    static void Close(Transform root, GuildHallScene scene)
    {
        var canvas = Screen(root, "CrystalCloseUp", 45);
        var scaler = canvas.GetComponent<CanvasScaler>(); // always filled from top to bottom; the pictures are wide enough for wide screens
        (scaler.screenMatchMode, scaler.matchWidthOrHeight) = (CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, 1f);
        scene.close = canvas.gameObject.AddComponent<CanvasGroup>();
        Whole(Image("Black", canvas.transform, null, 0, 0, 0, 0), new Color32(14, 10, 12, 255));
        Image("Hall", canvas.transform, Load("Close_Back"), 0, 0, 856, 360);
        scene.rays = Image("Rays", canvas.transform, Load("Close_Rays"), 0, 0, 856, 360);
        scene.rings = Image("Rings", canvas.transform, Load("Close_Rings"), 0, 0, 856, 360);
        scene.stone = Image("Stone", canvas.transform, Load("Stone_Pale"), 0, 0, 168, 360);
        scene.letter = Image("Letter", scene.stone.transform, Load("Stone_E"), 0, 0, 168, 360);
        scene.flash = Whole(Image("Flash", canvas.transform, null, 0, 0, 0, 0), Color.clear);
        (scene.stonePale, scene.stoneBlue, scene.letterE, scene.letterD) = (Load("Stone_Pale"), Load("Stone_Blue"), Load("Stone_E"), Load("Stone_D"));
        scene.breaking = Enumerable.Range(0, 4).Select(i => Load("Stone_Break_" + i)).ToArray();
        canvas.gameObject.SetActive(false);
    }

    // What the two at the upper table say, over their heads.
    static void Bubble(Transform root, GuildHallScene scene)
    {
        var canvas = Screen(root, "SpeechBubble", 45);
        var bubble = scene.bubble = canvas.gameObject.AddComponent<SpeechBubble>();
        bubble.group = canvas.gameObject.AddComponent<CanvasGroup>();
        bubble.dark = Whole(Box("Dark", canvas.transform, 0, 0, 0, 0).gameObject.AddComponent<RawImage>(), new Color32(10, 6, 10, 112));
        bubble.dark.raycastTarget = false;
        var paper = Image("Paper", canvas.transform, Load("Speech"), 0, 0, 100, 22);
        paper.type = UnityEngine.UI.Image.Type.Sliced;
        paper.pixelsPerUnitMultiplier = 100f / 32f; // or its outline would be three pixels thick
        bubble.paper = paper.rectTransform;
        bubble.paper.anchorMin = bubble.paper.anchorMax = bubble.paper.pivot = Vector2.zero;
        bubble.tail = Image("Tail", paper.transform, Load("Speech_Tail"), 0, 1, 12, 7).rectTransform;
        (bubble.tail.anchorMin, bubble.tail.anchorMax, bubble.tail.pivot) = (Vector2.zero, Vector2.zero, new Vector2(0.5f, 1f));
        bubble.words = Words("Words", paper.transform, "", 0, 1, 0, 16, new Color32(70, 50, 40, 255));
        bubble.bright = TownBuilder.Group(root, "TalkersMiddle");
        bubble.bright.position = At(540, 172);
        bubble.shine = DungeonBuilder.NewLight(root, "TalkersLight", At(540, 168), new Color32(255, 214, 160, 255), 0f, Light2D.LightType.Point);
        bubble.shine.pointLightInnerRadius = 1f;
        bubble.shine.pointLightOuterRadius = 3.6f;
        bubble.shine.falloffIntensity = 0.6f;
        DungeonBuilder.SetLayers(bubble.shine, SortingLayer.layers);
        bubble.shine.enabled = false;
        canvas.gameObject.SetActive(false);
    }

    static void Card(Transform root, GuildHallScene scene)
    {
        var canvas = Screen(root, "RankCard", 50);
        scene.card = canvas.gameObject.AddComponent<CanvasGroup>();
        Whole(Image("Dark", canvas.transform, null, 0, 0, 0, 0), new Color32(10, 8, 12, 153));
        var paper = Image("Paper", canvas.transform, Load("Rank_Card"), 0, 0, 240, 148);
        scene.paper = paper.rectTransform;
        scene.portrait = Image("Portrait", paper.transform, null, -55, -11, 96, 96);
        Color32 brown = new(78, 54, 45, 255), ink = new(40, 30, 30, 255);
        Words("Guild", paper.transform, "ADVENTURERS GUILD - ASHFORD", 0, 50, 220, 16, brown);
        scene.heroName = Words("Name", paper.transform, "Name", 53, 28, 112, 32, ink);
        Words("Gates", paper.transform, "Gates cleared: 0", 53, 8, 112, 16, brown);
        scene.stamp = Image("Stamp", paper.transform, Load("Stamp_D"), 53, -32, 112, 60);
        canvas.gameObject.SetActive(false);
    }

    static Image Image(string name, Transform parent, Sprite sprite, float x, float y, float w, float h)
    {
        var image = Box(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Words(string name, Transform parent, string text, float x, float y, float w, float size, Color32 color)
    {
        var t = Box(name, parent, x, y, w, size).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        (t.text, t.fontSize, t.color, t.alignment) = (text, size, color, TextAlignmentOptions.Center);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // x, y from the middle of the parent, y up.
    static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    // ------------------------------------------------------------ pieces

    // Several pictures that count as one thing with this foot.
    static Transform Sorted(Transform parent, string name, float x, float y, Vector4 solid)
    {
        var t = TownBuilder.Group(parent, name);
        t.position = At(x, y);
        t.gameObject.AddComponent<SortingGroup>().sortingLayerName = Standing;
        TownBuilder.Box(t.gameObject, solid);
        return t;
    }

    static SpriteRenderer Pic(Transform parent, string name, Vector3 at, string layer, int order) => TownBuilder.Picture(parent, name, Load(name), at, layer, order);

    static Sprite Load(string name) => AssetDatabase.LoadAllAssetsAtPath(Art + name + ".png").OfType<Sprite>().First();

    static void Quest()
    {
        var quest = AssetDatabase.LoadAssetAtPath<QuestData>(QuestPath);
        bool fresh = quest == null;
        if (fresh) quest = ScriptableObject.CreateInstance<QuestData>();
        (quest.id, quest.title, quest.kind, quest.order) = ("Guild", "The Adventurers Guild", QuestData.Kind.Main, 60);
        quest.startsWith = new[] { RankStory.Earned };
        quest.steps = new[] { new QuestData.Step { text = "Register at the Adventurers Guild",
            goals = new[] { new QuestData.Goal { flag = GuildGates.Registered, target = "GuildClerk", scene = Town.Guild } } } };
        if (fresh) AssetDatabase.CreateAsset(quest, QuestPath);
        else EditorUtility.SetDirty(quest);
    }

    static void Import()
    {
        foreach (var folder in new[] { Art, Npc }) Directory.CreateDirectory(folder);
        foreach (string gone in new[] { "Letter_E", "Letter_D", "Man_Left" }) AssetDatabase.DeleteAsset(Art + gone + ".png"); // replaced with card 107
        foreach (var source in Directory.GetFiles(From, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(source);
            bool face = name.StartsWith("Face_"), whole = name is "Hall_Back" or "Hall_Front";
            if (face) name = name.Substring(5);
            string path = (face ? Npc : Art) + name + ".png";
            File.Copy(source, path, true);
            AssetDatabase.ImportAsset(path);
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            var (alignment, pivot) = face || name == "Rank_Card" ? (SpriteAlignment.Center, new Vector2(0.5f, 0.5f))
                : whole ? (SpriteAlignment.TopLeft, new Vector2(0f, 1f)) : (SpriteAlignment.BottomCenter, new Vector2(0.5f, 0f));
            EldaArtBuilder.Slice(path, new() { (name, new Rect(0, 0, t.width, t.height)) }, alignment, pivot);
            Object.DestroyImmediate(t);
            if (name != "Speech") continue; // stretched to the words
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = Vector4.one * 4f;
            ti.SaveAndReimport();
        }
    }
}
