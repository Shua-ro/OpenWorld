using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Inventory UI
///
/// Builds the inventory window (Bag / Stats / Craft tabs, equipment around the player,
/// 6x4 bag, stats page, tooltip), the full-screen skill tree and the hotbar from the LiteUI Fantasy art, in the UI scene,
/// on its own "InventoryUI" canvas (640x360 reference, art drawn at 2x).
/// Then points InventoryManager, HotbarManager and EquipmentManager at the new slots. The old panels are switched off, not deleted.
///
/// Safe to run again: it replaces the previous InventoryUI. Also runs once
/// automatically on the first Unity load after it was added.
/// </summary>
[InitializeOnLoad]
public static partial class InventoryUIBuilder
{
    const string Art = "Assets/_Project/Art/UI/LiteUI/";
    const string Marker = "ProjectSettings/OpenWorldInventoryUIBuilt_v9.txt"; // bump to auto-rebuild once more
    const string CanvasName = "InventoryUI";
    const float ArtScale = 1f; // Image.pixelsPerUnitMultiplier: 1 art pixel = 1 canvas unit
    const string BoxArt = "Assets/_Project/Art/UI/Box/"; // the one frame; see Tools/Redesign/Interface

    static readonly Color Ink = new Color32(62, 46, 38, 255);
    static readonly Color Cream = new Color32(245, 236, 226, 255);
    static readonly Color Faint = new Color32(104, 82, 70, 255);
    static readonly Color Soft = new Color32(76, 56, 44, 255);      // stat labels
    static readonly Color TabText = new Color32(76, 56, 44, 255); // a closed tab: dark words on paper
    static readonly Color Gold = new Color32(228, 174, 81, 255);

    static TMP_FontAsset font;
    static bool pixelFont;
    // Text sizes (canvas units).
    const float SmallText = 8, TitleText = 10;
    const int PixelFontSampling = 32; // pixel font atlas size (SDF, so outlines work)
    const string PixelFontFolder = "Assets/_Project/Fonts/Pixel/";

    static InventoryUIBuilder()
    {
        if (System.IO.File.Exists(Marker)) return;
        EditorApplication.update += TryAutoBuild;
    }

    // Waits until Unity is idle and not in Play mode, then builds once.
    static void TryAutoBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= TryAutoBuild;
        AutoBuild();
    }

    static void AutoBuild()
    {
        if (System.IO.File.Exists(Marker)) return;
        // Play mode may start between the idle check and here: try again later.
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update += TryAutoBuild; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string report = Build();
        System.IO.File.WriteAllText(Marker, "Inventory UI built by InventoryUIBuilder. Delete to rebuild automatically.\n");
        EditorUtility.DisplayDialog("Build Inventory UI", report, "OK");
    }

    [MenuItem("Tools/OpenWorld/Build Inventory UI")]
    static void BuildFromMenu()
    {
        // Play mode may start between the idle check and here: try again later.
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update += TryAutoBuild; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorUtility.DisplayDialog("Build Inventory UI", Build(), "OK");
    }

    // ------------------------------------------------------------------ build

    static string Build()
    {
        ImportArt();

        string scenePath = FindScene("UI");
        if (scenePath == null) return "UI scene not found.";

        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        var inventory = Find<InventoryManager>(scene);
        var hotbar = Find<HotbarManager>(scene);
        var equipment = Find<EquipmentManager>(scene);
        if (inventory == null || hotbar == null || equipment == null)
            return "Couldn't find InventoryManager / HotbarManager / EquipmentManager in the UI scene.";

        PickFont(scene);

        // Old canvas from a previous build (kept until the held icon has moved out).
        GameObject previous = scene.GetRootGameObjects().FirstOrDefault(g => g.name == CanvasName);

        // ---- canvas
        var root = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        canvas.pixelPerfect = true;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640, 360);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // all of it fits in any window shape
        scaler.referencePixelsPerUnit = 100;
        RectTransform rootRect = (RectTransform)root.transform;

        // ---- dim background (closes with the window, blocks clicks to the world)
        var dim = NewRect("Dim", rootRect);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.45f);

        // Dialogue and death hide the whole canvas through this.
        var hudGroup = root.AddComponent<CanvasGroup>();

        // ---- window
        var window = NewRect("Window", rootRect);
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
        window.sizeDelta = new Vector2(448, 280);
        window.anchoredPosition = new Vector2(0, 18); // leaves room for the hotbar below
        Sliced(window.gameObject, "Box_Paper");

        var title = Img("Title", window, "Box_Dark", 154, -11, 140, 22, true);
        var titleText = Label("Text", title, "INVENTORY", 0, 3, 140, 16, 10, Cream, TextAlignmentOptions.Center);

        var close = Img("Close", window, "Box_Button", 422, 8, 18, 18, true);
        var closeButton = close.gameObject.AddComponent<Button>();
        Img("X", close, "Cross", 5, 5, 8, 8, false).GetComponent<Image>().raycastTarget = false;

        var bagTab = Tab("TabBag", window, "Bag", 0, true);
        var statsTab = Tab("TabStats", window, "Stats", 1, false);
        var craftTab = Tab("TabCraft", window, "Craft", 2, false);

        // ---- equipment (shared by Bag and Stats)
        var equipPanel = Img("EquipmentPanel", window, "Box_Sheet", 14, 58, 176, 206, true);
        var heading = Label("Label", equipPanel, "EQUIPMENT", 0, 7, 176, 12, 9, Ink, TextAlignmentOptions.Center);
        var portrait = NewRect("Portrait", equipPanel);
        var portraitImage = portrait.gameObject.AddComponent<Image>();
        HeroArtBuilder.FitPicture(portraitImage);
        portraitImage.raycastTarget = false;
        portraitImage.enabled = portraitImage.sprite != null;

        var equipSlots = NewRect("EquipSlots", equipPanel);
        Stretch(equipSlots);
        // Order must match EquipSlot: Head, Chest, Legs, Weapon, Shield, Ring, Amulet, Cape.
        Slot("Head", equipSlots, 70, 18, "head");
        Slot("Chest", equipSlots, 14, 104, "chest");
        Slot("Legs", equipSlots, 126, 104, "legs");
        Slot("Weapon", equipSlots, 14, 62, "weapon");
        Slot("Shield", equipSlots, 126, 62, "shield");
        Slot("Ring", equipSlots, 32, 146, "ring");
        Slot("Amulet", equipSlots, 108, 146, "amulet");
        CapeSlot(equipSlots);

        var levelLine = Label("Level", equipPanel, "LEVEL 1", 0, 186, 176, 16, 9, Ink, TextAlignmentOptions.Center);
        var statsView = root.AddComponent<InventoryStatsView>();
        statsView.text = levelLine;
        statsView.heading = heading;

        // ---- bag page
        var bagPage = NewRect("BagPage", window);
        Stretch(bagPage);

        Label("BagLabel", bagPage, "BAG", 204, 60, 100, 12, 9, Ink, TextAlignmentOptions.Left);
        var bagGrid = Grid("BagGrid", bagPage, 202, 74, 6, 4);
        for (int i = 0; i < 24; i++) Slot("Slot" + i, bagGrid, 0, 0, null);

        // ---- stats page
        var statsPage = BuildStatsPage(window, equipment);

        // ---- craft page
        var craftPage = BuildCraftPage(window, equipment);

        // ---- bonds page
        var bondsTab = Tab("TabBonds", window, "Bonds", InventoryTabs.Bonds, false);
        var bondsPage = BuildBondsPage(window);

        // ---- quests page
        var questsTab = Tab("TabQuests", window, "Quests", InventoryTabs.Quests, false);
        var questsPage = BuildQuestsPage(window);

        var tabs = window.gameObject.AddComponent<InventoryTabs>();
        tabs.tabs = new[] { bagTab.gameObject.AddComponent<Button>(), statsTab.gameObject.AddComponent<Button>(), craftTab.gameObject.AddComponent<Button>(), bondsTab.gameObject.AddComponent<Button>(), questsTab.gameObject.AddComponent<Button>() };
        tabs.pages = new[] { bagPage.gameObject, statsPage, craftPage, bondsPage, questsPage };
        tabs.equipmentPanel = equipPanel.gameObject;
        tabs.title = titleText;
        // At the top right corner of the tab.
        tabs.statsBadge = BuildTabBadge(window, "StatsBadge", InventoryTabs.Stats, 16);
        tabs.activeSprite = Load("Box_Dark");
        tabs.inactiveSprite = Load("Box_Button");
        tabs.inactiveText = TabText;
        statsPage.SetActive(false);
        craftPage.SetActive(false);
        bondsPage.SetActive(false);
        questsPage.SetActive(false);

        // ---- hotbar (always visible; BuildControlsHud makes it small and puts it in the corner)
        var bar = NewRect("Hotbar", rootRect);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = new Vector2(5 * 38 - 2, 36);
        bar.anchoredPosition = new Vector2(0, 6);
        var hotIcons = new Image[5];
        var hotHighlights = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            var slot = Slot("Slot" + i, bar, i * 38, 0, null, true);
            // Selected slot: the same slot with a gold line (keeps the icon readable).
            var highlight = Img("highlight", slot, "Slot_Gold", 0, 0, 36, 36, true).GetComponent<Image>();
            highlight.color = Color.white;
            highlight.raycastTarget = false;
            highlight.transform.SetSiblingIndex(0); // under the icon
            hotHighlights[i] = highlight;
            hotIcons[i] = slot.Find("slot_icon").GetComponent<Image>();
            Outlined(Label("key", slot, (i + 1).ToString(), 4, 1, 14, 14, SmallText, Cream, TextAlignmentOptions.TopLeft));
        }

        // ---- tooltip
        var tip = Img("TooltipBox", rootRect, "Box_Sheet", 0, 0, 150, 60, true);
        tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0.5f);
        tip.GetComponent<Image>().raycastTarget = false;
        var tooltip = root.AddComponent<ItemTooltip>();
        tooltip.box = tip;
        tooltip.nameText = Label("Name", tip, "", 10, 8, 132, 12, 10, Ink, TextAlignmentOptions.Left);
        tooltip.typeText = Label("Type", tip, "", 10, 21, 132, 10, 8, Faint, TextAlignmentOptions.Left);
        tooltip.statText = Label("Stat", tip, "", 10, 33, 132, 10, 8, Ink, TextAlignmentOptions.Left);
        tooltip.compareText = Label("Compare", tip, "", 10, 44, 132, 10, 8, Faint, TextAlignmentOptions.Left);

        tooltip.elementIcons = Elements.Select(e => Load("Elements/Element_" + e)).ToArray();

        // ---- skill tree (covers everything else)
        BuildSkillTree(rootRect);

        // ---- Elda's trade window, and the gold in the bag
        BuildTrade(rootRect, window);

        // ---- potion slots, portal button, basic attack spot
        BuildControlsHud(rootRect, inventory, hotbar);

        // ---- HUD (health, level, minimap), drawn under the inventory dim
        BuildHud(rootRect, scene);

        // ---- held item (on top of everything)
        if (inventory.heldIcon != null)
        {
            var held = inventory.heldIcon.rectTransform;
            held.SetParent(rootRect, false);
            held.anchorMin = held.anchorMax = held.pivot = new Vector2(0.5f, 0.5f);
            held.sizeDelta = new Vector2(32, 32);
            held.localScale = Vector3.one;
            inventory.heldIcon.raycastTarget = false;
            inventory.heldIcon.preserveAspect = true;
            held.SetAsLastSibling();
        }

        // ---- hide the old panels. Not SetActive(false): the managers' own objects live
        // inside some of them (HotbarManager in HotbarPanel) and must keep running. Invisible + unclickable instead.
        var oldPanels = new[] { inventory.inventoryMain, inventory.craftingMain, inventory.bgTransparent }
            .Where(o => o != null).Select(o => o.transform)
            .Concat(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                         .Where(t => OldPanelNames.Contains(t.name)));
        if (hotbar.slotRow != null) oldPanels = oldPanels.Append(hotbar.slotRow);
        foreach (Transform old in oldPanels.Distinct())
            if (!old.IsChildOf(rootRect) && (previous == null || !old.IsChildOf(previous.transform)))
                Hide(old.gameObject);

        // ---- other scripts that hide the HUD pointed at the old canvas
        int relinked = Relink(scene, previous, hudGroup);

        if (previous != null) Object.DestroyImmediate(previous);

        // ---- point the managers at the new slots
        inventory.slotRow = bagGrid;
        inventory.inventoryMain = window.gameObject;
        inventory.craftingMain = null;
        inventory.bgTransparent = dim.gameObject;
        inventory.closeButton = closeButton;
        hotbar.slotRow = bar;
        hotbar.slotIcons = hotIcons;
        hotbar.slotItemHighlight = hotHighlights;
        equipment.equipment = equipSlots;
        foreach (Object o in new Object[] { inventory, hotbar, equipment }) EditorUtility.SetDirty(o);

        window.gameObject.SetActive(false);
        dim.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);

        Debug.Log($"[Inventory] Built the inventory window (Bag / Stats / Craft), the skill tree, hotbar and HUD; relinked {relinked} HUD hider(s).");

        return "Built the inventory window, hotbar, health/XP bars and minimap in the UI scene and saved it.\n\n" +
               "Old panels are hidden (not deleted). Press Play, then B for the bag, C for stats or K for the skill tree.";
    }

    /// <summary>A pixel font in Fonts/Pixel wins; otherwise the font the UI scene already uses.</summary>
    static void PickFont(Scene scene)
    {
        TMP_FontAsset pixel = PixelFont();
        pixelFont = pixel != null;
        font = pixel ?? scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true))
                    .Select(t => t.font).FirstOrDefault(f => f != null) ?? TMP_Settings.defaultFontAsset;
    }

    /// <summary>Points DialogueSystem and RespawnManager at the new canvas, keeping their other groups.</summary>
    static int Relink(Scene scene, GameObject previous, CanvasGroup group)
    {
        CanvasGroup[] Swap(CanvasGroup[] list) =>
            (list ?? new CanvasGroup[0])
                .Where(g => g != null && (previous == null || !g.transform.IsChildOf(previous.transform)))
                .Append(group).Distinct().ToArray();

        int count = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var dialogue in root.GetComponentsInChildren<DialogueSystem>(true))
            {
                dialogue.hideWhileTalking = Swap(dialogue.hideWhileTalking);
                EditorUtility.SetDirty(dialogue);
                count++;
            }
            foreach (var respawn in root.GetComponentsInChildren<RespawnManager>(true))
            {
                respawn.hud = Swap(respawn.hud);
                EditorUtility.SetDirty(respawn);
                count++;
            }
        }
        return count;
    }

    // ------------------------------------------------------------------ tabs and stats page

    static RectTransform Tab(string name, Transform window, string text, int index, bool active)
    {
        var tab = Img(name, window, active ? "Box_Dark" : "Box_Button", 14 + index * 62, 27, 58, 24, true);
        Label("Text", tab, text, 0, 4, 58, 16, 9, active ? Cream : TabText, TextAlignmentOptions.Center);
        return tab;
    }

    /// <summary>A gold number on a tab. Grows leftwards, so it never covers the next tab.</summary>
    static GameObject BuildTabBadge(RectTransform window, string name, int tab, float y)
    {
        var holder = NewRect(name, window);
        Stretch(holder);

        float right = 14 + tab * 62 + 62; // a little past the tab's right edge
        var box = Fill("Box", holder, right - 16, y, 16, 16, Ink);
        box.pivot = new Vector2(1f, 1f);
        box.anchoredPosition = new Vector2(right, -y);
        var gold = Fill("Gold", box, 0, 0, 0, 0, Gold);
        Stretch(gold);
        gold.offsetMin = Vector2.one;
        gold.offsetMax = -Vector2.one;
        var number = Label("Text", box, "", 0, 0, 16, 16, 9, Ink, TextAlignmentOptions.Center);
        Stretch(number.rectTransform);

        var badge = holder.gameObject.AddComponent<PointsBadge>();
        badge.box = box;
        badge.text = number;
        return holder.gameObject;
    }

    /// <summary>Positions are from the window's top-left, like the rest of the window.</summary>
    static GameObject BuildStatsPage(RectTransform window, EquipmentManager equipment)
    {
        var page = NewRect("StatsPage", window);
        Stretch(page);
        var view = page.gameObject.AddComponent<CharacterStatsView>();
        view.equipment = equipment;
        view.header = Label("Header", page, "ATTRIBUTES", 202, 58, 220, 16, 9, Ink, TextAlignmentOptions.Left);

        string[] names = { "Strength", "Dexterity", "Intellect" };
        string[] effects = { "+12% damage +9 life", "+12% speed +3% crit", "+1.5 regen +9% dash" };
        view.rowHighlights = new Image[3];
        view.attributeValues = new TMP_Text[3];
        view.plusButtons = new Button[3];
        view.plusFills = new Image[3];
        view.maxLabels = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            float y = 76 + i * 24;
            view.rowHighlights[i] = Fill("Highlight" + i, page, 198, y, 234, 23, new Color32(207, 190, 172, 255)).GetComponent<Image>();
            view.rowHighlights[i].enabled = false;
            Label("Name" + i, page, names[i], 202, y + 3, 60, 16, 9, Ink, TextAlignmentOptions.Left);
            view.attributeValues[i] = Label("Value" + i, page, "0", 246, y + 3, 28, 16, 9, Ink, TextAlignmentOptions.Right);
            Label("Effect" + i, page, effects[i], 282, y + 3, 120, 16, 9, Soft, TextAlignmentOptions.Left);

            // "+": dark edge, gold face, cross.
            var plus = Fill("Plus" + i, page, 410, y + 1, 20, 20, Ink);
            plus.GetComponent<Image>().raycastTarget = true;
            var button = plus.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            view.plusButtons[i] = button;
            view.plusFills[i] = Fill("Face", plus, 2, 2, 16, 16, Gold).GetComponent<Image>();
            Fill("CrossV", plus, 9, 5, 2, 10, Ink);
            Fill("CrossH", plus, 5, 9, 10, 2, Ink);
            Hover(plus.gameObject, view, true, i);

            var max = Label("Max" + i, page, "Max", 406, y + 3, 28, 16, 9, Soft, TextAlignmentOptions.Center);
            max.gameObject.SetActive(false);
            view.maxLabels[i] = max.gameObject;
        }

        // ---- offence / defence, in CharacterStatsView.Value order
        view.values = new TMP_Text[7];
        string[] rows = { "Damage/sec", "Damage", "Attacks/sec", "Crit chance", "Life", "Life regen", "Dash delay" };
        Column(page, "OFFENCE", 202);
        Column(page, "DEFENCE", 324);
        for (int i = 0; i < rows.Length; i++)
        {
            bool offence = i < 4;
            float x = offence ? 202 : 324;
            float y = 176 + (offence ? i : i - 4) * 17;
            Label("Key" + i, page, rows[i], x, y, 80, 16, 9, Soft, TextAlignmentOptions.Left);
            view.values[i] = Label("Number" + i, page, "-", x + 66, y, 40, 16, 9, Ink, TextAlignmentOptions.Right);

            var value = (CharacterStatsView.Value)i;
            if (value == CharacterStatsView.Value.Damage || value == CharacterStatsView.Value.Crit || value == CharacterStatsView.Value.Life)
            {
                var area = Fill("Hover" + i, page, x, y, 106, 16, Color.clear);
                area.GetComponent<Image>().raycastTarget = true;
                Hover(area.gameObject, view, false, i);
            }
        }

        var undo = Img("Undo", page, "Box_Button", 370, 248, 60, 20, true);
        view.undoButton = undo.gameObject.AddComponent<Button>();
        Label("Text", undo, "Undo", 0, 1, 60, 16, 9, Ink, TextAlignmentOptions.Center);
        undo.gameObject.SetActive(false);

        // ---- sources of a value: over the equipment panel only
        var tip = Img("Breakdown", page, "Box_Sheet", 14, 154, 176, 53, true);
        tip.GetComponent<Image>().raycastTarget = false;
        view.breakdown = tip;
        view.breakdownLeft = new TMP_Text[6]; // the most a value has: crit with a cap is six lines
        view.breakdownRight = new TMP_Text[6];
        for (int i = 0; i < 6; i++)
        {
            Color color = i == 0 ? Ink : Soft;
            view.breakdownLeft[i] = Label("Left" + i, tip, "", 10, 5 + 13 * i, 120, 16, 9, color, TextAlignmentOptions.Left);
            view.breakdownRight[i] = Label("Right" + i, tip, "", 116, 5 + 13 * i, 50, 16, 9, color, TextAlignmentOptions.Right);
        }
        tip.gameObject.SetActive(false);

        return page.gameObject;
    }

    // ------------------------------------------------------------------ skill tree (own full screen)

    const string SkillArt = "Assets/_Project/Art/UI/SkillTree/";
    static readonly string[] NodeStateNames = { "locked", "idle", "open", "taken", "hover" }; // rows, from the top

    /// <summary>Covers the whole screen. SkillTreeScreen makes the nodes and paths when it opens.</summary>
    static void BuildSkillTree(RectTransform root)
    {
        var holder = NewRect("SkillTree", root); // stays active: it listens for K through InventoryManager
        Stretch(holder);
        var view = holder.gameObject.AddComponent<SkillTreeScreen>();
        view.nodeSprites = Sheet("skill_nodes", SkillTree.Art.Length, NodeStateNames.Length, 40, 40,
            (c, r) => $"node_{SkillTree.Art[c]}_{NodeStateNames[r]}");
        Sprite back = Sheet("skill_back", 1, 1, SkillTree.Width, SkillTree.Height, (c, r) => "skill_back")[0];

        // The panel's own colour continues the picture's edge, and takes the drag and scroll.
        var panel = Fill("Panel", holder, 0, 0, 0, 0, new Color32(24, 23, 32, 255));
        Stretch(panel);
        panel.GetComponent<Image>().raycastTarget = true;
        view.panel = panel.gameObject;

        // ---- the tree, on its own canvas: it moves in whole screen pixels by itself, and the
        // main canvas's pixel snapping would redo every node on every step of a drag.
        var world = NewRect("World", panel);
        world.sizeDelta = new Vector2(SkillTree.Width, SkillTree.Height);
        var canvas = world.gameObject.AddComponent<Canvas>();
        canvas.overridePixelPerfect = true;
        canvas.pixelPerfect = false;
        world.gameObject.AddComponent<GraphicRaycaster>();
        view.world = world;
        Picture("Back", world, back, 0, 0, SkillTree.Width, SkillTree.Height);
        var paths = NewRect("Paths", world);
        Stretch(paths);
        view.paths = paths.gameObject.AddComponent<RawImage>();
        view.paths.raycastTarget = false;
        view.nodeRoot = NewRect("Nodes", world);

        // ---- around it
        var title = Img("Title", panel, "Box_Dark", 0, 0, 140, 22, true);
        title.anchorMin = title.anchorMax = title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0, -8);
        title.GetComponent<Image>().raycastTarget = false;
        Label("Text", title, "SKILL TREE", 0, 3, 140, 16, 10, Cream, TextAlignmentOptions.Center);

        var points = Img("Points", panel, "Box_Dark", 8, 8, 100, 20, true);
        points.GetComponent<Image>().raycastTarget = false;
        view.pointsBox = points;
        var on = Inset("On", points, Gold);
        on.offsetMin = Vector2.one * 2f;
        on.offsetMax = Vector2.one * -2f;
        view.pointsOn = on.gameObject;
        view.pointsText = Label("Text", points, "", 0, 0, 100, 20, 9, Ink, TextAlignmentOptions.Center);
        Stretch(view.pointsText.rectTransform);

        var close = Img("Close", panel, "Box_Button", 0, 0, 18, 18, true);
        close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
        close.anchoredPosition = new Vector2(-8, -8);
        view.closeButton = close.gameObject.AddComponent<Button>();
        view.closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
        Img("X", close, "Cross", 5, 5, 8, 8, false).GetComponent<Image>().raycastTarget = false;

        var reset = Img("Reset", panel, "Box_Button", 0, 0, 66, 22, true);
        reset.anchorMin = reset.anchorMax = reset.pivot = Vector2.zero;
        reset.anchoredPosition = new Vector2(8, 8);
        view.resetButton = reset.gameObject.AddComponent<Button>();
        view.resetButton.navigation = new Navigation { mode = Navigation.Mode.None };
        view.resetLabel = Label("Text", reset, "Reset", 0, 2, 66, 16, 9, Ink, TextAlignmentOptions.Center);

        var help = Img("Help", panel, "Box_Dark", 0, 0, 196, 20, true);
        help.GetComponent<Image>().raycastTarget = false;
        help.anchorMin = help.anchorMax = help.pivot = new Vector2(1f, 0f);
        help.anchoredPosition = new Vector2(-8, 8);
        Stretch(Label("Text", help, "Drag to move   Scroll to zoom", 0, 0, 196, 20, 9, Cream, TextAlignmentOptions.Center).rectTransform);
        view.help = help.gameObject;

        // ---- tooltip
        var tip = Img("Tooltip", panel, "Box_Sheet", 0, 0, 150, 60, true);
        tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0.5f);
        tip.GetComponent<Image>().raycastTarget = false;
        view.tooltip = tip;
        view.rows = new TMP_Text[SkillTree.Nodes.Max(n => n.lines.Length) + 4]; // + name, kind, status, id
        for (int i = 0; i < view.rows.Length; i++)
            view.rows[i] = Label("Row" + i, tip, "", 12, 6 + 12 * i, 160, 16, 9, Ink, TextAlignmentOptions.Left);
        tip.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);
    }

    /// <summary>Fills the parent except for a 1-unit edge.</summary>
    static RectTransform Inset(string name, RectTransform parent, Color color)
    {
        var r = Fill(name, parent, 0, 0, 0, 0, color);
        Stretch(r);
        r.offsetMin = Vector2.one;
        r.offsetMax = -Vector2.one;
        return r;
    }

    static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float w, float h)
    {
        var r = NewRect(name, parent);
        Place(r, x, y, w, h);
        var image = r.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>
    /// Imports a sheet of equal cells as named sprites and returns them column by column
    /// (all rows of the first column, then the next). Rows count from the top.
    /// </summary>
    static Sprite[] Sheet(string file, int columns, int rows, int w, int h, System.Func<int, int, string> name)
    {
        string path = SkillArt + file + ".png";
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.npotScale = TextureImporterNPOTScale.None;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(settings);
        ti.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(ti);
        data.InitSpriteEditorDataProvider();

        // Reuse the ID of a sprite with the same name, so references survive a rerun.
        var old = data.GetSpriteRects();
        var rects = new SpriteRect[columns * rows];
        for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++)
            {
                string spriteName = name(c, r);
                var before = old.FirstOrDefault(s => s.name == spriteName);
                rects[c * rows + r] = new SpriteRect
                {
                    name = spriteName,
                    rect = new Rect(c * w, (rows - 1 - r) * h, w, h), // sprite rects start at the bottom
                    alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f),
                    spriteID = before != null ? before.spriteID : GUID.Generate()
                };
            }
        data.SetSpriteRects(rects);
        data.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(s => new SpriteNameFileIdPair(s.name, s.spriteID)).ToList());
        data.Apply();
        ti.SaveAndReimport();

        var loaded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        return rects.Select(s => loaded[s.name]).ToArray();
    }

    static void Column(Transform page, string heading, float x)
    {
        Label(heading, page, heading, x, 156, 106, 16, 9, Ink, TextAlignmentOptions.Left);
        Fill(heading + "Rule", page, x, 172, 106, 2, new Color32(140, 116, 98, 255));
    }

    static void Hover(GameObject go, CharacterStatsView view, bool plusButton, int index)
    {
        var hover = go.AddComponent<StatHover>();
        hover.view = view;
        hover.plusButton = plusButton;
        hover.index = index;
    }

    /// <summary>A flat coloured rectangle that ignores the mouse.</summary>
    static RectTransform Fill(string name, Transform parent, float x, float y, float w, float h, Color color)
    {
        var r = NewRect(name, parent);
        Place(r, x, y, w, h);
        var image = r.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return r;
    }

    // ------------------------------------------------------------------ HUD

    static void BuildHud(RectTransform rootRect, Scene scene)
    {
        var hud = NewRect("HUD", rootRect);
        Stretch(hud);
        hud.SetSiblingIndex(0); // under the dim + window

        // ---- top-left: level badge, HP bar (+ numbers), XP bar
        var status = Img("Status", hud, "Box_Dark", 8, 8, 150, 32, true);
        status.GetComponent<Image>().raycastTarget = false;
        var badge = Img("LevelBadge", status, "Box_Dark_Deep", 4, 4, 24, 24, true);
        badge.GetComponent<Image>().raycastTarget = false;
        var levelText = Label("LevelText", badge, "1", 0, 0, 24, 24, SmallText, Cream, TextAlignmentOptions.Center);

        // HP numbers sit inside the bar, so they can never run off the panel.
        Image hpFill = Bar("HP", status, "Life_Fill", 32, 4, 114, 15);
        var hpText = Label("HPText", hpFill.transform.parent, "", 0, 0, 114, 15, SmallText, Cream, TextAlignmentOptions.Center);
        Outlined(hpText);
        Image xpFill = Bar("XP", status, "Exp_Fill", 32, 22, 114, 5);

        var health = Find<HealthGlobeUI>(scene);
        if (health != null) { health.globeFill = hpFill; health.valueText = hpText; EditorUtility.SetDirty(health); }
        var exp = Find<ExpBarUI>(scene);
        if (exp != null) { exp.expFill = xpFill; exp.levelText = levelText; EditorUtility.SetDirty(exp); }

        // ---- under the health panel: unspent stat points
        var holder = NewRect("PointsHint", hud);
        Stretch(holder);
        var pill = Img("Box", holder, "Box_Dark", 8, 44, 120, 18, true);
        pill.GetComponent<Image>().raycastTarget = false;
        var hint = Label("Text", pill, "", 0, 0, 120, 18, SmallText, Cream, TextAlignmentOptions.Center);
        Stretch(hint.rectTransform);
        var pointsHint = holder.gameObject.AddComponent<PointsBadge>();
        pointsHint.box = pill;
        pointsHint.text = hint;
        pointsHint.sentence = true;
        pointsHint.minWidth = 0f;
        pointsHint.padding = 12f;

        // ---- top-right: drawn minimap
        var frame = Img("Minimap", hud, "Box_Dark", 0, 0, 92, 92, true);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1f, 1f);
        frame.anchoredPosition = new Vector2(-8, -8);
        frame.GetComponent<Image>().raycastTarget = false;

        var view = NewRect("View", frame);
        Place(view, 2, 2, 88, 88);
        view.gameObject.AddComponent<RectMask2D>();
        var ground = view.gameObject.AddComponent<Image>(); // shows where the map ends
        ground.color = new Color32(10, 10, 14, 255);
        ground.raycastTarget = false;

        var mapRect = NewRect("Map", view);
        Stretch(mapRect);
        var mapImage = mapRect.gameObject.AddComponent<RawImage>();
        mapImage.raycastTarget = false;

        var markers = NewRect("Markers", view);
        Stretch(markers);

        var minimap = frame.gameObject.AddComponent<MinimapUI>();
        minimap.mapImage = mapImage;
        minimap.markers = markers;
        minimap.frame = frame.gameObject;
        minimap.zoom = 1f; // 1 map pixel = 1 canvas unit: 2 map pixels per tile, so ~44 tiles across
        MinimapData world = MinimapBaker.Bake("WorldMap");
        if (world != null) mapImage.texture = world.map; // MinimapUI loads the map of the zone you're in
        // MinimapUI hides the frame in scenes without a map, so it must live on an
        // object that stays active: move the component up to the HUD.
        var keeper = hud.gameObject.AddComponent<MinimapUI>();
        EditorUtility.CopySerialized(minimap, keeper);
        Object.DestroyImmediate(minimap);

        BuildBossBar(hud);
    }

    // ------------------------------------------------------------------ boss bar

    [MenuItem("Tools/OpenWorld/Build Boss Bar")]
    static void BuildBossBarFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[BossBar] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildBossBarInScene();
    }

    /// <summary>Builds only the boss bar into the UI scene's HUD and saves the scene.</summary>
    internal static void BuildBossBarInScene()
    {
        string path = FindScene("UI");
        if (path == null) { Debug.LogError("[BossBar] UI scene not found."); return; }
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == CanvasName);
        Transform hud = canvas != null ? canvas.transform.Find("HUD") : null;
        if (hud != null)
        {
            PickFont(scene);
            BuildBossBar((RectTransform)hud);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[BossBar] Built the boss life bar in the UI scene.");
        }
        else Debug.LogError("[BossBar] No InventoryUI > HUD in the UI scene: build the inventory UI first.");

        if (openedHere) EditorSceneManager.CloseScene(scene, true);
    }

    /// <summary>Name and life bar at the bottom centre. Replaces an earlier one.</summary>
    internal static void BuildBossBar(RectTransform hud)
    {
        Transform old = hud.Find("BossBar");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var holder = NewRect("BossBar", hud); // stays active: it switches the box on and off
        Stretch(holder);
        var bar = holder.gameObject.AddComponent<BossBar>();

        // At the bottom centre, between the potions and the hotbar.
        var box = NewRect("Box", holder);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0f);
        box.sizeDelta = new Vector2(242, 35);
        box.anchoredPosition = new Vector2(0, 10);
        bar.box = box.gameObject;

        // Plain text on a dark plate: easier to read over the floor than outlined text.
        var plate = Img("Plate", box, "Box_Dark", 70, 0, 102, 18, true);
        plate.GetComponent<Image>().raycastTarget = false;
        bar.nameText = Label("Name", plate, "", 0, 1, 102, 16, SmallText, Cream, TextAlignmentOptions.Center);

        var frame = Img("Frame", box, "Box_Dark", 0, 19, 242, 16, true);
        frame.GetComponent<Image>().raycastTarget = false;
        Img("Back", frame, "Bar_Back", 4, 4, 234, 8, true).GetComponent<Image>().raycastTarget = false;
        bar.lag = Fill("Lag", frame, 5, 5, 232, 6, new Color32(250, 226, 190, 255)).GetComponent<Image>();
        FillsFromLeft(bar.lag); // BossBar gives it a plain white sprite: fillAmount needs one
        bar.fill = Img("Fill", frame, "Boss_Fill", 5, 5, 232, 6, false).GetComponent<Image>();
        FillsFromLeft(bar.fill);
        Fill("Half", frame, 120, 5, 2, 6, Cream);

        box.gameObject.SetActive(false);
    }

    /// <summary>Gives text a dark outline so it reads over anything (shared material).</summary>
    static void Outlined(TMP_Text t)
    {
        if (font == null || font.material == null) return;
        string path = "Assets/_Project/Fonts/" + font.name + " Outlined.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = mat == null;
        if (created) mat = new Material(font.material) { name = font.name + " Outlined" };
        mat.EnableKeyword("OUTLINE_ON");
        // An outline grows half inward, which hides a pixel font's 1-pixel strokes. Dilating the
        // face by the same amount cancels that: full strokes, and 0.2 is 1 font pixel of outline.
        mat.SetFloat("_OutlineWidth", pixelFont ? 0.2f : 0.3f);
        mat.SetFloat("_FaceDilate", pixelFont ? 0.2f : 0f);
        mat.SetColor("_OutlineColor", new Color32(34, 24, 20, 255));
        mat.DisableKeyword("UNDERLAY_ON"); // a shadow fills the gaps inside such small letters
        if (created) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
        t.fontSharedMaterial = mat;
    }

    /// <summary>A dark bar frame with a coloured fill inside (Image.fillAmount = 0..1).</summary>
    static Image Bar(string name, Transform parent, string fillSprite, float x, float y, float w, float h)
    {
        var frame = Img(name + "Frame", parent, "Bar_Back", x, y, w, h, true);
        frame.GetComponent<Image>().raycastTarget = false;
        var fill = Img(name + "Fill", frame, fillSprite, 1, 1, w - 2, h - 2, false).GetComponent<Image>();
        FillsFromLeft(fill);
        return fill;
    }

    static void FillsFromLeft(Image fill)
    {
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.raycastTarget = false;
    }

    // ------------------------------------------------------------------ art

    static readonly string[] Elements = { "Fire", "Ice", "Wind", "Lightning" }; // the order of the Element enum

    static void ImportArt()
    {
        foreach (var box in new[] { "Box_Dark", "Box_Dark_Deep", "Box_Paper", "Box_Sheet", "Box_Button", "Slot_Dark", "Slot_Paper", "Slot_Gold" }) ImportSprite(BoxArt + box + ".png", 3);
        ImportSprite(BoxArt + "Bar_Back.png", 2);
        foreach (var flat in new[] { "Life_Fill", "Boss_Fill", "Exp_Fill", "Cross" }) ImportSprite(BoxArt + flat + ".png", 0);
        Sprite("Arrow_Icon", 0); Sprite("Portal_Icon", 0);
        foreach (var h in new[] { "head", "chest", "legs", "weapon", "shield", "ring", "amulet", "cape", "basic", "potion" })
            Sprite("Hints/hint_" + h, 0);
        foreach (string element in Elements) Sprite("Elements/Element_" + element, 0);
    }

    static void Sprite(string name, int border) => ImportSprite(Art + name + ".png", border);

    static void ImportSprite(string path, int border)
    {
        AssetDatabase.ImportAsset(path);
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning("Missing UI art: " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.spritePixelsPerUnit = 100;
        ti.spriteBorder = new Vector4(border, border, border, border);
        ti.SaveAndReimport();
    }

    /// <summary>
    /// The first .ttf/.otf in Fonts/Pixel, turned into a crisp (non-blurry) TextMeshPro
    /// font asset next to it. Null if there's no pixel font there.
    /// </summary>
    static TMP_FontAsset PixelFont()
    {
        if (!AssetDatabase.IsValidFolder(PixelFontFolder.TrimEnd('/'))) return null;
        string ttf = AssetDatabase.FindAssets("t:Font", new[] { PixelFontFolder.TrimEnd('/') })
                                  .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        if (ttf == null) return null;

        string assetPath = System.IO.Path.ChangeExtension(ttf, null) + " (Pixel).asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) { BakeAll(existing); return existing; }

        var source = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        var asset = TMP_FontAsset.CreateFontAsset(source, PixelFontSampling, 5,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA_HINTED, 512, 512);
        if (asset == null) return null;
        asset.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(asset, assetPath);
        asset.atlasTexture.name = asset.name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        BakeAll(asset);
        return asset;
    }

    /// <summary>
    /// Puts every character of the font in the asset and locks it. A Dynamic font asset is emptied
    /// when Unity closes and refilled as text is shown, so its file would change all the time.
    /// </summary>
    static void BakeAll(TMP_FontAsset asset)
    {
        if (asset.atlasPopulationMode == AtlasPopulationMode.Static) return;
        asset.ClearFontAssetData();
        asset.TryAddCharacters(PixelFontCharacters, out string missing);
        if (!string.IsNullOrEmpty(missing)) { Debug.LogWarning(asset.name + " could not add: " + missing); return; }
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(asset);
        EditorUtility.SetDirty(asset.atlasTexture);
        AssetDatabase.SaveAssetIfDirty(asset);
    }

    // Everything monogram has, except special blank spaces.
    static readonly string PixelFontCharacters =
        new string(Enumerable.Range(32, 95).Concat(Enumerable.Range(0xA0, 10)).Select(i => (char)i).ToArray()) + "\u20AC";

    // The frames, bar fills and cross are in Box/, everything else in LiteUI/.
    static Sprite Load(string name)
    {
        string box = BoxArt + name + ".png";
        return AssetDatabase.LoadAssetAtPath<Sprite>(System.IO.File.Exists(box) ? box : Art + name + ".png");
    }

    // ------------------------------------------------------------------ helpers

    static readonly string[] OldPanelNames = { "InventoryMAIN", "CraftingMAIN", "bgtransparent", "HotbarPanel", "HealthGlobe", "Level", "minimapdDisplay" };

    /// <summary>Keeps the object (and any scripts on it) running but invisible and unclickable.</summary>
    static void Hide(GameObject go)
    {
        go.SetActive(true);
        var group = go.GetComponent<CanvasGroup>();
        if (group == null) group = go.AddComponent<CanvasGroup>(); // (not ??: Unity fakes null for missing components)
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.ignoreParentGroups = false;
    }

    static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<T>(true)).FirstOrDefault(c => c != null);

    static string FindScene(string name) =>
        AssetDatabase.FindAssets("t:Scene " + name).Select(AssetDatabase.GUIDToAssetPath)
                     .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    /// <summary>Position in "mockup" coordinates: x/y from the parent's top-left, y going down.</summary>
    static void Place(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }

    static Image Sliced(GameObject go, string sprite)
    {
        var img = go.AddComponent<Image>();
        img.sprite = Load(sprite);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ArtScale;
        return img;
    }

    static RectTransform Img(string name, Transform parent, string sprite, float x, float y, float w, float h, bool sliced)
    {
        var r = NewRect(name, parent);
        Place(r, x, y, w, h);
        if (sliced) Sliced(r.gameObject, sprite);
        else r.gameObject.AddComponent<Image>().sprite = Load(sprite);
        return r;
    }

    static TMP_Text Label(string name, Transform parent, string text, float x, float y, float w, float h,
                          float size, Color color, TextAlignmentOptions align)
    {
        var r = NewRect(name, parent);
        Place(r, x, y, w, h);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        // A pixel font stays crisp only at whole multiples of its pixel grid.
        // monogram is drawn on a 16-unit grid: small text = 16, big = 32 (crisp, readable).
        t.fontSize = pixelFont ? (size >= 14f ? 32f : 16f) : size;
        if (pixelFont) t.fontStyle = FontStyles.Normal;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform Grid(string name, Transform parent, float x, float y, int columns, int rows)
    {
        var r = NewRect(name, parent);
        Place(r, x, y, columns * 38 - 2, rows * 38 - 2);
        var grid = r.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(36, 36);
        grid.spacing = new Vector2(2, 2);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        return r;
    }

    /// <summary>The newest slot, upper right over Shield; the one over Weapon is the basic attack (ControlsHudBuilder). Also put into the finished window by ArmourPromiseBuilder.</summary>
    internal static void CapeSlot(Transform equipSlots)
    {
        Sprite("Hints/hint_cape", 0);
        if (equipSlots.Find("Cape") is { } old) Object.DestroyImmediate(old.gameObject);
        Slot("Cape", equipSlots, 126, 20, "cape");
    }

    /// <summary>A slot button: background, optional silhouette, icon and count (what SlotGridView expects).</summary>
    static RectTransform Slot(string name, Transform parent, float x, float y, string hint, bool dark = false)
    {
        var r = Img(name, parent, dark ? "Slot_Dark" : "Slot_Paper", x, y, 36, 36, true);
        var button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = r.GetComponent<Image>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.95f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.8f, 0.75f);
        button.colors = colors;

        if (hint != null)
        {
            var h = Img("slot_hint", r, "Hints/hint_" + hint, 6, 6, 24, 24, false).GetComponent<Image>();
            h.raycastTarget = false;
        }

        var icon = NewRect("slot_icon", r);
        Place(icon, 2, 2, 32, 32);
        var iconImage = icon.gameObject.AddComponent<Image>();
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;
        iconImage.enabled = false;

        var count = Label("slot_count", r, "", 2, 19, 31, 15, 8, Cream, TextAlignmentOptions.BottomRight);
        Outlined(count);
        return r;
    }
}
