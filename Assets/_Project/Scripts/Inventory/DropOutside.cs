using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The dark area around the open bag window: a click on it with something on the mouse drops that on the ground.
/// InventoryManager puts it on its background. Dragging out of the window: <see cref="SlotDrag"/>.
/// </summary>
public class DropOutside : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && !AtSlots(e.position)) InventoryManager.Instance.DropHeldItem();
    }

    /// <summary>On the hotbar or the potion slots, also in the small gaps between them: nobody means to throw it away there.</summary>
    public static bool AtSlots(Vector2 screen)
    {
        var hotbar = HotbarManager.Instance;
        return hotbar != null && (Within(hotbar.slotRow, screen) || Within(hotbar.potionRow, screen));
    }

    static bool Within(Transform row, Vector2 screen)
    {
        if (row == null || row.childCount == 0) return false;
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        var corners = new Vector3[4];
        foreach (RectTransform slot in row)
        {
            slot.GetWorldCorners(corners); // the canvas lies on the screen: these are pixels
            min = Vector2.Min(min, corners[0]);
            max = Vector2.Max(max, corners[2]);
        }
        const float Edge = 6f;
        return screen.x > min.x - Edge && screen.y > min.y - Edge && screen.x < max.x + Edge && screen.y < max.y + Edge;
    }
}
