using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shows a small box about an item when the mouse rests on any slot (bag, hotbar, equipment, crafting)
/// and on the stones in the circle: name in its rarity's colour, grade, lines, and what would change if it were equipped.
/// Holding left Alt adds details: how good each line is and what it does, or what a stone is for.
/// Works for every slot drawn by SlotGridView, no wiring needed. The box is as large as what it says.
/// </summary>
public class ItemTooltip : MonoBehaviour
{
    public RectTransform box;
    public TMP_Text nameText;
    public TMP_Text typeText;
    [Tooltip("The rows under the type are copies of this one.")]
    public TMP_Text statText;
    public TMP_Text compareText; // not used any more: rows took its place
    [Tooltip("Seconds the mouse must rest on a slot before the tooltip shows.")]
    public float delay = 0.15f;
    public Vector2 offset = new Vector2(14f, -14f);

    [Tooltip("Fire, ice, wind, lightning: 20 x 20 pixels each.")]
    public Sprite[] elementIcons = new Sprite[0];

    public Color better = new Color32(48, 104, 42, 255);
    public Color worse = new Color32(150, 44, 44, 255);

    static readonly Color32 Ink = new Color32(62, 46, 38, 255), Soft = new Color32(104, 82, 70, 255), Off = new Color32(164, 150, 140, 255);
    const float Side = 10f, FirstRow = 36f, RowHeight = 13f, RuleGap = 6f, MinWidth = 150f, Between = 18f, IconSize = 20f, IconGap = 4f;

    readonly List<RaycastResult> hits = new List<RaycastResult>();
    readonly List<(TMP_Text left, TMP_Text right)> rows = new();
    EquipmentManager equipment;
    Image elementIcon;
    RectTransform rule; // the thin line above the comparison
    PointerEventData pointer;
    Item hovered;
    Transform shownIn, filledIn; // where the pointed-at thing is shown, and what the box was filled for
    bool detailed;      // what the box says now is the long version
    int stonesHad;      // and how many of this stone it says there are
    float hoverTime;
    int used;           // rows filled so far
    Item filledHand;    // the support tome on the mouse when the box was filled
    float nextY;

    void Start()
    {
        equipment = FindAnyObjectByType<EquipmentManager>(FindObjectsInactive.Include);
        compareText.gameObject.SetActive(false);
        statText.gameObject.SetActive(false);
        typeText.color = Soft;

        rule = (RectTransform)new GameObject("Rule", typeof(RectTransform), typeof(Image)).transform;
        rule.SetParent(box, false);
        rule.anchorMin = rule.anchorMax = rule.pivot = new Vector2(0f, 1f);
        var line = rule.GetComponent<Image>();
        line.color = new Color32(200, 184, 168, 255);
        line.raycastTarget = false;

        elementIcon = new GameObject("Element", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        elementIcon.raycastTarget = false;
        RectTransform icon = elementIcon.rectTransform;
        icon.SetParent(box, false);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
        icon.sizeDelta = new Vector2(IconSize, IconSize);

        // Near the edges a tall box can lie under the mouse: it must never catch a click.
        box.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        box.gameObject.SetActive(false);
    }

    void Update()
    {
        Item item = ItemUnderPointer();
        Item hand = InventoryManager.Instance != null ? InventoryManager.Instance.Hand.Item : null;
        // Nothing while he holds something; but a support tome over a skill tome says what would happen.
        if (item == null || hand != null && (Support.Of(hand) == null || Tome.Of(item) == null))
        {
            hovered = null;
            box.gameObject.SetActive(false);
            return;
        }

        bool details = GameInput.DetailsHeld;
        int have = ManaStones.GradeOf(item) != null ? Have(item) : 0;
        if (item != hovered || shownIn != filledIn || details != detailed || have != stonesHad || hand != filledHand)
        {
            filledHand = hand;
            filledIn = shownIn;
            if (item != hovered) hoverTime = 0f;
            hovered = item;
            detailed = details;
            stonesHad = have;
            if (hand != null) FillPutting(item, Support.Of(hand));
            else Fill(item);
        }

        hoverTime += Time.unscaledDeltaTime;
        if (hoverTime < delay) return;

        box.gameObject.SetActive(true);
        Place();
    }

    Item ItemUnderPointer()
    {
        if (EventSystem.current == null) return null;
        pointer ??= new PointerEventData(EventSystem.current);
        pointer.position = GameInput.PointerPosition;
        hits.Clear();
        EventSystem.current.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            if (hit.gameObject.transform.IsChildOf(box)) continue;
            Item item = SlotGridView.ItemShownAt(hit.gameObject.transform);
            if (item != null) { shownIn = hit.gameObject.transform; return item; }
        }
        return null;
    }

    // ------------------------------------------------------------ what it says

    void Fill(Item item)
    {
        used = 0;
        nextY = FirstRow;
        rule.gameObject.SetActive(false);
        elementIcon.gameObject.SetActive(false);
        nameText.text = item.Label;
        nameText.color = RarityLook.OnPaper(item.Rarity);
        typeText.text = item.itemType;

        bool more = true; // is there anything to add with Alt
        if (item.IsGear) FillGear(item);
        else if (Tome.Of(item) is { } tome)
        {
            FillTome(item, tome);
            more = false;
        }
        else if (Support.Of(item) is { } page)
        {
            Row(Percent(page) + " damage", better);
            Row($"The skill takes {page.wait * 100f:0}% longer", worse);
            Row("Drop it on a skill tome", Soft);
            more = false;
        }
        else if (ManaStones.GradeOf(item) != null) FillStone(item);
        else if (item.heals > 0f)
        {
            Row($"Restores {item.heals} life", Ink);
            Row(GameInput.PotionWords, Soft);
            more = false;
        }
        else if (detailed) Row("No use yet.", Ink); // materials and cores: nothing in the game takes them so far
        if (more && !detailed) Row($"Hold {GameInput.DetailsKey} for details", Off);
        if (TradeWindow.SaysOfPrice(shownIn, item, out string who, out string coins)) Row(who, Soft, coins, Ink);
        Fit();
    }

    static readonly Color32 Violet = new Color32(110, 70, 170, 255);

    static string Percent(Support s) => $"+{s.damage * 100f:0}%";

    // A skill tome. With a support tome in it: the new numbers, and how to take it out.
    void FillTome(Item item, Tome tome)
    {
        var held = Support.In(item).ToList();
        string[] parts = tome.Words(Support.PowerOf(item)).Split('\n');
        for (int i = 0; i < parts.Length; i++) Row(parts[i], i == 1 && held.Count > 0 ? better : (Color)Ink);
        float wait = Support.WaitOf(item);
        if (tome is BoltStep)
        {
            Row("Kills it within 1 s", Soft, "ready at once", Ink);
            Row("Otherwise", Soft, $"{tome.WaitSeconds(wait) - 1f:0.##} s", held.Count > 0 ? worse : (Color)Ink);
        }
        else if (tome.cooldown > 0f) Row("Ready again after", Soft, $"{tome.WaitSeconds(wait):0.##} s", held.Count > 0 ? worse : (Color)Ink);
        else if (wait > 1f) Row($"Swings {(wait - 1f) * 100f:0}% slower", worse);
        else Row("Always ready", Soft);
        if (held.Count == 0)
        {
            Row("Put it on the bar and press its key,", Soft);
            Row($"or in the Basic attack spot: {GameInput.AttackKey}", Soft);
            return;
        }
        foreach (Support s in held) Row("Holds: " + s.label, Violet, Percent(s) + " damage", better);
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen && !TradeWindow.IsOpen)
            Row($"Right click: take {held[^1].label} out", Soft);
    }

    // A support tome on the mouse, over a skill tome.
    void FillPutting(Item item, Support page)
    {
        used = 0;
        nextY = FirstRow;
        rule.gameObject.SetActive(false);
        elementIcon.gameObject.SetActive(false);
        Tome tome = Tome.Of(item);
        nameText.color = RarityLook.OnPaper(item.Rarity);
        typeText.text = item.itemType;
        if (item.Supports.Count >= Support.Places || item.Supports.Contains(page.item))
        {
            nameText.text = item.Label;
            foreach (Support s in Support.In(item)) Row("Already holds " + s.label, worse);
        }
        else
        {
            nameText.text = $"Put {page.label} into {item.Label}";
            float power = Support.PowerOf(item), wait = Support.WaitOf(item);
            Row(tome.damageWords, Soft, $"{tome.damage * power:0.##}x > {tome.damage * (power + page.damage):0.##}x", better);
            if (tome.cooldown > 0f) Row("Ready again after", Soft, $"{tome.WaitSeconds(wait):0.##} s > {tome.WaitSeconds(wait + page.wait):0.##} s", worse);
            else Row($"Swings {(wait + page.wait - 1f) * 100f:0}% slower", worse);
            Row("Click to put it in", Soft);
        }
        Fit();
    }

    static int Have(Item stone) =>
        InventoryManager.Instance != null ? Crafting.Count(stone, InventoryManager.Instance.Slots) : 0;

    void FillStone(Item stone)
    {
        var uses = Crafting.Uses(stone);
        bool locked = uses.Count == 0;
        typeText.text = locked ? "Craft not found out yet" : "Craft: " + uses[0].plan.action;
        if (!detailed) return;

        if (locked)
        {
            Row("Locked: nobody knows its craft yet,", Ink);
            Row("so it can't be used.", Ink);
            Rule();
            Row("You have", Soft, stonesHad.ToString(), Ink);
            return;
        }

        Crafting.Plan plan = uses[0].plan;
        string lines = plan.minLines == plan.maxLines ? $"{plan.maxLines} lines" : $"{plan.minLines} or {plan.maxLines} random lines";
        Row(plan.action == CraftAction.Reshape ? "Rolls all lines again." : $"Makes gear {plan.becomes}, with {lines}.", Ink);
        Rule();
        Row("Works on", Soft, string.Join(" and ", uses.Select(u => u.on)) + " gear", Ink);
        bool oneCost = uses.All(u => u.plan.cost == plan.cost);
        Row("Costs", Soft, oneCost ? Ranks.Stones(plan.cost, plan.stone) : string.Join(", ", uses.Select(u => $"{u.plan.cost} on {u.on}")), Ink);
        Row("You have", Soft, stonesHad.ToString(), uses.Any(u => stonesHad >= u.plan.cost) ? Ink : worse);
        Row("Can be lost", Soft, plan.risk <= 0f ? "Nothing" : plan.risk >= 100f ? "All old lines" : $"{plan.risk:0.#}%: one line is swapped",
            plan.risk <= 0f ? Ink : worse);
    }

    /// <summary>"sword", "chest armour"</summary>
    public static string KindOf(Item item)
    {
        WeaponData weapon = ItemLookup.FindWeaponData(item.itemName);
        // "Long Sword" is a sword.
        string kind = weapon != null && !string.IsNullOrEmpty(weapon.weaponClass) ? weapon.weaponClass.Split(' ').Last()
            : item.equipSlot <= EquipSlot.Legs ? item.equipSlot + " armour" : item.equipSlot.ToString();
        return kind.ToLowerInvariant();
    }

    void FillGear(Item item)
    {
        WeaponData weapon = ItemLookup.FindWeaponData(item.itemName);
        typeText.text = $"{item.Rarity} {KindOf(item)} - {Ranks.Name(item.grade)}";

        if (weapon != null && item.Element == Element.Physical) Row($"Damage {weapon.Total}", Ink);
        else if (weapon != null) ElementRow(item.Element, $"{item.Element} damage {weapon.Total}");
        if (item.lessDamage > 0f) Row($"-{item.lessDamage:0.#}% physical damage taken", Ink);

        // Grey: a line for another element than the hero's hits have with this item on.
        var stats = PlayerStats.Instance;
        bool known = stats != null && equipment != null;
        GearBonus with = known ? equipment.BonusWith(item) : default;
        Element hit = known ? stats.HitElement(with) : item.Element;
        foreach (ItemLine line in item.Lines)
        {
            bool perfect = line.strength == LineStrength.Perfect;
            Element? needs = Gear.Needs(line.kind);
            bool unused = needs != null && (known ? !stats.Counts(needs.Value, with) : needs != hit);
            Color color = unused ? Off : RarityLook.OnPaper(perfect ? Rarity.Rare : Rarity.Magic);
            if (!detailed) { Row(Gear.Words(line) + (perfect ? "  PERFECT" : ""), color); continue; }
            Row(Gear.Words(line), color, Gear.StrengthWords(line), color);
            Row(unused ? $"Does nothing: your hits are {hit.ToString().ToLowerInvariant()}." : Gear.Does(line.kind), Soft);
        }

        if (!string.IsNullOrEmpty(item.effect))
            foreach (string part in item.effect.Split('\n')) Row(part, RarityLook.OnPaper(item.Rarity));
        if (!string.IsNullOrEmpty(item.flavour)) Row("\"" + item.flavour + "\"", Soft);
        if (detailed && item.Lines.Count == 0)
            Row(item.Rarity == Rarity.Unique ? Crafting.PlanFor(item, null, 0).why + "." : "No lines. Mana stones can add them.", Soft);

        if (!known) return;
        Rule();
        if (equipment.GetEquipped(item.equipSlot) == item) { Row("Equipped", Soft); return; }

        // The hero's real numbers with this on instead, so caps and skills count.
        Row("If equipped:", Soft);
        PlayerStats.Sheet now = stats.Calculate();
        PlayerStats.Sheet then = stats.CalculateWith(with,
            item.equipSlot == EquipSlot.Weapon ? weapon : PlayerCombatStats.Instance.CurrentWeapon);
        int before = used;
        Change("Damage", then.damage - now.damage, "0.#", "");
        Change("Attack speed", (then.attackSpeed - now.attackSpeed) * 100f, "0", "%");
        Change("Crit chance", (then.crit - now.crit) * 100f, "0", "%");
        Change("Life", then.life - now.life, "0", "");
        GearBonus worn = stats.Gear;
        Change("Crit damage", (then.critDamage - now.critDamage) * 100f, "0", "%");
        Change("Boss damage", (with.bossDamage - worn.bossDamage) * 100f, "0", "%");
        Change("Life steal", (with.lifeSteal - worn.lifeSteal) * 100f, "0.#", "%");
        Change("Life on kill", with.lifeOnKill - worn.lifeOnKill, "0", "");
        Change("Physical damage taken", (now.lessDamage - then.lessDamage) * 100f, "0", "%", lessIsBetter: true);
        for (Element e = Element.Fire; e <= Element.Lightning; e++)
            Change($"{e} resistance", (PlayerStats.ResistFor(with, e) - PlayerStats.ResistFor(worn, e)) * 100f, "0", "%");
        Change("Dodge", (then.dodge - now.dodge) * 100f, "0", "%");
        Change("Move speed", (with.moveSpeed - worn.moveSpeed) * 100f, "0", "%");
        Change("Stone find", (with.stoneFind - worn.stoneFind) * 100f, "0", "%");
        if (used == before) Row("No change", Soft);
    }

    void Change(string what, float by, string format, string unit, bool lessIsBetter = false)
    {
        string number = Mathf.Abs(by).ToString(format);
        if (number == "0") return;
        Row(what, Ink, (by > 0f ? "+" : "-") + number + unit, by > 0f != lessIsBetter ? better : worse);
    }

    // ------------------------------------------------------------ layout

    void Row(string text, Color color, string number = "", Color numberColor = default)
    {
        if (used == rows.Count) rows.Add((Instantiate(statText, box), Instantiate(statText, box)));
        var (left, right) = rows[used++];
        left.text = text;
        left.color = color;
        right.text = number;
        right.color = numberColor;
        right.alignment = TextAlignmentOptions.Right;
        left.rectTransform.anchoredPosition = right.rectTransform.anchoredPosition = new Vector2(Side, -nextY);
        nextY += RowHeight;
    }

    /// <summary>A higher row with the element's icon in front.</summary>
    void ElementRow(Element element, string text)
    {
        int index = (int)element - 1;
        Sprite icon = index < elementIcons.Length ? elementIcons[index] : null;
        float top = nextY;
        if (icon != null) nextY += (IconSize - 10f) / 2f;
        Row(text, RarityLook.OnPaper(element));
        if (icon == null) return;

        elementIcon.gameObject.SetActive(true);
        elementIcon.sprite = icon;
        elementIcon.rectTransform.anchoredPosition = new Vector2(Side, -top);
        rows[used - 1].left.rectTransform.anchoredPosition += new Vector2(IconSize + IconGap, 0f);
        nextY = top + IconSize + 3f;
    }

    void Rule()
    {
        rule.gameObject.SetActive(true);
        rule.anchoredPosition = new Vector2(Side, -nextY);
        nextY += RuleGap;
    }

    void Fit()
    {
        float inside = Mathf.Max(MinWidth - 2f * Side, nameText.preferredWidth, typeText.preferredWidth);
        for (int i = 0; i < used; i++)
        {
            float number = rows[i].right.text != "" ? Between + rows[i].right.preferredWidth : 0f;
            float indent = rows[i].left.rectTransform.anchoredPosition.x - Side;
            inside = Mathf.Max(inside, indent + rows[i].left.preferredWidth + number);
        }
        inside = Mathf.Ceil(inside / 2f) * 2f; // the art is drawn at 2x: whole steps only

        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i < used;
            rows[i].left.gameObject.SetActive(on);
            rows[i].right.gameObject.SetActive(on);
            rows[i].left.rectTransform.sizeDelta = rows[i].right.rectTransform.sizeDelta = new Vector2(inside, 10f);
        }
        rule.sizeDelta = new Vector2(inside, 1f);
        box.sizeDelta = new Vector2(inside + 2f * Side, Mathf.Ceil((nextY + 5f) / 2f) * 2f);
    }

    /// <summary>Next to the mouse, flipped if it would leave the screen.</summary>
    void Place()
    {
        var canvas = box.GetComponentInParent<Canvas>().rootCanvas;
        var canvasRect = (RectTransform)canvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, GameInput.PointerPosition,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 local);

        Vector2 size = box.rect.size;
        Vector2 half = canvasRect.rect.size * 0.5f;
        Vector2 pos = local + offset; // box pivot is its top-left corner
        if (pos.x + size.x > half.x) pos.x = local.x - offset.x - size.x;
        pos.x = Mathf.Max(pos.x, -half.x);
        if (pos.y - size.y < -half.y) pos.y = Mathf.Min(local.y - offset.y + size.y, half.y);
        box.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
    }
}
