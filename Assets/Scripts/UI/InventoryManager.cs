using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public GameObject inventoryPanel;   // the "Inventory" object under Canvas (shown/hidden with I)
    public Transform slotRow;           // the "SlotRow" object that holds slot_1 ... slot_16

    public HotbarManager hotbarManager; // we reuse its itemDatabase and slot list
    public Transform playerLocation;
    public PlayerMovement playerMovement;
    public float dropDistance = 1.5f;

    // Filled automatically in Start() from slotRow's children, so nothing to drag in
    private Image[] slotIcons;
    private Item[] slotItems;

    void Start()
    {
        int count = slotRow.childCount;
        slotIcons = new Image[count];
        slotItems = new Item[count];

        for (int i = 0; i < count; i++)
        {
            Transform slot = slotRow.GetChild(i);

            Transform iconTransform = slot.Find("slot_icon");
            if (iconTransform == null)
            {
                Debug.LogError(slot.name + " has no child named exactly 'Icon'");
                continue;
            }
            slotIcons[i] = iconTransform.GetComponent<Image>();

            // A for-loop reuses the same variable i, so every click handler would see the
            // FINAL value of i. Copying it into a new variable gives each handler its own.
            int index = i;
            slot.GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(index));

            RefreshSlot(i); // start with every icon hidden
        }

        inventoryPanel.SetActive(false); // start closed
    }

    void Update()
    {
        // tKey instead of iKey: first press shows the panel, second press hides it
        if (Keyboard.current.tKey.wasPressedThisFrame)
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);

    }

    // Returns true if the item fit, false if the inventory is full
    public bool AddItem(Item item)
    {
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (slotItems[i] == null)
            {
                slotItems[i] = item;
                RefreshSlot(i);
                return true;
            }
        }
        Debug.Log("Inventory is full");
        return false;
    }

    // Drops the item in slot 'index' into the world (not wired to any input yet)
    public void RemoveItem(int index)
    {
        if (slotItems[index] == null) return;

        // Look up the world prefab by name in the hotbar's table
        GameObject prefabToSpawn = null;
        foreach (var entry in hotbarManager.itemDatabase)
        {
            if (entry.itemName == slotItems[index].itemName)
            {
                prefabToSpawn = entry.prefab;
                break;
            }
        }

        // Bail out BEFORE clearing the slot, so a missing table entry doesn't delete the item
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

    // Clicking a slot sends its item to the hotbar (if the hotbar has room)
    void OnSlotClicked(int index)
    {
        if (slotItems[index] == null) return;

        // Same "is it empty" test the hotbar's own AddItem uses
        bool hotbarHasSpace = false;
        foreach (Image icon in hotbarManager.slotIcons)
        {
            if (icon.sprite == null)
            {
                hotbarHasSpace = true;
                break;
            }
        }
        if (!hotbarHasSpace) return;

        hotbarManager.AddItem(slotItems[index]);
        slotItems[index] = null;
        RefreshSlot(index);
    }

    // Makes one slot's icon match its data: item present -> show sprite, empty -> hide
    void RefreshSlot(int i)
    {
        bool hasItem = slotItems[i] != null;
        slotIcons[i].sprite = hasItem ? slotItems[i].icon : null;
        slotIcons[i].enabled = hasItem; // a disabled Image draws nothing (no white square)
    }
}
