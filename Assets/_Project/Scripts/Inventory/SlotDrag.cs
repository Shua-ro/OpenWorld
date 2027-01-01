using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Dragging from slot to slot: the button goes down on one, up on another. Each half is the same as a click there, so what may go where is only
/// decided in one place. Let go outside the window it falls on the ground (<see cref="DropOutside"/>), anywhere else it goes back.
/// <see cref="SlotGridView"/> puts it on its slots.
/// </summary>
public class SlotDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    HeldItem hand;
    Action click, rightClick;
    bool dragging;

    public void Begin(HeldItem held, Action onClick, Action onRight) => (hand, click, rightClick) = (held, onClick, onRight);

    // The Button only hears the left one.
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Right) rightClick();
    }

    static bool BagIsOpen => InventoryManager.Instance != null && InventoryManager.Instance.IsOpen;

    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || !BagIsOpen || !hand.IsEmpty || GameInput.MoveStackModifier) return;
        click();
        dragging = !hand.IsEmpty;
        if (dragging) e.eligibleForClick = false; // letting go is a drop, not a click
    }

    public void OnDrag(PointerEventData e) { } // InventoryManager moves the picture. Unity wants this one to be there

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) return;
        dragging = false;
        if (hand.IsEmpty || !BagIsOpen) return; // the window was closed meanwhile: it is back in the bag
        var under = new List<RaycastResult>();
        EventSystem.current.RaycastAll(e, under);
        SlotDrag to = under.Count > 0 ? under[0].gameObject.GetComponentInParent<SlotDrag>() : null;
        if (to != null && to != this)
        {
            to.click();
            if (hand.IsEmpty) return;
            // It doesn't go there, or something lay there: that comes here. If it doesn't go here, it stays on the mouse.
        }
        else if (under.Count > 0 && under[0].gameObject.TryGetComponent(out DropOutside _) && !DropOutside.AtSlots(e.position))
        {
            InventoryManager.Instance.DropHeldItem(); // if it can't, it stays on the mouse
            return;
        }
        click();
    }
}
