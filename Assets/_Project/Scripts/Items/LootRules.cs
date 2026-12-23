/// <summary>
/// Every number behind rarity and lines, in one place: change them here. Items that already exist keep what they rolled.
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
    public static readonly Odds Slime = new Odds { magic = 20.5f, rare = 1.5f };
    public static readonly Odds Boss = new Odds { magic = 55f, rare = 8f };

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
