using System.Linq;
using NUnit.Framework;
using UnityEditor;

/// <summary>EXP: levels get dearer, a boss pays by its rank, and enemies far below the hero give little.</summary>
public class ExpTests
{
    [Test]
    public void EveryLevelNeedsMore([Range(1, 20)] int level) => Assert.Greater(ExpRules.Needed(level + 1), ExpRules.Needed(level) * 1.4f);

    [Test]
    public void AHigherRankPaysMore()
    {
        for (Grade rank = Grade.F; rank < Grade.S; rank++)
        {
            Assert.Greater(ExpRules.Boss(rank + 1, true), ExpRules.Boss(rank, true));
            Assert.Less(ExpRules.Boss(rank, false), ExpRules.Boss(rank, true) / 5);
        }
    }

    [Test]
    public void EnemiesBelowHimGiveLess()
    {
        Assert.AreEqual(100, ExpRules.For(100, 4, 1), "above him");
        Assert.AreEqual(100, ExpRules.For(100, 4, 5), "one below");
        Assert.AreEqual(75, ExpRules.For(100, 4, 6));
        Assert.AreEqual(25, ExpRules.For(100, 4, 8));
        Assert.AreEqual(5, ExpRules.For(100, 4, 9));
        Assert.AreEqual(5, ExpRules.For(100, 4, 50));
        Assert.AreEqual(1, ExpRules.For(3, 4, 50), "never nothing");
        Assert.AreEqual(0, ExpRules.For(0, 4, 5), "unless it gives nothing");
        Assert.AreEqual(100, ExpRules.For(100, 0, 50), "level 0: a first win");
    }

    [Test]
    public void EveryEnemyHasALevelAndEveryBossARank()
    {
        var all = AssetDatabase.FindAssets("t:EnemyData").Select(g => AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        foreach (var one in all) Assert.Greater(one.level, 0, one.name);
        Assert.AreEqual(Grade.D, all.Single(e => e.name == "GiantSlime").rank);
        Assert.AreEqual(Grade.E, all.Single(e => e.name == "necromancer").rank);
    }
}
