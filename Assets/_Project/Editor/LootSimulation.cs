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
    public static string Report(int kills, int players)
    {
        var text = new StringBuilder();
        Kills(text, "Forest slime", LootRules.Slime, "WorldMap", kills);
        Kills(text, "Dungeon slime", LootRules.Slime, "DGrade", kills);
        Kills(text, "Old Gulper (the 40-win rule left out)", LootRules.OldGulper, "DGrade", kills);

        var lines = new List<ItemLine>();
        Item sword = ItemLookup.GearOf(Grade.D)[0];
        for (int i = 0; i < kills; i++) lines.AddRange(Gear.Roll(sword, Rarity.Rare).Lines);
        text.AppendLine("Lines: " + string.Join(", ", lines.GroupBy(l => l.strength).OrderBy(g => g.Key).Select(g => $"{g.Key} {100f * g.Count() / lines.Count:0.0}%")));

        var elements = new List<Element>();
        for (int i = 0; i < kills; i++) elements.Add(Gear.RollElement(sword).Element);
        text.AppendLine("Weapon elements: " + string.Join(", ", elements.GroupBy(e => e).OrderBy(g => g.Key).Select(g => $"{g.Key} {100f * g.Count() / kills:0.0}%")));

        Runs(text, "First Rare that drops", players, i => i.Rarity == Rarity.Rare);
        Runs(text, "Rare sword with damage and life", players, i => i.Rarity == Rarity.Rare && i.Lines.Any(l => l.kind == LineKind.Damage) && i.Lines.Any(l => l.kind == LineKind.Life));
        Runs(text, "Gulper's Tooth", players, i => i.Rarity == Rarity.Unique);
        return text.ToString();
    }

    static void Kills(StringBuilder text, string who, LootRules.Table table, string zone, int kills)
    {
        var count = new SortedDictionary<string, int>();
        void Add(string what, int n = 1) => count[what] = (count.TryGetValue(what, out int had) ? had : 0) + n;
        int gear = 0;
        for (int i = 0; i < kills; i++)
            foreach (var found in Loot.Roll(table, zone))
                if (!found.item.IsGear) Add(found.item.itemName, found.count);
                else { gear++; Add($"gear {found.item.grade} {found.item.Rarity}"); }
        text.AppendLine($"{who}, {kills} kills (per 100 kills):");
        foreach (var row in count) text.AppendLine($"  {row.Key,-24}{100f * row.Value / kills,8:0.00}" + (row.Key.StartsWith("gear") ? $"   = {100f * row.Value / gear:0.0}% of the gear" : ""));
    }

    static void Runs(StringBuilder text, string goal, int players, Func<Item, bool> wanted)
    {
        var runs = new int[players];
        for (int p = 0; p < players; p++)
        {
            bool done = false;
            int without = 0; // wins since the last Unique, counted as in BossRoom
            while (!done)
            {
                runs[p]++;
                for (int s = 0; s < 6; s++) done |= Loot.Roll(LootRules.Slime, "DGrade").Exists(f => wanted(f.item));
                var boss = Loot.Roll(LootRules.OldGulper, "DGrade", without + 1 >= LootRules.OldGulper.uniqueBy);
                without = boss.Exists(f => f.item.Rarity == Rarity.Unique) ? 0 : without + 1;
                done |= boss.Exists(f => wanted(f.item));
            }
        }
        Array.Sort(runs);
        text.AppendLine($"{goal}: half of players by run {runs[players / 2]}, 90% by run {runs[players * 9 / 10]}, last at run {runs[players - 1]}");
    }
}
