using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The backpack: its slots, opening/closing the inventory window (B for the bag, C for stats; K opens the skill tree instead),
/// and the item held on the mouse cursor, which all slot panels share.
/// </summary>
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Slots")]
    public Transform slotRow;
    public int maxStack = 32;

    [Header("Item on the cursor")]
    public Image heldIcon;

    [Header("Panels (opened and closed together)")]
    public GameObject inventoryMain;
    public GameObject craftingMain;
    public GameObject bgTransparent;
    public Button closeButton;

    [Header("Other slot panels")]
    public HotbarManager hotbarManager;
    public BasicAttack basicAttack;

    public ItemSlots Slots { get; private set; }
    /// <summary>The stack currently picked up with the mouse (shared by every slot panel).</summary>
    public HeldItem Hand { get; private set; }
    public bool IsOpen { get; private set; }

    SlotGridView view;

    void Awake()
    {
        Instance = this;
        Slots = new ItemSlots(slotRow.childCount, maxStack);
        Hand = new HeldItem();
        if (basicAttack != null) basicAttack.Begin();
        else Debug.LogError("[Inventory] No basic attack spot: run Tools > OpenWorld > Build Controls HUD.", this);
    }

    void Start()
    {
        view = new SlotGridView(SlotGridView.ChildrenOf(slotRow), OnSlotClicked, hand: Hand);
        view.RightClicked = index => TakeSupportOut(Slots, index);
        Slots.SlotChanged += index => view.Refresh(Slots, index);
        view.RefreshAll(Slots);

        Hand.Changed += RefreshHeldIcon;
        RefreshHeldIcon();

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseInventory);
        if (bgTransparent != null) bgTransparent.AddComponent<DropOutside>();

        SetOpen(false);
    }

    void Update()
    {
        if (RespawnManager.IsDying || Zones.Travelling || GameMenu.IsOpen || WorldMapScreen.IsOpen || GuildMapScreen.IsOpen || StoryScene.HandsOff) return;

        bool talking = DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen;
        if (TradeWindow.IsOpen)
        {
            if (GameInput.ToggleInventoryPressed) TradeWindow.Instance.Close(); // it shows the bag: the same key closes it
        }
        else if (!talking)
        {
            var tree = SkillTreeScreen.Instance;
            if (GameInput.ToggleInventoryPressed) { if (tree != null) tree.Close(); ToggleBag(); }
            else if (GameInput.ToggleStatsPressed) { if (tree != null) tree.Close(); TogglePage(InventoryTabs.Stats); }
            else if (GameInput.ToggleQuestsPressed) { if (tree != null) tree.Close(); TogglePage(InventoryTabs.Quests); }
            else if (GameInput.ToggleSkillsPressed && tree != null)
            {
                if (tree.IsOpen) tree.Close();
                else { if (IsOpen) SetOpen(false); tree.Show(); }
            }
        }

        if (!Hand.IsEmpty && heldIcon != null)
            heldIcon.transform.position = GameInput.PointerPosition;
    }

    public bool AddItem(Item item, int amount = 1)
    {
        if (Slots.TryAdd(item, amount)) return true;

        Debug.Log("Inventory is full");
        return false;
    }

    // Also wired to the close button(s) in the UI scene: keep this name.
    public void CloseInventory() => SetOpen(false);

    public void OpenInventory() => SetOpen(true);

    InventoryTabs Tabs => inventoryMain != null ? inventoryMain.GetComponent<InventoryTabs>() : null;

    void ToggleBag()
    {
        SetOpen(!IsOpen);
        var tabs = Tabs;
        if (IsOpen && tabs != null) tabs.Show(InventoryTabs.Bag);
    }

    // C and J: open on that page, switch to it, or close if already there.
    void TogglePage(int page)
    {
        var tabs = Tabs;
        if (tabs == null) return;
        if (IsOpen && tabs.Current == page) { SetOpen(false); return; }
        if (!IsOpen) SetOpen(true); // first: the window sets itself up when first shown
        tabs.Show(page);
    }

    /// <summary>Opens or closes the inventory and crafting panels together, so they can't get out of step.</summary>
    void SetOpen(bool open)
    {
        if (!open)
        {
            ReturnHeldItem();
            if (PlayerStats.Instance != null) PlayerStats.Instance.KeepChoices();
        }

        if (open != IsOpen) Sfx.Play(open ? Sound.WindowOpen : Sound.WindowClose);
        IsOpen = open;
        if (open) GamePause.Request(this); else GamePause.Release(this); // the world stops while the bag is open
        if (inventoryMain != null) inventoryMain.SetActive(open);
        if (craftingMain != null) craftingMain.SetActive(open);
        if (bgTransparent != null) bgTransparent.SetActive(open);
    }

    /// <summary>Put whatever is on the cursor back into the bag when closing. Full: a tome to the hotbar, potions to their slots, else at the hero's feet.</summary>
    void ReturnHeldItem()
    {
        if (Hand == null || Hand.IsEmpty) return;

        if (Slots.TryAdd(Hand.Item, Hand.Count) ||
            (hotbarManager != null && hotbarManager.TakeFromBag(Hand.Item, Hand.Count)))
        {
            Hand.Clear();
            return;
        }
        DropHeldItem();
    }

    /// <summary>The whole stack on the mouse falls at the hero's feet. False if it can't: then it stays on the mouse.</summary>
    public bool DropHeldItem()
    {
        if (Hand.IsEmpty || Player.Instance == null || Zones.Current == null || Zones.Travelling) return false;
        if (!ItemDropper.DropAtFeet(Hand.Item, Hand.Count)) return false;
        Hand.Clear();
        return true;
    }

    void OnSlotClicked(int index)
    {
        // Ctrl + click: a tome to the hotbar, potions to the potion slots.
        if (GameInput.MoveStackModifier)
        {
            if (hotbarManager != null && !Slots.IsEmpty(index) && !Slots.MoveStackTo(index, hotbarManager.TakeFromBag)) Sfx.Play(Sound.Refused);
            return;
        }

        if (!Slots.ClickWithHand(index, Hand)) Sfx.Play(Sound.Refused);
    }

    /// <summary>Right click on a skill tome (bag, bar, Basic attack spot): its support tome goes back to the bag.</summary>
    public void TakeSupportOut(ItemSlots from, int index)
    {
        if (!IsOpen || TradeWindow.IsOpen || !Hand.IsEmpty || !Support.In(from.GetItem(index)).Any()) return;
        Sfx.Play(Support.TakeOut(from, index, Slots) ? Sound.Page : Sound.Refused);
    }

    void RefreshHeldIcon()
    {
        if (heldIcon == null) return;

        heldIcon.gameObject.SetActive(!Hand.IsEmpty);
        if (!Hand.IsEmpty && heldIcon != null)
        {
            heldIcon.sprite = Hand.Item.icon;
            heldIcon.rectTransform.sizeDelta = Vector2.one * (Hand.Item.icon != null && Hand.Item.icon.rect.width == 36f ? 36f : 32f); // as in the slots
            heldIcon.transform.position = GameInput.PointerPosition;
        }
    }
}
