using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Quests Tab: the fifth tab of the inventory window, the quest log. The page draws itself (QuestLogScreen).
/// Build Inventory UI uses it too.
/// </summary>
public static partial class InventoryUIBuilder
{
    [MenuItem("Tools/OpenWorld/Build Quests Tab")]
    static void BuildQuestsTab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Quest log] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string path = FindScene("UI");
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        PickFont(scene);

        var tabs = Find<InventoryTabs>(scene);
        var window = (RectTransform)tabs.transform;
        foreach (string old in new[] { "TabQuests", "QuestsPage" })
            if (window.Find(old) is Transform found) Object.DestroyImmediate(found.gameObject);

        var tab = Tab("TabQuests", window, "Quests", InventoryTabs.Quests, false);
        tab.SetSiblingIndex(tabs.tabs[InventoryTabs.Bonds].transform.GetSiblingIndex() + 1);
        var page = BuildQuestsPage(window);
        page.transform.SetSiblingIndex(tabs.pages[InventoryTabs.Bonds].transform.GetSiblingIndex() + 1);
        page.SetActive(false);
        tabs.tabs = tabs.tabs.Take(InventoryTabs.Quests).Append(tab.gameObject.AddComponent<Button>()).ToArray();
        tabs.pages = tabs.pages.Take(InventoryTabs.Quests).Append(page).ToArray();
        EditorUtility.SetDirty(tabs);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[Quest log] Built the Quests tab in the UI scene.");
    }

    static GameObject BuildQuestsPage(RectTransform window)
    {
        var page = NewRect("QuestsPage", window);
        Stretch(page);
        Img("Sheet", page, "Box_Sheet", 192, 58, 242, 206, true).GetComponent<Image>().raycastTarget = false;
        page.gameObject.AddComponent<QuestLogScreen>().slot = Load("Slot_Paper");
        return page.gameObject;
    }
}
