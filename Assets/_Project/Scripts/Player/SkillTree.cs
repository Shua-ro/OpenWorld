using System.Collections.Generic;
using System.Linq;

public enum SkillKind { Start, Small, Notable, Keystone }

// Saved as a number (SaveData.hero): never reorder, only add at the end.
public enum Hero { Swordsman, Archer, Mage, Saint, Between }

public enum Mod { Damage, AttackSpeed, Crit, MoveSpeed, DashRecovery, Life, Regen }

/// <summary>What a skill does when it isn't just numbers.</summary>
public enum Power { None, CuttingDash, Slipstream, TwinDash, ThirdStrike, Executioner, AllIn, Riposte, SecondBreath, Unbroken }

/// <summary>
/// The skill tree all heroes share. SkillTreeMap says where the nodes are and how they connect,
/// a list for each class (SkillTreeSwordsman) says what they do, PlayerSkills holds what is taken, SkillTreeScreen draws it.
/// How to add a skill: ARCHITECTURE.md, "How to add".
/// </summary>
public static class SkillTree
{
    public class Node
    {
        public string id, name;
        public SkillKind kind;
        public Hero hero;
        public int x, y;       // centre, from the middle of the tree
        public string[] lines; // description
        public (Mod mod, float amount)[] mods;
        public Power power;
        public bool empty;     // no effect yet
        public int art;        // column in Art
    }

    public const int Width = SkillTreeMap.Width, Height = SkillTreeMap.Height;

    /// <summary>What a node does: plain numbers, or a power (its effect is in code, which asks PlayerSkills.Has).</summary>
    public class Gift
    {
        public string name;
        public string[] lines;
        public (Mod mod, float amount)[] mods = new (Mod, float)[0];
        public Power power;
    }

    // Short, for the lists of the classes.
    public static Gift S(string name, string[] lines, params (Mod, float)[] mods) => new Gift { name = name, lines = lines, mods = mods };
    public static Gift S(string name, string[] lines, Power power) => new Gift { name = name, lines = lines, power = power };
    public static string[] T(params string[] lines) => lines;

    /// <summary>What each node does, by id: the lists of all classes together. Nodes that aren't here are empty: small and
    /// notable ones can be taken to travel through, keystones can't be taken.</summary>
    public static readonly Dictionary<string, Gift> Filled = new[] { SkillTreeSwordsman.Filled }.SelectMany(list => list).ToDictionary(row => row.Key, row => row.Value);

    /// <summary>The columns of skill_nodes.png, left to right. A filled node without its own
    /// picture uses the empty one of its hero.</summary>
    public static readonly string[] Art =
    {
        "start_K", "start_A", "start_M", "start_S",
        "KW0", "KWN1", "KW1", "KW3", "KW2", "KWN2", "KWK",
        "KB0", "KBN1", "KB1", "KB3", "KB2", "KBN2", "KBK",
        "KS0", "KSN1", "KS1", "KS3", "KS2", "KSN2", "KSK", "KX1", "KX2",
        "empty_K_small", "empty_K_notable", "empty_K_keystone",
        "empty_A_small", "empty_A_notable", "empty_A_keystone",
        "empty_M_small", "empty_M_notable", "empty_M_keystone",
        "empty_S_small", "empty_S_notable", "empty_S_keystone",
        "empty_X_small",
    };

    public static readonly Node[] Nodes = BuildNodes();

    static readonly Dictionary<string, int> indexes = Enumerable.Range(0, Nodes.Length).ToDictionary(i => Nodes[i].id);

    /// <summary>Pairs of indexes into Nodes, and how far the path between them bends.</summary>
    public static readonly (int a, int b, float bulge)[] Links =
        SkillTreeMap.Links.Select(l => (IndexOf(l.a), IndexOf(l.b), l.bulge)).ToArray();

    /// <summary>For each node, the nodes linked to it.</summary>
    public static readonly int[][] Neighbours = BuildNeighbours();

    /// <summary>Where this hero starts.</summary>
    public static int StartOf(Hero hero) => System.Array.FindIndex(Nodes, n => n.kind == SkillKind.Start && n.hero == hero);

    /// <summary>-1 if there is no such node (an old save may name one).</summary>
    public static int IndexOf(string id) => indexes.TryGetValue(id, out int i) ? i : -1;

    static Node[] BuildNodes() => SkillTreeMap.Nodes.Select(m =>
    {
        bool filled = Filled.TryGetValue(m.id, out var f);
        string letter = m.hero switch { Hero.Swordsman => "K", Hero.Archer => "A", Hero.Mage => "M", Hero.Saint => "S", _ => "X" };
        int art = System.Array.IndexOf(Art, m.kind == SkillKind.Start ? "start_" + letter : m.id);
        if (art < 0) art = System.Array.IndexOf(Art, $"empty_{letter}_{m.kind.ToString().ToLowerInvariant()}");

        var node = new Node { id = m.id, hero = m.hero, kind = m.kind, x = m.x, y = m.y, art = art, empty = !filled };
        if (filled) { node.name = f.name; node.lines = f.lines; node.mods = f.mods; node.power = f.power; return node; }

        node.mods = new (Mod, float)[0];
        if (m.kind == SkillKind.Start) { node.name = m.hero.ToString(); node.lines = T("Another hero's start"); }
        else if (m.kind == SkillKind.Keystone) { node.name = "Not grown yet"; node.lines = T("Nothing here yet"); }
        else { node.name = m.kind == SkillKind.Notable ? "Empty notable" : "Empty"; node.lines = T("Path only:", "no effect yet"); }
        return node;
    }).ToArray();

    static int[][] BuildNeighbours()
    {
        var all = new int[Nodes.Length][];
        for (int i = 0; i < Nodes.Length; i++)
        {
            var near = new List<int>();
            foreach (var (a, b, _) in Links)
            {
                if (a == i) near.Add(b);
                if (b == i) near.Add(a);
            }
            all[i] = near.ToArray();
        }
        return all;
    }
}
