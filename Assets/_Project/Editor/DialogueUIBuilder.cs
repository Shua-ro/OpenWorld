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
/// bottom box, one framed face on the left for whoever is speaking, name tab, typed text, continue arrow,
/// a choice panel above the box on the right, and the name entry in the same place. The HUD canvas fades out while talking.
/// Safe to run again: it replaces the previous DialogueUI. The old dialogue panel is switched off.
/// Shares the helpers in InventoryUIBuilder (partial class).
/// </summary>
public static partial class InventoryUIBuilder
{
    const string DialogueCanvasName = "DialogueUI";
    const string SampleDialoguePath = "Assets/_Project/Dialogue/SampleDialogue.asset";
    const int MaxChoices = 4;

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
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100;
        var rootRect = (RectTransform)root.transform;

        // Everything lives under "Box", shown only while talking.
        var all = NewRect("Box", rootRect);
        Stretch(all);

        // Light dim over the frozen world; also blocks clicks to it.
        var dim = NewRect("Dim", all);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);

        // ---- bottom box: 608x96, 16 from the edges
        var box = Img("DialogueBox", all, "Panel", 16, 248, 608, 96, true);

        // Where these three go with and without a face is set by DialogueSystem, per line.
        var nameTab = Img("NameTab", box, "Title_Panel_1", 118, -12, 104, 24, true);
        var nameText = Label("Name", nameTab, "???", 0, 2, 104, 20, SmallText, Cream, TextAlignmentOptions.Center);
        Outlined(nameText);

        var textPanel = Img("TextPanel", box, "Panel_2", 118, 10, 478, 76, true);
        var body = Label("Text", textPanel, "", 12, 6, 450, 64, SmallText, Ink, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.overflowMode = TextOverflowModes.Truncate;

        var arrow = Img("Continue", textPanel, "Arrow_Icon", 450, 66, 10, 10, false);
        arrow.GetComponent<Image>().raycastTarget = false;
        arrow.localEulerAngles = new Vector3(0, 0, 90); // the art points left: turn it to point down

        // ---- the speaker's face: a frame over the box's left end, standing above it
        var frame = Img("PortraitFrame", all, "Panel", 20, 234, 108, 108, true);
        Fill("Line", frame, 5, 5, 98, 98, new Color32(30, 30, 42, 255));
        var window = Fill("Window", frame, 6, 6, 96, 96, new Color32(126, 136, 160, 255));
        window.gameObject.AddComponent<RectMask2D>(); // the pictures are waist up: only head and shoulders show
        var face = NewRect("Face", window).gameObject.AddComponent<Image>();
        face.raycastTarget = false;
        face.preserveAspect = true;

        // ---- choices: above the box, right side; grows upward
        var choices = Img("Choices", all, "Panel", 424, 0, 200, 12 + MaxChoices * 18, true);
        choices.pivot = new Vector2(0f, 0f);
        choices.anchoredPosition = new Vector2(424, -(248 - 6));

        var sys = root.AddComponent<DialogueSystem>();
        sys.DialogueSys = all.gameObject;
        sys.portraitFrame = frame.gameObject;
        sys.face = face;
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

    static NameEntry BuildNameEntry(RectTransform all)
    {
        const float Step = 12; // from one letter to the next; the same number is in NameEntry
        Color line = new Color32(92, 70, 58, 255);
        var panel = Img("NameEntry", all, "Panel", 424, 150, 200, 92, true);
        var entry = panel.gameObject.AddComponent<NameEntry>();
        Label("Heading", panel, "Enter your name:", 16, 11, 168, 16, SmallText, Ink, TextAlignmentOptions.TopLeft);

        Fill("FieldBorder", panel, 16, 28, 168, 22, line);
        Fill("Field", panel, 17, 29, 166, 20, new Color32(214, 195, 184, 255));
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
        entry.okEmpty = new Color32(190, 170, 148, 255); // the panel's own colour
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
