using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Craft Tab: builds only the Craft page of the inventory window (the Stone Circle)
/// into the UI scene. Build Inventory UI uses it too. Positions are from the window's top left; they and the
/// art come from Tools/Redesign/Crafting_Tab (1 pixel = 1 unit, unlike LiteUI).
/// </summary>
public static partial class InventoryUIBuilder
{
    const string CraftArt = "Assets/_Project/Art/UI/Crafting/";
    static readonly Vector2[] StoneCentres = // in the order of CraftScreen.Grades, from the circle's top left
    {
        new Vector2(45, 46), new Vector2(101, 23), new Vector2(157, 46), new Vector2(171, 96), new Vector2(132, 137), new Vector2(70, 137), new Vector2(31, 96),
    };
    static readonly Color CraftSoft = new Color32(112, 90, 78, 255), CraftRed = new Color32(170, 60, 60, 255),
        CraftRule = new Color32(190, 170, 152, 255), Quiet = new Color32(222, 204, 188, 255), QuietStrip = new Color32(180, 160, 144, 255);

    [MenuItem("Tools/OpenWorld/Build Craft Tab")]
    static void BuildCraftTab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Craft] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = FindScene("UI");
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        var tabs = Find<InventoryTabs>(scene);
        PickFont(scene);
        GameObject old = tabs.pages[InventoryTabs.Craft];
        int place = old.transform.GetSiblingIndex();
        GameObject page = BuildCraftPage((RectTransform)tabs.transform, Find<EquipmentManager>(scene));
        page.transform.SetSiblingIndex(place);
        page.SetActive(false);
        Object.DestroyImmediate(old);
        tabs.pages[InventoryTabs.Craft] = page;
        EditorUtility.SetDirty(tabs);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Craft] Built the Craft tab in the UI scene.");
    }

    static GameObject BuildCraftPage(RectTransform window, EquipmentManager equipment)
    {
        var page = NewRect("CraftPage", window);
        Stretch(page);
        var view = page.gameObject.AddComponent<CraftScreen>();
        view.equipment = equipment;
        view.elementIcons = Elements.Select(e => Load("Elements/Element_" + e)).ToArray();
        view.nodeOn = CraftSprite("Node_On");
        view.nodeOff = CraftSprite("Node_Off");
        view.nodeGlows = CraftScreen.Grades.Select(g => CraftSprite("Node_Glow_" + g)).ToArray();
        view.links = CraftScreen.Grades.Select(g => CraftSprite("Link_" + g)).ToArray();
        view.dimStones = CraftScreen.Grades.Select(g => CraftSprite("Stone_Dim_" + g)).ToArray();
        view.stones = StoneIcons();

        BuildCircle(page, view);
        BuildCard(page, view);
        BuildGearRow(page, view);
        return page.gameObject;
    }

    // ------------------------------------------------------------ left: the circle

    static void BuildCircle(RectTransform page, CraftScreen view)
    {
        var circle = Picture("Circle", page, CraftSprite("Circle_Back"), 14, 58, 202, 164).rectTransform;
        view.link = Picture("Link", circle, view.links[0], 0, 0, 202, 164);
        view.linkFlash = Fill("LinkFlash", circle, 0, 0, 10, 5, Color.white);
        view.linkFlash.pivot = new Vector2(0.5f, 0.5f);
        view.linkFlash.gameObject.SetActive(false);

        int count = CraftScreen.Grades.Length;
        view.nodes = new Image[count];
        view.stoneButtons = new Button[count];
        view.stoneIcons = new Image[count];
        view.stoneTexts = new TMP_Text[count];
        view.locks = new GameObject[count];
        for (int i = 0; i < count; i++)
        {
            Vector2 at = StoneCentres[i];
            view.nodes[i] = Picture("Node" + CraftScreen.Grades[i], circle, view.nodeOn, at.x - 18, at.y - 18, 37, 37);
            view.nodes[i].raycastTarget = true;
            view.stoneButtons[i] = FlatClick(view.nodes[i].gameObject);
        }
        for (int i = 0; i < count; i++)
            view.stoneIcons[i] = Picture("Stone" + CraftScreen.Grades[i], circle, view.stones[i], StoneCentres[i].x - 16, StoneCentres[i].y - 17, 32, 32);

        view.centre = Slot("Centre", circle, 83, 65, "weapon");
        view.centre.GetComponent<Button>().transition = Selectable.Transition.None;
        view.slotFlash = Fill("Flash", view.centre, 0, 0, 36, 36, Color.white).GetComponent<Image>();
        view.slotFlash.enabled = false;

        for (int i = 0; i < count; i++)
        {
            Vector2 at = StoneCentres[i];
            view.stoneTexts[i] = CraftText("Count" + CraftScreen.Grades[i], circle, at.x + 1 - 24, at.y + 8, 48, Cream, TextAlignmentOptions.Center);
            Outlined(view.stoneTexts[i]);
            view.locks[i] = Picture("Lock" + CraftScreen.Grades[i], circle, CraftSprite("Lock"), at.x + 3, at.y + 8, 9, 10).gameObject;
        }
        view.craftName = CraftText("CraftName", circle, 8, 6, 100, Cream);
    }

    // ------------------------------------------------------------ right: the card

    static void BuildCard(RectTransform page, CraftScreen view)
    {
        const float X = 235, Width = 188;
        Img("Card", page, "Panel_2", 224, 58, 210, 164, true).GetComponent<Image>().raycastTarget = false;

        // ---- nothing picked
        var intro = Group("Intro", page);
        view.intro = intro.gameObject;
        view.introTop = CraftText("Top", intro, X, 66, Width, Ink);
        view.introBottom = CraftText("Bottom", intro, X, 78, Width, Ink);
        var help = new (int stone, string cost, string what)[]
        {
            (0, LootRules.AwakenCost + " F", "Common to Magic"), (1, LootRules.ReshapeMagicCost + " E", "new lines, Magic"),
            (1, LootRules.ReshapeRareCost + " E", "new lines, Rare"), (2, LootRules.AscendCost + " D", "Magic to Rare"),
        };
        for (int i = 0; i < help.Length; i++)
        {
            Picture("HelpStone" + i, intro, view.stones[help[i].stone], X - 4, 94 + i * 22, 32, 32);
            CraftText("HelpCost" + i, intro, X + 28, 104 + i * 22, 30, Ink).text = help[i].cost;
            CraftText("HelpWhat" + i, intro, X + 58, 104 + i * 22, 130, CraftSoft).text = help[i].what;
        }

        // ---- an item
        var details = Group("Details", page);
        view.details = details.gameObject;
        view.nameText = CraftText("Name", details, X, 64, Width, Ink);
        view.baseText = CraftText("Base", details, X, 76, Width, CraftSoft);
        view.elementIcon = Picture("Element", details, view.elementIcons[0], 403, 66, 20, 20);
        view.lines = new CraftScreen.LineRow[4];
        view.lower = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            float y = 90 + i * 12;
            var root = Group("Line" + i, details);
            view.lines[i] = new CraftScreen.LineRow
            {
                root = root.gameObject,
                bars = Enumerable.Range(0, 3).Select(b => Fill("Bar" + b, root, X, y + 9 - b * 4, 5, 3, Ink).GetComponent<Image>()).ToArray(),
                words = CraftText("Words", root, X + 9, y, Width - 9, Ink),
                tag = CraftText("Tag", root, X, y, Width, Ink, TextAlignmentOptions.Right),
            };
            view.lower[i] = CraftText("Lower" + i, details, X, 141 + i * 12, Width, Ink);
        }
        Fill("Rule", details, X, 139, Width, 1, CraftRule);
        view.beforeTag = CraftText("Before", details, X, 141, Width, CraftSoft, TextAlignmentOptions.Right);
        view.beforeTag.text = "BEFORE";
        view.strike = Fill("Strike", details, X, 141, 10, 1, CraftRed);

        // ---- the gold button
        view.main = Flat("Main", page, X, 192, Width, Gold, new Color32(184, 128, 52, 255), Ink, "", TextAlignmentOptions.Left);
        view.main.icon = Picture("Stone", view.main.button.transform, view.stones[0], 0, -4, 32, 32);

        // ---- break it down?
        var ask = Group("Question", page);
        view.question = ask.gameObject;
        CraftText("Ask", ask, X, 66, Width, Ink).text = "Break it down?";
        view.questionName = CraftText("Name", ask, X, 86, Width, Ink);
        view.questionWhat = CraftText("What", ask, X, 100, Width, Ink);
        CraftText("Gone", ask, X, 112, Width, CraftRed).text = "are gone for good.";
        Fill("Rule", ask, X, 139, Width, 1, CraftRule);
        view.questionGet = CraftText("Get", ask, X, 156, Width, Ink);
        view.questionStone = Picture("Stone", ask, view.stones[1], X + 82, 145, 32, 32);
        view.breakIt = Flat("BreakIt", ask, X, 192, 92, CraftRed, new Color32(132, 42, 44, 255), Cream, "Break it").button;
        view.keepIt = Flat("KeepIt", ask, X + 96, 192, 92, Quiet, QuietStrip, Ink, "Keep it").button;
        ask.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------ bottom: the gear

    static void BuildGearRow(RectTransform page, CraftScreen view)
    {
        // Takes the mouse wheel between the slots too.
        Fill("Wheel", page, 14, 228, 338, 36, Color.clear).GetComponent<Image>().raycastTarget = true;
        var row = Group("GearRow", page);
        view.row = row;
        view.wornLabels = new GameObject[8];
        for (int i = 0; i < 8; i++)
        {
            var slot = Slot("Gear" + i, row, 32 + i * 38, 228, null);
            var worn = CraftText("Worn", slot, 4, 20, 30, Cream);
            worn.text = "worn";
            Outlined(worn);
            view.wornLabels[i] = worn.gameObject;
        }
        view.left = Arrow("Left", page, 14, false);
        view.right = Arrow("Right", page, 336, true);
        view.breakDown = Flat("BreakDown", page, 358, 234, 76, Quiet, QuietStrip, Ink, "Break down").button;
    }

    static Button Arrow(string name, RectTransform page, float x, bool mirrored)
    {
        var area = Fill(name, page, x, 228, 16, 36, Color.clear);
        area.GetComponent<Image>().raycastTarget = true;
        var arrow = Img("Arrow", area, "Arrow_Icon", 0, 10, 16, 16, false).GetComponent<Image>(); // the art points left
        arrow.raycastTarget = false;
        if (mirrored)
        {
            arrow.rectTransform.pivot = Vector2.one;
            arrow.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }
        Button button = FlatClick(area.gameObject);
        button.targetGraphic = arrow;
        return button;
    }

    // ------------------------------------------------------------ helpers

    static RectTransform Group(string name, Transform parent)
    {
        var group = NewRect(name, parent);
        Stretch(group);
        return group;
    }

    static Button FlatClick(GameObject on)
    {
        var button = on.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    /// <summary>24 high: a 2 unit edge, a face, and a darker strip at its bottom.</summary>
    static CraftScreen.FlatButton Flat(string name, Transform parent, float x, float y, float w, Color face, Color strip, Color ink, string text,
                                       TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var edge = Fill(name, parent, x, y, w, 24, Ink);
        edge.GetComponent<Image>().raycastTarget = true;
        var made = new CraftScreen.FlatButton
        {
            button = FlatClick(edge.gameObject),
            face = Fill("Face", edge, 2, 2, w - 4, 20, face).GetComponent<Image>(),
            strip = Fill("Strip", edge, 2, 20, w - 4, 2, strip).GetComponent<Image>(),
            text = CraftText("Text", edge, 0, 6, w, ink, align),
        };
        made.text.text = text;
        return made;
    }

    /// <summary>Text in a 12 high row that starts at y. The label is 16 high, or the font would be cut.</summary>
    static TMP_Text CraftText(string name, Transform parent, float x, float y, float w, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left) =>
        Label(name, parent, "", x, y - 2, w, 16, SmallText, color, align);

    static Sprite CraftSprite(string name)
    {
        string path = CraftArt + name + ".png";
        ImportSprite(path, 0);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>The icons of the mana stones' own prefabs, in the order of CraftScreen.Grades.</summary>
    static Sprite[] StoneIcons()
    {
        var items = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponentInChildren<ItemPickup>(true))
            .Where(pickup => pickup != null && Crafting.IsStone(pickup.item)).Select(pickup => pickup.item).ToList();
        return CraftScreen.Grades.Select(g =>
        {
            Item item = items.Find(i => i.itemName == "ManaStone" + g + "Grade");
            if (item == null) Debug.LogError($"[Craft] No prefab for the {g} stone.");
            return item?.icon;
        }).ToArray();
    }
}
