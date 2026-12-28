using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Elda's trade window, laid out like the merchants of Path of Exile: her wares on the left, his real bag on the right, and between them
/// what was clicked, how many, and the total. Stacks in the hotbar can be sold too. What things cost is in <see cref="Trade"/>.
/// Built by Tools > OpenWorld > Build Trade Window; <see cref="EldaMerchant"/> opens it.
/// </summary>
public class TradeWindow : MonoBehaviour
{
    public static TradeWindow Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    public GameObject panel;
    public Transform wares, bag;
    public Button close;

    [Header("The deal, in the middle")]
    public GameObject deal;
    public Image icon;
    public TMP_Text itemName, each, amount, total, note;
    public GameObject controls;
    public CraftScreen.FlatButton less, more, one, all, confirm;

    static readonly Color32 Ink = new(62, 46, 38, 255), Red = new(170, 60, 60, 255), Off = new(150, 136, 126, 255), Picked = new(232, 184, 88, 255),
        PriceColor = new(255, 216, 110, 255), GoldFace = new(228, 174, 81, 255), GoldStrip = new(184, 128, 52, 255), OffFace = new(176, 160, 146, 255), OffStrip = new(150, 134, 122, 255);

    enum Side { None, Wares, Bag, Hotbar }

    List<Item> stock;
    SlotGridView wareView, bagView;
    List<Transform> wareSlots, bagSlots;
    Side side;
    int slot, count;
    bool open;
    int openedFrame;

    static ItemSlots Bag => InventoryManager.Instance.Slots;
    static ItemSlots Hotbar => HotbarManager.Instance.Slots;
    ItemSlots From => side == Side.Bag ? Bag : Hotbar;
    Item Chosen => side == Side.None ? null : side == Side.Wares ? stock[slot] : From.GetItem(slot);
    bool Buying => side == Side.Wares;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    void Start()
    {
        stock = Trade.Wares();
        wareSlots = SlotGridView.ChildrenOf(wares);
        bagSlots = SlotGridView.ChildrenOf(bag);
        wareView = new SlotGridView(wareSlots, i => { if (i < stock.Count) Choose(Side.Wares, i); });
        bagView = new SlotGridView(bagSlots, i => Choose(Side.Bag, i));
        close.onClick.AddListener(Close);
        less.button.onClick.AddListener(() => SetCount(count - 1));
        more.button.onClick.AddListener(() => SetCount(count + 1));
        one.button.onClick.AddListener(() => SetCount(1));
        all.button.onClick.AddListener(() => SetCount(Most));
        confirm.button.onClick.AddListener(Confirm);
        Bag.SlotChanged += _ => Draw();
        Hotbar.SlotChanged += _ => Draw();
    }

    public void Open()
    {
        if (open || GamePause.IsPaused) return;
        open = true;
        openedFrame = Time.frameCount;
        side = Side.None;
        GamePause.Request(this);
        Sfx.Play(Sound.WindowOpen);
        panel.SetActive(true);
        Draw();
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        panel.SetActive(false);
        Sfx.Play(Sound.WindowClose);
        GamePause.Release(this);
    }

    // The bag key and Esc are heard by InventoryManager and GameMenu, as for the bag.
    void Update()
    {
        if (open && Time.frameCount != openedFrame && GameInput.InteractPressed) Close();
    }

    /// <summary>A click on the hotbar while this is open.</summary>
    public void ChooseHotbar(int index) => Choose(Side.Hotbar, index);

    void Choose(Side where, int index)
    {
        (side, slot, count) = (where, index, 1);
        if (Chosen == null) side = Side.None;
        else Sfx.Play(Sound.Click);
        Draw();
    }

    static bool IsPotion(Item item) => item.heals > 0f;

    /// <summary>Where a bought one goes: potions to the potion slots first, as when he picks one up.</summary>
    static ItemSlots Into(Item item) => IsPotion(item) && HotbarManager.Instance.PotionSlots.RoomFor(item) > 0 ? HotbarManager.Instance.PotionSlots : Bag;

    int MostToBuy(Item item) => Mathf.Min(Trade.MostOf(item, Into(item)), IsPotion(item) ? HotbarManager.Instance.PotionsLeft : int.MaxValue);

    /// <summary>How many he could sell or buy at most.</summary>
    int Most => Chosen == null ? 0 : Buying ? MostToBuy(Chosen) : Trade.Pays(Chosen) > 0 ? From.GetCount(slot) : 0;

    void SetCount(int to)
    {
        to = Mathf.Clamp(to, 1, Mathf.Max(1, Most));
        if (to != count) Sfx.Play(Sound.Click);
        count = to;
        Draw();
    }

    void Confirm()
    {
        bool buying = Buying;
        if (Most == 0 || !(buying ? Trade.Buy(Chosen, count, Into(Chosen)) : Trade.Sell(From, slot, count))) { Sfx.Play(Sound.Refused); return; }
        Sfx.Play(Sound.Pickup);
        count = 1;
        SaveGame.Instance.Soon();
        Draw(); // the gold changed after the slots did
    }

    void Draw()
    {
        if (!open) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); // or Space would click it again
        if (Chosen == null) side = Side.None; // sold the last one

        for (int i = 0; i < wareSlots.Count; i++)
        {
            Item item = i < stock.Count ? stock[i] : null;
            wareView.Refresh(i, item, 1);
            var price = wareSlots[i].Find("slot_count").GetComponent<TMP_Text>();
            price.text = item != null ? Gold.Words(Trade.Asks(item)) : ""; // she never runs out: the number is what one costs
            price.color = PriceColor;
            Mark(wareSlots[i], side == Side.Wares && slot == i);
        }
        bagView.RefreshAll(Bag);
        for (int i = 0; i < bagSlots.Count; i++)
        {
            bool wanted = Trade.Pays(Bag.GetItem(i)) > 0;
            bagSlots[i].Find("slot_icon").GetComponent<Image>().color = new Color(1f, 1f, 1f, wanted ? 1f : 0.35f);
            Mark(bagSlots[i], side == Side.Bag && slot == i);
        }
        DrawDeal();
    }

    static void Mark(Transform slot, bool on) => slot.GetComponent<Image>().color = on ? Picked : Color.white;

    void DrawDeal()
    {
        Item item = Chosen;
        deal.SetActive(item != null);
        if (item == null) return;

        int price = Buying ? Trade.Asks(item) : Trade.Pays(item), most = Most;
        count = Mathf.Clamp(count, 1, Mathf.Max(1, most));
        icon.sprite = item.icon;
        itemName.text = item.Label;
        controls.SetActive(price > 0);
        each.text = price > 0 ? $"{Gold.Words(price)} gold each" : "";
        note.text = price <= 0 ? "Elda doesn't\nbuy this" : "";
        if (price <= 0) return;

        amount.text = count.ToString();
        bool poor = Buying && Gold.Amount < price;
        bool enough = Buying && IsPotion(item) && HotbarManager.Instance.PotionsLeft == 0;
        total.text = enough ? $"{HotbarManager.MaxPotions} is the most" : poor ? "Not enough gold" : most == 0 ? "Bag is full" : $"Total {Gold.Words((long)price * count)}";
        total.color = most == 0 ? Red : Ink;
        confirm.text.text = Buying ? "Buy" : "Sell";
        all.text.text = Buying ? "Max" : "All";
        Look(less, count > 1);
        Look(more, count < most);
        Look(one, most > 0);
        Look(all, most > 0);
        Look(confirm, most > 0);
        confirm.face.color = most > 0 ? GoldFace : OffFace;
        confirm.strip.color = most > 0 ? GoldStrip : OffStrip;
    }

    static void Look(CraftScreen.FlatButton b, bool on)
    {
        b.button.interactable = on;
        b.text.color = on ? Ink : Off;
    }
}
