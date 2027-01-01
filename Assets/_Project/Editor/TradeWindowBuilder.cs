using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Trade Window: the trade window of Elda and Bertram (TradeWindow) and the money in the bag, in the UI scene.
/// Build Inventory UI uses it too. The places are version A of Tools/Redesign/Elda_Trade/BRIEF.md.
/// </summary>
public static partial class InventoryUIBuilder
{
    const string CoinSheet = Art + "Coins.png", CoinAsset = "Assets/_Project/Resources/Sprite Assets/Coins.asset"; // where TMP looks for <sprite="Coins">

    [MenuItem("Tools/OpenWorld/Build Trade Window")]
    static void BuildTradeFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Trade] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = FindScene("UI");
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        PickFont(scene);

        var window = (RectTransform)Find<InventoryTabs>(scene).transform;
        BuildTrade((RectTransform)window.parent, window);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Trade] Built the trade window in the UI scene.");
    }

    /// <summary>Over the bag window, under the hotbar, the tooltip and the rest.</summary>
    static void BuildTrade(RectTransform root, RectTransform window)
    {
        MakeCoins();
        Transform page = window.Find("BagPage");
        foreach (var old in new[] { root.Find("Trade"), page.Find("Gold"), page.Find("Money") }) if (old != null) Object.DestroyImmediate(old.gameObject);
        MoneyAt(page, 277, 58, 150, TextAlignmentOptions.Right); // the right end of the "BAG" line

        var trade = NewRect("Trade", root);
        Stretch(trade);
        trade.SetSiblingIndex(window.GetSiblingIndex() + 1);
        var view = trade.gameObject.AddComponent<TradeWindow>();

        var panel = NewRect("Panel", trade);
        Stretch(panel);
        view.panel = panel.gameObject;
        var dim = NewRect("Dim", panel);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);

        var screen = NewRect("Screen", panel);
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(0.5f, 0.5f);
        screen.sizeDelta = new Vector2(640, 360);

        // ---- hers, or Bertram's: TradeWindow puts in the face, the name and the wares
        Img("HerWindow", screen, "Box_Paper", 8, 128, 254, 190, true);
        var face = NewRect("Portrait", screen);
        Place(face, 162, 34, 96, 96);
        var faceImage = face.gameObject.AddComponent<Image>();
        if (EldaArtBuilder.AllFaces().TryGetValue("Elda_polite_smile", out Sprite smile)) faceImage.sprite = smile;
        else Debug.LogError("[Trade] No face Elda_polite_smile.");
        faceImage.raycastTarget = false;
        view.portrait = faceImage;
        view.faces = new[]
        {
            new TradeWindow.Face { merchant = Trade.Elda.name, portrait = faceImage.sprite },
            new TradeWindow.Face { merchant = Trade.Bertram.name, portrait = ArmourShopBuilder.Portrait() },
        };
        view.plate = Plate(screen, "HerPlate", "ELDA", 22);
        var wares = Grid("Wares", screen, 22, 156, 6, 4);
        for (int i = 0; i < 24; i++) Slot("Slot" + i, wares, 0, 0, null);
        view.wares = wares;
        var offered = Grid("Offer", screen, 22, 156, 6, 4); // the same places: only one of the two is shown
        for (int i = 0; i < 24; i++) OfferSlot(Slot("Slot" + i, offered, 0, 0, null));
        view.offered = offered;
        view.tabs = Tabs(screen, ("Buy", 125f, 35f), ("Sell", 163f, 38f), ("Forge", 204f, 44f));
        ForgeLeft(view, screen);

        // ---- his
        Img("BagWindow", screen, "Box_Paper", 378, 128, 254, 190, true);
        Plate(screen, "BagPlate", "BAG", 500);
        var bag = Grid("Bag", screen, 392, 156, 6, 4);
        for (int i = 0; i < 24; i++) Slot("Slot" + i, bag, 0, 0, null);
        view.bag = bag;
        MoneyAt(screen, 394, 136, 200, TextAlignmentOptions.Left);
        var close = Img("Close", screen, "Box_Button", 609, 133, 18, 18, true);
        view.close = close.gameObject.AddComponent<Button>();
        Img("X", close, "Cross", 5, 5, 8, 8, false).GetComponent<Image>().raycastTarget = false;

        // ---- the deal between them
        var deal = Img("Deal", screen, "Box_Sheet", 265, 128, 110, 190, true);
        view.deal = deal.gameObject;
        var under = Img("IconSlot", deal, "Slot_Paper", 37, 8, 36, 36, true);
        under.GetComponent<Image>().raycastTarget = false;
        var icon = NewRect("Icon", under);
        Place(icon, 2, 2, 32, 32);
        view.icon = icon.gameObject.AddComponent<Image>();
        view.icon.preserveAspect = true;
        view.icon.raycastTarget = false;
        view.itemName = Label("Name", deal, "", 7, 44, 96, 26, SmallText, Ink, TextAlignmentOptions.Center);
        view.itemName.textWrappingMode = TextWrappingModes.Normal; // "F Rank Mana Stone" needs two lines
        view.each = CraftText("Each", deal, 0, 71, 110, CraftSoft, TextAlignmentOptions.Center);
        view.note = Label("Note", deal, "", 0, 72, 110, 32, SmallText, CraftSoft, TextAlignmentOptions.Center);

        var controls = Group("Controls", deal);
        view.controls = controls.gameObject;
        view.less = Flat("Less", controls, 10, 86, 24, Quiet, QuietStrip, Ink, "-");
        view.amount = CraftText("Amount", controls, 34, 92, 42, Ink, TextAlignmentOptions.Center);
        view.more = Flat("More", controls, 76, 86, 24, Quiet, QuietStrip, Ink, "+");
        view.one = Flat("One", controls, 10, 113, 43, Quiet, QuietStrip, Ink, "1");
        view.all = Flat("All", controls, 57, 113, 43, Quiet, QuietStrip, Ink, "Max");
        view.addAll = Flat("AddAll", controls, 10, 113, 90, Quiet, QuietStrip, Ink, "Add all");
        view.total = CraftText("Total", controls, 0, 141, 110, Ink, TextAlignmentOptions.Center);
        view.confirm = Flat("Confirm", controls, 10, 157, 90, Gold, GoldEdge, Ink, "Sell");

        ForgeMiddle(view, deal);
        view.equipment = Find<EquipmentManager>(window.gameObject.scene);

        var hint = Group("Hint", deal);
        view.hint = hint.gameObject;
        view.hintText = Label("Text", hint, "", 0, 24, 110, 84, SmallText, Ink, TextAlignmentOptions.Center);

        // "Keep it" lies where "Sell" was: a fast second click keeps it.
        var question = Group("Question", deal);
        view.question = question.gameObject;
        view.questionText = Label("Text", question, "", 0, 36, 110, 84, SmallText, Ink, TextAlignmentOptions.Center);
        view.sellIt = Flat("SellIt", question, 10, 129, 90, CraftRed, new Color32(132, 42, 44, 255), Cream, "Sell it").button;
        view.keepIt = Flat("KeepIt", question, 10, 157, 90, Quiet, QuietStrip, Ink, "Keep it").button;
        question.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);
    }

    // Bertram's Forge tab, left: the sword and the four elements. Places from Tools/Redesign/Sword_Forge/BRIEF.md.
    static void ForgeLeft(TradeWindow view, RectTransform screen)
    {
        var left = Group("Forge", screen);
        view.forgeLeft = left.gameObject;
        view.forgeSword = Slot("Sword", left, 22, 157, null);
        view.forgeName = CraftText("Name", left, 66, 163, 190, Ink);
        view.forgeDamage = CraftText("Damage", left, 66, 177, 190, CraftSoft);
        view.elements = new CraftScreen.FlatButton[Elements.Length];
        view.elementLines = new TMP_Text[Elements.Length];
        for (int i = 0; i < Elements.Length; i++)
        {
            var row = Flat(Elements[i], left, 22, 200 + i * 27, 226, Quiet, QuietStrip, RarityLook.OnPaper((Element)(i + 1)), Elements[i],
                           TextAlignmentOptions.Left, height: 25);
            var edge = (RectTransform)row.button.transform;
            row.text.rectTransform.anchoredPosition += new Vector2(27, 0);
            row.text.rectTransform.sizeDelta = new Vector2(62, row.text.rectTransform.sizeDelta.y);
            Img("Sign", edge, "Elements/Element_" + Elements[i], 5, 4, 16, 16, false).GetComponent<Image>().raycastTarget = false;
            view.elements[i] = row;
            view.elementLines[i] = CraftText("Line", edge, 90, 6, 130, Ink);
        }
        left.gameObject.SetActive(false);
    }

    // The middle box of the Forge tab: what comes out, what it costs, and the question before it.
    static void ForgeMiddle(TradeWindow view, RectTransform deal)
    {
        var made = Group("Forged", deal);
        view.forgeDeal = made.gameObject;
        view.forgeResult = Slot("Result", made, 37, 8, null);
        view.resultName = CraftText("Name", made, 0, 49, 110, Ink, TextAlignmentOptions.Center);
        view.resultDamage = CraftText("Damage", made, 0, 63, 110, Ink, TextAlignmentOptions.Center);
        view.resultKeeps = CraftText("Keeps", made, 0, 77, 110, CraftSoft, TextAlignmentOptions.Center);
        view.costs = CraftText("Costs", made, 0, 97, 110, Ink, TextAlignmentOptions.Center);
        view.price = CraftText("Price", made, 0, 112, 110, Ink, TextAlignmentOptions.Center);
        view.why = Label("Why", made, "", 5, 128, 100, 28, SmallText, CraftRed, TextAlignmentOptions.Bottom);
        view.why.textWrappingMode = TextWrappingModes.Normal;
        view.forge = Flat("Forge", made, 10, 157, 90, Gold, GoldEdge, Ink, "Forge");

        // "No" lies where "Forge" was: a fast second click changes nothing.
        var ask = Group("ForgeAsk", deal);
        view.forgeAsk = ask.gameObject;
        view.askText = Label("Text", ask, "", 0, 36, 110, 84, SmallText, Ink, TextAlignmentOptions.Center);
        view.yes = Flat("Yes", ask, 10, 129, 90, Gold, GoldEdge, Ink, "Yes").button;
        view.no = Flat("No", ask, 10, 157, 90, Quiet, QuietStrip, Ink, "No").button;
        made.gameObject.SetActive(false);
        ask.gameObject.SetActive(false);
    }

    /// <summary>One more tab at a merchant: one more row in the call.</summary>
    static CraftScreen.FlatButton[] Tabs(Transform screen, params (string words, float x, float w)[] tabs) =>
        System.Array.ConvertAll(tabs, t => Flat("Tab" + t.words, screen, t.x, 132, t.w, Quiet, QuietStrip, Ink, t.words, height: 21));

    // How many, top left: the money for all of it stands at the bottom, as a ware's price does.
    static void OfferSlot(RectTransform slot)
    {
        var count = slot.Find("slot_count").GetComponent<TMP_Text>();
        var held = Object.Instantiate(count, slot);
        held.name = "slot_held";
        Place(held.rectTransform, 3, 2, 31, 15);
        held.alignment = TextAlignmentOptions.TopLeft;
        held.color = Cream;
    }

    static readonly Color GoldEdge = new Color32(184, 128, 52, 255);

    static TMP_Text Plate(Transform screen, string name, string words, float x)
    {
        var plate = Img(name, screen, "Box_Dark", x, 117, 100, 22, true);
        plate.GetComponent<Image>().raycastTarget = false;
        return Label("Text", plate, words, 0, 3, 100, 16, TitleText, Cream, TextAlignmentOptions.Center);
    }

    /// <summary>What he has, as coins.</summary>
    static void MoneyAt(Transform parent, float x, float y, float w, TextAlignmentOptions align)
    {
        var text = Label("Money", parent, "", x, y, w, 16, SmallText, Ink, align);
        text.gameObject.AddComponent<MoneyLabel>().text = text;
    }

    /// <summary>
    /// The coins a text can show (Money.Coins): Coins.png, from Tools/Redesign/Coins, is bronze, silver, gold, each 9 x 9 with 1 empty between.
    /// Kept when it exists, so what points at it stays; its measures are written anew.
    /// </summary>
    static void MakeCoins()
    {
        const int Size = 9;
        ImportSprite(CoinSheet, 0);
        var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(CoinSheet);
        var coins = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(CoinAsset);
        if (coins == null)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(CoinAsset));
            AssetDatabase.Refresh();
            coins = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            AssetDatabase.CreateAsset(coins, CoinAsset);
        }
        var data = new SerializedObject(coins); // no public way to these two
        data.FindProperty("m_Version").stringValue = "1.1.0"; // before it gets its material, or TMP takes it for an old one and converts it
        data.FindProperty("m_FaceInfo.m_PointSize").floatValue = 16f;
        data.FindProperty("m_FaceInfo.m_Scale").floatValue = 1f;
        data.ApplyModifiedPropertiesWithoutUndo();
        if (coins.material == null)
        {
            var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "Coins Material" };
            AssetDatabase.AddObjectToAsset(material, coins);
            coins.material = material;
        }
        coins.material.SetTexture("_MainTex", sheet);
        coins.spriteSheet = sheet;
        coins.spriteGlyphTable.Clear();
        coins.spriteCharacterTable.Clear();
        string[] names = { "Bronze", "Silver", "Gold" };
        for (uint i = 0; i < names.Length; i++)
        {
            // One coin pixel is one pixel of the font: both are 16 to the line. It hangs one below the numbers' foot.
            var glyph = new TMP_SpriteGlyph(i, new GlyphMetrics(Size, Size, 0, Size - 1, Size), new GlyphRect((int)i * (Size + 1), 0, Size, Size), 1f, 0);
            coins.spriteGlyphTable.Add(glyph);
            coins.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, glyph) { name = names[i], scale = 1f });
        }
        coins.UpdateLookupTables();
        EditorUtility.SetDirty(coins);
        AssetDatabase.SaveAssets();
    }
}
