using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Twist = Elites.Twist;
using Random = UnityEngine.Random;

/// <summary>Elite enemies: who gets which twist, what they are and what they drop.</summary>
public class EliteTests
{
    Random.State dice;
    readonly System.Collections.Generic.List<GameObject> made = new();

    [SetUp]
    public void Keep() { dice = Random.state; Random.InitState(1); ItemLookup.Reload(); }

    [TearDown]
    public void Back()
    {
        Random.state = dice;
        foreach (var go in made) Object.DestroyImmediate(go);
        made.Clear();
    }

    static EnemyData Slime => AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Project/Prefabs/Enemy/slime.asset");

    Enemy New(EnemyData data)
    {
        var go = new GameObject("Test enemy");
        made.Add(go);
        var enemy = go.AddComponent<Enemy>(); // Health comes with it
        enemy.data = data;
        return enemy;
    }

    [Test]
    public void TheSameKeyAlwaysGetsTheSame() =>
        Assert.IsTrue(Enumerable.Range(0, 2000).All(i => Elites.Of(7, "slime " + i) == Elites.Of(7, "slime " + i)));

    [Test]
    public void OneInSixtyAndEachTwistAThird()
    {
        const int keys = 60000;
        var got = Enumerable.Range(0, keys).Select(i => Elites.Of(1234 + i / 256, $"slime {i % 256}.00 3.50")).Where(t => t != Twist.None).ToList();
        Assert.That(got.Count, Is.EqualTo(keys / 60f).Within(keys / 600f));
        foreach (var twist in new[] { Twist.Fast, Twist.Burst, Twist.Shield })
            Assert.That(got.Count(t => t == twist), Is.EqualTo(got.Count / 3f).Within(got.Count / 30f), twist.ToString());
    }

    [Test]
    public void NotABossNorOneWithoutDropsNorOfAGroup()
    {
        var data = Object.Instantiate(Slime);
        Assert.IsTrue(Elites.CanBe(New(data)));
        data.isBoss = true;
        Assert.IsFalse(Elites.CanBe(New(data)));
        (data.isBoss, data.dropsNothing) = (false, true);
        Assert.IsFalse(Elites.CanBe(New(data)));
        data.dropsNothing = false;
        var grouped = New(data);
        var group = new GameObject("Group");
        made.Add(group);
        group.AddComponent<EnemyGroup>();
        grouped.transform.SetParent(group.transform);
        Assert.IsFalse(Elites.CanBe(grouped));
        Object.DestroyImmediate(data);
    }

    [Test]
    public void AlwaysAnEStoneAndNowAndThenADStone()
    {
        const int kills = 40000;
        foreach (var (find, percent) in new[] { (0f, 5f), (0.5f, 7.5f) })
        {
            int d = 0;
            for (int i = 0; i < kills; i++)
            {
                var found = Loot.ForElite(find);
                Assert.AreEqual(1, found.Count(f => ManaStones.GradeOf(f.item) == Grade.E && f.count == 1));
                d += found.Count(f => ManaStones.GradeOf(f.item) == Grade.D);
            }
            Assert.That(100f * d / kills, Is.EqualTo(percent).Within(0.5f));
        }
    }

    [Test]
    public void MoreLifeAndExpAndTheSharedFileUnchanged()
    {
        var data = Slime;
        float life = data.life, speed = data.walkSpeed;
        int exp = data.exp;
        var enemy = New(data);
        enemy.MakeElite(Twist.Fast);
        Assert.AreEqual(life * 2.5f, enemy.FullLife);
        Assert.AreEqual(exp * 3, enemy.Exp);
        Assert.AreEqual(speed * 2.2f, enemy.WalkSpeed, 0.001f);
        Assert.AreEqual(data.touchEvery * 0.6f, enemy.TouchEvery, 0.001f);
        typeof(Enemy).GetProperty(nameof(Enemy.AtNight)).SetValue(enemy, true);
        Assert.AreEqual(life * 2.5f * NightRules.Life, enemy.FullLife);
        Assert.AreEqual((life, exp, speed), (data.life, data.exp, data.walkSpeed));
    }

    [Test]
    public void AShieldBreaksAfterFiveHits()
    {
        var enemy = New(Slime);
        enemy.MakeElite(Twist.Shield);
        var health = enemy.GetComponent<Health>();
        health.SetMaxHealth(enemy.FullLife);
        health.ResetToFull();
        for (int i = 0; i < 4; i++) Assert.IsFalse(health.TakeDamage(i == 0 ? 10000f : 1f));
        Assert.IsTrue(enemy.Shielded);
        Assert.IsFalse(health.TakeDamage(1f));
        Assert.IsFalse(enemy.Shielded);
        Assert.AreEqual(enemy.FullLife, health.CurrentHealth);
        Assert.IsTrue(health.TakeDamage(1f));
        Assert.Less(health.CurrentHealth, enemy.FullLife);
    }

    [Test]
    public void TheTripRemembersWhichOnes() =>
        Assert.AreEqual(4321, JsonUtility.FromJson<PortalTrip>(JsonUtility.ToJson(new PortalTrip { elites = 4321 })).elites);
}
