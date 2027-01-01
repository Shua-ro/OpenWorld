using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tools > OpenWorld > Build Controls HUD: makes the hotbar small, in the bottom right corner with the town portal button left of it, the potion slots in the bottom left corner, and the basic attack spot over the
/// weapon in the bag. Replaces only these; building the whole inventory UI makes them too.
/// </summary>
public static partial class InventoryUIBuilder
{
    const float HudSize = 2f / 3f; // the bars at the bottom next to the slots in the bag. The art stays sharp only at thirds of its size.
    const float Edge = 8f;         // to the edges of the screen. The bottom centre stays free: in Mouse mode he walks by clicking there
    const float Apart = 10f;       // between the hotbar and the portal
    const int PotionSlots = 2; // more: also a key in KeyBinds and GameInput.PotionSlot

    [MenuItem("Tools/OpenWorld/Build Controls HUD")]
    static void BuildControlsFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Controls] Leave Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = FindScene("UI");
        if (path == null) { Debug.LogError("[Controls] UI scene not found."); return; }
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == CanvasName);
        var inventory = Find<InventoryManager>(scene);
        var hotbar = Find<HotbarManager>(scene);
        if (canvas != null && inventory != null && hotbar != null)
        {
            ImportArt();
            PickFont(scene);
            BuildControlsHud((RectTransform)canvas.transform, inventory, hotbar);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Controls] Built the potion slots, the portal button and the basic attack spot in the UI scene.");
        }
        else Debug.LogError("[Controls] No InventoryUI in the UI scene: build the inventory UI first.");

        if (openedHere) EditorSceneManager.CloseScene(scene, true);
    }

    static void BuildControlsHud(RectTransform root, InventoryManager inventory, HotbarManager hotbar)
    {
        var bar = (RectTransform)root.Find("Hotbar");
        var equip = root.Find("Window/EquipmentPanel");
        foreach (var old in new[] { root.Find("PotionBar"), root.Find("PortalButton"), equip.Find("BasicAttack") })
            if (old != null) Object.DestroyImmediate(old.gameObject);

        // ---- potions
        Small(bar);
        InCorner(bar, 1f, Edge);
        var potions = Beside("PotionBar", root, bar, PotionSlots * 38 - 2);
        for (int i = 0; i < PotionSlots; i++) Corner(Slot("Potion" + i, potions, i * 38, 0, "potion", true));
        Small(potions);
        InCorner(potions, 0f, Edge);

        // ---- portal
        var holder = Beside("PortalButton", root, bar, 36);
        var slot = Slot("Button", holder, 0, 0, null, true);
        slot.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.None };
        var portal = holder.gameObject.AddComponent<PortalButton>();
        portal.button = slot.GetComponent<Button>();
        portal.picture = slot.Find("slot_icon").GetComponent<Image>();
        portal.picture.sprite = Load("Portal_Icon");
        portal.picture.enabled = true;
        portal.key = Corner(slot);
        Small(holder);
        InCorner(holder, 1f, Edge + bar.sizeDelta.x * HudSize + Apart); // not in the corner itself: it is hidden until he can open one

        // ---- the basic attack
        var spot = NewRect("BasicAttack", equip);
        Place(spot, 14, 20, 36, 36); // right over the weapon
        Slot("Basic", spot, 0, 0, "basic");
        var basic = spot.gameObject.AddComponent<BasicAttack>();
        basic.slotRow = spot;
        basic.inventoryManager = inventory;

        // The old shade at the bottom of the screen is only a picture, but it took the clicks of half the screen.
        foreach (var shade in root.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Graphic>(true)).Where(g => g.name == "gradientbot"))
        {
            shade.raycastTarget = false;
            EditorUtility.SetDirty(shade);
        }

        inventory.basicAttack = basic;
        hotbar.potionRow = potions;
        EditorUtility.SetDirty(inventory);
        EditorUtility.SetDirty(hotbar);
    }

    // The slots get smaller, the letters and numbers on them don't.
    static void Small(RectTransform bar)
    {
        bar.localScale = new Vector3(HudSize, HudSize, 1f);
        foreach (RectTransform slot in bar)
        {
            // Scaled by two thirds: this keeps the line of the frame exactly one dot.
            if (slot.TryGetComponent(out Image frame)) frame.pixelsPerUnitMultiplier = HudSize;
            if (slot.Find("highlight") is Transform lit) lit.GetComponent<Image>().pixelsPerUnitMultiplier = HudSize;
            if (slot.Find("key") is RectTransform key) key.localScale = Vector3.one / HudSize;
            if (slot.Find("slot_count") is not RectTransform count) continue;
            count.pivot = new Vector2(1f, 0f);
            count.anchoredPosition = new Vector2(34f, -35f);
            count.localScale = Vector3.one / HudSize;
        }
    }

    // side: 0 = left, 1 = right.
    static void InCorner(RectTransform r, float side, float fromEdge)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(side, 0f);
        r.anchoredPosition = new Vector2(side > 0f ? -fromEdge : fromEdge, Edge);
    }

    // Drawn right after the hotbar, so windows and the tooltip lie over it.
    static RectTransform Beside(string name, RectTransform root, RectTransform bar, float width)
    {
        var r = NewRect(name, root);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(width, 36);
        r.SetSiblingIndex(bar.GetSiblingIndex() + 1);
        return r;
    }

    static TMP_Text Corner(RectTransform slot)
    {
        var key = Label("key", slot, "", 4, 1, 14, 14, SmallText, Cream, TextAlignmentOptions.TopLeft);
        Outlined(key);
        return key;
    }
}
