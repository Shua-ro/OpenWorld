using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Stats tab: spend points, see what they change, and where Damage, Life,
/// Crit chance and Armour (with the rest that gear gives) come from. Redraws only when something changes.
/// Built by Tools > OpenWorld > Build Inventory UI. Arrays follow the Stat order
/// (Strength, Dexterity, Intellect) and the Value order below.
/// </summary>
public class CharacterStatsView : MonoBehaviour
{
    public enum Value { DamagePerSecond, Damage, AttacksPerSecond, Crit, Life, Regen, Dash, Armour, FireResist, IceResist, WindResist, LightningResist }

    public EquipmentManager equipment;
    public TMP_Text header;
    public Image[] rowHighlights;
    public TMP_Text[] attributeValues;
    public Button[] plusButtons;
    public Image[] plusFills;
    public GameObject[] maxLabels;
    public TMP_Text[] values;
    public Button undoButton;
    public RectTransform breakdown;
    public TMP_Text[] breakdownLeft, breakdownRight;

    public Color ink = new Color32(62, 46, 38, 255);
    public Color soft = new Color32(122, 104, 88, 255);
    public Color pointsText = new Color32(92, 42, 6, 255);
    public Color preview = new Color32(22, 72, 31, 255);
    public Color plusNormal = new Color32(228, 174, 81, 255);
    public Color plusHover = new Color32(244, 204, 120, 255);

    PlayerStats stats;
    PlayerCombatStats combat;
    int hovered = -1;          // attribute whose + is under the pointer or focused
    Value? explained;          // value whose sources are showing

    void Awake()
    {
        for (int i = 0; i < plusButtons.Length; i++)
        {
            var stat = (Stat)i;
            plusButtons[i].onClick.AddListener(() => { if (stats != null) { stats.Spend(stat); Sfx.Play(Sound.Learn); } });
        }
        AddArmourRow();
        AddResistSigns();
        undoButton.onClick.AddListener(() => { if (stats != null) { stats.Undo(); Sfx.Play(Sound.Click); } });
    }

    // One more row under Dash delay than the scene has: copies of the Life row.
    void AddArmourRow()
    {
        Transform page = values[(int)Value.Life].transform.parent;
        RectTransform Copy(string name)
        {
            var copy = (RectTransform)Instantiate(page.Find(name + (int)Value.Life), page);
            copy.name = name + (int)Value.Armour;
            copy.anchoredPosition += Vector2.down * 17f * (Value.Armour - Value.Life);
            return copy;
        }
        Copy("Key").GetComponent<TMP_Text>().text = "Armour";
        System.Array.Resize(ref values, (int)Value.Armour + 1);
        values[(int)Value.Armour] = Copy("Number").GetComponent<TMP_Text>();
        Copy("Hover").GetComponent<StatHover>().index = (int)Value.Armour;
    }

    // Four signs with a number each, left of Undo. The pictures are the tooltip's.
    void AddResistSigns()
    {
        var tooltip = FindAnyObjectByType<ItemTooltip>(FindObjectsInactive.Include);
        var like = values[(int)Value.Armour];
        Transform page = like.transform.parent;
        System.Array.Resize(ref values, (int)Value.LightningResist + 1);
        for (int i = 0; i < 4; i++)
        {
            float x = 201f + 42f * i;
            RectTransform Place(RectTransform rect, float left, float top, float width, float height)
            {
                rect.SetParent(page, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(left, -top);
                rect.sizeDelta = new Vector2(width, height);
                return rect;
            }
            var sign = new GameObject("ResistSign" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Place(sign.rectTransform, x, 243f, 20f, 20f);
            sign.raycastTarget = false;
            if (tooltip != null && i < tooltip.elementIcons.Length) sign.sprite = tooltip.elementIcons[i];

            var number = Instantiate(like, page);
            number.name = "ResistNumber" + i;
            Place(number.rectTransform, x + 21f, 245f, 21f, 16f);
            number.alignment = TextAlignmentOptions.Left;
            number.raycastTarget = false;
            values[(int)Value.FireResist + i] = number;

            var area = new GameObject("ResistHover" + i, typeof(RectTransform), typeof(Image), typeof(StatHover));
            Place((RectTransform)area.transform, x, 243f, 42f, 20f);
            area.GetComponent<Image>().color = Color.clear;
            var hover = area.GetComponent<StatHover>();
            (hover.view, hover.index) = (this, (int)Value.FireResist + i);
        }
    }

    // The tab is only opened by the player, so both scenes are loaded by now.
    void OnEnable()
    {
        stats = PlayerStats.Instance;
        combat = PlayerCombatStats.Instance;
        if (stats != null) stats.Changed += Redraw;
        if (combat != null) combat.StatsChanged += Redraw;
        if (BasicAttack.Instance != null) BasicAttack.Instance.Slots.SlotChanged += SpotChanged;
        Redraw();
    }

    void OnDisable()
    {
        if (stats != null) stats.Changed -= Redraw;
        if (combat != null) combat.StatsChanged -= Redraw;
        if (BasicAttack.Instance != null) BasicAttack.Instance.Slots.SlotChanged -= SpotChanged;
        hovered = -1;
        explained = null;
        breakdown.gameObject.SetActive(false);
    }

    void SpotChanged(int slot) => Redraw();

    /// <summary>The pointer or focus entered (or left) a + button.</summary>
    public void Preview(int attribute, bool on)
    {
        if (on) hovered = attribute;
        else if (hovered == attribute) hovered = -1;
        Redraw();
    }

    /// <summary>The pointer entered (or left) a Damage, Life, Crit or Armour row.</summary>
    public void Explain(Value value, bool on)
    {
        if (on) explained = value;
        else if (explained == value) explained = null;
        DrawBreakdown();
    }

    void Redraw()
    {
        if (stats == null) return;

        int points = stats.Points;
        header.text = points > 0 ? $"{points} point{(points == 1 ? "" : "s")} to spend" : "ATTRIBUTES";
        header.color = points > 0 ? pointsText : ink;

        for (int i = 0; i < plusButtons.Length; i++)
        {
            bool maxed = stats.IsMaxed((Stat)i);
            bool canBuy = points > 0 && !maxed;
            if (!canBuy && hovered == i) hovered = -1;

            attributeValues[i].text = stats.Get((Stat)i).ToString();
            plusButtons[i].gameObject.SetActive(canBuy);
            maxLabels[i].SetActive(maxed);
            plusFills[i].color = hovered == i ? plusHover : plusNormal;
            rowHighlights[i].enabled = hovered == i;
        }
        undoButton.gameObject.SetActive(stats.CanUndo);

        PlayerStats.Sheet now = stats.Calculate();
        PlayerStats.Sheet shown = hovered >= 0 ? stats.Calculate((Stat)hovered) : now;
        for (int i = 0; i < values.Length; i++)
        {
            string text = Format((Value)i, shown);
            values[i].text = text;
            values[i].color = text != Format((Value)i, now) ? preview : ink;
            if (i >= (int)Value.FireResist && text == "0%") values[i].color = soft;
        }
        DrawBreakdown();
    }

    static Element ElementOf(Value value) => Element.Fire + (value - Value.FireResist);

    string Format(Value value, PlayerStats.Sheet s)
    {
        if (value >= Value.FireResist) return Percent(PlayerStats.ResistFor(stats.Gear, ElementOf(value)));
        switch (value)
        {
            case Value.DamagePerSecond: return s.hasWeapon ? Mathf.RoundToInt(s.damagePerSecond).ToString() : "-";
            case Value.Damage: return !s.hasWeapon ? "-" : s.damage < 20f ? s.damage.ToString("0.0") : Mathf.RoundToInt(s.damage).ToString();
            case Value.AttacksPerSecond: return s.attacksPerSecond.ToString("0.0");
            case Value.Crit: return $"{Mathf.RoundToInt(s.crit * 100f)}%";
            case Value.Life: return Mathf.RoundToInt(s.life).ToString();
            case Value.Armour: return Percent(s.lessDamage);
            case Value.Regen: return $"{s.regen:0.0}/s";
            default: return $"{s.dash:0.00}s";
        }
    }

    static string Percent(float share) => $"{share * 100f:0.#}%";

    void DrawBreakdown()
    {
        if (stats == null || explained == null) { breakdown.gameObject.SetActive(false); return; }

        PlayerStats.Sheet now = stats.Calculate();
        var lines = new List<(string, string)>();
        int str = stats.Get(Stat.Strength), dex = stats.Get(Stat.Dexterity);
        var skills = PlayerSkills.Instance;
        float Tree(Mod mod) => skills != null ? skills.Sum(mod) : 0f;

        if (explained == Value.Damage)
        {
            lines.Add(("Damage", Format(Value.Damage, now)));
            if (!now.hasWeapon) lines.Add(("No weapon equipped", ""));
            else
            {
                Item weapon = equipment != null ? equipment.GetEquipped(EquipSlot.Weapon) : null;
                lines.Add((weapon != null ? weapon.Label : "Weapon", combat.TotalDamage.ToString()));
                if (stats.SwingPower != 1f) lines.Add(("Sword swing", $"x{stats.SwingPower:0.#}"));
                if (str > 0) lines.Add(($"Strength {str}", "+" + Percent(PlayerStats.StrDamage * str)));
                if (stats.Gear.damage > 0f) lines.Add(("Gear", $"+{Mathf.RoundToInt(stats.Gear.damage * 100f)}%"));
                if (PlayerStats.Cutting != null && Support.PowerOf(BasicAttack.Item) != 1f)
                    lines.Add((PlayerStats.Cutting.label, $"x{Support.PowerOf(BasicAttack.Item):0.##}"));
                Element hit = stats.BasicElement(stats.Gear);
                if (hit != Element.Physical) lines.Add(($"{hit} gear", "+" + Percent(stats.Gear.Matching(hit))));
                if (Tree(Mod.Damage) > 0f) lines.Add(("Skills", $"+{Mathf.RoundToInt(Tree(Mod.Damage) * 100f)}%"));
                if (skills != null && skills.NormalHitFactor < 1f) lines.Add(("All In", "-10%"));
                if (skills != null && skills.DamageFactor < 1f) lines.Add(("Unbroken", "-10%"));
                if (stats.Gear.bossDamage > 0f) lines.Add(("Against bosses", "+" + Percent(stats.Gear.bossDamage)));
            }
        }
        else if (explained == Value.Life)
        {
            lines.Add(("Life", Format(Value.Life, now)));
            lines.Add(("Base", Mathf.RoundToInt(stats.BaseLife).ToString()));
            if (stats.Level > 1) lines.Add(($"Level {stats.Level}", $"+{Mathf.RoundToInt(PlayerStats.LifePerLevel * (stats.Level - 1))}"));
            if (str > 0) lines.Add(($"Strength {str}", $"+{PlayerStats.StrLife * str:0}"));
            if (stats.Gear.life > 0f) lines.Add(("Gear", $"+{Mathf.RoundToInt(stats.Gear.life)}"));
            if (Tree(Mod.Life) > 0f) lines.Add(("Skills", $"+{Mathf.RoundToInt(Tree(Mod.Life))}"));
            if (skills != null && skills.Has(Power.TwinDash)) lines.Add(("Twin Dash", "-10%"));
        }
        else if (explained == Value.Armour)
        {
            GearBonus gear = stats.Gear;
            void Add(string what, float share, string sign) { if (share > 0f) lines.Add((what, sign + Percent(share))); }
            lines.Add(("Physical hits", (now.lessDamage > 0f ? "-" : "") + Percent(now.lessDamage)));
            Add("Armour worn", gear.armour, "-");
            Add("Gear", gear.lessDamage, "-");
            Add("Dodge", now.dodge, "");
            Add("Life steal", gear.lifeSteal, "");
            if (gear.lifeOnKill > 0f) lines.Add(("Life on kill", $"+{gear.lifeOnKill:0}"));
            Add("Move speed", gear.moveSpeed, "+");
            Add("Stone find", gear.stoneFind, "+");
        }
        else if (explained >= Value.FireResist)
        {
            Element element = ElementOf(explained.Value);
            GearBonus gear = stats.Gear;
            lines.Add(($"{element} resistance", Format(explained.Value, now)));
            if (gear.Resist(element) > 0f) lines.Add(("Gear", Percent(gear.Resist(element))));
            float over = gear.Resist(element) - LootRules.MaxResist / 100f;
            if (over > 0.001f) lines.Add(("Over the limit", "-" + Percent(over)));
            lines.Add(("A hit of 100", Mathf.RoundToInt(100f * PlayerStats.LeftOfHit(gear, element)).ToString()));
            lines.Add(($"At most {LootRules.MaxResist:0}%", ""));
        }
        else
        {
            lines.Add(("Crit chance", Format(Value.Crit, now)));
            lines.Add(("Base", $"{Mathf.RoundToInt(PlayerStats.BaseCrit * 100f)}%"));
            if (dex > 0) lines.Add(($"Dexterity {dex}", "+" + Percent(PlayerStats.DexCrit * dex)));
            if (stats.Gear.crit > 0f) lines.Add(("Gear", $"+{Mathf.RoundToInt(stats.Gear.crit * 100f)}%"));
            if (Tree(Mod.Crit) > 0f) lines.Add(("Skills", $"+{Mathf.RoundToInt(Tree(Mod.Crit) * 100f)}%"));
            if (Titles.Crit > 0f) lines.Add(("Title", $"+{Mathf.RoundToInt(Titles.Crit * 100f)}%"));
            int over = Mathf.RoundToInt((PlayerStats.BaseCrit + PlayerStats.DexCrit * dex + Tree(Mod.Crit) + stats.Gear.crit + Titles.Crit - PlayerStats.MaxCrit) * 100f);
            if (over > 0) lines.Add(($"Cap {Mathf.RoundToInt(PlayerStats.MaxCrit * 100f)}%", $"-{over}%"));
            lines.Add(("Crit damage", $"{Mathf.RoundToInt(now.critDamage * 100f)}%"));
        }

        while (breakdownLeft.Length < lines.Count) { AddRow(ref breakdownLeft); AddRow(ref breakdownRight); }
        for (int i = 0; i < breakdownLeft.Length; i++)
        {
            bool used = i < lines.Count;
            breakdownLeft[i].text = used ? lines[i].Item1 : "";
            breakdownRight[i].text = used ? lines[i].Item2 : "";
        }
        breakdown.sizeDelta = new Vector2(breakdown.sizeDelta.x, 14 + 13 * lines.Count);
        breakdown.gameObject.SetActive(true);
    }

    // One more line than the scene has: a copy of the last one, a step lower.
    static void AddRow(ref TMP_Text[] column)
    {
        TMP_Text last = column[column.Length - 1];
        TMP_Text row = Instantiate(last, last.transform.parent);
        row.rectTransform.anchoredPosition = last.rectTransform.anchoredPosition + Vector2.down * 13f;
        System.Array.Resize(ref column, column.Length + 1);
        column[column.Length - 1] = row;
    }
}
