using System.Collections.Generic;
using System.Linq;

public enum SkillKind { Start, Small, Notable, Keystone }

// Saved as a number (SaveData.hero): never reorder, only add at the end.
public enum Hero { Swordsman, Archer, Mage, Saint, Between }

public enum Mod { Damage, AttackSpeed, Crit, MoveSpeed, DashRecovery, Life, Regen }

/// <summary>
/// The skill tree all heroes share. SkillTreeMap says where the nodes are and how they connect,
/// Filled says what they do, PlayerSkills holds what is taken, SkillTreeScreen draws it.
///
/// To fill in a node: point at it in the Editor to see its id, then add a line to Filled.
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
        public bool empty;     // no effect yet
        public int art;        // column in Art
    }

    public const int Width = SkillTreeMap.Width, Height = SkillTreeMap.Height;

    static (string name, string[] lines, (Mod, float)[] mods) S(string name, string[] lines, params (Mod, float)[] mods) => (name, lines, mods);

    static string[] T(params string[] lines) => lines;

    /// <summary>What each node does, by id. Nodes that aren't here are empty: small and notable
    /// ones can be taken to travel through, keystones can't be taken.</summary>
    static readonly Dictionary<string, (string name, string[] lines, (Mod, float)[] mods)> Filled = new()
    {
        ["KH"] = S("Swordsman", T("Your path starts here")),

        // Wind
        ["KW0"] = S("Light Feet", T("+8% move speed"), (Mod.MoveSpeed, 0.08f)),
        ["KWN1"] = S("Cutting Dash", T("Dashing cuts enemies", "for 200% damage")),
        ["KWN2"] = S("Slipstream", T("After a dash, deal", "25% more damage", "for 2 seconds")),
        ["KW1"] = S("Quick Recovery", T("Dash ready 10% faster"), (Mod.DashRecovery, 0.10f)),
        ["KW2"] = S("Fast Hands", T("+5% attack speed"), (Mod.AttackSpeed, 0.05f)),
        ["KW3"] = S("Fast Hands", T("+5% attack speed"), (Mod.AttackSpeed, 0.05f)),
        ["KWK"] = S("Twin Dash", T("Two dashes in a row", "10% less life")),

        // Blade
        ["KB0"] = S("Sharp Edge", T("+8% damage"), (Mod.Damage, 0.08f)),
        ["KBN1"] = S("Third Strike", T("Every third swing", "deals 60% more")),
        ["KBN2"] = S("Executioner", T("50% more damage to", "enemies at half life", "or less")),
        ["KB1"] = S("Sharp Edge", T("+8% damage"), (Mod.Damage, 0.08f)),
        ["KB2"] = S("Keen Eye", T("+3% crit chance"), (Mod.Crit, 0.03f)),
        ["KB3"] = S("Keen Eye", T("+5% crit chance"), (Mod.Crit, 0.05f)),
        ["KBK"] = S("All In", T("Crits deal 250%", "Other hits 10% less")),

        // Stone
        ["KS0"] = S("Tough", T("+15 life"), (Mod.Life, 15f)),
        ["KSN1"] = S("Riposte", T("When hit, hit back", "for 10% of max life")),
        ["KSN2"] = S("Second Breath", T("Each kill heals 3%", "of max life")),
        ["KS1"] = S("Tough", T("+15 life"), (Mod.Life, 15f)),
        ["KS2"] = S("Recovery", T("+1 life per second"), (Mod.Regen, 1f)),
        ["KS3"] = S("Tough", T("+20 life"), (Mod.Life, 20f)),
        ["KSK"] = S("Unbroken", T("Once a minute, a", "killing blow leaves", "you at 30% life", "10% less damage")),

        // Between the arms
        ["KX1"] = S("Flow", T("+3% attack speed", "+4% move speed"), (Mod.AttackSpeed, 0.03f), (Mod.MoveSpeed, 0.04f)),
        ["KX2"] = S("Bloodied Steel", T("+5% damage", "+5 life"), (Mod.Damage, 0.05f), (Mod.Life, 5f)),
    };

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

    /// <summary>Where the Swordsman, the only playable hero so far, starts.</summary>
    public static readonly int Start = IndexOf("KH");

    /// <summary>-1 if there is no such node (an old save may name one).</summary>
    public static int IndexOf(string id) => indexes.TryGetValue(id, out int i) ? i : -1;

    static Node[] BuildNodes() => SkillTreeMap.Nodes.Select(m =>
    {
        bool filled = Filled.TryGetValue(m.id, out var f);
        string letter = m.hero switch { Hero.Swordsman => "K", Hero.Archer => "A", Hero.Mage => "M", Hero.Saint => "S", _ => "X" };
        int art = System.Array.IndexOf(Art, m.kind == SkillKind.Start ? "start_" + letter : m.id);
        if (art < 0) art = System.Array.IndexOf(Art, $"empty_{letter}_{m.kind.ToString().ToLowerInvariant()}");

        var node = new Node { id = m.id, hero = m.hero, kind = m.kind, x = m.x, y = m.y, art = art, empty = !filled };
        if (filled) { node.name = f.name; node.lines = f.lines; node.mods = f.mods; return node; }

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
