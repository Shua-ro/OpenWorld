using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The 5-slot hotbar: picking items up, choosing a slot (1-5), dropping (G),
/// and moving items between the hotbar and the bag.
/// Also holds the Item Database list (item name -> world prefab).
/// </summary>
public class HotbarManager : MonoBehaviour
{
    public static HotbarManager Instance { get; private set; }

    [Header("Slots")]
    public Transform slotRow;
    public Image[] slotIcons;
    public Image[] slotItemHighlight;
    public int currentSelected;

    [Header("Other slot panels")]
    public InventoryManager inventoryManager;

    [System.Serializable]
    public class ItemPrefabEntry
    {
        public string itemName;
        public string itemType;
        public GameObject prefab;
    }

    [Header("Item Database (name -> prefab dropped in the world)")]
    public ItemPrefabEntry[] itemDatabase;

    public ItemSlots Slots { get; private set; }

    SlotGridView view;

    void Awake()
    {
        Instance = this;
        Slots = new ItemSlots(slotRow.childCount, inventoryManager.maxStack);
    }

    void Start()
    {
        view = new SlotGridView(SlotGridView.ChildrenOf(slotRow), OnSlotClicked, slotIcons);
        Slots.SlotChanged += index => view.Refresh(Slots, index);
        view.RefreshAll(Slots);

        Select(Mathf.Clamp(currentSelected, 0, Slots.Count - 1));
    }

    void Update()
    {
        if (RespawnManager.IsDying || GameMenu.IsOpen) return;

        int pressed = GameInput.HotbarSlotPressed;
        if (pressed >= 0 && pressed < Slots.Count && pressed != currentSelected)
            Select(pressed);

        bool hidden = SkillTreeScreen.Instance != null && SkillTreeScreen.Instance.IsOpen;
        if (GameInput.DropItemPressed && !hidden && !Zones.Travelling)
            DropOne(currentSelected);
    }

    /// <summary>
    /// Adds items to the hotbar. If they don't all fit, they go to the bag instead
    /// (unless allowOverflowToInventory is false).
    /// </summary>
    public bool AddItem(Item item, int amount = 1, bool allowOverflowToInventory = true)
    {
        if (Slots.TryAdd(item, amount)) return true;

        return allowOverflowToInventory && inventoryManager.AddItem(item, amount);
    }

    /// <summary>Drops one item from a slot into the world in front of the player.</summary>
    public void DropOne(int index)
    {
        Item item = Slots.GetItem(index);
        if (item == null) return;

        if (ItemDropper.DropInFrontOfPlayer(item))
            Slots.RemoveOne(index);
    }

    public void Select(int index)
    {
        for (int i = 0; i < slotItemHighlight.Length; i++)
            SetAlpha(slotItemHighlight[i], i == index ? 1f : 0f);

        currentSelected = index;
    }

    static void SetAlpha(Image image, float alpha)
    {
        Color c = image.color;
        image.color = new Color(c.r, c.g, c.b, alpha);
    }

    void OnSlotClicked(int index)
    {
        Select(index);

        // Ctrl + click moves the whole stack to the bag.
        if (GameInput.MoveStackModifier)
        {
            Slots.MoveStackTo(index, inventoryManager.AddItem);
            return;
        }

        // Normal click only moves items while the bag is open.
        if (inventoryManager.IsOpen)
            Slots.ClickWithHand(index, inventoryManager.Hand);
    }
}
