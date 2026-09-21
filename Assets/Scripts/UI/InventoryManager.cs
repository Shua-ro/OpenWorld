using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public GameObject inventoryPanel;
    public Transform slotRow;
    public Image heldIcon;
    private Item heldItem;
    public HotbarManager hotbarManager;
    public Transform playerLocation;
    public PlayerMovement playerMovement;
    public float dropDistance = 1.5f;


    private Image[] slotIcons;
    private Item[] slotItems;

    void Start()
    {
        heldIcon.gameObject.SetActive(false);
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


            int index = i;
            slot.GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(index));

            RefreshSlot(i); // if its empty then its hidden
        }

        inventoryPanel.SetActive(false); // start closed
    }

    void Update()
    {
        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (inventoryPanel.activeSelf && heldItem != null)
            {
                if (AddItem(heldItem)) // put the item back if held and closed
                {
                    heldItem = null;
                    RefreshHeld();
                }
            }
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
        }


        if (heldItem != null)
            heldIcon.transform.position = Mouse.current.position.ReadValue();
    }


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

        // If no set prefab then dont delete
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

    // this just swaps the items in the inventory
    void OnSlotClicked(int index)
    {
        Item temp = slotItems[index];
        slotItems[index] = heldItem;
        heldItem = temp;

        RefreshSlot(index);
        RefreshHeld();
    }
    void RefreshHeld()
    {
        // Hand has an item: show the icon. Hand empty: hide the whole object.
        heldIcon.gameObject.SetActive(heldItem != null);

        if (heldItem != null)
        {
            heldIcon.sprite = heldItem.icon;
            heldIcon.transform.position = Mouse.current.position.ReadValue();
        }
    }

    void RefreshSlot(int i)
    {
        bool hasItem = slotItems[i] != null;
        slotIcons[i].sprite = hasItem ? slotItems[i].icon : null;
        slotIcons[i].enabled = hasItem;
    }
}
