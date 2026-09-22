using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public Transform slotRow;
    public Image heldIcon;


    [System.NonSerialized] public Item heldItem;

    public HotbarManager hotbarManager;
    public Transform playerLocation;
    public PlayerMovement playerMovement;
    public float dropDistance = 1.5f;
    public Button closeButton;
    public GameObject inventoryMain;
    private Image[] slotIcons;
    private Item[] slotItems;

    void Start()
    {
        heldItem = null;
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
                Debug.LogError(slot.name + " has no child named exactly 'slot_icon'");
                continue;
            }
            slotIcons[i] = iconTransform.GetComponent<Image>();

            int index = i;
            slot.GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(index));
            RefreshSlot(i); // if it's empty then it's hidden
        }

        closeButton.onClick.AddListener(() => CloseInventory());   // once, outside the loop

        inventoryMain.SetActive(false); // start closed
    }

    void Update()
    {
        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (inventoryMain.activeSelf && heldItem != null)
            {
                if (AddItem(heldItem)) // put the item back if held and closed
                {
                    heldItem = null;
                    RefreshHeld();
                }
            }
            inventoryMain.SetActive(!inventoryMain.activeSelf);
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

    // this just swaps the items in the inventory
    void OnSlotClicked(int index)
    {
        // ctrl + click moves the item to the hotbar
        if (Keyboard.current.ctrlKey.isPressed)
        {
            if (slotItems[index] == null) return;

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
            return;
        }

        Item temp = slotItems[index];
        slotItems[index] = heldItem;
        heldItem = temp;


        RefreshSlot(index);
        RefreshHeld();
    }

    public void RefreshHeld()
    {
        heldIcon.gameObject.SetActive(heldItem != null);   // show when holding, hide when hand is empty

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
        slotIcons[i].color = new Color(1f, 1f, 1f, 1f);
    }

    void CloseInventory()
    {
        inventoryMain.SetActive(false);
    }
}