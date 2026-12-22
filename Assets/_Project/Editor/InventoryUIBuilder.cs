using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Inventory UI
///
/// Builds the inventory window (Bag / Craft tabs, equipment around the player,
/// 6x4 bag, tooltip) and the hotbar from the LiteUI Fantasy art, in the UI scene,
/// on its own "InventoryUI" canvas (640x360 reference, art drawn at 2x).
/// Then points InventoryManager, HotbarManager, EquipmentManager and
/// CraftingManager at the new slots. The old panels are switched off, not deleted.
///
/// Safe to run again: it replaces the previous InventoryUI. Also runs once
/// automatically on the first Unity load after it was added.
/// </summary>
[InitializeOnLoad]
public static partial class InventoryUIBuilder
{
    const string Art = "Assets/_Project/Art/UI/LiteUI/";
    const string Marker = "ProjectSettings/OpenWorldInventoryUIBuilt_v7.txt"; // bump to auto-rebuild once more
    const string CanvasName = "InventoryUI";
    const float ArtScale = 0.5f; // Image.pixelsPerUnitMultiplier: 1 art pixel = 2 canvas units

    static readonly Color Ink = new Color32(62, 46, 38, 255);
    static readonly Color Cream = new Color32(245, 236, 226, 255);
    static readonly Color Faint = new Color32(150, 128, 110, 255);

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
        var crafting = Find<CraftingManager>(scene);
        if (inventory == null || hotbar == null || equipment == null || crafting == null)
            return "Couldn't find InventoryManager / HotbarManager / EquipmentManager / CraftingManager in the UI scene.";

        // A pixel font in Fonts/Pixel wins; otherwise the font the UI scene already uses.
        TMP_FontAsset pixel = PixelFont();
        pixelFont = pixel != null;
        font = pixel ?? scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true))
                    .Select(t => t.font).FirstOrDefault(f => f != null) ?? TMP_Settings.defaultFontAsset;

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
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100;
        RectTransform rootRect = (RectTransform)root.transform;

        // ---- dim background (closes with the window, blocks clicks to the world)
        var dim = NewRect("Dim", rootRect);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.45f);

        // ---- window
        var window = NewRect("Window", rootRect);
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
        window.sizeDelta = new Vector2(448, 280);
        window.anchoredPosition = new Vector2(0, 18); // leaves room for the hotbar below
        Sliced(window.gameObject, "Panel");

        var title = Img("Title", window, "Title_Panel_1", 154, -12, 140, 34, true);
        Label("Text", title, "INVENTORY", 0, 9, 140, 14, 10, Cream, TextAlignmentOptions.Center);

        var close = Img("Close", window, "Btn_Frame", 418, 8, 24, 24, true);
        var closeButton = close.gameObject.AddComponent<Button>();
        Img("X", close, "Cross_Icon", 4, 4, 16, 16, false).GetComponent<Image>().raycastTarget = false;

        var bagTab = Img("TabBag", window, "Tab_Btn_1", 14, 22, 58, 34, false);
        Label("Text", bagTab, "Bag", 4, 10, 44, 14, 9, Cream, TextAlignmentOptions.Center);
        var craftTab = Img("TabCraft", window, "Tab_Btn_2", 76, 22, 56, 34, false);
        Label("Text", craftTab, "Craft", 4, 10, 44, 14, 9, Faint, TextAlignmentOptions.Center);

        // ---- bag page
        var bagPage = NewRect("BagPage", window);
        Stretch(bagPage);

        var equipPanel = Img("EquipmentPanel", bagPage, "Panel_2", 14, 58, 176, 206, true);
        Label("Label", equipPanel, "EQUIPMENT", 0, 7, 176, 12, 9, Ink, TextAlignmentOptions.Center);
        var portrait = NewRect("Portrait", equipPanel);
        Place(portrait, 54, 56, 68, 68);
        var portraitImage = portrait.gameObject.AddComponent<Image>();
        portraitImage.sprite = PlayerPortrait();
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;
        portraitImage.enabled = portraitImage.sprite != null;

        var equipSlots = NewRect("EquipSlots", equipPanel);
        Stretch(equipSlots);
        // Order must match EquipSlot: Head, Chest, Legs, Weapon, Shield, Ring, Amulet.
        Slot("Head", equipSlots, 70, 18, "head");
        Slot("Chest", equipSlots, 14, 104, "chest");
        Slot("Legs", equipSlots, 126, 104, "legs");
        Slot("Weapon", equipSlots, 14, 62, "weapon");
        Slot("Shield", equipSlots, 126, 62, "shield");
        Slot("Ring", equipSlots, 32, 146, "ring");
        Slot("Amulet", equipSlots, 108, 146, "amulet");

        var stats = Label("Stats", equipPanel, "ATK 0     LV 1", 0, 186, 176, 14, 9, Ink, TextAlignmentOptions.Center);
        root.AddComponent<InventoryStatsView>().text = stats;

        Label("BagLabel", bagPage, "BAG", 204, 60, 100, 12, 9, Ink, TextAlignmentOptions.Left);
        var bagGrid = Grid("BagGrid", bagPage, 202, 74, 6, 4);
        for (int i = 0; i < 24; i++) Slot("Slot" + i, bagGrid, 0, 0, null);

        // ---- craft page
        var craftPage = NewRect("CraftPage", window);
        Stretch(craftPage);
        Label("CraftLabel", craftPage, "CRAFTING", 14, 60, 200, 12, 9, Ink, TextAlignmentOptions.Left);
        var craftGrid = Grid("CraftGrid", craftPage, 168, 84, 3, 3);
        for (int i = 0; i < 9; i++) Slot("Slot" + i, craftGrid, 0, 0, null);
        Label("Note", craftPage, "Recipes coming soon", 0, 210, 448, 12, 8, Faint, TextAlignmentOptions.Center);

        var tabs = window.gameObject.AddComponent<InventoryTabs>();
        tabs.tabs = new[] { bagTab.gameObject.AddComponent<Button>(), craftTab.gameObject.AddComponent<Button>() };
        tabs.pages = new[] { bagPage.gameObject, craftPage.gameObject };
        craftPage.gameObject.SetActive(false);

        // ---- hotbar (bottom centre, always visible)
        var bar = NewRect("Hotbar", rootRect);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = new Vector2(5 * 38 - 2, 36);
        bar.anchoredPosition = new Vector2(0, 6);
        var hotIcons = new Image[5];
        var hotHighlights = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            var slot = Slot("Slot" + i, bar, i * 38, 0, null);
            // Selected slot: the same slot art tinted gold (keeps the icon readable).
            var highlight = Img("highlight", slot, "Slot", 0, 0, 36, 36, true).GetComponent<Image>();
            highlight.color = new Color32(232, 184, 88, 255);
            highlight.raycastTarget = false;
            highlight.transform.SetSiblingIndex(0); // under the icon
            hotHighlights[i] = highlight;
            hotIcons[i] = slot.Find("slot_icon").GetComponent<Image>();
            Outlined(Label("key", slot, (i + 1).ToString(), 4, 1, 14, 14, SmallText, Cream, TextAlignmentOptions.TopLeft));
        }

        // ---- tooltip
        var tip = Img("TooltipBox", rootRect, "Tooltips_Panel", 0, 0, 150, 60, true);
        tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0.5f);
        tip.GetComponent<Image>().raycastTarget = false;
        var tooltip = root.AddComponent<ItemTooltip>();
        tooltip.box = tip;
        tooltip.nameText = Label("Name", tip, "", 10, 8, 132, 12, 10, Ink, TextAlignmentOptions.Left);
        tooltip.typeText = Label("Type", tip, "", 10, 21, 132, 10, 8, Faint, TextAlignmentOptions.Left);
        tooltip.statText = Label("Stat", tip, "", 10, 33, 132, 10, 8, Ink, TextAlignmentOptions.Left);
        tooltip.compareText = Label("Compare", tip, "", 10, 44, 132, 10, 8, Faint, TextAlignmentOptions.Left);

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
        // inside some of them (HotbarManager in HotbarPanel, CraftingManager in
        // CraftingMAIN) and must keep running. Invisible + unclickable instead.
        var oldPanels = new[] { inventory.inventoryMain, inventory.craftingMain, inventory.bgTransparent }
            .Where(o => o != null).Select(o => o.transform)
            .Concat(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                         .Where(t => OldPanelNames.Contains(t.name)));
        if (hotbar.slotRow != null) oldPanels = oldPanels.Append(hotbar.slotRow);
        foreach (Transform old in oldPanels.Distinct())
            if (!old.IsChildOf(rootRect) && (previous == null || !old.IsChildOf(previous.transform)))
                Hide(old.gameObject);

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
        crafting.slotRows = new Transform[] { craftGrid };
        foreach (Object o in new Object[] { inventory, hotbar, equipment, crafting }) EditorUtility.SetDirty(o);

        window.gameObject.SetActive(false);
        dim.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);

        return "Built the inventory window, hotbar, health/XP bars and minimap in the UI scene and saved it.\n\n" +
               "Old panels are hidden (not deleted). Press Play and B to try it.";
    }

    // ------------------------------------------------------------------ HUD

    static void BuildHud(RectTransform rootRect, Scene scene)
    {
        var hud = NewRect("HUD", rootRect);
        Stretch(hud);
        hud.SetSiblingIndex(0); // under the dim + window

        // ---- top-left: level badge, HP bar (+ numbers), XP bar
        var status = Img("Status", hud, "Tooltips_Panel", 6, 6, 160, 42, true);
        status.GetComponent<Image>().raycastTarget = false;
        var badge = Img("LevelBadge", status, "Gold_Desc_Frame", 6, 7, 28, 28, true);
        badge.GetComponent<Image>().raycastTarget = false;
        var levelText = Label("LevelText", badge, "1", 0, 0, 28, 28, TitleText, Cream, TextAlignmentOptions.Center);
        Outlined(levelText);

        // HP numbers sit inside the bar, so they can never run off the panel.
        Image hpFill = Bar("HP", status, "HP_Bar", 40, 8, 112, 14);
        var hpText = Label("HPText", hpFill.transform.parent, "", 0, 0, 112, 14, SmallText, Cream, TextAlignmentOptions.Center);
        Outlined(hpText);
        Image xpFill = Bar("XP", status, "STM_Bar", 40, 26, 112, 8);

        var health = Find<HealthGlobeUI>(scene);
        if (health != null) { health.globeFill = hpFill; health.valueText = hpText; EditorUtility.SetDirty(health); }
        var exp = Find<ExpBarUI>(scene);
        if (exp != null) { exp.expFill = xpFill; exp.levelText = levelText; EditorUtility.SetDirty(exp); }

        // ---- top-right: drawn minimap
        var frame = Img("Minimap", hud, "Tooltips_Panel", 0, 0, 96, 96, true);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1f, 1f);
        frame.anchoredPosition = new Vector2(-6, -6);
        frame.GetComponent<Image>().raycastTarget = false;

        var view = NewRect("View", frame);
        Place(view, 4, 4, 88, 88);
        view.gameObject.AddComponent<RectMask2D>();
        var ground = view.gameObject.AddComponent<Image>(); // shows where the map ends
        ground.color = new Color32(62, 46, 38, 255);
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
        MinimapData world = MinimapBaker.Bake(MinimapBaker.WorldScene);
        minimap.maps = world != null ? new[] { world } : new MinimapData[0];
        if (world != null) mapImage.texture = world.map;
        // MinimapUI hides the frame in scenes without a map, so it must live on an
        // object that stays active: move the component up to the HUD.
        var keeper = hud.gameObject.AddComponent<MinimapUI>();
        EditorUtility.CopySerialized(minimap, keeper);
        Object.DestroyImmediate(minimap);
    }

    /// <summary>Gives text a dark outline + drop shadow so it reads over anything (shared material).</summary>
    static void Outlined(TMP_Text t)
    {
        if (font == null || font.material == null) return;
        string path = "Assets/_Project/Fonts/" + font.name + " Outlined.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = mat == null;
        if (created) mat = new Material(font.material) { name = font.name + " Outlined" };
        // Thin outline for a pixel font (a thick one eats its 1-pixel strokes).
        mat.EnableKeyword("OUTLINE_ON");
        mat.SetFloat("_OutlineWidth", pixelFont ? 0.12f : 0.3f);
        mat.SetColor("_OutlineColor", new Color32(34, 24, 20, 255));
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color32(20, 14, 12, 220));
        mat.SetFloat("_UnderlayOffsetX", 0.8f);
        mat.SetFloat("_UnderlayOffsetY", -0.8f);
        mat.SetFloat("_UnderlayDilate", 0.2f);
        if (created) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
        t.fontSharedMaterial = mat;
    }

    /// <summary>A dark bar frame with a coloured fill inside (Image.fillAmount = 0..1).</summary>
    static Image Bar(string name, Transform parent, string fillSprite, float x, float y, float w, float h)
    {
        var frame = Img(name + "Frame", parent, "Bar_Frame", x, y, w, h, true);
        frame.GetComponent<Image>().raycastTarget = false;
        var fill = Img(name + "Fill", frame, fillSprite, 2, 2, w - 4, h - 4, false).GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        fill.raycastTarget = false;
        return fill;
    }

    // ------------------------------------------------------------------ art

    static void ImportArt()
    {
        Sprite("Panel", 6); Sprite("Panel_2", 6); Sprite("Title_Panel_1", 6); Sprite("Tooltips_Panel", 6);
        Sprite("Slot", 4); Sprite("Gold_Desc_Frame", 4); Sprite("Btn_Frame", 4);
        Sprite("Tab_Btn_1", 0); Sprite("Tab_Btn_2", 0); Sprite("Cross_Icon", 0); Sprite("Arrow_Icon", 0);
        Sprite("Bar_Frame", 2); Sprite("HP_Bar", 0); Sprite("STM_Bar", 0); Sprite("MGC_Bar", 0);
        foreach (var h in new[] { "head", "chest", "legs", "weapon", "shield", "ring", "amulet" })
            Sprite("Hints/hint_" + h, 0);
    }

    static void Sprite(string name, int border)
    {
        string path = Art + name + ".png";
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
        if (existing != null) return existing;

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
        AssetDatabase.SaveAssets();
        return asset;
    }

    static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

    static Sprite PlayerPortrait()
    {
        string guid = AssetDatabase.FindAssets("Swordsman_lvl3_Idle_with_shadow t:Texture2D").FirstOrDefault();
        if (guid == null) return null;
        return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Sprite>()
                            .OrderByDescending(s => s.rect.y).ThenBy(s => s.rect.x).FirstOrDefault();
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

    /// <summary>A slot button: background, optional silhouette, icon and count (what SlotGridView expects).</summary>
    static RectTransform Slot(string name, Transform parent, float x, float y, string hint)
    {
        var r = Img(name, parent, "Slot", x, y, 36, 36, true);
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
