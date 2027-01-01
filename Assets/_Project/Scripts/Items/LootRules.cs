/// <summary>
/// Every number behind loot, in one place: rarity, stones, lines and crafting. Items that already exist keep what they rolled.
/// Chances are percentages. The plan is in Loot_Proposal.md.
/// </summary>
public static class LootRules
{
    // How strong a line is. The rest is Weak.
    public const float Perfect = 5f, Good = 25f;

    // How many lines. Common has none.
    public const float MagicSecondLine = 50f;
    public const int RareLines = 3;

    // ------------------------------------------------------------ what falls. What each enemy drops is in its EnemyData

    /// <summary>How often an ordinary enemy drops nothing at all, whatever its table and the place: <see cref="Loot"/> fills up with F stones
    /// to get there. A boss always drops something.</summary>
    public const float Nothing = 20f;

    // Which stone, when an enemy drops one.
    public static readonly (Grade grade, float share)[] Stones =
    {
        (Grade.F, 93f), (Grade.E, 6.5f), (Grade.D, 0.5f),
    };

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
        new Line { kind = LineKind.FireResist, words = "% fire resistance", weak = (6, 9), good = (10, 14), perfect = (15, 18),
            does = "Fire hits hurt you less." },
        new Line { kind = LineKind.IceResist, words = "% ice resistance", weak = (6, 9), good = (10, 14), perfect = (15, 18),
            does = "Ice hits hurt you less." },
        new Line { kind = LineKind.WindResist, words = "% wind resistance", weak = (6, 9), good = (10, 14), perfect = (15, 18),
            does = "Wind hits hurt you less." },
        new Line { kind = LineKind.LightningResist, words = "% lightning resistance", weak = (6, 9), good = (10, 14), perfect = (15, 18),
            does = "Lightning hits hurt you less." },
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
        LineKind.FireResist, // add IceResist, WindResist, LightningResist with the first enemy that deals that element
    };
    static readonly LineKind[] RingLines = { LineKind.Life, LineKind.Crit, LineKind.MoveSpeed, LineKind.StoneFind, LineKind.FireResist };
    public static LineKind[] LinesFor(EquipSlot slot) => slot == EquipSlot.Weapon ? WeaponLines : slot == EquipSlot.Ring ? RingLines : ArmourLines;

    // The most that everything worn can add up to.
    public const float MaxDodge = 30f, MaxLessDamage = 50f, MaxResist = 75f;
    // Enemies: how much less they take from their own element, and more from their weak one.
    public const float EnemyResists = 40f, EnemyWeak = 25f;

    // ------------------------------------------------------------ crafting

    // How many stones: F makes Common Magic, E rerolls every line, D makes Magic Rare.
    public const int AwakenCost = 1, ReshapeMagicCost = 1, ReshapeRareCost = 4, AscendCost = 1;
    // D: the chance that one old line is swapped for a random one.
    public const float AscendRisk = 25f;
    // Breaking gear down gives one stone of this grade. Common gives nothing.
    public const Grade MagicBreaksInto = Grade.F, RareBreaksInto = Grade.E;

    // ------------------------------------------------------------ elements

    // What the smith asks to put an element on a sword, by the sword's Rank, in bronze. 0 = not a Rank he can work.
    public static int ForgeCost(Grade rank) => rank switch { Grade.F => 100, Grade.E => 250, Grade.D => 600, _ => 0 };
    // Names: "Fine Iron Sword" for Magic, two words such as "Grim Edge" for Rare.
    public const string MagicWord = "Fine";
    public static readonly string[] RareFirst = { "Grim", "Bitter", "Hollow", "Pale", "Ashen", "Cruel", "Silent", "Storm", "Dusk", "Iron" };
    public static readonly string[] RareLast = { "Edge", "Fang", "Bite", "Thorn", "Talon", "Sting", "Cleaver", "Oath", "Whisper", "Sorrow" };
    public static readonly string[] RareLastArmour = { "Ward", "Shell", "Hide", "Guard", "Veil", "Shroud", "Mantle", "Husk", "Vow", "Refuge" };
}
