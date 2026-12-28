using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// Plays thousands of dungeon runs with the real tables (Loot.Roll) and counts what falls, to compare with Loot_Proposal.md.
/// The button is in Tools > OpenWorld > Give Item (in Play). One run = 6 dungeon slimes and Old Gulper.
/// </summary>
public static class LootSimulation
{
    static LootTable Slime => Of("slime");
    static LootTable OldGulper => Of("GiantSlime");
    /// <summary>The table in Prefabs/Enemy/(name).asset.</summary>
    static LootTable Of(string enemy) => UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/_Project/Prefabs/Enemy/{enemy}.asset").loot;

    public static string Report(int kills, int players)
    {
        var text = new StringBuilder();
        Kills(text, "Forest slime", Slime, "WorldMap", kills);
        Kills(text, "Dungeon slime", Slime, "DGrade", kills);
        Kills(text, "Old Gulper (the rule that makes the Tooth certain left out)", OldGulper, "DGrade", kills);

        var lines = new List<ItemLine>();
        Item sword = ItemLookup.GearOf(Grade.D)[0];
        for (int i = 0; i < kills; i++) lines.AddRange(Gear.Roll(sword, Rarity.Rare).Lines);
        text.AppendLine("Lines: " + string.Join(", ", lines.GroupBy(l => l.strength).OrderBy(g => g.Key).Select(g => $"{g.Key} {100f * g.Count() / lines.Count:0.0}%")));

        var elements = new List<Element>();
        for (int i = 0; i < kills; i++) elements.Add(Gear.RollElement(sword).Element);
        text.AppendLine("Weapon elements: " + string.Join(", ", elements.GroupBy(e => e).OrderBy(g => g.Key).Select(g => $"{g.Key} {100f * g.Count() / kills:0.0}%")));

        Runs(text, "First Rare that drops", players, i => i.Rarity == Rarity.Rare);
        Runs(text, "Rare sword with damage and life", players, i => i.Rarity == Rarity.Rare && Wanted(i) == 2);
        Crafted(text, players);
        Runs(text, "Gulper's Tooth", players, i => i.Rarity == Rarity.Unique);
        return text.ToString();
    }

    static void Kills(StringBuilder text, string who, LootTable table, string zone, int kills)
    {
        var count = new SortedDictionary<string, int>();
        void Add(string what, int n = 1) => count[what] = (count.TryGetValue(what, out int had) ? had : 0) + n;
        int gear = 0, nothing = 0;
        for (int i = 0; i < kills; i++)
        {
            var all = Loot.Roll(table, zone, boss: table == OldGulper);
            if (all.Count == 0) nothing++;
            foreach (var found in all)
                if (!found.item.IsGear) Add(found.item.itemName, found.count);
                else { gear++; Add($"gear {found.item.grade} {found.item.Rarity}"); }
        }
        text.AppendLine($"{who}, {kills} kills (per 100 kills):");
        text.AppendLine($"  {"nothing",-24}{100f * nothing / kills,8:0.00}");
        foreach (var row in count) text.AppendLine($"  {row.Key,-24}{100f * row.Value / kills,8:0.00}" + (row.Key.StartsWith("gear") ? $"   = {100f * row.Value / gear:0.0}% of the gear" : ""));
    }

    static void Runs(StringBuilder text, string goal, int players, Func<Item, bool> wanted)
    {
        var runs = new int[players];
        LootTable slime = Slime, gulper = OldGulper;
        for (int p = 0; p < players; p++)
        {
            bool done = false;
            int without = 0; // wins since the last Unique, counted as in BossRoom
            while (!done)
            {
                runs[p]++;
                for (int s = 0; s < 6; s++) done |= Loot.Roll(slime, "DGrade").Exists(f => wanted(f.item));
                var boss = Loot.Roll(gulper, "DGrade", without + 1 >= gulper.uniqueBy, boss: true);
                without = boss.Exists(f => f.item.Rarity == Rarity.Unique) ? 0 : without + 1;
                done |= boss.Exists(f => wanted(f.item));
            }
        }
        Print(text, goal, runs);
    }

    static int Wanted(Item item) => item.Lines.Count(l => l.kind == LineKind.Damage || l.kind == LineKind.Life);

    /// <summary>A player who uses every stone for this goal: rerolls a Rare with E (4 each); without one, makes a Magic (F),
    /// rerolls that (E) once there is a D to raise it with, and breaks down all other gear.</summary>
    static void Crafted(StringBuilder text, int players)
    {
        Item f = ItemLookup.FindItem(ManaStones.NameOf(Grade.F)), e = ItemLookup.FindItem(ManaStones.NameOf(Grade.E)), d = ItemLookup.FindItem(ManaStones.NameOf(Grade.D));
        var runs = new int[players];
        LootTable slime = Slime, gulper = OldGulper;
        for (int p = 0; p < players; p++)
        {
            var have = new Dictionary<string, int> { [f.itemName] = 0, [e.itemName] = 0, [d.itemName] = 0 };
            Item best = null;
            void Keep(Item item)
            {
                if (item.Rarity == Rarity.Unique) return;
                Item worse = item;
                if (best == null || item.Rarity > best.Rarity || (item.Rarity == best.Rarity && Wanted(item) > Wanted(best))) { worse = best; best = item; }
                Item stone = worse != null ? Crafting.BreaksInto(worse, out _) : null;
                if (stone != null) have[stone.itemName]++;
            }
            bool Use(Item stone)
            {
                var plan = Crafting.PlanFor(best, stone, have[stone.itemName]);
                if (!plan.Can) return false;
                have[stone.itemName] -= plan.cost;
                best = Crafting.Make(best, plan.action, out _);
                return true;
            }

            bool Done() => best != null && best.Rarity == Rarity.Rare && Wanted(best) == 2;
            while (!Done())
            {
                runs[p]++;
                var found = Enumerable.Range(0, 6).SelectMany(_ => Loot.Roll(slime, "DGrade")).Concat(Loot.Roll(gulper, "DGrade", boss: true));
                foreach (var one in found)
                    if (one.item.IsGear) Keep(one.item);
                    else if (have.ContainsKey(one.item.itemName)) have[one.item.itemName] += one.count;

                if (best == null) continue;
                if (best.Rarity == Rarity.Common) Use(f);
                if (best.Rarity == Rarity.Magic && have[d.itemName] > 0)
                {
                    while (Wanted(best) < best.Lines.Count && Use(e)) { }
                    Use(d);
                }
                while (best.Rarity == Rarity.Rare && !Done() && Use(e)) { }
            }
        }
        Print(text, "The same, with crafting", runs);
    }

    static void Print(StringBuilder text, string goal, int[] runs)
    {
        int players = runs.Length;
        Array.Sort(runs);
        text.AppendLine($"{goal}: half of players by run {runs[players / 2]}, 90% by run {runs[players * 9 / 10]}, last at run {runs[players - 1]}");
    }
}
