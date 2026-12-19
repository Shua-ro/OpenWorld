using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The crafting grid's slots. For now it only holds items (no recipes yet);
/// it shares the cursor "hand" with the bag and hotbar.
/// </summary>
public class CraftingManager : MonoBehaviour
{
    [Header("Slots (all children of these rows, in order)")]
    public Transform[] slotRows;

    [Header("Other slot panels")]
    public InventoryManager inventoryManager;
    public HotbarManager hotbarManager;

    public ItemSlots Slots { get; private set; }

    SlotGridView view;
    List<Transform> slotTransforms;

    void Awake()
    {
        if (inventoryManager == null || slotRows == null || slotRows.Length == 0)
        {
            Debug.LogError("CraftingManager: assign the Inventory Manager and at least one slot row in the Inspector.", this);
            enabled = false;
            return;
        }

        slotTransforms = SlotGridView.ChildrenOf(slotRows);
        Slots = new ItemSlots(slotTransforms.Count, inventoryManager.maxStack);
    }

    void Start()
    {
        if (!enabled) return;

        view = new SlotGridView(slotTransforms, OnSlotClicked);
        Slots.SlotChanged += index => view.Refresh(Slots, index);
        view.RefreshAll(Slots);
    }

    public bool AddItem(Item item, int amount = 1)
    {
        if (Slots.TryAdd(item, amount)) return true;

        Debug.Log("Crafting grid is full");
        return false;
    }

    void OnSlotClicked(int index)
    {
        // Ctrl + click moves the whole stack to the bag.
        if (GameInput.MoveStackModifier)
        {
            Slots.MoveStackTo(index, inventoryManager.AddItem);
            return;
        }

        Slots.ClickWithHand(index, inventoryManager.Hand);
    }
}
