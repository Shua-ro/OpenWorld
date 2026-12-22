using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows a small box with an item's name, type and stats when the mouse rests on
/// any slot (bag, hotbar, equipment, crafting). Weapons compare their damage to
/// the equipped weapon; potions say what they restore. Works for every slot drawn by SlotGridView, no wiring needed.
/// </summary>
public class ItemTooltip : MonoBehaviour
{
    public RectTransform box;
    public TMP_Text nameText;
    public TMP_Text typeText;
    public TMP_Text statText;
    public TMP_Text compareText;
    [Tooltip("Seconds the mouse must rest on a slot before the tooltip shows.")]
    public float delay = 0.15f;
    public Vector2 offset = new Vector2(14f, -14f);

    public Color better = new Color32(70, 140, 60, 255);
    public Color worse = new Color32(170, 60, 60, 255);
    public Color same = new Color32(150, 128, 110, 255);

    readonly List<RaycastResult> hits = new List<RaycastResult>();
    PointerEventData pointer;
    Item hovered;
    float hoverTime;

    void Start() => box.gameObject.SetActive(false);

    void Update()
    {
        Item item = ItemUnderPointer();
        bool holding = InventoryManager.Instance != null && !InventoryManager.Instance.Hand.IsEmpty;
        if (item == null || holding)
        {
            hovered = null;
            box.gameObject.SetActive(false);
            return;
        }

        if (item != hovered)
        {
            hovered = item;
            hoverTime = 0f;
            Fill(item);
        }

        hoverTime += Time.unscaledDeltaTime;
        if (hoverTime < delay) return;

        box.gameObject.SetActive(true);
        Place();
    }

    Item ItemUnderPointer()
    {
        if (EventSystem.current == null) return null;
        pointer ??= new PointerEventData(EventSystem.current);
        pointer.position = GameInput.PointerPosition;
        hits.Clear();
        EventSystem.current.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            if (hit.gameObject.transform.IsChildOf(box)) continue;
            Item item = SlotGridView.ItemShownAt(hit.gameObject.transform);
            if (item != null) return item;
        }
        return null;
    }

    void Fill(Item item)
    {
        nameText.text = item.itemName;
        typeText.text = item.equipSlot != EquipSlot.None ? item.equipSlot.ToString() : item.itemType;

        if (item.heals > 0f)
        {
            statText.text = $"Restores {item.heals} life";
            compareText.text = "Press Q to drink";
            compareText.color = same;
            return;
        }

        WeaponData weapon = ItemLookup.FindWeaponData(item.itemName);
        if (weapon == null)
        {
            statText.text = "";
            compareText.text = "";
            return;
        }

        statText.text = $"Damage {weapon.meleeAttack}";
        WeaponData equipped = PlayerCombatStats.Instance != null ? PlayerCombatStats.Instance.CurrentWeapon : null;
        if (equipped == null)
        {
            compareText.text = "";
            return;
        }

        int diff = weapon.meleeAttack - equipped.meleeAttack;
        compareText.text = diff > 0 ? $"+{diff} vs equipped" : diff < 0 ? $"{diff} vs equipped" : "same as equipped";
        compareText.color = diff > 0 ? better : diff < 0 ? worse : same;
    }

    /// <summary>Next to the mouse, flipped if it would leave the screen.</summary>
    void Place()
    {
        var canvas = box.GetComponentInParent<Canvas>().rootCanvas;
        var canvasRect = (RectTransform)canvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, GameInput.PointerPosition,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 local);

        Vector2 size = box.rect.size;
        Vector2 half = canvasRect.rect.size * 0.5f;
        Vector2 pos = local + offset; // box pivot is its top-left corner
        if (pos.x + size.x > half.x) pos.x = local.x - offset.x - size.x;
        if (pos.y - size.y < -half.y) pos.y = local.y - offset.y + size.y;
        box.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
    }
}
