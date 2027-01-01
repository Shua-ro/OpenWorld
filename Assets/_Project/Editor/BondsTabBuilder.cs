using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Bonds Tab: the fourth tab of the inventory window, and Elda's asset in Resources/Affinity if there is none yet.
/// The page draws itself (BondsScreen). Build Inventory UI uses it too.
/// </summary>
public static partial class InventoryUIBuilder
{
    const string AffinityFolder = "Assets/_Project/Resources/Affinity";

    [MenuItem("Tools/OpenWorld/Build Bonds Tab")]
    static void BuildBondsTab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Bonds] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        MakeElda();

        string path = FindScene("UI");
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        PickFont(scene);

        var tabs = Find<InventoryTabs>(scene);
        var window = (RectTransform)tabs.transform;
        foreach (string old in new[] { "TabBonds", "BondsPage" })
            if (window.Find(old) is Transform found) Object.DestroyImmediate(found.gameObject);

        var craftTab = tabs.tabs[InventoryTabs.Craft].transform;
        var tab = Tab("TabBonds", window, "Bonds", InventoryTabs.Bonds, false);
        tab.SetSiblingIndex(craftTab.GetSiblingIndex() + 1);
        var page = BuildBondsPage(window);
        page.transform.SetSiblingIndex(tabs.pages[InventoryTabs.Craft].transform.GetSiblingIndex() + 1);
        page.SetActive(false);
        tabs.tabs = tabs.tabs.Take(InventoryTabs.Bonds).Append(tab.gameObject.AddComponent<Button>()).ToArray();
        tabs.pages = tabs.pages.Take(InventoryTabs.Bonds).Append(page).ToArray();
        EditorUtility.SetDirty(tabs);

        var stats = Find<InventoryStatsView>(scene);
        stats.heading = tabs.equipmentPanel.transform.Find("Label").GetComponent<TMPro.TMP_Text>();
        EditorUtility.SetDirty(stats);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Bonds] Built the Bonds tab in the UI scene.");
    }

    static GameObject BuildBondsPage(RectTransform window)
    {
        var page = NewRect("BondsPage", window);
        Stretch(page);
        Img("People", page, "Box_Sheet", 14, 58, 176, 206, true).GetComponent<Image>().raycastTarget = false;
        page.gameObject.AddComponent<BondsScreen>();
        return page.gameObject;
    }

    // Only the first time: afterwards the asset is changed by hand.
    static void MakeElda()
    {
        string path = AffinityFolder + "/Elda.asset";
        if (AssetDatabase.LoadAssetAtPath<AffinityData>(path) != null) return;
        if (!AssetDatabase.IsValidFolder(AffinityFolder)) AssetDatabase.CreateFolder("Assets/_Project/Resources", "Affinity");
        var elda = ScriptableObject.CreateInstance<AffinityData>();
        elda.id = elda.displayName = Affinity.Elda;
        elda.who = "Shopkeeper, Ashford";
        elda.metFlag = AshfordScene.Met;
        elda.face = EldaArtBuilder.AllFaces().GetValueOrDefault("Elda_shop_smile");
        elda.steps = new[]
        {
            new AffinityData.Step { name = "Stranger", points = 0 },
            new AffinityData.Step { name = "Acquaintance", points = 50 },
            new AffinityData.Step { name = "Trusted", points = 400, opens = "Quest: ???" },
            new AffinityData.Step { name = "Close", points = 800, opens = "Quest: ???" },
            new AffinityData.Step { name = "Bonded", points = 1200, opens = "???" },
        };
        elda.rewards = new[]
        {
            new AffinityData.Reward { flag = Affinity.ListenedFlag(Affinity.Elda), points = 50, words = "Listened to her that night" },
            new AffinityData.Reward { flag = "Boss_OldGulper", points = 30, words = "Beat Old Gulper" },
        };
        Gives(elda);
        AssetDatabase.CreateAsset(elda, path);
        AssetDatabase.SaveAssets();
    }

    /// <summary>What the user decided on 2026-12-30: the talk of the day and her better prices.</summary>
    public static void Gives(AffinityData elda)
    {
        elda.dailyFile = "Elda_Daily";
        elda.dailyPoints = 10;
        elda.dailyWords = "Talked with her";
        elda.perks = new[]
        {
            new AffinityData.Perk { points = 200, name = "Her prices", opens = "10% less", asksLess = 10 },
            new AffinityData.Perk { points = 600, name = "She pays you", opens = "10% more", asksLess = 10, paysMore = 10 },
            new AffinityData.Perk { points = 1000, name = "Both", opens = "20%", asksLess = 20, paysMore = 20 },
        };
        EditorUtility.SetDirty(elda);
    }
}
