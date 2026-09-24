using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
public class HotbarManager : MonoBehaviour

{
    public static HotbarManager Instance;
    public Image[] slotIcons;
    /* [System.NonSerialized] public Item[] slotItems; */
    private Item[] slotItems;
    private int[] slotCounts;
    private TMP_Text[] slotCountTexts;
    public InventoryManager inventoryManager;
    public Transform slotRow;
    void Awake()
    {
        Instance = this;
    }
    void Start()
    {
        slotCounts = new int[5];
        slotCountTexts = new TMP_Text[5];
        inventoryManager.heldIcon.gameObject.SetActive(false);
        slotItems = new Item[5];
        inventoryManager.heldItem = null;
        selectedSlot(slotNumber);
        for (int i = 0; i < slotRow.childCount; i++)
        {
            Transform slot = slotRow.GetChild(i);
            slotCountTexts[i] = slot.Find("slot_count").GetComponent<TMP_Text>();
            int index = i;
            slot.GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(index));
            RefreshSlot(i);

        }
    }
    void Update()
    {
        if (Keyboard.current.digit1Key.isPressed) slotNumber = 0;
        if (Keyboard.current.digit2Key.isPressed) slotNumber = 1;
        if (Keyboard.current.digit3Key.isPressed) slotNumber = 2;
        if (Keyboard.current.digit4Key.isPressed) slotNumber = 3;
        if (Keyboard.current.digit5Key.isPressed) slotNumber = 4;

        if (Keyboard.current.gKey.wasPressedThisFrame)
        {

            RemoveItem(currentSelected);

        }
        if (inventoryManager.heldItem != null)
            inventoryManager.heldIcon.transform.position = Mouse.current.position.ReadValue();

    }
    void FixedUpdate()
    {
        selectedSlot(slotNumber);
        playerLocation = Player.Instance.transform;
    }
    public bool AddItem(Item item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        int max = inventoryManager.maxStack;

        int room = 0;
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (slotItems[i] == null) room += max;
            else if (slotItems[i].itemName == item.itemName) room += max - slotCounts[i];
        }

        if (room < amount)
            return inventoryManager.AddItem(item, amount);   // hotbar can't hold it all, use inventory

        // 1) fill existing stacks that still have room
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (amount <= 0) break;
            if (slotItems[i] != null && slotItems[i].itemName == item.itemName && slotCounts[i] < max)
            {
                int add = Mathf.Min(max - slotCounts[i], amount);
                slotCounts[i] += add;
                amount -= add;
                RefreshSlot(i);
            }
        }

        // 2) leftover goes into empty hotbar slots
        for (int i = 0; i < slotItems.Length; i++)
        {
            if (amount <= 0) break;
            if (slotItems[i] == null)
            {
                int add = Mathf.Min(max, amount);
                slotItems[i] = item;
                slotCounts[i] = add;
                amount -= add;
                RefreshSlot(i);
            }
        }
        return true;
    }

    public Image[] slotItemHighlight;
    public int currentSelected;

    public Transform playerLocation;


    [System.Serializable]
    public class ItemPrefabEntry
    {
        public string itemName;
        public string itemType;
        public GameObject prefab;
    }
    public ItemPrefabEntry[] itemDatabase;

    public void RemoveItem(int selected)
    {
        if (slotItems[selected] == null)
        {
            Debug.Log("its empty mate");
            return;
        }

        GameObject prefabToSpawn = null;
        foreach (ItemPrefabEntry entry in itemDatabase)
        {
            if (entry.itemName == slotItems[selected].itemName)
            {
                prefabToSpawn = entry.prefab;
                break;
            }
        }
        Vector3 dropPosition = playerLocation.position + (Vector3)(PlayerMovement.Instance.lastDirection * 1.5f);

        slotCounts[selected]--;
        if (slotCounts[selected] <= 0)
        {
            slotItems[selected] = null;
            slotCounts[selected] = 0;
        }
        RefreshSlot(selected);
        Instantiate(prefabToSpawn, dropPosition, Quaternion.identity);
    }



    private int slotNumber = 0;
    public void selectedSlot(int select)
    {
        for (int i = 0; i < slotItemHighlight.Length; i++)
        {
            Color c = slotItemHighlight[i].color;
            slotItemHighlight[i].color = new Color(c.r, c.b, c.g, 0f);
        }
        Color selected = slotItemHighlight[select].color;
        slotItemHighlight[select].color = new Color(selected.r, selected.g, selected.b, 1f);
        currentSelected = select;

    }



    void OnSlotClicked(int index)
    {
        selectedSlot(index);
        slotNumber = index;

        // ctrl + click moves the whole stack to the inventory
        if (Keyboard.current.ctrlKey.isPressed)
        {
            if (slotItems[index] == null)
                return;

            if (inventoryManager.AddItem(slotItems[index], slotCounts[index]))
            {
                slotItems[index] = null;
                slotCounts[index] = 0;
                RefreshSlot(index);
            }
            return;
        }

        if (inventoryManager.inventoryMain.activeSelf)
        {
            if (slotItems[index] != null && inventoryManager.heldItem != null
                && slotItems[index].itemName == inventoryManager.heldItem.itemName)
            {
                // same item: move as much as fits from hand into the slot
                int space = inventoryManager.maxStack - slotCounts[index];
                int moved = Mathf.Min(space, inventoryManager.heldCount);
                slotCounts[index] += moved;
                inventoryManager.heldCount -= moved;
                if (inventoryManager.heldCount <= 0)
                {
                    inventoryManager.heldItem = null;
                    inventoryManager.heldCount = 0;
                }
            }
            else
            {
                // different item, or one side is empty: swap
                Item temp = slotItems[index];
                slotItems[index] = inventoryManager.heldItem;
                inventoryManager.heldItem = temp;

                int tempCount = slotCounts[index];
                slotCounts[index] = inventoryManager.heldCount;
                inventoryManager.heldCount = tempCount;
            }

            RefreshSlot(index);
            inventoryManager.RefreshHeld();
        }
    }

    void RefreshSlot(int i)
    {
        bool hasItem = slotItems[i] != null;
        slotIcons[i].sprite = hasItem ? slotItems[i].icon : null;
        slotIcons[i].enabled = hasItem;
        if (hasItem)
        {
            slotIcons[i].color = new Color(1f, 1f, 1f, 1f);
        }
        slotCountTexts[i].text = (hasItem && slotCounts[i] >= 1) ? slotCounts[i].ToString() : "";
    }

}
