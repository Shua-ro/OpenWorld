using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Draws a set of slot buttons from an ItemSlots model.
///
/// Each slot in the UI is a Button with two children:
///   "slot_icon"  (Image)    - the item's icon
///   "slot_count" (TMP_Text) - the stack size (optional)
///   "slot_hint"  (any)      - faint silhouette shown only while empty (optional)
/// Shared by the inventory, hotbar, Craft tab and equipment panel.
/// </summary>
public class SlotGridView
{
    readonly Image[] icons;
    readonly TMP_Text[] countTexts;
    readonly GameObject[] hints;
    readonly Image[] rarityFrames; // made when first needed
    readonly Transform[] slotTransforms;
    readonly Image[] signs; // the element of a sword, made when first needed
    static Sprite[] signSprites;
    readonly GameObject[] ribbons; // on a skill tome that holds a support tome
    readonly GameObject[] golds;   // round a skill tome that can take what he holds
    readonly HeldItem holding;

    static readonly Color32 Gold = new Color32(228, 174, 81, 255), RibbonEdge = new Color32(44, 30, 60, 255),
        Violet = new Color32(150, 104, 214, 255), Shine = new Color32(196, 160, 244, 255);

    /// <summary>A right click on a slot (only where things can be dragged).</summary>
    public Action<int> RightClicked;

    // Which item each slot on screen shows, so tooltips can ask "what is under the mouse?".
    static readonly Dictionary<Transform, Item> shown = new Dictionary<Transform, Item>();

    /// <summary>The item a slot (or any child of it) is showing, or null.</summary>
    public static Item ItemShownAt(Transform t)
    {
        for (; t != null; t = t.parent)
            if (shown.TryGetValue(t, out Item item)) return item;
        return null;
    }

    /// <summary>For things that show an item but aren't a slot of a grid (the stones in the circle).</summary>
    public static void SetShownAt(Transform t, Item item) => shown[t] = item;

    public int Count => icons.Length;

    /// <param name="slots">The slot buttons, in order.</param>
    /// <param name="onClick">Called with the slot index when a slot is clicked.</param>
    /// <param name="iconOverrides">Optional icon Images to use instead of each slot's "slot_icon" child.</param>
    /// <param name="hand">What the mouse holds: then things can also be dragged from here and dropped here.</param>
    public SlotGridView(IList<Transform> slots, Action<int> onClick, IList<Image> iconOverrides = null, HeldItem hand = null)
    {
        icons = new Image[slots.Count];
        countTexts = new TMP_Text[slots.Count];
        hints = new GameObject[slots.Count];
        rarityFrames = new Image[slots.Count];
        slotTransforms = new Transform[slots.Count];
        signs = new Image[slots.Count];
        ribbons = new GameObject[slots.Count];
        golds = new GameObject[slots.Count];
        holding = hand;
        if (hand != null) hand.Changed += () => { for (int i = 0; i < Count; i++) ShowGold(i); };

        for (int i = 0; i < slots.Count; i++)
        {
            Transform slot = slots[i];
            slotTransforms[i] = slot;
            Transform hint = slot.Find("slot_hint"); // optional faint silhouette shown while empty
            if (hint != null) hints[i] = hint.gameObject;

            if (iconOverrides != null && i < iconOverrides.Count && iconOverrides[i] != null)
                icons[i] = iconOverrides[i];
            else
            {
                Transform icon = slot.Find("slot_icon");
                if (icon != null) icons[i] = icon.GetComponent<Image>();
                else Debug.LogError($"{slot.name} has no child named exactly 'slot_icon'", slot);
            }

            Transform count = slot.Find("slot_count");
            if (count != null) countTexts[i] = count.GetComponent<TMP_Text>();

            Button button = slot.GetComponent<Button>();
            int index = i; // capture a copy for the click listener
            if (button != null) button.onClick.AddListener(() => Click(index, onClick));
            else Debug.LogError($"{slot.name} has no Button component", slot);
            if (hand != null) slot.gameObject.AddComponent<SlotDrag>().Begin(hand, () => Click(index, onClick), () => RightClicked?.Invoke(index));
        }
    }

    // Heard only when the click moved something.
    void Click(int index, Action<int> onClick)
    {
        shown.TryGetValue(slotTransforms[index], out Item item);
        string count = countTexts[index] != null ? countTexts[index].text : null;
        onClick(index);
        shown.TryGetValue(slotTransforms[index], out Item now);
        if (now != item || (countTexts[index] != null && countTexts[index].text != count))
            Sfx.Play(item != null && now != null && item.itemName == now.itemName && now.Supports.Count > item.Supports.Count ? Sound.Page : Sound.Click);
    }

    /// <summary>All direct children of each row, in order.</summary>
    public static List<Transform> ChildrenOf(params Transform[] rows)
    {
        var result = new List<Transform>();
        foreach (Transform row in rows)
        {
            if (row == null) continue;
            for (int i = 0; i < row.childCount; i++)
                result.Add(row.GetChild(i));
        }
        return result;
    }

    public void Refresh(int index, Item item, int count)
    {
        bool hasItem = item != null;
        if (hints[index] != null) hints[index].SetActive(!hasItem);
        if (slotTransforms[index] != null) shown[slotTransforms[index]] = item;

        Image icon = icons[index];
        if (icon != null)
        {
            icon.sprite = hasItem ? item.icon : null;
            icon.enabled = hasItem;
            icon.color = Color.white;
            if (hasItem && item.icon != null)
            {
                // Armour is drawn at 36 pixels: in the usual 32 it would be squeezed.
                float size = item.icon.rect.width == 36f ? 36f : 32f, edge = (36f - size) / 2f;
                icon.rectTransform.sizeDelta = new Vector2(size, size);
                icon.rectTransform.anchoredPosition = new Vector2(edge, -edge);
            }
            IconFrames.Show(icon, hasItem ? item.iconFrames : null);
        }

        RarityLook.Frame(ref rarityFrames[index], icon, hasItem ? item.Rarity : Rarity.Common);

        ShowSign(index, item);
        ShowRibbon(index, item);
        ShowGold(index);

        TMP_Text text = countTexts[index];
        if (text != null)
            text.text = hasItem && !item.IsGear && !item.isTome && count >= 1 ? count.ToString() : "";
    }

    // Fire, ice, wind or lightning: its sign, top left. The pictures are the tooltip's.
    void ShowSign(int index, Item item)
    {
        int which = item != null && item.equipSlot == EquipSlot.Weapon ? (int)item.Element - 1 : -1;
        if (which >= 0 && (signSprites == null || signSprites.Length == 0 || signSprites[0] == null))
        {
            var tooltip = UnityEngine.Object.FindAnyObjectByType<ItemTooltip>(FindObjectsInactive.Include);
            signSprites = tooltip != null ? tooltip.elementIcons : null;
        }
        bool on = which >= 0 && signSprites != null && which < signSprites.Length && icons[index] != null;
        if (signs[index] == null)
        {
            if (!on) return;
            var made = new GameObject("slot_element", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)made.transform;
            rect.SetParent(icons[index].transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(2f, -2f);
            rect.sizeDelta = new Vector2(12f, 12f);
            signs[index] = made.GetComponent<Image>();
            signs[index].raycastTarget = false;
        }
        signs[index].enabled = on;
        if (on) signs[index].sprite = signSprites[which];
    }

    // A small purple ribbon, top right.
    void ShowRibbon(int index, Item item)
    {
        bool on = item != null && item.Supports.Count > 0 && icons[index] != null;
        if (ribbons[index] == null)
        {
            if (!on) return;
            RectTransform ribbon = Block("slot_ribbon", icons[index].transform.parent, RibbonEdge, 0f, 0f, 7f, 11f);
            ribbon.anchorMin = ribbon.anchorMax = ribbon.pivot = new Vector2(1f, 1f);
            ribbon.anchoredPosition = new Vector2(-4f, -1f);
            Block("violet", ribbon, Violet, 1f, 0f, 5f, 10f);
            Block("shine", ribbon, Shine, 1f, 0f, 2f, 10f);
            Block("notch", ribbon, RibbonEdge, 3f, 8f, 1f, 3f);
            ribbons[index] = ribbon.gameObject;
        }
        ribbons[index].SetActive(on);
    }

    // A gold frame round every skill tome that can take the support tome on the mouse.
    void ShowGold(int index)
    {
        Transform slot = slotTransforms[index];
        if (slot == null) return;
        bool on = holding != null && shown.TryGetValue(slot, out Item item) && Support.CanTake(item, holding.Item);
        if (golds[index] == null)
        {
            if (!on) return;
            var size = ((RectTransform)slot).rect.size;
            float w = size.x + 4f, h = size.y + 4f;
            RectTransform frame = Block("slot_gold", slot, Color.clear, -2f, -2f, w, h);
            Block("top", frame, Gold, 0f, 0f, w, 2f);
            Block("bottom", frame, Gold, 0f, h - 2f, w, 2f);
            Block("left", frame, Gold, 0f, 0f, 2f, h);
            Block("right", frame, Gold, w - 2f, 0f, 2f, h);
            golds[index] = frame.gameObject;
        }
        golds[index].SetActive(on);
    }

    // A flat block; x and y from the parent's top left corner, y downwards.
    static RectTransform Block(string name, Transform parent, Color color, float x, float y, float width, float height)
    {
        var made = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)made.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        var image = made.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    public void Refresh(ItemSlots model, int index) => Refresh(index, model.GetItem(index), model.GetCount(index));

    public void RefreshAll(ItemSlots model)
    {
        for (int i = 0; i < Math.Min(Count, model.Count); i++)
            Refresh(model, i);
    }
}
