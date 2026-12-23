using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The 5-slot hotbar: picking items up, choosing a slot (1-5), dropping (G),
/// drinking a potion (Q), and moving items between the hotbar and the bag.
/// Also holds the Item Database list (item name -> world prefab).
/// </summary>
public class HotbarManager : MonoBehaviour
{
    public static HotbarManager Instance { get; private set; }

    public const int MaxPotions = 5;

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

    const float PotionCooldown = 1f;
    static readonly Color32 PotionHintColor = new Color32(255, 216, 61, 255);
    static readonly Color32 HealColor = new Color32(150, 240, 130, 255);
    static readonly Color32 RefusedColor = new Color32(220, 220, 225, 255);

    SlotGridView view;
    TMP_Text potionHint; // the "Q" on the first slot holding a potion
    float potionReady;

    void Awake()
    {
        Instance = this;
        Slots = new ItemSlots(slotRow.childCount, inventoryManager.maxStack);
    }

    void Start()
    {
        view = new SlotGridView(SlotGridView.ChildrenOf(slotRow), OnSlotClicked, slotIcons);
        MakePotionHint();
        Slots.SlotChanged += index => { view.Refresh(Slots, index); ShowPotionHint(); };
        view.RefreshAll(Slots);
        ShowPotionHint();

        Select(Mathf.Clamp(currentSelected, 0, Slots.Count - 1));
    }

    void Update()
    {
        if (RespawnManager.IsDying || GameMenu.IsOpen || WorldMapScreen.IsOpen || Prologue.Playing || ClearingScene.Running) return;

        int pressed = GameInput.HotbarSlotPressed;
        if (pressed >= 0 && pressed < Slots.Count && pressed != currentSelected)
        {
            Select(pressed);
            Sfx.Play(Sound.MenuMove);
        }

        bool hidden = SkillTreeScreen.Instance != null && SkillTreeScreen.Instance.IsOpen;
        if (GameInput.DropItemPressed && !hidden && !Zones.Travelling)
            DropOne(currentSelected);

        if (GameInput.DrinkPotionPressed && !GamePause.IsPaused && !Zones.Travelling)
            DrinkPotion();
    }

    /// <summary>Drinks the first potion found: hotbar first, then the bag.</summary>
    void DrinkPotion()
    {
        if (Time.time < potionReady) return;
        var player = Player.Instance;
        if (player == null || player.Health == null || player.Health.IsDead) return;
        potionReady = Time.time + PotionCooldown;

        Vector3 above = player.transform.position + new Vector3(0f, 1.1f);
        ItemSlots from = Slots;
        int slot = FindPotion(from);
        if (slot < 0)
        {
            from = inventoryManager.Slots;
            slot = FindPotion(from);
        }
        if (slot < 0) { Refuse(above, "No potions"); return; }

        Health health = player.Health;
        float before = health.CurrentHealth;
        if (before >= health.maxHealth) { Refuse(above, "Life is full"); return; }

        health.Heal(from.GetItem(slot).heals);
        from.RemoveOne(slot);
        FloatingText.Show(above, "+" + Mathf.RoundToInt(health.CurrentHealth - before), HealColor);
        Sfx.Play(Sound.Potion);
    }

    static void Refuse(Vector3 above, string why)
    {
        FloatingText.Show(above, why, RefusedColor);
        Sfx.Play(Sound.Refused);
    }

    static int FindPotion(ItemSlots slots)
    {
        for (int i = 0; i < slots.Count; i++)
            if (!slots.IsEmpty(i) && slots.GetItem(i).heals > 0f) return i;
        return -1;
    }

    // A copy of the first slot's number label, mirrored to the top right.
    void MakePotionHint()
    {
        if (slotRow.childCount == 0) return;
        Transform key = slotRow.GetChild(0).Find("key");
        if (key == null || !key.TryGetComponent(out TMP_Text label)) return;

        potionHint = Instantiate(label, key.parent);
        potionHint.name = "potion_key";
        potionHint.text = "Q";
        potionHint.color = PotionHintColor;
        potionHint.alignment = TextAlignmentOptions.TopRight;
        potionHint.raycastTarget = false;
        RectTransform r = potionHint.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
        Vector2 at = ((RectTransform)key).anchoredPosition;
        r.anchoredPosition = new Vector2(-at.x, at.y);
        potionHint.gameObject.SetActive(false);
    }

    void ShowPotionHint()
    {
        if (potionHint == null) return;
        int slot = FindPotion(Slots);
        potionHint.gameObject.SetActive(slot >= 0);
        if (slot < 0) return;
        potionHint.transform.SetParent(slotRow.GetChild(slot), false);
        potionHint.transform.SetAsLastSibling(); // over the icon
    }

    /// <summary>
    /// Adds items to the hotbar. If they don't all fit, they go to the bag instead
    /// (unless allowOverflowToInventory is false).
    /// No potion limit here on purpose: loading a save and moving stacks between panels
    /// use it and must never refuse or lose potions. Ask TooManyPotions before a pickup.
    /// </summary>
    public bool AddItem(Item item, int amount = 1, bool allowOverflowToInventory = true)
    {
        if (Slots.TryAdd(item, amount)) return true;

        return allowOverflowToInventory && inventoryManager.AddItem(item, amount);
    }

    /// <summary>True if picking these up would take the player over MaxPotions.</summary>
    public bool TooManyPotions(Item item, int amount = 1)
    {
        if (item == null || item.heals <= 0f) return false;

        var crafting = FindAnyObjectByType<CraftingManager>(FindObjectsInactive.Include);
        int carried = CountPotions(Slots) + CountPotions(inventoryManager.Slots)
                    + CountPotions(crafting != null ? crafting.Slots : null);
        HeldItem hand = inventoryManager.Hand;
        if (hand != null && !hand.IsEmpty && hand.Item.heals > 0f) carried += hand.Count;
        return carried + amount > MaxPotions;
    }

    static int CountPotions(ItemSlots slots)
    {
        if (slots == null) return 0;
        int count = 0;
        for (int i = 0; i < slots.Count; i++)
            if (!slots.IsEmpty(i) && slots.GetItem(i).heals > 0f) count += slots.GetCount(i);
        return count;
    }

    /// <summary>Drops one item from a slot into the world in front of the player.</summary>
    public void DropOne(int index)
    {
        Item item = Slots.GetItem(index);
        if (item == null) return;

        if (!ItemDropper.DropInFrontOfPlayer(item)) return;
        Slots.RemoveOne(index);
        Sfx.Play(Sound.Click);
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
