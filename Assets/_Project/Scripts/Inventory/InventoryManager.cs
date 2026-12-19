using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class InventoryManager : MonoBehaviour
{
    public Transform slotRow;
    public Image heldIcon;
    private TMP_Text[] slotCountTexts;

    [System.NonSerialized] public Item heldItem;
    [System.NonSerialized] public int heldCount;
    public int maxStack = 32;
    public HotbarManager hotbarManager;
    public Transform playerLocation;
    public PlayerMovement playerMovement;
    public float dropDistance = 1.5f;
    public Button closeButton;
    public GameObject inventoryMain;
    public GameObject craftingMain;
    public GameObject bgTransparent;
    private Image[] slotIcons;
    private Item[] slotItems;
    private int[] slotCounts;
    

    void Start()
    {

        heldItem = null;
        heldCount = 0;
        heldIcon.gameObject.SetActive(false);

        int count = slotRow.childCount;
        slotIcons = new Image[count];
        slotItems = new Item[count];
        slotCounts = new int[count];
        slotCountTexts = new TMP_Text[count];

        for (int i = 0; i < count; i++)
        {
            Transform slot = slotRow.GetChild(i);
            slotCountTexts[i] = slot.Find("slot_count").GetComponent<TMP_Text>();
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
        craftingMain.SetActive(false); // start closed
        bgTransparent.SetActive(false); // start closed
    }

    void Update()
    {

        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            if (inventoryMain.activeSelf && heldItem != null)
            {
                if (AddItem(heldItem, heldCount)) // put the item back if held and closed
                {
                    heldItem = null;
                    heldCount = 0;
                    RefreshHeld();
                }
            }
            inventoryMain.SetActive(!inventoryMain.activeSelf);
            craftingMain.SetActive(!craftingMain.activeSelf);
            bgTransparent.SetActive(!bgTransparent.activeSelf);
        }

        if (heldItem != null)
            heldIcon.transform.position = Mouse.current.position.ReadValue();
    }
    public int RoomFor(Item item)
    {
        int room = 0;
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (slotItems[i] == null)
                room += maxStack;                          // empty slot: a whole new stack
            else if (slotItems[i].itemName == item.itemName)
                room += maxStack - slotCounts[i];          // space left in this stack
        }
        return room;
    }

    public bool HasEmptySlot()
    {
        foreach (Item item in slotItems)
        {
            if (item == null) return true;
        }
        return false;
    }

    public bool AddItem(Item item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;     // refuse zero-count items

        if (RoomFor(item) < amount)
        {
            Debug.Log("Inventory is full");
            return false;               // nothing added
        }

        // 1) fill existing stacks that still have room
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (amount <= 0) break;
            if (slotItems[i] != null && slotItems[i].itemName == item.itemName && slotCounts[i] < maxStack)
            {
                int add = Mathf.Min(maxStack - slotCounts[i], amount);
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
                int add = Mathf.Min(maxStack, amount);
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

    // this just swaps the items in the inventory
    void OnSlotClicked(int index)
    {

        // ctrl + click moves the whole stack to the hotbar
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

            // only clear this slot if the hotbar actually accepted the items
            if (hotbarManager.AddItem(slotItems[index], slotCounts[index]))
            {
                slotItems[index] = null;
                slotCounts[index] = 0;
                RefreshSlot(index);
            }
            return;
        }

        if (slotItems[index] != null && heldItem != null && slotItems[index].itemName == heldItem.itemName)
        {
            // same item: move only what fits, keep the rest in hand
            int space = maxStack - slotCounts[index];
            int moved = Mathf.Min(space, heldCount);
            slotCounts[index] += moved;
            heldCount -= moved;
            if (heldCount <= 0)
            {
                heldItem = null;
                heldCount = 0;
            }
        }
        else
        {
            // different item, or one side is empty: swap
            Item temp = slotItems[index];
            slotItems[index] = heldItem;
            heldItem = temp;

            int tempCount = slotCounts[index];
            slotCounts[index] = heldCount;
            heldCount = tempCount;
        }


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

        slotCountTexts[i].text = (hasItem && slotCounts[i] >= 1) ? slotCounts[i].ToString() : "";
    }
    public GameObject crafting;
    public void CloseInventory()
    {
        craftingMain.SetActive(false);
        inventoryMain.SetActive(false);
        bgTransparent.SetActive(false);
    }
}