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
            if (hand != null) slot.gameObject.AddComponent<SlotDrag>().Begin(hand, () => Click(index, onClick));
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
            Sfx.Play(Sound.Click);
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

    public void Refresh(ItemSlots model, int index) => Refresh(index, model.GetItem(index), model.GetCount(index));

    public void RefreshAll(ItemSlots model)
    {
        for (int i = 0; i < Math.Min(Count, model.Count); i++)
            Refresh(model, i);
    }
}
