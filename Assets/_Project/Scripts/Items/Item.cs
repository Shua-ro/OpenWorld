using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One item. Potions and stones are all alike and stack; every piece of gear is its own copy with a rarity and lines.
/// An item is never changed after it is made: crafting makes a new one with <see cref="With"/> and puts it in the slot.
/// </summary>
[Serializable]
public class Item
{
    [Tooltip("Also what save files store: don't rename it, change Display Name instead.")]
    public string itemName;
    [Tooltip("What the player reads. Empty = Item Name.")]
    public string displayName;
    public Sprite icon;
    [Tooltip("Optional: the icon moves through these in the slots.")]
    public Sprite[] iconFrames;
    public string itemType;
    public EquipSlot equipSlot;
    [Tooltip("Gear only: how strong the base is.")]
    public Grade grade;
    [Tooltip("Armour: how much less damage the hero takes, in percent, without its lines.")]
    public float lessDamage;
    [Tooltip("Life given back when drunk (Q). 0 = not a potion.")]
    public float heals;
    [Tooltip("A skill tome: its number in the hotbar uses the class of the same name in Player/Tomes.")]
    public bool isTome;
    [Tooltip("Given by somebody in the story: merchants pay nothing for it and it can't be broken down.")]
    public bool gift;
    [TextArea, Tooltip("Uniques: what is special about it, for the tooltip. The effect itself is on the Weapon.")]
    public string effect;
    [Tooltip("Uniques: the quote at the bottom of the tooltip.")]
    public string flavour;

    [Tooltip("Leave this on Common: Magic and Rare are rolled. Unique = hand-made.")]
    [SerializeField] Rarity rarity;
    [SerializeField, Tooltip("Weapons: the damage type of its hits. The ones that drop roll it.")] Element element;
    [SerializeField, HideInInspector] string title; // a Rare's own name
    [SerializeField, HideInInspector] List<ItemLine> lines = new();

    [SerializeField, HideInInspector] List<string> supports; // a skill tome: the item names of the support tomes in it

    static readonly ItemLine[] NoLines = new ItemLine[0];
    static readonly string[] NoSupports = new string[0];

    public bool IsGear => equipSlot != EquipSlot.None;
    public bool IsArmour => equipSlot == EquipSlot.Head || equipSlot == EquipSlot.Chest || equipSlot == EquipSlot.Legs || equipSlot == EquipSlot.Cape;
    public Rarity Rarity => rarity;
    public Element Element => element;
    public string Title => title;
    public IReadOnlyList<ItemLine> Lines => lines != null ? lines : NoLines;

    public string Label
    {
        get
        {
            if (!string.IsNullOrEmpty(title)) return title;
            return rarity == Rarity.Magic ? LootRules.MagicWord + " " + BaseName : BaseName;
        }
    }

    /// <summary>"Iron Sword", also for a Rare with its own name.</summary>
    public string BaseName => string.IsNullOrEmpty(displayName) ? itemName : displayName;

    /// <summary>A new item of the same kind with this rarity and these lines.</summary>
    public Item With(Rarity newRarity, string newTitle, IEnumerable<ItemLine> newLines)
    {
        var copy = (Item)MemberwiseClone();
        copy.rarity = newRarity;
        copy.title = newTitle ?? "";
        copy.lines = newLines != null ? new List<ItemLine>(newLines) : new List<ItemLine>();
        return copy;
    }

    /// <summary>The same item with another damage type. Its rarity and lines stay.</summary>
    public Item WithElement(Element newElement)
    {
        Item copy = Copy();
        copy.element = newElement;
        return copy;
    }

    public Item Copy() => With(rarity, title, lines);

    public IReadOnlyList<string> Supports => supports != null ? supports : NoSupports;

    /// <summary>A copy that holds these support tomes.</summary>
    public Item WithSupports(IEnumerable<string> names)
    {
        Item copy = Copy();
        copy.supports = new List<string>(names);
        return copy;
    }
}

// Save files store these numbers too: only add at the end.
public enum EquipSlot { None, Head, Chest, Legs, Weapon, Shield, Ring, Amulet, Cape }

// Save files store the numbers of the four below: only add at the end, never reorder.
public enum Rarity { Common = 0, Magic = 1, Rare = 2, Unique = 3 }
public enum LineKind
{
    Damage = 0, AttackSpeed = 1, Crit = 2, Life = 3,
    CritDamage = 4, LifeSteal = 5, LifeOnKill = 6, BossDamage = 7, MoveSpeed = 8, Dodge = 9, StoneFind = 10, LessDamage = 11,
    Fire = 12, Ice = 13, Wind = 14, Lightning = 15,
    FireResist = 16, IceResist = 17, WindResist = 18, LightningResist = 19,
}
public enum LineStrength { Weak = 0, Good = 1, Perfect = 2 }
public enum Element { Physical = 0, Fire = 1, Ice = 2, Wind = 3, Lightning = 4 }

public enum Grade { F, E, D, C, B, A, S }

/// <summary>How the player reads a grade: never the letter alone.</summary>
public static class Ranks
{
    public static string Name(object grade) => grade + " Rank";       // a Grade or its letter
    public static string Stones(int count, object grade) => $"{count} {Name(grade)} stone{(count == 1 ? "" : "s")}";
}

/// <summary>One random line on a piece of gear. The rolled number itself is kept, so changing LootRules later leaves old items alone.</summary>
[Serializable]
public struct ItemLine
{
    public LineKind kind;
    public LineStrength strength;
    public int value; // percent, or points of life; tenths where LootRules says so
}
