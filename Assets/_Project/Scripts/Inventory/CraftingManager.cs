using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class CraftingManager : MonoBehaviour
{
    public Transform[] slotRows;
    public InventoryManager inventoryManager;
    public HotbarManager hotbarManager;
    private Transform playerLocation;
    private PlayerMovement playerMovement;
    public float dropDistance = 1.5f;
    private Image[] slotIcons;
    private Item[] slotItems;
    private int[] slotCounts;
    private TMP_Text[] slotCountTexts;

    void Start()
    {
        if (inventoryManager == null)
        {
            Debug.LogError("CraftingManager: InventoryManager reference not assigned!");
            enabled = false;
            return;
        }

        if (slotRows == null || slotRows.Length == 0)
        {
            Debug.LogError("CraftingManager: No slot rows assigned!");
            enabled = false;
            return;
        }

        // First, count total slots across all rows
        int totalSlots = 0;
        foreach (Transform row in slotRows)
        {
            if (row != null)
                totalSlots += row.childCount;
        }

        slotIcons = new Image[totalSlots];
        slotItems = new Item[totalSlots];
        slotCounts = new int[totalSlots];
        slotCountTexts = new TMP_Text[totalSlots];

        int slotIndex = 0;
        foreach (Transform row in slotRows)
        {
            if (row == null) continue;

            for (int i = 0; i < row.childCount; i++)
            {
                Transform slot = row.GetChild(i);
                Transform countTransform = slot.Find("slot_count");
                if (countTransform == null)
                {
                    Debug.LogError(slot.name + " has no child named exactly 'slot_count'");
                    continue;
                }
                slotCountTexts[slotIndex] = countTransform.GetComponent<TMP_Text>();
                Transform iconTransform = slot.Find("slot_icon");
                if (iconTransform == null)
                {
                    Debug.LogError(slot.name + " has no child named exactly 'slot_icon'");
                    continue;
                }
                slotIcons[slotIndex] = iconTransform.GetComponent<Image>();

                int index = slotIndex; // capture for listener
                Button btn = slot.GetComponent<Button>();
                if (btn == null)
                {
                    Debug.LogError(slot.name + " has no Button component");
                    continue;
                }
                btn.onClick.AddListener(() => OnSlotClicked(index));
                RefreshSlot(slotIndex); // if it's empty then it's hidden

                slotIndex++;
            }
        }
    }

    void Update()
    {
        if (inventoryManager.heldItem != null && inventoryManager.heldIcon != null)
            inventoryManager.heldIcon.transform.position = Mouse.current.position.ReadValue();
        else if (inventoryManager.heldItem != null && inventoryManager.heldIcon == null)
        {
            Debug.LogWarning("CraftingManager: InventoryManager's HeldIcon is not assigned. Please assign the Held Icon reference in the InventoryManager Inspector.");
        }
    }

    int RoomFor(Item item)
    {
        int room = 0;
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (slotItems[i] == null)
                room += inventoryManager.maxStack;                          // empty slot: a whole new stack
            else if (slotItems[i].itemName == item.itemName)
                room += inventoryManager.maxStack - slotCounts[i];          // space left in this stack
        }
        return room;
    }

    public bool AddItem(Item item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;     // refuse zero-count items

        if (RoomFor(item) < amount)
        {
            Debug.Log("Crafting is full");
            return false;               // nothing added
        }

        // 1) fill existing stacks that still have room
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (amount <= 0) break;
            if (slotItems[i] != null && slotItems[i].itemName == item.itemName && slotCounts[i] < inventoryManager.maxStack)
            {
                int add = Mathf.Min(inventoryManager.maxStack - slotCounts[i], amount);
                slotCounts[i] += add;
                amount -= add;
                RefreshSlot(i);
            }
        }

        // 2) leftover goes into empty slots
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (amount <= 0) break;
            if (slotItems[i] == null)
            {
                int add = Mathf.Min(inventoryManager.maxStack, amount);
                slotItems[i] = item;
                slotCounts[i] = add;
                amount -= add;
                RefreshSlot(i);
            }
        }
        return true;
    }

    // take index and drop it in the ground
    public void RemoveItem(int index)
    {
        if (slotItems[index] == null) return;

        GameObject prefabToSpawn = null;
        foreach (var entry in hotbarManager.itemDatabase)
        {
            if (entry.itemName == slotItems[index].itemName)
            {
                prefabToSpawn = entry.prefab;
                break;
            }
        }

        // If no set prefab then don't delete
        if (prefabToSpawn == null)
        {
            Debug.LogWarning("No prefab in itemDatabase for " + slotItems[index].itemName);
            return;
        }

        Vector3 dropPosition = playerLocation.position + (Vector3)(playerMovement.lastDirection * dropDistance);

        slotItems[index] = null;
        RefreshSlot(index);
        Instantiate(prefabToSpawn, dropPosition, Quaternion.identity);
    }

    void OnSlotClicked(int index)
    {
        // ctrl + click moves the whole stack to the inventory
        if (Keyboard.current.ctrlKey.isPressed)
        {
            if (slotItems[index] == null) return;

            if (!inventoryManager.HasEmptySlot()) return;

            // only clear this slot if the inventory actually accepted the items
            if (inventoryManager.AddItem(slotItems[index], slotCounts[index]))
            {
                slotItems[index] = null;
                slotCounts[index] = 0;
                RefreshSlot(index);
            }
            return;
        }

        // no ctrl: use inventoryManager's held item for picking up/placing
        if (inventoryManager.heldItem != null)
        {
            // Holding an item: try to place it into the slot
            if (slotItems[index] != null && slotItems[index].itemName == inventoryManager.heldItem.itemName)
            {
                // Same item: merge as much as fits
                int space = inventoryManager.maxStack - slotCounts[index];
                int moved = Mathf.Min(space, inventoryManager.heldCount);
                slotCounts[index] += moved;
                inventoryManager.heldCount -= moved;
                if (slotItems[index] == null)
                {
                    slotItems[index] = inventoryManager.heldItem;
                }
                if (inventoryManager.heldCount <= 0)
                {
                    inventoryManager.heldItem = null;
                    inventoryManager.heldCount = 0;
                }
            }
            else
            {
                // Different item or empty slot: swap
                Item temp = slotItems[index];
                slotItems[index] = inventoryManager.heldItem;
                inventoryManager.heldItem = temp;

                int tempCount = slotCounts[index];
                slotCounts[index] = inventoryManager.heldCount;
                inventoryManager.heldCount = tempCount;
            }
        }
        else
        {
            // Not holding anything: pick up from slot
            if (slotItems[index] != null)
            {
                inventoryManager.heldItem = slotItems[index];
                inventoryManager.heldCount = slotCounts[index];
                slotItems[index] = null;
                slotCounts[index] = 0;
            }
        }

        RefreshSlot(index);
        inventoryManager.RefreshHeld();
    }

    public void RefreshHeld()
    {
        if (inventoryManager.heldIcon == null)
        {
            Debug.LogWarning("CraftingManager: InventoryManager's HeldIcon is not assigned. Please assign the Held Icon reference in the InventoryManager Inspector.");
            return;
        }
        inventoryManager.heldIcon.gameObject.SetActive(inventoryManager.heldItem != null);   // show when holding, hide when hand is empty

        if (inventoryManager.heldItem != null)
        {
            inventoryManager.heldIcon.sprite = inventoryManager.heldItem.icon;
            inventoryManager.heldIcon.transform.position = Mouse.current.position.ReadValue();
        }
    }

    void RefreshSlot(int i)
    {
        bool hasItem = slotItems[i] != null;
        if (slotIcons[i] != null)
        {
            slotIcons[i].sprite = hasItem ? slotItems[i].icon : null;
            slotIcons[i].enabled = hasItem;
            slotIcons[i].color = new Color(1f, 1f, 1f, 1f);
        }
        if (slotCountTexts[i] != null)
        {
            slotCountTexts[i].text = (hasItem && slotCounts[i] >= 1) ? slotCounts[i].ToString() : "";
        }
    }
}