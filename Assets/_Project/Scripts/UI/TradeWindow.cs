using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The trade window of Elda and Bertram, laid out like the merchants of Path of Exile: on the left the wares (tab Buy) or what he offers
/// (tab Sell, see <see cref="Offer"/>), his real bag on the right, and between them the chosen thing, how many, and the total.
/// Who sells what for how much is in <see cref="Trade"/>.
/// Built by Tools > OpenWorld > Build Trade Window; <see cref="TownMerchant"/> opens it.
/// </summary>
public class TradeWindow : MonoBehaviour
{
    public static TradeWindow Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    public GameObject panel;
    public Transform wares, offered, bag;
    public Button close;

    [Header("Tabs, in the order of Tab")]
    public CraftScreen.FlatButton[] tabs;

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
    public CraftScreen.FlatButton less, more, one, all, confirm, addAll;
    public GameObject hint;
    public TMP_Text hintText;

    [Header("Asked before a Rare piece is sold")]
    public GameObject question;
    public TMP_Text questionText;
    public Button sellIt, keepIt;

    static readonly Color32 Ink = new(62, 46, 38, 255), Red = new(170, 60, 60, 255), Off = new(150, 136, 126, 255), Picked = new(232, 184, 88, 255),
        PriceColor = new(255, 216, 110, 255), GoldFace = new(228, 174, 81, 255), GoldStrip = new(184, 128, 52, 255), QuietFace = new(222, 204, 188, 255), QuietStrip = new(180, 160, 144, 255), OffFace = new(176, 160, 146, 255), OffStrip = new(150, 134, 122, 255), DeepRose = new(150, 60, 92, 255);

    enum Tab { Buy, Sell }

    Merchant merchant = Trade.Elda;
    List<Item> stock;
    Offer offer;
    SlotGridView wareView, offerView, bagView;
    List<Transform> wareSlots, offerSlots, bagSlots;
    Tab tab;
    int ware = -1, wareCount = 1; // Buy: the chosen ware
    int chosenPlace = -1;         // Sell: the chosen bag place, one of the offer
    Item unwanted;                // Sell: clicked, but the merchant doesn't buy it
    bool open, asking, room;
    GameObject heart; // affinity changes this price
    Color noteColor;
    int openedFrame;

    static ItemSlots Bag => InventoryManager.Instance.Slots;
    bool Buying => tab == Tab.Buy;
    Item Chosen => Buying ? ware < 0 ? null : stock[ware] : unwanted != null ? unwanted : chosenPlace < 0 ? null : Bag.GetItem(chosenPlace);

    void Awake()
    {
        noteColor = note.color;
        Instance = this;
        panel.SetActive(false);
    }

    void Start()
    {
        wareSlots = SlotGridView.ChildrenOf(wares);
        offerSlots = SlotGridView.ChildrenOf(offered);
        bagSlots = SlotGridView.ChildrenOf(bag);
        wareView = new SlotGridView(wareSlots, ClickWare);
        offerView = new SlotGridView(offerSlots, ClickOffer);
        bagView = new SlotGridView(bagSlots, ClickBag);
        close.onClick.AddListener(Close);
        for (int i = 0; i < tabs.Length; i++)
        {
            var to = (Tab)i;
            tabs[i].button.onClick.AddListener(() => Show(to));
        }
        less.button.onClick.AddListener(() => SetCount(Count - 1));
        more.button.onClick.AddListener(() => SetCount(Count + 1));
        one.button.onClick.AddListener(() => SetCount(1));
        all.button.onClick.AddListener(() => SetCount(Most));
        addAll.button.onClick.AddListener(AddAll);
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
        offer = new Offer(Bag, who);
        portrait.sprite = Array.Find(faces, f => f.merchant == who.name).portrait;
        plate.text = who.name.ToUpperInvariant();
        open = true;
        asking = false;
        openedFrame = Time.frameCount;
        ware = chosenPlace = -1;
        unwanted = null;
        tab = Tab.Buy;
        for (int i = 0; i < Bag.Count; i++)
            if (who.Pays(Bag.GetItem(i)) > 0) tab = Tab.Sell;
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

    /// <summary>Esc while it asks means "keep it": the Rare pieces leave the offer, and the window stays. False = it asks nothing.</summary>
    public bool CancelQuestion()
    {
        if (!asking) return false;
        asking = false;
        offer.TakeOutRares();
        KeepChoice();
        Sfx.Play(Sound.Click);
        Draw();
        return true;
    }

    /// <summary>The last row of the tooltip for a thing in the bag or the offer. False = the window is shut or it is a ware.</summary>
    public static bool SaysOfPrice(Transform shownIn, Item item, out string left, out string right)
    {
        left = right = "";
        if (!IsOpen || shownIn == null || !shownIn.IsChildOf(Instance.bag) && !shownIn.IsChildOf(Instance.offered)) return false;
        int pays = Instance.merchant.Pays(item);
        left = pays > 0 ? $"{Instance.merchant.name} pays" : $"{Instance.merchant.name} doesn't buy this";
        if (pays > 0) right = Money.Coins(pays);
        return true;
    }

    // The bag key and Esc are heard by InventoryManager and GameMenu, as for the bag.
    void Update()
    {
        if (open && Time.frameCount != openedFrame && GameInput.InteractPressed) Close();
    }

    void Show(Tab to)
    {
        asking = false;
        tab = to;
        unwanted = null;
        Sfx.Play(Sound.Click);
        Draw();
    }

    void ClickWare(int index)
    {
        if (index >= stock.Count) return;
        (ware, wareCount) = (index, 1);
        Sfx.Play(Sound.Click);
        Draw();
    }

    // A place of the offer shows the offer's things in their order.
    void ClickOffer(int index)
    {
        if (index >= offer.Places.Count) return;
        asking = false;
        unwanted = null;
        offer.Toggle(offer.Places[index]);
        KeepChoice();
        Draw(); // the slot shows something else now: SlotGridView clicks
    }

    // The "move a whole stack" key (Ctrl) with a click sells that stack at once. A Rare piece only joins the offer.
    void ClickBag(int index)
    {
        asking = false;
        Item item = Bag.GetItem(index);
        if (item == null) { Draw(); return; }
        tab = Tab.Sell;
        unwanted = null;
        if (merchant.Pays(item) <= 0)
        {
            unwanted = item;
            Sfx.Play(Sound.Refused);
        }
        else if (GameInput.MoveStackModifier)
        {
            if (item.IsGear && item.Rarity == Rarity.Rare)
            {
                if (!offer.Has(index)) offer.Toggle(index);
                chosenPlace = index;
                Sfx.Play(Sound.Click);
            }
            else
            {
                if (offer.Has(index)) offer.Toggle(index);
                if (merchant.Sell(Bag, index, Bag.GetCount(index))) Sold();
                KeepChoice();
            }
        }
        else
        {
            offer.Toggle(index);
            if (offer.Has(index)) chosenPlace = index;
            else KeepChoice();
            Sfx.Play(Sound.Click);
        }
        Draw();
    }

    // The chosen one left the offer: the last one left is chosen.
    void KeepChoice()
    {
        if (!offer.Has(chosenPlace)) chosenPlace = offer.Places.Count > 0 ? offer.Places[offer.Places.Count - 1] : -1;
    }

    void AddAll()
    {
        asking = false;
        unwanted = null;
        if (offer.CanAddMore)
        {
            offer.AddAll();
            chosenPlace = offer.Places[offer.Places.Count - 1];
        }
        else
        {
            offer.Clear();
            chosenPlace = -1;
        }
        Sfx.Play(Sound.Click);
        Draw();
    }

    static bool IsPotion(Item item) => item.heals > 0f;

    /// <summary>Where a bought one goes: potions to the potion slots first, as when he picks one up.</summary>
    static ItemSlots Into(Item item) => IsPotion(item) && HotbarManager.Instance.PotionSlots.RoomFor(item) > 0 ? HotbarManager.Instance.PotionSlots : Bag;

    int MostToBuy(Item item) => Mathf.Min(merchant.MostOf(item, Into(item)), IsPotion(item) ? HotbarManager.Instance.PotionsLeft : int.MaxValue);

    /// <summary>How many he could buy, or offer of the chosen place.</summary>
    int Most => Chosen == null || unwanted != null ? 0 : Buying ? MostToBuy(Chosen) : Bag.GetCount(chosenPlace);

    int Count => Buying ? wareCount : offer.CountAt(chosenPlace);

    void SetCount(int to)
    {
        to = Mathf.Clamp(to, 1, Mathf.Max(1, Most));
        if (to != Count) Sfx.Play(Sound.Click);
        if (Buying) wareCount = to;
        else offer.SetCount(chosenPlace, to);
        Draw();
    }

    void Confirm()
    {
        if (!Buying && offer.Rares > 0) // rolled: there is no second one like it, and no buying back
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
        bool done = Buying ? Most > 0 && merchant.Buy(Chosen, wareCount, Into(Chosen)) : offer.Sell();
        if (!done) { Sfx.Play(Sound.Refused); return; }
        if (Buying) wareCount = 1;
        else { KeepChoice(); unwanted = null; }
        Sold();
        Draw(); // the money changed after the slots did
    }

    // One sound for a whole deal.
    static void Sold()
    {
        Sfx.Play(Sound.Pickup);
        SaveGame.Instance.Soon();
    }

    void Draw()
    {
        if (!open) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); // or Space would click it again
        offer.Tidy();
        KeepChoice();

        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == (int)tab;
            tabs[i].face.color = on ? GoldFace : QuietFace;
            tabs[i].strip.color = on ? GoldStrip : QuietStrip;
        }
        wares.gameObject.SetActive(Buying);
        offered.gameObject.SetActive(!Buying);

        for (int i = 0; i < wareSlots.Count; i++)
        {
            Item item = i < stock.Count ? stock[i] : null;
            wareView.Refresh(i, item, 1);
            var price = wareSlots[i].Find("slot_count").GetComponent<TMP_Text>();
            // never sold out: the number is what one costs. The slot is narrow: silver above bronze.
            price.text = item != null ? Priced(merchant.Asks(item)) : "";
            price.color = PriceColor;
            Mark(wareSlots[i], ware == i);
        }
        for (int i = 0; i < offerSlots.Count; i++)
        {
            int place = i < offer.Places.Count ? offer.Places[i] : -1;
            Item item = place < 0 ? null : Bag.GetItem(place);
            offerView.Refresh(i, item, 1);
            var money = offerSlots[i].Find("slot_count").GetComponent<TMP_Text>();
            money.text = item != null ? Priced((long)merchant.Pays(item) * offer.CountAt(place)) : "";
            money.color = PriceColor;
            offerSlots[i].Find("slot_held").GetComponent<TMP_Text>().text = item != null && !item.IsGear && !item.isTome ? offer.CountAt(place).ToString() : "";
            Mark(offerSlots[i], item != null && place == chosenPlace);
        }
        bagView.RefreshAll(Bag);
        for (int i = 0; i < bagSlots.Count; i++)
        {
            bool faded = offer.Has(i) || merchant.Pays(Bag.GetItem(i)) <= 0;
            var tint = new Color(1f, 1f, 1f, faded ? 0.35f : 1f);
            var icon = bagSlots[i].Find("slot_icon");
            icon.GetComponent<Image>().color = tint;
            var frame = bagSlots[i].Find("slot_rarity"); // RarityLook makes it, and colours it anew on every refresh
            if (frame != null && faded) frame.GetComponent<Image>().color *= tint;
            Mark(bagSlots[i], offer.Has(i));
        }
        DrawDeal();
    }

    static string Priced(long bronze) => "<line-height=10>" + Money.Coins(bronze, "\n");

    static void Mark(Transform slot, bool on) => slot.GetComponent<Image>().color = on ? Picked : Color.white;

    // The line for a better price has no place of its own: what is above it moves up a little, and it stands under the price.
    void MakeRoom(bool on)
    {
        if (room == on) return;
        room = on;
        float up = on ? 1f : -1f;
        foreach (var (rect, by) in new[] { ((RectTransform)icon.transform.parent, 4f), (itemName.rectTransform, 5f), (each.rectTransform, 8f), (note.rectTransform, 8f) })
            rect.anchoredPosition += Vector2.up * (up * by);
    }

    // The middle box: the chosen thing (or a hint), the buttons under it, or the question.
    void DrawDeal()
    {
        Item item = Chosen;
        deal.SetActive(true);
        int price = item == null ? 0 : Buying ? merchant.Asks(item) : merchant.Pays(item), most = Most;
        bool shown = item != null && !asking;
        icon.transform.parent.gameObject.SetActive(shown);
        itemName.gameObject.SetActive(shown);
        each.gameObject.SetActive(shown);
        note.gameObject.SetActive(shown);
        hint.SetActive(item == null && !asking);
        question.SetActive(asking);
        controls.SetActive(!asking && (!Buying || price > 0));

        if (item == null)
            hintText.text = Buying ? "Click what\nyou want\nto buy"
                : $"Click things in\nyour bag to\nsell them\n\n<color=#705A4E>{GameInput.MoveStackKey} + click\nsells at once</color>";
        else
        {
            if (Buying) wareCount = Mathf.Clamp(wareCount, 1, Mathf.Max(1, most));
            icon.sprite = item.icon;
            itemName.text = item.Label;
            each.text = price > 0 ? $"{Money.Coins(price)} each" : "";
        }
        string forYou = shown && price > 0 ? merchant.ForYou(item, Buying) : "";
        note.text = shown && price <= 0 ? $"{merchant.name} doesn't\nbuy this" : forYou != "" ? "  " + forYou : ""; // the heart stands in the two spaces
        note.color = forYou != "" ? DeepRose : noteColor;
        if (heart == null) heart = PixelUI.Picture("Heart", note.transform.parent, 24f, 76f, 9f, 8f, PixelUI.Heart(true)).gameObject;
        heart.SetActive(forYou != "");
        MakeRoom(forYou != "");
        if (asking)
        {
            int rares = offer.Rares;
            questionText.text = (rares == 1 ? "1 Rare piece\nis in it." : $"{rares} Rare pieces\nare in it.") + "\nReally sell?\n\n" + $"Total {Money.Coins(offer.Total)}";
            return;
        }

        bool counted = item != null && price > 0; // there is a count to change
        less.button.gameObject.SetActive(counted);
        more.button.gameObject.SetActive(counted);
        amount.gameObject.SetActive(counted);
        one.button.gameObject.SetActive(counted && Buying);
        all.button.gameObject.SetActive(counted && Buying);
        addAll.button.gameObject.SetActive(!Buying);
        total.gameObject.SetActive(!Buying || item != null);
        confirm.button.gameObject.SetActive(!Buying || item != null);
        if (!Buying)
        {
            addAll.text.text = offer.CanAddMore || offer.Places.Count == 0 ? "Add all" : "Take all back";
            Look(addAll, offer.CanAddMore || offer.Places.Count > 0);
        }
        if (counted)
        {
            amount.text = Count.ToString();
            Look(less, Count > 1);
            Look(more, Count < most);
            Look(one, most > 0);
            Look(all, most > 0);
        }

        bool can;
        if (Buying)
        {
            if (item == null) return;
            bool poor = Money.Amount < price;
            bool enough = IsPotion(item) && HotbarManager.Instance.PotionsLeft == 0;
            total.text = enough ? $"{HotbarManager.MaxPotions} is the most" : poor ? "Too expensive" : most == 0 ? "Bag is full" : $"Total {Money.Coins((long)price * wareCount)}";
            total.color = most == 0 ? Red : Ink;
            can = most > 0;
        }
        else
        {
            can = offer.Places.Count > 0;
            total.text = can ? $"Total {Money.Coins(offer.Total)}" : "Total 0";
            total.color = can ? Ink : Off;
        }
        confirm.text.text = Buying ? "Buy" : "Sell";
        Look(confirm, can);
        confirm.face.color = can ? GoldFace : OffFace;
        confirm.strip.color = can ? GoldStrip : OffStrip;
    }

    static void Look(CraftScreen.FlatButton b, bool on)
    {
        b.button.interactable = on;
        b.text.color = on ? Ink : Off;
    }
}
