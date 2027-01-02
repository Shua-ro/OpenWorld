using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>The Guild's gates (card 105): how many are open, where and of which rank, what clearing one brings, and that a save keeps them.</summary>
public class GuildTests
{
    const float Day = DayClock.WholeDay;

    [SetUp] public void Fresh() { StoryFlags.Load(null); GuildGates.Load(null); }
    [TearDown] public void Forget() => Fresh();

    static GuildBook Book => GuildGates.Book;

    static void Finish(GuildGate gate) { Book.chosen = Book.inside = gate.id; GuildGates.BossIsDead(); Book.inside = 0; }

    [Test]
    public void AlwaysThreeThatHeCanEnterAndNeverTwoInOnePlace()
    {
        var random = new Random(1);
        for (int day = 0; day < 400; day++)
        {
            GuildGates.Refresh(day * Day, random);
            var open = Book.gates.Where(GuildGates.CanEnter).ToList();
            Assert.AreEqual(GuildRules.Open, open.Count + Book.opensAt.Count, "day " + day);
            Assert.AreEqual(Book.gates.Count, Book.gates.Select(g => g.spot).Distinct().Count());
            Assert.IsTrue(open.Exists(g => g.posted == Grade.E), "something he can do alone");
            Assert.IsTrue(Book.gates.TrueForAll(g => g.posted <= Grade.C && !g.Name.Contains("Crown")), "he is D Rank");
            var done = open[0];
            done.cleared = done.paid = true;
            Book.opensAt.Add((day + 1) * Day);
        }
    }

    [Test]
    public void MostAreERankAndAboutOneInTenIsWorse()
    {
        var random = new Random(2);
        int all = 0, e = 0, wrong = 0, locked = 0;
        for (int i = 0; i < 3000; i++)
        {
            GuildGates.Load(null);
            Book.opensAt.Add(0f);
            GuildGates.Refresh(1f, random);
            foreach (var g in Book.gates)
            {
                bool bad = GuildRules.Bad.Contains(g.lastParty);
                Assert.AreEqual(g.real != g.posted, bad, "the last party tells it");
                if (GuildGates.IsLocked(g)) { locked++; continue; }
                all++;
                if (g.posted == Grade.E) e++;
                if (bad) wrong++;
            }
        }
        Assert.That(e / (float)all, Is.InRange(0.68f, 0.88f));
        Assert.That(wrong / (float)all, Is.InRange(0.08f, 0.12f));
        Assert.Greater(locked, 0);
    }

    [Test]
    public void AClearedGateIsPaidOnceByItsTrueRankAndGoes()
    {
        GuildGates.Refresh(0f, new Random(3));
        var gate = Book.gates[0];
        (gate.posted, gate.real) = (Grade.E, Grade.D);
        StoryFlags.Set("Chest_A_Gate" + gate.id);
        StoryFlags.Set("Chest_A_Gate" + gate.id + "9");
        long before = Money.Amount;
        Finish(gate);
        Assert.IsFalse(GuildGates.CanEnter(gate));
        var paid = GuildGates.CollectPay();
        Assert.AreEqual((1, 2), (paid.gates, paid.points));
        Assert.AreEqual(GuildRules.Pay(Grade.D), Money.Amount - before);
        Assert.AreEqual(0, GuildGates.CollectPay().gates);
        Money.Set(before);

        GuildGates.Refresh(GuildGates.Now, new Random(4));
        Assert.IsFalse(Book.gates.Contains(gate));
        Assert.AreEqual(2, Book.gates.Count(GuildGates.CanEnter), "the new one takes a day or so");
        Assert.IsFalse(StoryFlags.Has("Chest_A_Gate" + gate.id));
        Assert.IsTrue(StoryFlags.Has("Chest_A_Gate" + gate.id + "9"), "another gate's chest");
        GuildGates.Refresh(GuildGates.Now + 31f * 60f, new Random(5));
        Assert.AreEqual(3, Book.gates.Count(GuildGates.CanEnter));
        Assert.IsFalse(Book.gates.Exists(g => g.spot == gate.spot), "never where one was just cleared");
    }

    [Test]
    public void TenPointsMakeHimCRankAndALockedGateOpens()
    {
        Book.gates.Add(new GuildGate { id = 90, spot = 0, posted = Grade.C, real = Grade.C, goneAt = 5000f });
        Book.nextId = 91;
        Assert.IsTrue(GuildGates.IsLocked(Book.gates[0]));
        Book.points = 9;
        long before = Money.Amount;
        Book.gates.Add(new GuildGate { id = 91, spot = 1, posted = Grade.E, real = Grade.E });
        Finish(Book.gates[1]);
        Assert.IsTrue(GuildGates.CollectPay().rankUp);
        Money.Set(before);
        Assert.AreEqual(Grade.C, GuildGates.HisRank);
        GuildGates.Refresh(0f, new Random(6));
        Assert.IsTrue(GuildGates.CanEnter(Book.gates.Find(g => g.id == 90)));
        GuildGates.Refresh(9000f, new Random(6));
        Assert.IsNotNull(Book.gates.Find(g => g.id == 90), "it stays now");
    }

    [Test]
    public void TheWayInAndOutIsTheChosenGate()
    {
        StoryFlags.Set(GuildGates.Registered);
        Book.gates.Add(new GuildGate { id = 7, spot = 0, layout = 0, posted = Grade.D, real = Grade.D });
        Book.chosen = 7;
        Assert.AreEqual("DGrade", GuildGates.LeadsTo(RankStory.GateZone));
        Assert.IsNull(GuildGates.LeadsTo("DGrade"), "he isn't in it");
        GuildGates.GoThrough(RankStory.GateZone);
        StoryFlags.Set(BossRoom.FirstBoss + BossRoom.StillBeaten);
        GuildGates.Leaving("DGrade", false);
        Assert.IsFalse(StoryFlags.Has(BossRoom.FirstBoss + BossRoom.StillBeaten), "the boss is there again");
        Assert.AreSame(Book.gates[0], GuildGates.Inside);
        Assert.AreEqual("_Gate7", GuildGates.Mark("DGrade"));
        Assert.AreEqual("", GuildGates.Mark(TownPortal.Town));

        GuildGates.Leaving(TownPortal.Town, true); // home by his own portal, and back
        Assert.IsNotNull(GuildGates.Inside);
        GuildGates.Leaving("DGrade", true);
        Assert.AreEqual(RankStory.GateZone, GuildGates.LeadsTo("DGrade"));
        GuildGates.GoThrough("DGrade");
        GuildGates.Leaving(RankStory.GateZone, false);
        Assert.IsNull(GuildGates.Inside);
        Assert.AreSame(Book.gates[0], GuildGates.Chosen, "he stands before the same gate");
        GuildGates.Leaving(TownPortal.Town, false);
        Assert.IsNull(GuildGates.Chosen);
    }

    [Test]
    public void AHigherGateOnlyMakesBetterStonesLikelier()
    {
        Assert.AreSame(LootRules.Stones, GuildRules.Stones(Grade.E), "the approved odds");
        Assert.IsNull(GuildGates.Stones, "outside the gates nothing changes");
        var table = new LootTable { stone = 100f };
        float before = -1f;
        for (Grade rank = Grade.F; rank <= Grade.B; rank++)
        {
            var odds = GuildRules.Stones(rank);
            Assert.AreEqual(100f, odds.Sum(o => o.share), 0.01f, rank.ToString());
            float better = 100f - odds.First(o => o.grade == Grade.F).share;
            Assert.Greater(better, before);
            before = better;

            Book.gates.Clear();
            Book.gates.Add(new GuildGate { id = 5, posted = Grade.E, real = rank });
            Book.inside = 5;
            const int Kills = 20000;
            int good = 0;
            for (int i = 0; i < Kills; i++) if (ManaStones.GradeOf(Loot.Roll(table, "DGrade", stones: GuildGates.Stones)[0].item) != Grade.F) good++;
            Assert.AreEqual(better, 100f * good / Kills, 1.5f, "by the true rank: " + rank);
        }
    }

    [Test]
    public void ASaveKeepsTheGates()
    {
        GuildGates.Refresh(100f, new Random(8));
        Book.chosen = Book.gates[1].id;
        string was = JsonUtility.ToJson(Book);
        var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { guild = Book }));
        GuildGates.Load(data.guild);
        Assert.AreEqual(was, JsonUtility.ToJson(Book));
        Assert.AreEqual(0, GuildGates.AsIfHome().chosen);
        Assert.AreNotEqual(0, Book.chosen);
    }

    [Test]
    public void EveryDungeonAndPlaceIsThere()
    {
        foreach (var layout in GuildRules.Layouts) Assert.IsTrue(UnityEditor.EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith("/" + layout.scene + ".unity")), layout.scene);
        Assert.AreEqual(GuildRules.Spots.Length, GuildRules.Spots.Select(s => s.name).Distinct().Count());
        for (Grade rank = Grade.F; rank <= Grade.B; rank++) Assert.AreEqual(48, GuildGateLook.Of(rank)?.idle?.Length, rank.ToString());
    }
}
