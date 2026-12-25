/// <summary>
/// Every number behind loot, in one place: what enemies drop, rarity and lines. Items that already exist keep what they rolled.
/// Chances are percentages. The plan is in Loot_Proposal.md.
/// </summary>
public static class LootRules
{
    // How strong a line is. The rest is Weak.
    public const float Perfect = 5f, Good = 25f;

    // How many lines. Common has none.
    public const float MagicSecondLine = 50f;
    public const int RareLines = 3;

    /// <summary>Rarity of a piece of gear that drops. The rest is Common.</summary>
    public struct Odds { public float magic, rare; }

    // ------------------------------------------------------------ what enemies drop: one table each

    /// <summary>Each row is rolled on its own.</summary>
    public class Table
    {
        public Drop[] items = new Drop[0];
        public float stone;         // one mana stone, of a grade picked from Stones
        public float gear;          // one piece of gear...
        public Odds rarity;         // ...of this rarity
        public Grade? grade;        // ...and this grade. Left out = the zone's, see ZoneGrades below
        public string unique;       // comes instead of the gear
        public float uniqueChance;
        public int uniqueBy;        // certain at this win at the latest, if it hasn't dropped since the last one
    }

    public class Drop
    {
        public string item;         // its itemName
        public float chance = 100f;
        public int count = 1;
        public string onlyIn;       // a zone's scene name. Left out = everywhere
    }

    public static readonly Table Slime = new Table
    {
        stone = 50f,
        gear = 6f,
        rarity = new Odds { magic = 20.5f, rare = 1.5f },
        items = new[]
        {
            new Drop { item = "SlimeCore", chance = 6f },
            new Drop { item = "SlimeGel", chance = 25f },
            new Drop { item = "HealingMoss", chance = 8f, onlyIn = "WorldMap" }, // until there are green slimes
        },
    };

    public static readonly Table OldGulper = new Table
    {
        items = new[]
        {
            new Drop { item = "ManaStoneFGrade", count = 3 },
            new Drop { item = "ManaStoneEGrade" },
            new Drop { item = "SwallowedIron" },
            new Drop { item = "ManaStoneDGrade", chance = 12f },
        },
        gear = 100f,
        rarity = new Odds { magic = 55f, rare = 8f },
        grade = Grade.D,
        unique = "GulpersTooth",
        uniqueChance = 0.5f, // very hard to farm: it is the prize for beating him on the first try, see BossRoom
        uniqueBy = 200,
    };

    public static Table Of(Mob mob) => mob == Mob.OldGulper ? OldGulper : Slime;

    // Which stone, when an enemy drops one.
    public static readonly (string item, float share)[] Stones =
    {
        ("ManaStoneFGrade", 93f), ("ManaStoneEGrade", 6.5f), ("ManaStoneDGrade", 0.5f),
    };

    // How good the gear of ordinary enemies is, by scene name. A zone that isn't here gives F.
    static readonly (string zone, Grade grade)[] ZoneGrades = { ("WorldMap", Grade.F), ("DGrade", Grade.E) };

    public static Grade GradeOf(string zone)
    {
        foreach (var row in ZoneGrades) if (row.zone == zone) return row.grade;
        return Grade.F;
    }

    // ------------------------------------------------------------ lines

    public class Line
    {
        public LineKind kind;
        public string words;      // after the number
        public string does;       // for the tooltip while Alt is held. No numbers in it
        public string sign = "+"; // before it
        public float unit = 1f;   // the numbers are whole; 0.1 = they are tenths
        public float weight = Normal; // how often this kind is picked, against the others the slot can roll
        public (int min, int max) weak, good, perfect;
    }

    const float Often = 3f, Normal = 1f, Seldom = 0.5f;

    // A piece of gear never has the same kind twice.
    public static readonly Line[] Lines =
    {
        new Line { kind = LineKind.Damage,      words = "% damage",       weak = (6, 9),   good = (10, 13), perfect = (14, 15), weight = Often,
            does = "Your hits deal more damage." },
        new Line { kind = LineKind.AttackSpeed, words = "% attack speed", weak = (3, 5),   good = (6, 7),   perfect = (8, 8),
            does = "You swing faster." },
        new Line { kind = LineKind.Crit,        words = "% crit chance",  weak = (1, 2),   good = (3, 3),   perfect = (4, 4), weight = Often,
            does = "Your hits are crits more often." },
        new Line { kind = LineKind.Life,        words = " life",          weak = (10, 15), good = (16, 22), perfect = (23, 25), weight = Often,
            does = "You have more life." },
        new Line { kind = LineKind.CritDamage,  words = "% crit damage",  weak = (8, 12),  good = (13, 18), perfect = (19, 22),
            does = "Your crits deal more damage." },
        new Line { kind = LineKind.LifeSteal,   words = "% life steal",   weak = (5, 5),   good = (10, 10), perfect = (15, 15), unit = 0.1f, weight = Seldom,
            does = "Heals you for a share of your damage." },
        new Line { kind = LineKind.LifeOnKill,  words = " life on kill",  weak = (1, 2),   good = (3, 4),   perfect = (5, 5), weight = Seldom,
            does = "Heals you for every kill." },
        new Line { kind = LineKind.BossDamage,  words = "% boss damage",  weak = (8, 12),  good = (13, 17), perfect = (18, 20), weight = Seldom,
            does = "Your hits deal more damage to bosses." },
        new Line { kind = LineKind.MoveSpeed,   words = "% move speed",   weak = (2, 3),   good = (4, 5),   perfect = (6, 6),
            does = "You walk faster." },
        new Line { kind = LineKind.Dodge,       words = "% dodge",        weak = (1, 1),   good = (2, 2),   perfect = (3, 3),
            does = "A chance that a hit misses you." },
        new Line { kind = LineKind.StoneFind,   words = "% stone find",   weak = (4, 6),   good = (7, 9),   perfect = (10, 10),
            does = "Enemies drop mana stones more often." },
        new Line { kind = LineKind.LessDamage,  words = "% damage taken", weak = (1, 1),   good = (2, 2),   perfect = (3, 3), sign = "-",
            does = "Hits hurt you less." },
        new Line { kind = LineKind.Fire,        words = "% fire damage",      weak = (4, 6), good = (7, 9), perfect = (10, 10),
            does = "Only counts while your hits are fire." },
        new Line { kind = LineKind.Ice,         words = "% ice damage",       weak = (4, 6), good = (7, 9), perfect = (10, 10),
            does = "Only counts while your hits are ice." },
        new Line { kind = LineKind.Wind,        words = "% wind damage",      weak = (4, 6), good = (7, 9), perfect = (10, 10),
            does = "Only counts while your hits are wind." },
        new Line { kind = LineKind.Lightning,   words = "% lightning damage", weak = (4, 6), good = (7, 9), perfect = (10, 10),
            does = "Only counts while your hits are lightning." },
    };

    // Which kinds each slot can roll. How often: the weights above.
    static readonly LineKind[] WeaponLines =
    {
        LineKind.Damage, LineKind.AttackSpeed, LineKind.Crit, LineKind.CritDamage, LineKind.Life, LineKind.LifeSteal, LineKind.LifeOnKill,
        LineKind.BossDamage, LineKind.StoneFind, LineKind.Fire, LineKind.Ice, LineKind.Wind, LineKind.Lightning,
    };
    static readonly LineKind[] ArmourLines =
    {
        LineKind.Life, LineKind.LessDamage, LineKind.Dodge, LineKind.MoveSpeed, LineKind.StoneFind,
        LineKind.Fire, LineKind.Ice, LineKind.Wind, LineKind.Lightning,
    };
    public static LineKind[] LinesFor(EquipSlot slot) => slot == EquipSlot.Weapon ? WeaponLines : ArmourLines;

    // The most that everything worn can add up to.
    public const float MaxDodge = 30f, MaxLessDamage = 50f;

    // ------------------------------------------------------------ crafting

    // How many stones: F makes Common Magic, E rerolls every line, D makes Magic Rare.
    public const int AwakenCost = 3, ReshapeMagicCost = 1, ReshapeRareCost = 4, AscendCost = 1;
    // D: the chance that one old line is swapped for a random one.
    public const float AscendRisk = 25f;
    // Breaking gear down gives one of these. Common gives nothing.
    public const string MagicBreaksInto = "ManaStoneFGrade", RareBreaksInto = "ManaStoneEGrade";

    // ------------------------------------------------------------ elements

    // The element of a weapon that drops. Uniques have their own.
    public static readonly (Element element, float share)[] WeaponElements =
    {
        (Element.Physical, 60f), (Element.Fire, 10f), (Element.Ice, 10f), (Element.Wind, 10f), (Element.Lightning, 10f),
    };

    // ------------------------------------------------------------ armour

    /// <summary>A plain piece of armour. LootBuilder makes its prefab. Enemies never drop armour: merchants will sell it.</summary>
    public class ArmourBase
    {
        public string item, label;  // item: in save files, and the name of its picture
        public EquipSlot slot;
        public Grade grade;
        public float lessDamage;    // how much less damage the hero takes
    }

    public static readonly ArmourBase[] Armour =
    {
        new ArmourBase { item = "WornLeatherCap",      label = "Worn Leather Cap",      slot = EquipSlot.Head,  grade = Grade.F, lessDamage = 2f },
        new ArmourBase { item = "WornLeatherVest",     label = "Worn Leather Vest",     slot = EquipSlot.Chest, grade = Grade.F, lessDamage = 4f },
        new ArmourBase { item = "WornLeatherTrousers", label = "Worn Leather Trousers", slot = EquipSlot.Legs,  grade = Grade.F, lessDamage = 3f },
    };

    /// <summary>How much less damage this item gives by itself, without its lines. 0 = it isn't armour.</summary>
    public static float ArmourOf(Item item) => System.Array.Find(Armour, a => a.item == item.itemName)?.lessDamage ?? 0f;

    // Names: "Fine Iron Sword" for Magic, two words such as "Grim Edge" for Rare.
    public const string MagicWord = "Fine";
    public static readonly string[] RareFirst = { "Grim", "Bitter", "Hollow", "Pale", "Ashen", "Cruel", "Silent", "Storm", "Dusk", "Iron" };
    public static readonly string[] RareLast = { "Edge", "Fang", "Bite", "Thorn", "Talon", "Sting", "Cleaver", "Oath", "Whisper", "Sorrow" };
    public static readonly string[] RareLastArmour = { "Ward", "Shell", "Hide", "Guard", "Veil", "Shroud", "Mantle", "Husk", "Vow", "Refuge" };
}

/// <summary>Whose loot table. Prefabs store the number: only add at the end.</summary>
public enum Mob { Slime = 0, OldGulper = 1 }
