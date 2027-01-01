using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Random = UnityEngine.Random;

/// <summary>When the night is on, and what falls then (NightRules).</summary>
public class NightTests
{
    const int Kills = 40000;
    GameDate day; float minute; Random.State dice;

    [SetUp]
    public void Keep() { day = DayClock.Today; minute = DayClock.Minute; dice = Random.state; Random.InitState(1); ItemLookup.Reload(); WorldPlaces.Reload(); }

    [TearDown]
    public void Back() { DayClock.Set(day, minute); Random.state = dice; StoryFlags.Load(null); }

    static LootTable Slime => AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/Prefabs/Enemy/slime.asset").loot;

    // How often per 100 kills something that fits falls.
    static float Per100(bool night, System.Predicate<Item> fits) =>
        100f * Enumerable.Range(0, Kills).Sum(_ => Loot.Roll(Slime, "WorldMap", night: night).Count(f => fits(f.item))) / Kills;

    static bool Stone(Item item) => ManaStones.GradeOf(item) != null;

    [Test]
    public void TheNightDropsBetterThings()
    {
        Assert.That(Per100(true, i => i.itemName == "SlimeCore"), Is.EqualTo(12f).Within(1f));
        Assert.That(Per100(true, i => i.itemName == "SlimeGel"), Is.EqualTo(50f).Within(1.5f));
        Assert.That(Per100(true, i => i.itemName == "HealingMoss"), Is.EqualTo(16f).Within(1f));
        Assert.That(Per100(true, i => ManaStones.GradeOf(i) == Grade.E), Is.EqualTo(8.25f).Within(0.8f));
        Assert.That(Per100(true, i => ManaStones.GradeOf(i) == Grade.D), Is.EqualTo(0.75f).Within(0.3f));
        Assert.That(100f * Enumerable.Range(0, Kills).Count(_ => Loot.Roll(Slime, "WorldMap", night: true).Count == 0) / Kills, Is.EqualTo(6f).Within(0.7f));
    }

    [Test]
    public void AboutAsManyStonesAsByDayAndTheDayUnchanged()
    {
        Assert.That(Per100(true, Stone), Is.EqualTo(Per100(false, Stone)).Within(2f));
        Assert.That(Per100(false, i => i.itemName == "SlimeCore"), Is.EqualTo(6f).Within(0.7f));
        Assert.That(Per100(false, i => ManaStones.GradeOf(i) == Grade.D), Is.LessThan(0.5f));
        Assert.That(100f * Enumerable.Range(0, Kills).Count(_ => Loot.Roll(Slime, "WorldMap").Count == 0) / Kills, Is.EqualTo(20f).Within(1.2f));
    }

    [Test]
    public void OnlyOutsideAfterDarkAndNotInTheStorysNights()
    {
        DayClock.Set(DayClock.FirstDay, DayClock.Evening);
        StoryFlags.Load(null);
        Assert.IsFalse(NightRules.IsWild("WorldMap"), "the first night is the story's");
        foreach (var part in Story.Parts.Where(p => p.night)) { StoryFlags.Set(part.done); if (!string.IsNullOrEmpty(part.nightUntil)) StoryFlags.Set(part.nightUntil); }
        Assert.IsFalse(Story.Night);
        Assert.IsTrue(NightRules.IsWild("WorldMap"));
        Assert.IsFalse(NightRules.IsWild("DGrade"));
        DayClock.Set(DayClock.FirstDay, 12f * 60f);
        Assert.IsFalse(NightRules.IsWild("WorldMap"));
    }
}
