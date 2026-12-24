using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Dialogue UI
///
/// Builds the NPC conversation box in the UI scene on its own "DialogueUI" canvas
/// (640x360, same LiteUI art and pixel font as the inventory):
/// bottom box, two framed faces (the hero left, the other right), name tab, typed text, continue arrow, thoughts without a box,
/// the bubble over someone without a face,
/// a choice panel above the box on the right, and the name entry in the same place. The HUD canvas fades out while talking.
/// Safe to run again: it replaces the previous DialogueUI. The old dialogue panel is switched off.
/// Shares the helpers in InventoryUIBuilder (partial class).
/// </summary>
public static partial class InventoryUIBuilder
{
    const string DialogueCanvasName = "DialogueUI";
    const string SampleDialoguePath = "Assets/_Project/Dialogue/SampleDialogue.asset";
    const int MaxChoices = 4;
    const string TalkArt = "Assets/_Project/Art/UI/Talk/"; // made by Tools/Redesign/Dialogue_Polish/make_ui.py

    [MenuItem("Tools/OpenWorld/Build Dialogue UI")]
    static void BuildDialogueFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Build Dialogue UI", "Leave Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorUtility.DisplayDialog("Build Dialogue UI", BuildDialogue(), "OK");
    }

    static string BuildDialogue()
    {
        ImportArt();
        ImportSprite(TalkArt + "Box.png", 9); // its corners are 9 dots: a smaller border smears them
        ImportSprite(TalkArt + "Bubble.png", 0); ImportSprite(TalkArt + "Arrow_Light.png", 0);
        string scenePath = FindScene("UI");
        if (scenePath == null) return "UI scene not found.";
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        TMP_FontAsset pixel = PixelFont();
        pixelFont = pixel != null;
        font = pixel ?? TMP_Settings.defaultFontAsset;

        // ---- remove the previous build and the old dialogue (switched off, not deleted)
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == DialogueCanvasName).ToList())
            Object.DestroyImmediate(old);
        foreach (var oldSys in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DialogueSystem>(true)).ToList())
        {
            if (oldSys.DialogueSys != null) oldSys.DialogueSys.SetActive(false);
            Object.DestroyImmediate(oldSys);
        }

        // ---- canvas (above the inventory canvas)
        var root = new GameObject(DialogueCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        canvas.pixelPerfect = true;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640, 360);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // all of it fits in any window shape
        scaler.referencePixelsPerUnit = 100;
        var rootRect = (RectTransform)root.transform;

        // Everything lives under "Box", shown only while talking.
        var all = NewRect("Box", rootRect);
        Stretch(all);

        all.gameObject.AddComponent<CanvasGroup>();

        // The world gets darker away from the speakers; also blocks clicks to it. DialogueSystem draws the picture.
        var edges = Raw("Edges", all, new Color(0.012f, 0.012f, 0.05f, 0.55f));
        Stretch(edges.rectTransform);
        edges.raycastTarget = true;

        // ---- the box: 16 from the edges, 76 high. It moves up a little when it comes.
        var talk = NewRect("Talk", all);
        Stretch(talk);
        talk.gameObject.AddComponent<CanvasGroup>();
        var box = Framed("DialogueBox", talk);
        box.anchorMin = Vector2.zero; box.anchorMax = new Vector2(1f, 0f); box.pivot = new Vector2(0.5f, 0f);
        box.offsetMin = new Vector2(16, 16); box.offsetMax = new Vector2(-16, 92);

        // The sides of the words and the place and width of the name are set by DialogueSystem, per line.
        var textPanel = NewRect("TextPanel", box);
        Stretch(textPanel);
        textPanel.offsetMin = new Vector2(121, 6); textPanel.offsetMax = new Vector2(-20, -12);
        var body = Words("Text", textPanel, Ink);
        Stretch(body.rectTransform);
        body.rectTransform.offsetMax = new Vector2(-8, 0);
        var arrow = Arrow("Continue", textPanel, Load("Arrow_Icon"));

        var heroFace = Face("HeroFace", talk, 0f);
        var otherFace = Face("OtherFace", talk, 1f);

        var nameTab = NewRect("NameTab", box);
        nameTab.anchorMin = nameTab.anchorMax = nameTab.pivot = new Vector2(0f, 1f);
        nameTab.anchoredPosition = new Vector2(117, 11);
        nameTab.sizeDelta = new Vector2(60, 20);
        nameTab.gameObject.AddComponent<Image>().color = new Color32(240, 235, 220, 255);
        var tabFill = NewRect("Fill", nameTab);
        Stretch(tabFill);
        tabFill.offsetMin = Vector2.one; tabFill.offsetMax = -Vector2.one;
        tabFill.gameObject.AddComponent<Image>().color = new Color32(38, 38, 54, 255);
        var nameText = Label("Name", nameTab, "???", 0, 0, 10, 10, SmallText, Cream, TextAlignmentOptions.Center);
        Stretch(nameText.rectTransform);

        // ---- a thought: his face and the words, no box
        var think = NewRect("Think", all);
        Stretch(think);
        think.gameObject.AddComponent<CanvasGroup>();
        var darkness = Raw("Darkness", think, new Color(0.05f, 0.055f, 0.1f, 0.97f));
        darkness.rectTransform.anchorMin = Vector2.zero; darkness.rectTransform.anchorMax = new Vector2(1f, 0f);
        darkness.rectTransform.pivot = new Vector2(0.5f, 0f);
        darkness.rectTransform.offsetMin = Vector2.zero; darkness.rectTransform.offsetMax = new Vector2(0, 150);
        var thinkWindow = NewRect("ThinkFace", think);
        thinkWindow.anchorMin = thinkWindow.anchorMax = thinkWindow.pivot = Vector2.zero;
        thinkWindow.anchoredPosition = new Vector2(50, 0);
        thinkWindow.sizeDelta = new Vector2(96, 96);
        var thinkFace = Pictures(thinkWindow);
        var thoughtPanel = NewRect("Thought", think);
        thoughtPanel.anchorMin = Vector2.zero; thoughtPanel.anchorMax = new Vector2(1f, 0f); thoughtPanel.pivot = new Vector2(0.5f, 0f);
        thoughtPanel.offsetMin = new Vector2(164, 8); thoughtPanel.offsetMax = new Vector2(-36, 72);
        var thought = Words("Text", thoughtPanel, new Color32(226, 229, 242, 255));
        Stretch(thought.rectTransform);
        thought.rectTransform.offsetMax = new Vector2(-8, 0);
        var thoughtArrow = Arrow("Continue", thoughtPanel, AssetDatabase.LoadAssetAtPath<Sprite>(TalkArt + "Arrow_Light.png"));

        // ---- over the figure of a speaker who has no face
        var bubble = NewRect("Bubble", all);
        bubble.anchorMin = bubble.anchorMax = Vector2.zero;
        bubble.pivot = new Vector2(0.5f, 0f);
        bubble.sizeDelta = new Vector2(17, 13);
        var bubbleImage = bubble.gameObject.AddComponent<Image>();
        bubbleImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TalkArt + "Bubble.png");
        bubbleImage.raycastTarget = false;
        bubble.gameObject.SetActive(false);

        // ---- choices: above the box, right side; grows upward. DialogueSystem lifts it over a face on the right.
        var choices = Framed("Choices", all);
        choices.anchorMin = choices.anchorMax = choices.pivot = new Vector2(1f, 0f);
        choices.anchoredPosition = new Vector2(-16, 96);
        choices.sizeDelta = new Vector2(200, 12 + MaxChoices * 18);

        var sys = root.AddComponent<DialogueSystem>();
        sys.DialogueSys = all.gameObject;
        sys.talk = talk.GetComponent<CanvasGroup>();
        sys.think = think.GetComponent<CanvasGroup>();
        sys.heroFace = heroFace;
        sys.otherFace = otherFace;
        sys.thinkFace = thinkFace;
        sys.thoughtText = thought;
        sys.thoughtArrow = thoughtArrow;
        sys.edges = edges;
        sys.darkness = darkness;
        sys.bubble = bubble;
        sys.nameTab = nameTab;
        sys.textPanel = textPanel;
        sys.nameText = nameText;
        sys.bodyText = body;
        sys.continueArrow = arrow;
        sys.choicePanel = choices;
        sys.choiceRows = new Image[MaxChoices];
        sys.choiceTexts = new TMP_Text[MaxChoices];
        for (int i = 0; i < MaxChoices; i++)
        {
            var row = NewRect("Choice" + i, choices);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
            row.anchoredPosition = new Vector2(6, -(6 + i * 18));
            row.sizeDelta = new Vector2(188, 18);
            var rowImage = row.gameObject.AddComponent<Image>();
            rowImage.color = Color.clear;
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            UnityEventTools.AddIntPersistentListener(button.onClick, sys.Choose, i);
            sys.choiceRows[i] = rowImage;
            sys.choiceTexts[i] = Label("Text", row, "", 8, 1, 176, 16, SmallText, Ink, TextAlignmentOptions.Left);
        }

        sys.nameEntry = BuildNameEntry(all);

        // Fade the HUD / hotbar canvas while talking.
        var hud = scene.GetRootGameObjects().FirstOrDefault(g => g.name == CanvasName);
        bool hudFound = hud != null; // checked now: closing the scene below destroys it
        if (hudFound)
        {
            var group = hud.GetComponent<CanvasGroup>();
            if (group == null) group = hud.AddComponent<CanvasGroup>();
            sys.hideWhileTalking = new[] { group };
        }

        sys.fallbackDialogue = SampleDialogue();
        all.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);

        return "Built the dialogue box in the UI scene and saved it.\n\n" +
               (!hudFound ? "Couldn't find the InventoryUI canvas: the HUD won't hide while talking.\n\n" : "") +
               "NPCs without an NpcDialogue use " + SampleDialoguePath + ".\n" +
               "To give an NPC its own lines: add NpcDialogue to it and create a conversation with Assets > Create > OpenWorld > Dialogue.";
    }

    static RawImage Raw(string name, Transform parent, Color color)
    {
        var raw = NewRect(name, parent).gameObject.AddComponent<RawImage>();
        raw.color = color;
        raw.raycastTarget = false;
        return raw;
    }

    // The frame of the box: one dot of the picture is one canvas unit, like the words and the world.
    static RectTransform Framed(string name, Transform parent)
    {
        var r = NewRect(name, parent);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TalkArt + "Box.png");
        img.type = Image.Type.Sliced;
        return r;
    }

    static TMP_Text Words(string name, Transform parent, Color color)
    {
        var t = Label(name, parent, "", 0, 0, 10, 10, SmallText, color, TextAlignmentOptions.TopLeft);
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    static RectTransform Arrow(string name, Transform parent, Sprite picture)
    {
        var arrow = NewRect(name, parent);
        arrow.anchorMin = arrow.anchorMax = new Vector2(1f, 0f);
        arrow.pivot = new Vector2(0.5f, 0.5f);
        arrow.anchoredPosition = new Vector2(-2, 9);
        arrow.sizeDelta = new Vector2(10, 10);
        var img = arrow.gameObject.AddComponent<Image>();
        img.sprite = picture;
        img.raycastTarget = false;
        arrow.localEulerAngles = new Vector3(0, 0, 90); // the art points left: turn it to point down
        return arrow;
    }

    // A framed face at the box's left (0) or right (1) end, standing above it.
    static SpeakerFace Face(string name, Transform parent, float side)
    {
        var frame = Framed(name, parent);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(side, 0f);
        frame.anchoredPosition = new Vector2(side == 0f ? 16 : -16, 16);
        frame.sizeDelta = new Vector2(108, 108);
        Fill("Line", frame, 5, 5, 98, 98, new Color32(20, 20, 34, 255));
        var window = Fill("Window", frame, 6, 6, 96, 96, new Color32(55, 59, 87, 255));
        var face = Pictures(window);
        Object.DestroyImmediate(face);
        face = frame.gameObject.AddComponent<SpeakerFace>();
        face.face = window.Find("Face").GetComponent<Image>();
        face.old = window.Find("Before").GetComponent<Image>();
        face.shade = Fill("Shade", window, 0, 0, 96, 96, new Color32(30, 31, 48, 0)).GetComponent<Image>();
        face.shade.raycastTarget = false;
        return face;
    }

    // The face and the one before it, cut off at the window's edges.
    static SpeakerFace Pictures(RectTransform window)
    {
        window.gameObject.AddComponent<RectMask2D>();
        var made = window.gameObject.AddComponent<SpeakerFace>();
        made.face = NewRect("Face", window).gameObject.AddComponent<Image>();
        made.old = NewRect("Before", window).gameObject.AddComponent<Image>();
        made.face.raycastTarget = made.old.raycastTarget = false;
        return made;
    }

    static NameEntry BuildNameEntry(RectTransform all)
    {
        const float Step = 12; // from one letter to the next; the same number is in NameEntry
        Color line = new Color32(92, 70, 58, 255);
        var panel = Framed("NameEntry", all);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0f);
        panel.anchoredPosition = new Vector2(-16, 96);
        panel.sizeDelta = new Vector2(200, 92);
        var entry = panel.gameObject.AddComponent<NameEntry>();
        Label("Heading", panel, "Enter your name:", 16, 11, 168, 16, SmallText, Ink, TextAlignmentOptions.TopLeft);

        Fill("FieldBorder", panel, 16, 28, 168, 22, line);
        Fill("Field", panel, 17, 29, 166, 20, new Color32(236, 226, 214, 255));
        entry.places = new Image[HeroName.MaxLength];
        for (int i = 0; i < entry.places.Length; i++)
            entry.places[i] = Fill("Place" + i, panel, 30 + i * Step, 45, 9, 1, line).GetComponent<Image>();
        entry.letters = Label("Letters", panel, "", 29, 30, Step * HeroName.MaxLength, 16, SmallText, Ink, TextAlignmentOptions.TopLeft);

        entry.note = Label("Note", panel, "", 16, 59, 96, 16, SmallText, new Color32(142, 42, 42, 255), TextAlignmentOptions.TopLeft);
        var ok = Fill("Ok", panel, 152, 57, 32, 18, line);
        var key = Fill("EnterKey", panel, 108, 59, 38, 14, line);
        entry.okEdge = ok.GetComponent<Image>();
        entry.keyEdge = key.GetComponent<Image>();
        entry.okFill = Fill("Fill", ok, 1, 1, 30, 16, Color.white).GetComponent<Image>();
        Fill("Fill", key, 1, 1, 36, 12, new Color32(214, 195, 184, 255));
        entry.okText = Label("Text", ok, "OK", 0, 1, 32, 16, SmallText, Ink, TextAlignmentOptions.Top);
        entry.keyText = Label("Text", key, "Enter", 0, -1, 38, 16, SmallText, Ink, TextAlignmentOptions.Top);

        entry.placeEmpty = new Color32(150, 128, 110, 255);
        entry.placeFilled = line;
        entry.placeNext = new Color32(200, 120, 40, 255);
        entry.okOn = new Color32(236, 205, 160, 255);
        entry.okHover = new Color32(244, 205, 140, 255);
        entry.okEmpty = new Color32(214, 198, 184, 255); // the panel's own colour
        entry.textOn = Ink;
        entry.textOff = new Color32(126, 106, 92, 255);
        panel.gameObject.SetActive(false);
        return entry;
    }

    static DialogueData SampleDialogue()
    {
        var existing = AssetDatabase.LoadAssetAtPath<DialogueData>(SampleDialoguePath);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Dialogue")) AssetDatabase.CreateFolder("Assets/_Project", "Dialogue");
        var d = ScriptableObject.CreateInstance<DialogueData>();
        d.lines = new[]
        {
            new DialogueLine { text = "Oh, a traveller. The roads haven't been safe since the cult moved in." },
            new DialogueLine { text = "Will you help us?", choices = new[]
            {
                new DialogueChoice { text = "I'll help you", goTo = 2, setFlag = "Sample_AgreedToHelp" },
                new DialogueChoice { text = "What's in it for me?", goTo = 3 },
                new DialogueChoice { text = "Not now", goTo = -1 },
            }},
            new DialogueLine { text = "Thank you. Come back when you're ready.", endHere = true },
            new DialogueLine { text = "Gold, if you live. Think about it.", endHere = true },
        };
        AssetDatabase.CreateAsset(d, SampleDialoguePath);
        AssetDatabase.SaveAssets();
        return d;
    }
}
