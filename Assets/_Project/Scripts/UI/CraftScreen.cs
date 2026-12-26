using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The Craft tab: pick gear in the bottom row, a mana stone in the circle, then the gold button.
/// Gear never leaves its place (bag, hotbar or worn): the craft swaps it there. Stones are counted and taken
/// from the bag and the hotbar together. What the stones do is in <see cref="Crafting"/>; this only shows it.
/// Built by Tools > OpenWorld > Build Craft Tab. The game is paused here, so it uses unscaled time.
/// </summary>
public class CraftScreen : MonoBehaviour, IScrollHandler
{
    public const string Grades = "FEDCBAS"; // the order of every array of seven below

    /// <summary>One flat button with an edge, a face and a darker strip.</summary>
    [Serializable]
    public class FlatButton
    {
        public Button button;
        public Image face, strip, icon;
        public TMP_Text text;
    }

    /// <summary>One line of the item: three bars, the words, a tag on the right.</summary>
    [Serializable]
    public class LineRow
    {
        public GameObject root;
        public Image[] bars; // from the bottom
        public TMP_Text words, tag;
    }

    public EquipmentManager equipment;

    [Header("Circle")]
    public Image link;
    public RectTransform linkFlash;
    public Image slotFlash;
    public TMP_Text craftName;
    public Button[] stoneButtons;
    public Image[] nodes, stoneIcons;
    public TMP_Text[] stoneTexts;
    public GameObject[] locks;
    public Transform centre;
    public Sprite nodeOn, nodeOff;
    public Sprite[] nodeGlows, links, stones, dimStones;

    [Header("Card")]
    public GameObject intro;
    public TMP_Text introTop, introBottom;
    public GameObject details;
    public TMP_Text nameText, baseText;
    public Image elementIcon;
    [Tooltip("Fire, ice, wind, lightning")]
    public Sprite[] elementIcons;
    public LineRow[] lines;
    public TMP_Text[] lower;
    public TMP_Text beforeTag;
    public RectTransform strike;
    public FlatButton main;

    [Header("Break down")]
    public GameObject question;
    public TMP_Text questionName, questionWhat, questionGet;
    public Image questionStone;
    public Button breakDown, breakIt, keepIt;

    [Header("Gear row")]
    public Transform row;
    public GameObject[] wornLabels;
    public Button left, right;

    static readonly Color32 Ink = new Color32(62, 46, 38, 255), Soft = new Color32(112, 90, 78, 255), Red = new Color32(170, 60, 60, 255),
        Green = new Color32(70, 140, 60, 255), Off = new Color32(150, 136, 126, 255), NoBar = new Color32(200, 184, 168, 255),
        Cream = new Color32(245, 236, 226, 255), LockedText = new Color32(170, 152, 168, 255), Picked = new Color32(232, 184, 88, 255),
        Gold = new Color32(228, 174, 81, 255), GoldStrip = new Color32(184, 128, 52, 255),
        OffFace = new Color32(176, 160, 146, 255), OffStrip = new Color32(150, 134, 122, 255);
    static readonly Color32[] Glow =
    {
        new Color32(190, 178, 160, 255), new Color32(200, 212, 222, 255), new Color32(80, 200, 125, 255), new Color32(96, 156, 240, 255),
        new Color32(240, 164, 64, 255), new Color32(226, 70, 78, 255), new Color32(232, 184, 88, 255),
    };
    const float LowerLeft = 235f, WordsLeft = 244f;
    const int LettersPerRow = 31; // of 6 units, in the card's 188
    const float FlashTime = 0.15f, PerfectPause = 0.8f;

    enum Where { Nowhere, Worn, Hotbar, Bag }

    static CraftScreen asking; // the open one, while it asks about breaking down

    readonly List<Item> gear = new();   // the row, in an order that doesn't jump while crafting
    readonly Item[] stoneItems = new Item[Grades.Length];
    SlotGridView rowView, centreView;
    Image[] rowSlots;
    Image centreSlot;
    int first;                          // the leftmost one shown
    Item picked;
    int stone = -1;
    Crafting.Result last;               // the craft just done, while its old lines are shown
    CraftAction lastAction;
    string note;                        // one thing to say, until the next click
    string brokenInto;                  // "E", right after breaking something down
    float waitUntil, flashLeft;
    bool changed;

    static ItemSlots Bag => InventoryManager.Instance.Slots;
    static ItemSlots Hotbar => HotbarManager.Instance.Slots;

    /// <summary>Esc while it asks about breaking down means "keep it", and doesn't close the window.</summary>
    public static bool CancelQuestion()
    {
        if (asking == null) return false;
        asking.Keep();
        return true;
    }

    void Awake()
    {
        var slots = SlotGridView.ChildrenOf(row);
        rowView = new SlotGridView(slots, OnGear);
        rowSlots = slots.Select(s => s.GetComponent<Image>()).ToArray();
        centreView = new SlotGridView(new[] { centre }, _ => { });
        centreSlot = centre.GetComponent<Image>();
        for (int i = 0; i < stoneButtons.Length; i++)
        {
            int index = i;
            stoneButtons[i].onClick.AddListener(() => OnStone(index));
        }
        main.button.onClick.AddListener(Craft);
        breakDown.onClick.AddListener(AskBreakDown);
        breakIt.onClick.AddListener(BreakDown);
        keepIt.onClick.AddListener(Keep);
        left.onClick.AddListener(() => Move(-1));
        right.onClick.AddListener(() => Move(1));
    }

    void OnEnable()
    {
        if (InventoryManager.Instance == null || HotbarManager.Instance == null) return;
        for (int i = 0; i < stoneItems.Length; i++)
        {
            stoneItems[i] = ItemLookup.FindItem(ManaStones.NameOf((Grade)i));
            SlotGridView.SetShownAt(stoneButtons[i].transform, stoneItems[i]); // for the tooltip
        }
        Bag.SlotChanged += OnSlotChanged;
        Hotbar.SlotChanged += OnSlotChanged;
        gear.Clear();
        first = 0;
        waitUntil = flashLeft = 0f;
        Unpick();
        FindGear();
        Show();
    }

    void OnDisable()
    {
        if (asking == this) asking = null;
        if (InventoryManager.Instance == null || HotbarManager.Instance == null) return;
        Bag.SlotChanged -= OnSlotChanged;
        Hotbar.SlotChanged -= OnSlotChanged;
    }

    // The hotbar stays usable below the window: things can be moved or dropped (G) at any time.
    void OnSlotChanged(int index) => changed = true;

    void Update()
    {
        if (changed)
        {
            FindGear();
            Show();
        }
        ShowFlash();
        flashLeft -= Mathf.Min(Time.unscaledDeltaTime, 0.05f); // the frame that saves may be a long one
    }

    // ------------------------------------------------------------ the gear and where it is

    /// <summary>Keeps the order: what is gone leaves, what is new comes last.</summary>
    void FindGear()
    {
        changed = false;
        gear.RemoveAll(item => Find(item).where == Where.Nowhere);
        foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
            if (slot != EquipSlot.None) Add(equipment.GetEquipped(slot));
        for (int i = 0; i < Hotbar.Count; i++) Add(Hotbar.GetItem(i));
        for (int i = 0; i < Bag.Count; i++) Add(Bag.GetItem(i));
        if (picked != null && !gear.Contains(picked)) Unpick();
        first = Mathf.Clamp(first, 0, Mathf.Max(0, gear.Count - rowView.Count));

        void Add(Item item)
        {
            if (item != null && item.IsGear && !gear.Contains(item)) gear.Add(item);
        }
    }

    (Where where, int index) Find(Item item)
    {
        if (item == null) return (Where.Nowhere, -1);
        if (equipment.GetEquipped(item.equipSlot) == item) return (Where.Worn, (int)item.equipSlot);
        for (int i = 0; i < Hotbar.Count; i++) if (Hotbar.GetItem(i) == item) return (Where.Hotbar, i);
        for (int i = 0; i < Bag.Count; i++) if (Bag.GetItem(i) == item) return (Where.Bag, i);
        return (Where.Nowhere, -1);
    }

    void Put((Where where, int index) place, Item item)
    {
        if (place.where == Where.Worn) equipment.Replace((EquipSlot)place.index, item);
        else (place.where == Where.Hotbar ? Hotbar : Bag).Set(place.index, item, item != null ? 1 : 0);
    }

    void Unpick()
    {
        picked = null;
        stone = -1;
        Forget();
    }

    /// <summary>Something else was clicked: the last craft and any message go away.</summary>
    void Forget()
    {
        last = null;
        note = brokenInto = null;
        asking = null;
    }

    // ------------------------------------------------------------ clicks

    void OnGear(int index)
    {
        if (first + index >= gear.Count) return;
        Item item = gear[first + index];
        if (item != picked) Forget();
        note = null;
        asking = null;
        picked = item;
        Sfx.Play(Sound.Click);
        Show();
    }

    void OnStone(int index)
    {
        asking = null;
        if (Locked(index))
        {
            note = "Not found out yet.";
            Sfx.Play(Sound.Refused);
        }
        else
        {
            if (index != stone) Forget();
            note = brokenInto = null;
            stone = index;
            Sfx.Play(Sound.Click);
        }
        Show();
    }

    bool Locked(int index) => stoneItems[index] == null || Crafting.PlanFor(null, stoneItems[index], 0).action == CraftAction.None;

    void Craft()
    {
        if (Time.unscaledTime < waitUntil) return; // a perfect line was just rolled: fast clicks must not lose it unseen
        note = null;
        var place = Find(picked);
        if (place.where == Where.Nowhere || stone < 0) { Refuse(null); return; }

        CraftAction action = Plan().action;
        Crafting.Result result = Crafting.Craft(picked, stoneItems[stone], item => Put(place, item), Bag, Hotbar);
        if (result.made == null) { Refuse(null); return; }

        gear[gear.IndexOf(picked)] = result.made;
        picked = result.made;
        last = result;
        lastAction = action;
        bool perfect = result.added.Any(line => line.strength == LineStrength.Perfect);
        if (perfect) waitUntil = Time.unscaledTime + PerfectPause;
        flashLeft = FlashTime;
        Sfx.Play(perfect || action == CraftAction.Ascend ? Sound.DropRare : Sound.Learn);
        Show();
    }

    void AskBreakDown()
    {
        if (picked == null) { Refuse(null); return; }
        if (Find(picked).where == Where.Worn) { Refuse("Take it off first."); return; }
        if (Crafting.BreaksInto(picked, out string why) == null) { Refuse(why + "."); return; }
        asking = this;
        note = null;
        Sfx.Play(Sound.Click);
        Show();
    }

    void BreakDown()
    {
        var place = Find(picked);
        if (asking != this || place.where == Where.Nowhere || place.where == Where.Worn) return;
        asking = null;
        // Next to stones of the same kind, else in the bag.
        Item into = Crafting.BreaksInto(picked, out _);
        bool hotbarFirst = Crafting.Count(into, Bag) == 0 && Crafting.Count(into, Hotbar) > 0;
        Item got = Crafting.BreakDown(picked, item => Put(place, item), out string why, hotbarFirst ? Hotbar : Bag, hotbarFirst ? Bag : Hotbar);
        if (got == null) { Refuse(why + "."); return; }

        Unpick();
        brokenInto = Letter(got);
        FindGear();
        Sfx.Play(Sound.StoneCut);
        Show();
    }

    void Keep()
    {
        asking = null;
        Sfx.Play(Sound.Click);
        Show();
    }

    void Refuse(string why)
    {
        note = why;
        Sfx.Play(Sound.Refused);
        Show();
    }

    void Move(int by)
    {
        int to = Mathf.Clamp(first + by, 0, Mathf.Max(0, gear.Count - rowView.Count));
        if (to == first) return;
        first = to;
        Sfx.Play(Sound.MenuMove);
        ShowRow();
    }

    public void OnScroll(PointerEventData e)
    {
        if (e.scrollDelta.y != 0f) Move(e.scrollDelta.y > 0f ? -1 : 1);
    }

    // ------------------------------------------------------------ what it shows

    Crafting.Plan Plan() => Crafting.PlanFor(picked, stone >= 0 ? stoneItems[stone] : null, Bag, Hotbar);

    static string Letter(Item manaStone) => ManaStones.GradeOf(manaStone).ToString();

    void Show()
    {
        bool ask = asking == this;
        ShowRow();
        ShowCircle(ask);

        question.SetActive(ask);
        intro.SetActive(!ask && picked == null);
        details.SetActive(!ask && picked != null);
        main.button.gameObject.SetActive(!ask);
        if (ask) { ShowQuestion(); return; }

        if (picked == null) ShowIntro();
        else ShowDetails();
        ShowMain();
    }

    void ShowRow()
    {
        for (int i = 0; i < rowView.Count; i++)
        {
            Item item = first + i < gear.Count ? gear[first + i] : null;
            rowView.Refresh(i, item, 1);
            Mark(rowSlots[i], item != null && item == picked);
            wornLabels[i].SetActive(item != null && Find(item).where == Where.Worn);
        }
        bool more = gear.Count > rowView.Count;
        left.gameObject.SetActive(more);
        right.gameObject.SetActive(more);
        left.targetGraphic.color = new Color(1f, 1f, 1f, first > 0 ? 1f : 0.35f);
        right.targetGraphic.color = new Color(1f, 1f, 1f, first < gear.Count - rowView.Count ? 1f : 0.35f);
    }

    void ShowCircle(bool ask)
    {
        int lit = ask ? -1 : stone;
        for (int i = 0; i < nodes.Length; i++)
        {
            bool locked = Locked(i);
            int count = locked ? 0 : Crafting.Count(stoneItems[i], Bag, Hotbar);
            nodes[i].sprite = locked ? nodeOff : i == lit ? nodeGlows[i] : nodeOn;
            stoneIcons[i].sprite = count > 0 ? stones[i] : dimStones[i];
            locks[i].SetActive(locked);
            stoneTexts[i].text = locked ? Grades[i].ToString() : $"{Grades[i]} {count}";
            stoneTexts[i].color = locked ? LockedText : count > 0 ? Cream : Off;
            // Its letter makes room for the lock.
            stoneTexts[i].rectTransform.anchoredPosition = new Vector2(
                nodes[i].rectTransform.anchoredPosition.x + 18f + (locked ? -4f : 1f) - stoneTexts[i].rectTransform.sizeDelta.x / 2f,
                stoneTexts[i].rectTransform.anchoredPosition.y);
        }
        link.enabled = lit >= 0;
        if (lit >= 0)
        {
            link.sprite = links[lit];
            // The flash is a white bar from the stone to the middle.
            Vector2 middle = ((RectTransform)centre).anchoredPosition + new Vector2(18f, -18f);
            Vector2 node = nodes[lit].rectTransform.anchoredPosition + new Vector2(18f, -18f);
            linkFlash.anchoredPosition = (middle + node) / 2f;
            linkFlash.sizeDelta = new Vector2(Vector2.Distance(middle, node), 5f);
            linkFlash.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(node.y - middle.y, node.x - middle.x) * Mathf.Rad2Deg);
        }
        craftName.text = lit >= 0 ? Crafting.PlanFor(null, stoneItems[lit], 0).action.ToString() : "";
        if (lit >= 0) craftName.color = Glow[lit];

        centreView.Refresh(0, picked, 1);
        Mark(centreSlot, picked != null);
        ShowFlash();
    }

    /// <summary>Gold if picked, without the rarity's own frame: it would hide the gold.</summary>
    static void Mark(Image slot, bool on)
    {
        slot.color = on ? Picked : Color.white;
        Transform frame = slot.transform.Find("slot_rarity");
        if (on && frame != null) frame.GetComponent<Image>().enabled = false; // back with the next Refresh
    }

    void ShowFlash()
    {
        bool on = flashLeft > 0f;
        if (slotFlash.enabled == on) return;
        slotFlash.enabled = on;
        linkFlash.gameObject.SetActive(on);
    }

    void ShowIntro()
    {
        introTop.color = introBottom.color = Ink;
        introBottom.text = "";
        if (note != null) introTop.text = note;
        else if (brokenInto != null)
        {
            introTop.text = "Broken down.";
            introBottom.text = $"You got {Ranks.Stones(1, brokenInto)}.";
        }
        else if (gear.Count == 0)
        {
            introTop.text = "No gear yet.";
            introBottom.text = "Enemies drop it.";
        }
        else if (stone >= 0) introTop.text = "Pick an item below.";
        else
        {
            introTop.text = "Pick an item below,";
            introBottom.text = "then a stone in the circle.";
        }
    }

    void ShowQuestion()
    {
        Item stoneBack = Crafting.BreaksInto(picked, out _);
        string letter = Letter(stoneBack);
        questionName.text = picked.Label;
        questionName.color = RarityLook.OnPaper(picked.Rarity);
        string what = ItemTooltip.KindOf(picked).Split(' ').Last();
        questionWhat.text = $"The {what} and its {(picked.Lines.Count == 1 ? "line" : picked.Lines.Count + " lines")}";
        questionGet.text = "You get   " + Ranks.Stones(1, letter);
        questionStone.sprite = stones[Grades.IndexOf(letter, StringComparison.Ordinal)];
    }

    void ShowDetails()
    {
        bool rare = picked.Rarity == Rarity.Rare;
        nameText.text = picked.Label;
        nameText.color = RarityLook.OnPaper(picked.Rarity);
        baseText.text = (rare ? picked.BaseName : $"{picked.Rarity} {ItemTooltip.KindOf(picked)}") + " - " + Ranks.Name(picked.grade);

        int icon = (int)picked.Element - 1;
        elementIcon.enabled = picked.equipSlot == EquipSlot.Weapon && icon >= 0 && icon < elementIcons.Length;
        if (elementIcon.enabled) elementIcon.sprite = elementIcons[icon];

        // As in the tooltip: a line for another element than the hits have with this on does nothing.
        var stats = PlayerStats.Instance;
        Element hit = stats != null ? stats.HitElement(equipment.BonusWith(picked)) : picked.Element;
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i].root.SetActive(i < picked.Lines.Count);
            if (i < picked.Lines.Count) ShowLine(lines[i], picked.Lines[i], i, hit);
        }
        ShowLower();
    }

    void ShowLine(LineRow to, ItemLine line, int index, Element hit)
    {
        Element? needs = Gear.Needs(line.kind);
        bool unused = needs != null && needs != hit, perfect = line.strength == LineStrength.Perfect;
        Color32 color = unused ? Off : RarityLook.OnPaper(perfect ? Rarity.Rare : Rarity.Magic);
        to.words.text = Gear.Words(line);
        to.words.color = color;
        for (int i = 0; i < to.bars.Length; i++) to.bars[i].color = i <= (int)line.strength ? color : NoBar;

        // An Ascend keeps the order: kept lines, then the one swapped in, then new ones.
        bool ascended = last != null && lastAction == CraftAction.Ascend;
        bool swapped = ascended && last.swapped && index == last.kept.Count;
        bool added = ascended && index >= last.kept.Count;
        to.tag.text = swapped ? "SWAPPED" : unused ? "unused" : perfect ? "PERFECT" : added ? "NEW" : "";
        to.tag.color = swapped ? Red : unused ? Soft : perfect ? RarityLook.OnPaper(Rarity.Rare) : Green;
    }

    void ShowLower()
    {
        foreach (TMP_Text text in lower) text.text = "";
        beforeTag.enabled = false;
        strike.gameObject.SetActive(false);

        Crafting.Plan plan = Plan();
        if (last != null)
        {
            ShowBefore();
            string why = note ?? (plan.Can ? null : ShortReason(plan));
            if (why != null) Say(lower.Length - 1, why, Red);
            return;
        }
        if (note != null) Refusal(note);
        else if (stone < 0) Say(0, "Pick a stone in the circle.", Ink);
        else if (plan.Can) ShowPlan(plan);
        else if (Short(plan))
        {
            Say(0, $"Needs {Ranks.Stones(plan.cost, plan.stone)}.", Red);
            Say(1, $"You have {plan.have}.", Red);
        }
        else Refusal(plan.why + ".");
    }

    void ShowPlan(Crafting.Plan plan)
    {
        int now = picked.Lines.Count;
        if (plan.action == CraftAction.Awaken)
        {
            Color32 magic = RarityLook.OnPaper(plan.becomes);
            Say(0, $"Becomes {plan.becomes}, with {plan.minLines} or {plan.maxLines}", magic);
            Say(1, "random lines.", magic);
            Say(2, "No risk.", Soft);
        }
        else if (plan.action == CraftAction.Reshape)
        {
            Say(0, now == 1 ? "Its line is rolled again." : $"All {now} lines are rolled again.", Ink);
            Say(1, now == 1 ? "The line above is lost." : "The lines above are lost.", Red);
            Say(2, $"Costs {plan.cost} {Ranks.Name(plan.stone)}, you have {plan.have}", Soft);
        }
        else
        {
            Say(0, $"Becomes {plan.becomes}, with {plan.maxLines} lines.", RarityLook.OnPaper(plan.becomes));
            Say(1, now == 1 ? "Your line stays, but with a" : "Your lines stay, but with a", Ink);
            Say(2, $"{plan.risk:0.#}% risk that {(now == 1 ? "it" : "one")} is swapped", Red);
            Say(3, "for a random line.", Red);
        }
    }

    void ShowBefore()
    {
        beforeTag.enabled = true;
        IReadOnlyList<ItemLine> old = last.before.Lines;
        if (old.Count == 0) Say(0, "No lines", Soft, WordsLeft);
        for (int i = 0; i < old.Count && i < lower.Length; i++)
        {
            bool gone = last.swapped && last.lost.Contains(old[i]);
            Say(i, Gear.Words(old[i]), gone ? Red : Soft, WordsLeft);
            if (!gone) continue;
            strike.gameObject.SetActive(true);
            strike.sizeDelta = new Vector2(Mathf.Round(lower[i].preferredWidth) + 1f, 1f);
            strike.anchoredPosition = new Vector2(WordsLeft - 1f, lower[i].rectTransform.anchoredPosition.y - 8f);
        }
    }

    bool Short(Crafting.Plan plan) => plan.action != CraftAction.None && plan.have < plan.cost && Crafting.PlanFor(picked, stoneItems[stone], plan.cost).Can;

    string ShortReason(Crafting.Plan plan) =>
        Short(plan) ? $"Needs {Ranks.Stones(plan.cost, plan.stone)}, you have {plan.have}." : $"Already {picked.Rarity}.";

    /// <summary>In red, over two rows if it is long.</summary>
    void Refusal(string why)
    {
        int cut = why.Length > LettersPerRow ? why.LastIndexOf(' ', LettersPerRow) : -1;
        Say(0, cut > 0 ? why.Substring(0, cut) : why, Red);
        if (cut > 0) Say(1, why.Substring(cut + 1), Red);
    }

    void Say(int index, string text, Color32 color, float x = LowerLeft)
    {
        lower[index].text = text;
        lower[index].color = color;
        RectTransform rect = lower[index].rectTransform;
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
    }

    void ShowMain()
    {
        Crafting.Plan plan = Plan();
        bool ready = picked != null && stone >= 0, can = ready && plan.Can;
        string word = last != null && lastAction == CraftAction.Reshape && plan.action == CraftAction.Reshape ? "Again" : plan.action.ToString();
        main.text.text = ready ? $"{word}  {plan.cost}" : "Craft";
        main.text.color = can ? Ink : Soft;
        main.face.color = can ? Gold : OffFace;
        main.strip.color = can ? GoldStrip : OffStrip;
        main.icon.enabled = ready;
        if (ready) main.icon.sprite = stones[stone];

        // The words and the stone's picture (24 wide) are centred together.
        float width = ((RectTransform)main.button.transform).sizeDelta.x;
        float words = Mathf.Round(main.text.preferredWidth), all = words + (ready ? 24f : 0f), x = Mathf.Round((width - all) / 2f);
        main.text.rectTransform.anchoredPosition = new Vector2(x, main.text.rectTransform.anchoredPosition.y);
        main.icon.rectTransform.anchoredPosition = new Vector2(x + words - 2f, main.icon.rectTransform.anchoredPosition.y);
    }
}
