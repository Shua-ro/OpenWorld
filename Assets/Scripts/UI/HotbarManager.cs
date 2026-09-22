using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class HotbarManager : MonoBehaviour
{
    public Image[] slotIcons;
    /* [System.NonSerialized] public Item[] slotItems; */
    private Item[] slotItems;
    public int defaultSlotSelected = 0;
    public InventoryManager inventoryManager;

    public bool AddItem(Item item)
    {
        for (int i = 0; i < slotIcons.Length; i++)
        {
            if (slotIcons[i].sprite == null)
            {
                slotItems[i] = item;
                slotIcons[i].sprite = slotItems[i].icon;
                slotIcons[i].enabled = true;
                slotIcons[i].color = new Color(1f, 1f, 1f, 1f);
                return true;
            }
        }

        if (inventoryManager == null) return false;
        return inventoryManager.AddItem(item);
    }

    public Image[] slotItemHighlight;
    public int currentSelected;

    public Transform playerLocation;
    public PlayerMovement playerMovement;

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
        Vector3 dropPosition = playerLocation.position + (Vector3)(playerMovement.lastDirection * 1.5f);

        slotIcons[selected].sprite = null;
        slotIcons[selected].color = new Color(1f, 1f, 1f, 0f);
        slotItems[selected] = null;
        Instantiate(prefabToSpawn, dropPosition, Quaternion.identity);
    }
    public Transform slotRow;
    void Start()
    {
        slotItems = new Item[5];
        inventoryManager.heldIcon.gameObject.SetActive(false);
        inventoryManager.heldItem = null;
        selectedSlot(slotNumber);
        for (int i = 0; i < slotRow.childCount; i++)
        {
            Transform slot = slotRow.GetChild(i);
            int index = i;
            slot.GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(index));

        }
    }

    public GameObject itemPrefab;

    public int weaponDamage;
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
    }

    void OnSlotClicked(int index)
    {

        selectedSlot(index);
        slotNumber = index;
        if (Keyboard.current.ctrlKey.isPressed)
        {
            if (slotItems[index] == null)
                return;

            if (inventoryManager.AddItem(slotItems[index]))
            {
                slotItems[index] = null;
                slotIcons[index].sprite = null;
                slotIcons[index].color = new Color(1f, 1f, 1f, 0f);
            }
            return;
        }
        if (inventoryManager.inventoryMain.activeSelf)
        {

            Item temp = slotItems[index];
            slotItems[index] = inventoryManager.heldItem;
            inventoryManager.heldItem = temp;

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
    }

}
