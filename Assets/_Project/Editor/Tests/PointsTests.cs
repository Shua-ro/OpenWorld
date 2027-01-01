using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Stat points, skill points and the caps. In Edit Mode nothing wakes up, so Restore is the start of each hero.</summary>
public class PointsTests
{
    GameObject hero;
    PlayerStats stats;
    PlayerSkills skills;

    [SetUp]
    public void NewHero()
    {
        hero = new GameObject("Test hero");
        stats = hero.AddComponent<PlayerStats>();
        skills = hero.AddComponent<PlayerSkills>();
    }

    [TearDown]
    public void Gone() => Object.DestroyImmediate(hero);

    [Test]
    public void EveryLevelGivesItsPoints([Values(1, 2, 10)] int level)
    {
        stats.Restore(level, 0, 0, 0);
        skills.Restore(level, new List<string>());
        Assert.AreEqual(PlayerStats.PointsPerLevel * (level - 1), stats.Points);
        Assert.AreEqual(level - 1, skills.Points);
    }

    [Test]
    public void SpentStatPointsComeBackUntilTheWindowCloses()
    {
        stats.Restore(10, 0, 0, 0);
        int had = stats.Points;
        stats.Spend(Stat.Strength);
        stats.Spend(Stat.Intellect);
        Assert.AreEqual(had - 2, stats.Points);
        stats.Undo();
        Assert.AreEqual(had, stats.Points);
        Assert.AreEqual(0, stats.Get(Stat.Strength));

        stats.Spend(Stat.Strength);
        stats.KeepChoices();
        Assert.IsFalse(stats.CanUndo);
        Assert.AreEqual(1, stats.Get(Stat.Strength));
    }

    [Test]
    public void WithoutPointsNothingIsBought()
    {
        stats.Restore(1, 0, 0, 0);
        stats.Spend(Stat.Strength);
        Assert.AreEqual(0, stats.Get(Stat.Strength));

        skills.Restore(1, new List<string>());
        int next = Enumerable.Range(0, SkillTree.Nodes.Length).First(i => skills.Reachable(i) && !skills.IsTaken(i));
        skills.Take(next);
        Assert.IsFalse(skills.IsTaken(next));
    }

    [Test]
    public void NodesAreTakenInOrderAndGivenBack()
    {
        skills.Restore(20, new List<string>());
        int far = Enumerable.Range(0, SkillTree.Nodes.Length).First(i => !skills.IsTaken(i) && !skills.Reachable(i) && !skills.Blocked(i));
        skills.Take(far);
        Assert.IsFalse(skills.IsTaken(far), "not linked yet");

        List<int> way = skills.Route(far);
        Assert.AreEqual(far, way.Last());
        foreach (int step in way) skills.Take(step);
        Assert.IsTrue(skills.IsTaken(far));
        Assert.AreEqual(19 - way.Count, skills.Points);

        skills.ResetTree();
        Assert.AreEqual(19, skills.Points);
        Assert.IsFalse(skills.AnyTaken);
    }

    [Test]
    public void OnlyOneKeystone()
    {
        skills.Restore(60, SkillTree.Nodes.Select(n => n.id).ToList());
        Assert.AreEqual(1, skills.TakenIds().Count(id => SkillTree.Nodes[SkillTree.IndexOf(id)].kind == SkillKind.Keystone));
    }

    [Test]
    public void NodesThatNoLongerExistGiveTheirPointBack()
    {
        skills.Restore(5, new List<string> { "KW0", "NotANode" });
        Assert.AreEqual(3, skills.Points);
        CollectionAssert.AreEqual(new[] { "KW0" }, skills.TakenIds());
    }

    [Test]
    public void NothingGoesOverItsCap()
    {
        var much = new GearBonus { crit = 9f, lessDamage = 9f, dodge = 9f, fireResist = 2f };
        Assert.AreEqual(LootRules.MaxResist / 100f, PlayerStats.ResistFor(much, Element.Fire));
        Assert.AreEqual(PlayerStats.MaxCrit, PlayerStats.CritFor(99, much));
        Assert.AreEqual(1f + PlayerStats.MaxAttackSpeedBonus, PlayerStats.AttackSpeedFor(99));
        Assert.AreEqual(LootRules.MaxLessDamage / 100f, PlayerStats.LessDamageFor(much));
        Assert.AreEqual(LootRules.MaxDodge / 100f, PlayerStats.DodgeFor(much));
        stats.Restore(99, 0, 0, 99);
        Assert.AreEqual(PlayerStats.MinDashCooldown, stats.DashCooldown);
    }
}
