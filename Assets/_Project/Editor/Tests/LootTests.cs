using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Random = UnityEngine.Random;

/// <summary>What falls agrees with the tables, whatever their numbers are.</summary>
public class LootTests
{
    const int Kills = 20000;
    Random.State before;

    [SetUp]
    public void SameDice() { before = Random.state; Random.InitState(1); ItemLookup.Reload(); }

    [TearDown]
    public void PutBack() => Random.state = before;

    static IEnumerable<EnemyData> Enemies => AssetDatabase.FindAssets("t:EnemyData").Select(g => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))).Where(e => !e.dropsNothing);

    [Test]
    public void DropsFallAsOftenAsTheTableSays([ValueSource(nameof(Enemies))] EnemyData enemy)
    {
        LootTable table = enemy.loot;
        const string zone = "DGrade";
        var found = new Dictionary<string, int>();
        int gear = 0, rare = 0, uniques = 0;
        for (int i = 0; i < Kills; i++)
            foreach (var one in Loot.Roll(table, zone))
            {
                found[one.item.itemName] = (found.TryGetValue(one.item.itemName, out int had) ? had : 0) + one.count;
                if (!one.item.IsGear) continue;
                if (one.item.Rarity == Rarity.Unique) { uniques++; continue; }
                gear++;
                if (one.item.Rarity == Rarity.Rare) rare++;
                Assert.AreEqual(table.GradeIn(zone), one.item.grade);
            }

        foreach (var drop in table.items.Where(d => ManaStones.GradeOf(d.item) == null))
            Near(string.IsNullOrEmpty(drop.onlyIn) || drop.onlyIn == zone ? drop.chance * drop.count : 0f, found.TryGetValue(drop.item, out int n) ? n : 0, Kills, drop.item);
        float unique = table.HasUnique ? table.uniqueChance : 0f;
        Near(unique, uniques, Kills, "the Unique");
        Near(table.gear * (1f - unique / 100f), gear, Kills, "gear");
        if (gear > 0) Near(table.rarity.rare, rare, gear, "Rares among the gear");
    }

    // Five standard deviations: with these dice it always passes, and a wrong table never does.
    static void Near(float percent, int got, int of, string what) =>
        Assert.That(100f * got / of, Is.EqualTo(percent).Within(5f * UnityEngine.Mathf.Sqrt(percent * UnityEngine.Mathf.Max(1f, 100f - percent) / of) + 0.05f), what);

    static IEnumerable<EnemyData> Ordinary => Enemies.Where(e => !e.isBoss);
    static IEnumerable<string> Zones => new[] { "WorldMap", "DGrade", "nowhere" };

    [Test]
    public void AnOrdinaryEnemyDropsNothingAFifthOfTheTime([ValueSource(nameof(Ordinary))] EnemyData enemy, [ValueSource(nameof(Zones))] string zone)
    {
        int empty = Enumerable.Range(0, Kills).Count(_ => Loot.Roll(enemy.loot, zone).Count == 0);
        Assert.AreEqual(20f, LootRules.Nothing);
        Near(20f, empty, Kills, "nothing");
        // With stone find fewer stay empty, never more.
        Assert.Less(Enumerable.Range(0, Kills).Count(_ => Loot.Roll(enemy.loot, zone, stoneFind: 0.5f).Count == 0), empty);
    }

    [Test]
    public void OnlyFStonesFillUpTheRest([ValueSource(nameof(Enemies))] EnemyData enemy)
    {
        int f = 0, better = 0;
        for (int i = 0; i < Kills; i++)
            foreach (var one in Loot.Roll(enemy.loot, "DGrade"))
                if (ManaStones.GradeOf(one.item) is { } grade) { if (grade == Grade.F) f += one.count; else better += one.count; }
        float all = LootRules.Stones.Sum(s => s.share), fShare = LootRules.Stones.First(s => s.grade == Grade.F).share;
        float Rows(bool ofF) => enemy.loot.items.Where(d => ManaStones.GradeOf(d.item) is { } g && g == Grade.F == ofF).Sum(d => LootTable.ChanceOf(d, "DGrade") * d.count);
        Near(enemy.loot.stone * (1f - fShare / all) + Rows(false), better, Kills, "E stones and better");
        Near(enemy.loot.stone * fShare / all + Rows(true) + enemy.loot.EmptyIn("DGrade") * Loot.FillChance(enemy.loot, "DGrade") / 100f, f, Kills, "F stones");
    }

    [Test]
    public void ABossAlwaysDropsSomething()
    {
        // Also one whose table would give nothing.
        foreach (var table in Enemies.Where(e => e.isBoss).Select(e => e.loot).Append(new LootTable()).Append(new LootTable { stone = 10f, gear = 5f }))
            for (int i = 0; i < 2000; i++) Assert.IsNotEmpty(Loot.Roll(table, "DGrade", boss: true));
    }

    [Test]
    public void OldGulpersSmallSlimesDropNothing() =>
        Assert.IsTrue(AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/Prefabs/Enemy/slime_gulper.asset").dropsNothing);

    [Test]
    public void TheCertainUniqueIsCertain()
    {
        foreach (var table in Enemies.Select(e => e.loot).Where(t => t.HasUnique))
            for (int i = 0; i < 200; i++)
                Assert.IsTrue(Loot.Roll(table, "DGrade", uniqueNow: true).Exists(f => f.item.itemName == table.unique));
    }

    [Test]
    public void StoneFindGivesMoreStones()
    {
        LootTable table = Enemies.First(e => e.loot.stone is > 0f and <= 60f).loot;
        int Stones(float find)
        {
            Random.InitState(1);
            return Enumerable.Range(0, Kills).Sum(_ => Loot.Roll(table, "DGrade", stoneFind: find).Count(f => ManaStones.GradeOf(f.item) != null));
        }
        // The filling stones have the higher chance too, but fewer rolls are left empty for them.
        float find = 1.5f, left = table.EmptyIn("DGrade") / (100f - table.stone), fill = Loot.FillChance(table, "DGrade") / 100f;
        float Expected(float by) => table.stone * by + left * (100f - table.stone * by) * fill * by;
        Assert.That(Stones(0.5f) / (float)Stones(0f), Is.EqualTo(Expected(find) / Expected(1f)).Within(0.05f));
    }
}
