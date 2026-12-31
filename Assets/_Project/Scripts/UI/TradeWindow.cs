using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The trade window of Elda and Bertram, laid out like the merchants of Path of Exile: the wares on the left, his real bag on the right, and
/// between them what was clicked, how many, and the total. Who sells what for how much is in <see cref="Trade"/>.
/// Built by Tools > OpenWorld > Build Trade Window; <see cref="TownMerchant"/> opens it.
/// </summary>
public class TradeWindow : MonoBehaviour
{
    public static TradeWindow Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    public GameObject panel;
    public Transform wares, bag;
    public Button close;

    [Serializable]
    public struct Face
    {
        public string merchant;
        public Sprite portrait;
    }

    [Header("Who trades")]
    public Image portrait;
    public TMP_Text plate;
    public Face[] faces;

    [Header("The deal, in the middle")]
    public GameObject deal;
    public Image icon;
    public TMP_Text itemName, each, amount, total, note;
    public GameObject controls;
    public CraftScreen.FlatButton less, more, one, all, confirm;

    [Header("Asked before a Magic or Rare piece is sold")]
    public GameObject question;
    public TMP_Text questionText;
    public Button sellIt, keepIt;

    static readonly Color32 Ink = new(62, 46, 38, 255), Red = new(170, 60, 60, 255), Off = new(150, 136, 126, 255), Picked = new(232, 184, 88, 255),
        PriceColor = new(255, 216, 110, 255), GoldFace = new(228, 174, 81, 255), GoldStrip = new(184, 128, 52, 255), OffFace = new(176, 160, 146, 255), OffStrip = new(150, 134, 122, 255), DeepRose = new(150, 60, 92, 255);

    enum Side { None, Wares, Bag }

    Merchant merchant = Trade.Elda;
    List<Item> stock;
    SlotGridView wareView, bagView;
    List<Transform> wareSlots, bagSlots;
    Side side;
    int slot, count;
    bool open, asking, room;
    GameObject heart; // affinity changes this price
    Color noteColor;
    int openedFrame;

    static ItemSlots Bag => InventoryManager.Instance.Slots;
    Item Chosen => side == Side.None ? null : side == Side.Wares ? stock[slot] : Bag.GetItem(slot);
    bool Buying => side == Side.Wares;

    void Awake()
    {
        noteColor = note.color;
        Instance = this;
        panel.SetActive(false);
    }

    void Start()
    {
        wareSlots = SlotGridView.ChildrenOf(wares);
        bagSlots = SlotGridView.ChildrenOf(bag);
        wareView = new SlotGridView(wareSlots, i => { if (i < stock.Count) Choose(Side.Wares, i); });
        bagView = new SlotGridView(bagSlots, ClickBag);
        close.onClick.AddListener(Close);
        less.button.onClick.AddListener(() => SetCount(count - 1));
        more.button.onClick.AddListener(() => SetCount(count + 1));
        one.button.onClick.AddListener(() => SetCount(1));
        all.button.onClick.AddListener(() => SetCount(Most));
        confirm.button.onClick.AddListener(Confirm);
        sellIt.onClick.AddListener(Deal);
        keepIt.onClick.AddListener(() => CancelQuestion());
        Bag.SlotChanged += _ => Draw();
    }

    public void Open(Merchant who)
    {
        if (open || GamePause.IsPaused) return;
        merchant = who;
        stock = who.Wares();
        portrait.sprite = Array.Find(faces, f => f.merchant == who.name).portrait;
        plate.text = who.name.ToUpperInvariant();
        open = true;
        asking = false;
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

    /// <summary>Esc while it asks means "keep it", and doesn't close the window. False = it asks nothing.</summary>
    public bool CancelQuestion()
    {
        if (!asking) return false;
        asking = false;
        Sfx.Play(Sound.Click);
        Draw();
        return true;
    }

    // The bag key and Esc are heard by InventoryManager and GameMenu, as for the bag.
    void Update()
    {
        if (open && Time.frameCount != openedFrame && GameInput.InteractPressed) Close();
    }

    void Choose(Side where, int index)
    {
        (side, slot, count) = (where, index, 1);
        asking = false;
        if (Chosen == null) side = Side.None;
        else Sfx.Play(Sound.Click);
        Draw();
    }

    // The "move a whole stack" key (Ctrl) with a click sells that stack at once. A Magic or Rare piece is still asked about.
    void ClickBag(int index)
    {
        Choose(Side.Bag, index);
        if (!GameInput.MoveStackModifier || Chosen == null) return;
        if (merchant.Pays(Chosen) <= 0) { Sfx.Play(Sound.Refused); return; }
        count = Bag.GetCount(index);
        Confirm();
    }

    static bool IsPotion(Item item) => item.heals > 0f;

    /// <summary>Where a bought one goes: potions to the potion slots first, as when he picks one up.</summary>
    static ItemSlots Into(Item item) => IsPotion(item) && HotbarManager.Instance.PotionSlots.RoomFor(item) > 0 ? HotbarManager.Instance.PotionSlots : Bag;

    int MostToBuy(Item item) => Mathf.Min(merchant.MostOf(item, Into(item)), IsPotion(item) ? HotbarManager.Instance.PotionsLeft : int.MaxValue);

    /// <summary>How many he could sell or buy at most.</summary>
    int Most => Chosen == null ? 0 : Buying ? MostToBuy(Chosen) : merchant.Pays(Chosen) > 0 ? Merchant.Held(Bag, slot) : 0;

    void SetCount(int to)
    {
        to = Mathf.Clamp(to, 1, Mathf.Max(1, Most));
        if (to != count) Sfx.Play(Sound.Click);
        count = to;
        Draw();
    }

    void Confirm()
    {
        if (!Buying && Most > 0 && Chosen.IsGear && Chosen.Rarity != Rarity.Common) // rolled: there is no second one like it, and no buying back
        {
            asking = true;
            Sfx.Play(Sound.Click);
            Draw();
        }
        else Deal();
    }

    void Deal()
    {
        asking = false;
        if (Most == 0 || !(Buying ? merchant.Buy(Chosen, count, Into(Chosen)) : merchant.Sell(Bag, slot, count))) { Sfx.Play(Sound.Refused); return; }
        Sfx.Play(Sound.Pickup);
        count = 1;
        SaveGame.Instance.Soon();
        Draw(); // the money changed after the slots did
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
            // never sold out: the number is what one costs. The slot is narrow: silver above bronze.
            price.text = item != null ? "<line-height=10>" + Money.Coins(merchant.Asks(item), "\n") : "";
            price.color = PriceColor;
            Mark(wareSlots[i], side == Side.Wares && slot == i);
        }
        bagView.RefreshAll(Bag);
        for (int i = 0; i < bagSlots.Count; i++)
        {
            bool wanted = merchant.Pays(Bag.GetItem(i)) > 0;
            bagSlots[i].Find("slot_icon").GetComponent<Image>().color = new Color(1f, 1f, 1f, wanted ? 1f : 0.35f);
            Mark(bagSlots[i], side == Side.Bag && slot == i);
        }
        DrawDeal();
    }

    static void Mark(Transform slot, bool on) => slot.GetComponent<Image>().color = on ? Picked : Color.white;

    // The line for a better price has no place of its own: what is above it moves up a little, and it stands under the price.
    void MakeRoom(bool on)
    {
        if (room == on) return;
        room = on;
        float up = on ? 1f : -1f;
        foreach (var (rect, by) in new[] { ((RectTransform)icon.transform.parent, 4f), (itemName.rectTransform, 5f), (each.rectTransform, 8f), (note.rectTransform, 24f) })
            rect.anchoredPosition += Vector2.up * (up * by);
    }

    void DrawDeal()
    {
        Item item = Chosen;
        deal.SetActive(item != null);
        if (item == null) return;

        int price = Buying ? merchant.Asks(item) : merchant.Pays(item), most = Most;
        count = Mathf.Clamp(count, 1, Mathf.Max(1, most));
        icon.sprite = item.icon;
        itemName.text = item.Label;
        controls.SetActive(price > 0 && !asking);
        question.SetActive(price > 0 && asking);
        if (asking) questionText.text = $"This is {item.Rarity}.\nReally sell?";
        each.text = price > 0 ? $"{Money.Coins(price)} each" : "";
        string forYou = price > 0 ? merchant.ForYou(item, Buying) : "";
        note.text = price <= 0 ? $"{merchant.name} doesn't\nbuy this" : forYou != "" ? "  " + forYou : ""; // the heart stands in the two spaces
        note.color = forYou != "" ? DeepRose : noteColor;
        if (heart == null) heart = PixelUI.Picture("Heart", note.transform.parent, 24f, 76f, 9f, 8f, PixelUI.Heart(true)).gameObject;
        heart.SetActive(forYou != "");
        MakeRoom(forYou != "");
        if (price <= 0) return;

        amount.text = count.ToString();
        bool poor = Buying && InnStay.Spendable < price;
        bool enough = Buying && IsPotion(item) && HotbarManager.Instance.PotionsLeft == 0;
        total.text = enough ? $"{HotbarManager.MaxPotions} is the most" : poor ? Money.Amount >= price ? "Keep 5 for a room" : "Too expensive" : most == 0 ? "Bag is full" : $"Total {Money.Coins((long)price * count)}";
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
