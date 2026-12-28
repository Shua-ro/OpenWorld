using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Trade Window: the trade window of Elda and Bertram (TradeWindow) and the gold in the bag, in the UI scene.
/// Build Inventory UI uses it too. The places are version A of Tools/Redesign/Elda_Trade/BRIEF.md.
/// </summary>
public static partial class InventoryUIBuilder
{
    const string CoinPath = Art + "Coin.png";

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
        MakeCoin();
        Transform page = window.Find("BagPage");
        foreach (var old in new[] { root.Find("Trade"), page.Find("Gold") }) if (old != null) Object.DestroyImmediate(old.gameObject);
        GoldAt(page, 370, 58); // the right end of the "BAG" line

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
        Img("HerWindow", screen, "Panel", 8, 128, 254, 190, true);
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

        // ---- his
        Img("BagWindow", screen, "Panel", 378, 128, 254, 190, true);
        Plate(screen, "BagPlate", "BAG", 500);
        var bag = Grid("Bag", screen, 392, 156, 6, 4);
        for (int i = 0; i < 24; i++) Slot("Slot" + i, bag, 0, 0, null);
        view.bag = bag;
        GoldAt(screen, 394, 136);
        var close = Img("Close", screen, "Btn_Frame", 604, 131, 24, 24, true);
        view.close = close.gameObject.AddComponent<Button>();
        Img("X", close, "Cross_Icon", 4, 4, 16, 16, false).GetComponent<Image>().raycastTarget = false;

        // ---- the deal between them
        var deal = Img("Deal", screen, "Panel_2", 265, 128, 110, 190, true);
        view.deal = deal.gameObject;
        var under = Img("IconSlot", deal, "Slot", 37, 8, 36, 36, true);
        under.GetComponent<Image>().raycastTarget = false;
        var icon = NewRect("Icon", under);
        Place(icon, 2, 2, 32, 32);
        view.icon = icon.gameObject.AddComponent<Image>();
        view.icon.preserveAspect = true;
        view.icon.raycastTarget = false;
        view.itemName = Label("Name", deal, "", 7, 44, 96, 26, SmallText, Ink, TextAlignmentOptions.Center);
        view.itemName.textWrappingMode = TextWrappingModes.Normal; // "F Rank Mana Stone" needs two lines
        view.each = CraftText("Each", deal, 0, 71, 110, CraftSoft, TextAlignmentOptions.Center);
        view.note = Label("Note", deal, "", 0, 88, 110, 32, SmallText, CraftSoft, TextAlignmentOptions.Center);

        var controls = Group("Controls", deal);
        view.controls = controls.gameObject;
        view.less = Flat("Less", controls, 10, 86, 24, Quiet, QuietStrip, Ink, "-");
        view.amount = CraftText("Amount", controls, 34, 92, 42, Ink, TextAlignmentOptions.Center);
        view.more = Flat("More", controls, 76, 86, 24, Quiet, QuietStrip, Ink, "+");
        view.one = Flat("One", controls, 10, 113, 43, Quiet, QuietStrip, Ink, "1");
        view.all = Flat("All", controls, 57, 113, 43, Quiet, QuietStrip, Ink, "All");
        view.total = CraftText("Total", controls, 0, 141, 110, Ink, TextAlignmentOptions.Center);
        view.confirm = Flat("Confirm", controls, 10, 157, 90, Gold, GoldEdge, Ink, "Sell");

        // "Keep it" lies where "Sell" was: a fast second click keeps it.
        var question = Group("Question", deal);
        view.question = question.gameObject;
        view.questionText = Label("Text", question, "", 0, 90, 110, 32, SmallText, Ink, TextAlignmentOptions.Center);
        view.sellIt = Flat("SellIt", question, 10, 129, 90, CraftRed, new Color32(132, 42, 44, 255), Cream, "Sell it").button;
        view.keepIt = Flat("KeepIt", question, 10, 157, 90, Quiet, QuietStrip, Ink, "Keep it").button;
        question.gameObject.SetActive(false);

        deal.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    static readonly Color GoldEdge = new Color32(184, 128, 52, 255);

    static TMP_Text Plate(Transform screen, string name, string words, float x)
    {
        var plate = Img(name, screen, "Title_Panel_1", x, 116, 100, 34, true);
        plate.GetComponent<Image>().raycastTarget = false;
        return Label("Text", plate, words, 0, 9, 100, 14, TitleText, Cream, TextAlignmentOptions.Center);
    }

    /// <summary>A coin and the number after it.</summary>
    static void GoldAt(Transform parent, float x, float y)
    {
        var holder = NewRect("Gold", parent);
        Place(holder, x, y, 60, 16);
        var coin = NewRect("Coin", holder);
        Place(coin, 0, 4, 9, 9);
        var image = coin.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoinPath);
        image.raycastTarget = false;
        holder.gameObject.AddComponent<GoldLabel>().text = Label("Text", holder, "0", 13, 0, 47, 16, SmallText, Ink, TextAlignmentOptions.Left);
    }

    // 9 x 9, in the colours of the gold buttons.
    static void MakeCoin()
    {
        if (System.IO.File.Exists(CoinPath)) return;
        string[] rows = { "..ooooo..", ".ohhhggo.", "ohhgggggo", "ohggsggso", "ohggsggso", "ohggsggso", "ogggggsso", ".oggssso.", "..ooooo.." };
        var t = new Texture2D(9, 9, TextureFormat.RGBA32, false);
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                t.SetPixel(x, 8 - y, rows[y][x] switch
                {
                    'o' => new Color32(110, 70, 30, 255), 'h' => new Color32(255, 236, 160, 255), 'g' => new Color32(238, 190, 84, 255), 's' => new Color32(190, 130, 48, 255), _ => new Color32(0, 0, 0, 0),
                });
        System.IO.File.WriteAllBytes(CoinPath, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        ImportSprite(CoinPath, 0);
    }
}
