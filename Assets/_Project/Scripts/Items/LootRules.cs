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
        uniqueChance = 2f,
        uniqueBy = 40,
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
        public string words; // after the number
        public (int min, int max) weak, good, perfect;
    }

    // A piece of gear never has the same kind twice.
    public static readonly Line[] Lines =
    {
        new Line { kind = LineKind.Damage,      words = "% damage",       weak = (6, 9),   good = (10, 13), perfect = (14, 15) },
        new Line { kind = LineKind.AttackSpeed, words = "% attack speed", weak = (3, 5),   good = (6, 7),   perfect = (8, 8) },
        new Line { kind = LineKind.Crit,        words = "% crit chance",  weak = (1, 2),   good = (3, 3),   perfect = (4, 4) },
        new Line { kind = LineKind.Life,        words = " life",          weak = (10, 15), good = (16, 22), perfect = (23, 25) },
    };

    // Names: "Fine Iron Sword" for Magic, two words such as "Grim Edge" for Rare.
    public const string MagicWord = "Fine";
    public static readonly string[] RareFirst = { "Grim", "Bitter", "Hollow", "Pale", "Ashen", "Cruel", "Silent", "Storm", "Dusk", "Iron" };
    public static readonly string[] RareLast = { "Edge", "Fang", "Bite", "Thorn", "Talon", "Sting", "Cleaver", "Oath", "Whisper", "Sorrow" };
}

/// <summary>Whose loot table. Prefabs store the number: only add at the end.</summary>
public enum Mob { Slime = 0, OldGulper = 1 }
