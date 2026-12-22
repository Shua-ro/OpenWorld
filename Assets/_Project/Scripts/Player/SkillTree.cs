public enum SkillKind { Start, Small, Notable, Keystone }

public enum Mod { Damage, AttackSpeed, Crit, MoveSpeed, DashRecovery, Life, Regen }

/// <summary>
/// The Swordsman skill tree: every node and link, as data. PlayerSkills holds what
/// is taken, SkillTreeView draws it. The ORDER of Nodes and Links is the order of
/// the columns in the art (Art/UI/SkillTree), so only add at the end.
/// </summary>
public static class SkillTree
{
    public class Node
    {
        public string id, name;
        public SkillKind kind;
        public int x, y;       // centre, inside the 280x206 tree panel
        public string[] lines; // description
        public (Mod mod, float amount)[] mods;
    }

    static Node N(string id, SkillKind kind, int x, int y, string name, string[] lines, params (Mod, float)[] mods) =>
        new Node { id = id, kind = kind, x = x, y = y, name = name, lines = lines, mods = mods };

    static string[] T(params string[] lines) => lines;

    public static readonly Node[] Nodes =
    {
        N("H", SkillKind.Start, 140, 186, "Swordsman", T("Your path starts here")),

        // Wind
        N("W0", SkillKind.Small, 92, 164, "Light Feet", T("+8% move speed"), (Mod.MoveSpeed, 0.08f)),
        N("WN1", SkillKind.Notable, 38, 134, "Cutting Dash", T("Dashing cuts enemies", "for 150% damage")),
        N("WN2", SkillKind.Notable, 76, 128, "Slipstream", T("After a dash, deal", "25% more damage", "for 2 seconds")),
        N("W1", SkillKind.Small, 26, 98, "Quick Recovery", T("Dash ready 10% faster"), (Mod.DashRecovery, 0.10f)),
        N("W2", SkillKind.Small, 72, 92, "Fast Hands", T("+5% attack speed"), (Mod.AttackSpeed, 0.05f)),
        N("W3", SkillKind.Small, 46, 62, "Fast Hands", T("+5% attack speed"), (Mod.AttackSpeed, 0.05f)),
        N("WK", SkillKind.Keystone, 40, 24, "Twin Dash", T("Two dashes in a row", "10% less life")),

        // Blade
        N("B0", SkillKind.Small, 140, 154, "Sharp Edge", T("+8% damage"), (Mod.Damage, 0.08f)),
        N("BN1", SkillKind.Notable, 116, 120, "Third Strike", T("Every third swing", "deals 60% more")),
        N("BN2", SkillKind.Notable, 164, 120, "Executioner", T("50% more damage to", "enemies at half life", "or less")),
        N("B1", SkillKind.Small, 119, 86, "Sharp Edge", T("+8% damage"), (Mod.Damage, 0.08f)),
        N("B2", SkillKind.Small, 161, 86, "Keen Eye", T("+3% crit chance"), (Mod.Crit, 0.03f)),
        N("B3", SkillKind.Small, 140, 58, "Keen Eye", T("+5% crit chance"), (Mod.Crit, 0.05f)),
        N("BK", SkillKind.Keystone, 140, 24, "All In", T("Crits deal 250%", "Other hits 10% less")),

        // Stone
        N("S0", SkillKind.Small, 188, 164, "Tough", T("+15 life"), (Mod.Life, 15f)),
        N("SN1", SkillKind.Notable, 204, 128, "Riposte", T("When hit, hit back", "for 10% of max life")),
        N("SN2", SkillKind.Notable, 242, 134, "Second Breath", T("Each kill heals 3%", "of max life")),
        N("S1", SkillKind.Small, 208, 92, "Tough", T("+15 life"), (Mod.Life, 15f)),
        N("S2", SkillKind.Small, 254, 98, "Recovery", T("+1 life per second"), (Mod.Regen, 1f)),
        N("S3", SkillKind.Small, 234, 62, "Tough", T("+20 life"), (Mod.Life, 20f)),
        N("SK", SkillKind.Keystone, 240, 24, "Unbroken", T("Once a minute, a", "killing blow leaves", "you at 30% life", "10% less damage")),

        // Between the arms
        N("X1", SkillKind.Small, 95, 103, "Flow", T("+3% attack speed", "+4% move speed"), (Mod.AttackSpeed, 0.03f), (Mod.MoveSpeed, 0.04f)),
        N("X2", SkillKind.Small, 185, 103, "Bloodied Steel", T("+5% damage", "+5 life"), (Mod.Damage, 0.05f), (Mod.Life, 5f)),
    };

    /// <summary>Pairs of indexes into Nodes.</summary>
    public static readonly (int a, int b)[] Links = BuildLinks();

    /// <summary>For each node, the nodes linked to it.</summary>
    public static readonly int[][] Neighbours = BuildNeighbours();

    public static int IndexOf(string id) => System.Array.FindIndex(Nodes, n => n.id == id);

    static (int, int)[] BuildLinks()
    {
        var links = new System.Collections.Generic.List<(int, int)>();
        void Link(string a, string b) => links.Add((IndexOf(a), IndexOf(b)));

        Link("H", "W0"); Link("H", "B0"); Link("H", "S0");
        foreach (var arm in new[] { "W", "B", "S" })
        {
            Link(arm + "0", arm + "N1"); Link(arm + "0", arm + "N2");
            Link(arm + "N1", arm + "1"); Link(arm + "N2", arm + "2");
            Link(arm + "1", arm + "3"); Link(arm + "2", arm + "3");
            Link(arm + "3", arm + "K");
        }
        Link("W2", "X1"); Link("X1", "B1"); Link("B2", "X2"); Link("X2", "S1");
        return links.ToArray();
    }

    static int[][] BuildNeighbours()
    {
        var all = new int[Nodes.Length][];
        for (int i = 0; i < Nodes.Length; i++)
        {
            var near = new System.Collections.Generic.List<int>();
            foreach (var (a, b) in Links)
            {
                if (a == i) near.Add(b);
                if (b == i) near.Add(a);
            }
            all[i] = near.ToArray();
        }
        return all;
    }
}
