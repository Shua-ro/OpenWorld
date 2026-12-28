using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The 5-slot hotbar and the potion slots beside it: picking items up, choosing a slot, dropping, drinking potions,
/// and moving items between them and the bag. The slots are the same in both control modes, only their keys differ:
/// WASD 1-5 and Q for the first potion there is, Mouse Q W E R T (a potion there is drunk) and 1, 2 for the potion slots.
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
    [Tooltip("As many potion slots as it has children. Each needs a key in KeyBinds and GameInput.PotionSlot.")]
    public Transform potionRow;

    [Header("Other slot panels")]
    public InventoryManager inventoryManager;

    public ItemSlots Slots { get; private set; }
    /// <summary>Only for potions. Those he picks up go here first.</summary>
    public ItemSlots PotionSlots { get; private set; }

    const float PotionCooldown = 1f;
    static readonly Color32 PotionHintColor = new Color32(255, 216, 61, 255);
    static readonly Color32 HealColor = new Color32(150, 240, 130, 255);
    static readonly Color32 RefusedColor = new Color32(220, 220, 225, 255);

    SlotGridView view, potionView;
    TMP_Text potionHint; // WASD: the "Q" on the first slot holding a potion
    TMP_Text[] slotKeys, potionKeys;
    int keyVersion;      // the player's keys the labels show
    float potionReady;

    /// <summary>He drank this one.</summary>
    public event System.Action<Item> Drunk;

    void Awake()
    {
        Instance = this;
        Slots = new ItemSlots(slotRow.childCount, inventoryManager.maxStack);
        PotionSlots = new ItemSlots(potionRow != null ? potionRow.childCount : 0, inventoryManager.maxStack);
        if (potionRow == null) Debug.LogError("[Hotbar] No potion slots: run Tools > OpenWorld > Build Controls HUD.", this);
    }

    void Start()
    {
        view = new SlotGridView(SlotGridView.ChildrenOf(slotRow), OnSlotClicked, slotIcons, inventoryManager.Hand);
        potionView = new SlotGridView(SlotGridView.ChildrenOf(potionRow), OnPotionClicked, hand: inventoryManager.Hand);
        MakePotionHint();
        gameObject.AddComponent<TomeCooldowns>().Begin(this);
        Slots.SlotChanged += index => { view.Refresh(Slots, index); ShowPotionHint(); };
        view.RefreshAll(Slots);
        PotionSlots.SlotChanged += index => { potionView.Refresh(PotionSlots, index); ShowPotionHint(); };
        potionView.RefreshAll(PotionSlots);
        slotKeys = KeysOf(slotRow);
        potionKeys = KeysOf(potionRow);
        ShowKeys();

        Select(Mathf.Clamp(currentSelected, 0, Slots.Count - 1));
    }

    static TMP_Text[] KeysOf(Transform row)
    {
        var keys = new TMP_Text[row != null ? row.childCount : 0];
        for (int i = 0; i < keys.Length; i++) keys[i] = row.GetChild(i).Find("key")?.GetComponent<TMP_Text>();
        return keys;
    }

    // The player's own keys, in the corners of the slots.
    void ShowKeys()
    {
        keyVersion = KeyBinds.Version;
        for (int i = 0; i < slotKeys.Length; i++) if (slotKeys[i] != null) slotKeys[i].text = GameInput.ShortName(GameInput.HotbarKey(i));
        for (int i = 0; i < potionKeys.Length; i++) if (potionKeys[i] != null) potionKeys[i].text = GameInput.ShortPotionName(i);
        ShowPotionHint();
    }

    void Update()
    {
        if (keyVersion != KeyBinds.Version) ShowKeys();
        if (RespawnManager.IsDying || GameMenu.IsOpen || WorldMapScreen.IsOpen || Prologue.Playing || StoryScene.HandsOff) return;

        int pressed = GameInput.HotbarSlotPressed;
        if (pressed >= 0 && pressed < Slots.Count && pressed != currentSelected)
        {
            Select(pressed);
            Sfx.Play(Sound.MenuMove);
        }

        bool hidden = TradeWindow.IsOpen || SkillTreeScreen.Instance != null && SkillTreeScreen.Instance.IsOpen;
        if (GameInput.DropItemPressed && !hidden && !Zones.Travelling)
            DropOne(currentSelected);

        if (GamePause.IsPaused || Zones.Travelling) return;
        if (GameInput.DrinkPotionPressed) DrinkPotion();
        for (int i = 0; i < PotionSlots.Count; i++) if (GameInput.PotionSlotPressed(i)) DrinkFrom(PotionSlots, i);
        if (!GameSettings.MouseMode) return; // there a number only chooses
        for (int i = 0; i < Slots.Count; i++) if (IsPotion(Slots, i) && GameInput.HotbarSlotDown(i)) DrinkFrom(Slots, i);
    }

    static bool IsPotion(ItemSlots slots, int slot) => !slots.IsEmpty(slot) && slots.GetItem(slot).heals > 0f;

    /// <summary>Drinks the first potion found: potion slots, then the hotbar, then the bag.</summary>
    void DrinkPotion()
    {
        foreach (var from in new[] { PotionSlots, Slots, inventoryManager.Slots })
        {
            int slot = FindPotion(from);
            if (slot < 0) continue;
            DrinkFrom(from, slot);
            return;
        }
        DrinkFrom(Slots, -1);
    }

    /// <summary>Drinks the potion in this slot, or says why not.</summary>
    void DrinkFrom(ItemSlots from, int slot)
    {
        if (Time.time < potionReady) return;
        var player = Player.Instance;
        if (player == null || player.Health == null || player.Health.IsDead) return;
        potionReady = Time.time + PotionCooldown;

        Vector3 above = player.transform.position + new Vector3(0f, 1.1f);
        if (slot < 0 || !IsPotion(from, slot)) { Refuse(above, FindPotion(inventoryManager.Slots) >= 0 ? "Potions are in your bag" : "No potions"); return; }

        Health health = player.Health;
        float before = health.CurrentHealth;
        if (before >= health.maxHealth) { Refuse(above, "Life is full"); return; }

        health.Heal(from.GetItem(slot).heals);
        Item drunk = from.RemoveOne(slot); // not inside the ?. below: with nobody listening it would not happen
        Drunk?.Invoke(drunk);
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
            if (IsPotion(slots, i)) return i;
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
        // Where the next one comes from. In Mouse mode every slot has a key of its own.
        potionHint.text = GameInput.ShortName(GameKey.Potion);
        int first = FindPotion(PotionSlots), slot = first >= 0 ? first : FindPotion(Slots);
        potionHint.gameObject.SetActive(slot >= 0 && potionHint.text != "");
        if (slot < 0) return;
        potionHint.transform.SetParent((first >= 0 ? potionRow : slotRow).GetChild(slot), false);
        potionHint.transform.SetAsLastSibling(); // over the icon
    }

    /// <summary>
    /// Adds items to the hotbar, potions to the potion slots first. If they don't all fit, they go to the bag instead
    /// (unless allowOverflowToInventory is false).
    /// No potion limit here on purpose: loading a save and moving stacks between panels
    /// use it and must never refuse or lose potions. Ask TooManyPotions before a pickup.
    /// </summary>
    public bool AddItem(Item item, int amount = 1, bool allowOverflowToInventory = true)
    {
        if (item != null && item.heals > 0f && PotionSlots.TryAdd(item, amount)) return true;
        if (Slots.TryAdd(item, amount)) return true;

        return allowOverflowToInventory && inventoryManager.AddItem(item, amount);
    }

    /// <summary>True if picking these up would take the player over MaxPotions.</summary>
    public bool TooManyPotions(Item item, int amount = 1) => item != null && item.heals > 0f && amount > PotionsLeft;

    /// <summary>How many more potions he may carry.</summary>
    public int PotionsLeft
    {
        get
        {
            int carried = CountPotions(Slots) + CountPotions(PotionSlots) + CountPotions(inventoryManager.Slots);
            HeldItem hand = inventoryManager.Hand;
            if (hand != null && !hand.IsEmpty && hand.Item.heals > 0f) carried += hand.Count;
            return Mathf.Max(0, MaxPotions - carried);
        }
    }

    static int CountPotions(ItemSlots slots)
    {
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

    // With the bag closed a click drinks it.
    void OnPotionClicked(int index)
    {
        if (UnityEngine.EventSystems.EventSystem.current is { } events) events.SetSelectedGameObject(null); // or Space would click it again
        var hand = inventoryManager.Hand;
        if (!inventoryManager.IsOpen) { if (!GamePause.IsPaused && !Zones.Travelling && !StoryScene.HandsOff) DrinkFrom(PotionSlots, index); }
        else if (GameInput.MoveStackModifier) PotionSlots.MoveStackTo(index, inventoryManager.AddItem);
        else if (!hand.IsEmpty && hand.Item.heals <= 0f) Sfx.Play(Sound.Refused);
        else PotionSlots.ClickWithHand(index, hand);
    }

    void OnSlotClicked(int index)
    {
        Select(index);
        if (TradeWindow.IsOpen) { TradeWindow.Instance.ChooseHotbar(index); return; }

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
