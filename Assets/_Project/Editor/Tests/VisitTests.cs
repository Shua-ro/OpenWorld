using NUnit.Framework;
using UnityEngine;

/// <summary>A visit to an area: when its loot waits for him, and the big portal tip after Old Gulper.</summary>
public class VisitTests
{
    const string Dungeon = Zones.Dungeon, Town = TownPortal.Town;

    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    [TestCase("WorldMap", Town, null, false)]     // leaving an area
    [TestCase(Dungeon, Town, null, false)]
    [TestCase(Town, "WorldMap", null, false)]     // Ashford too
    [TestCase("WorldMap", Town, "WorldMap", true)] // home by his own portal
    [TestCase("WorldMap", "WorldMap", "WorldMap", true)] // and back through it
    [TestCase("WorldMap", "EldaShop", "WorldMap", true)]
    [TestCase(Town, "WorldMap", "WorldMap", false)]
    [TestCase(Town, "EldaShop", null, true)]      // the square and its rooms are all Ashford
    [TestCase("ArmourShop", Town, null, true)]
    public void LootWaitsOnlyForTheSameVisit(string zone, string heading, string portalZone, bool waits) =>
        Assert.AreEqual(waits, Zones.VisitGoesOn(zone, heading, portalZone));

    [Test]
    public void HisFirstSwordIsAnItem() => Assert.IsNotNull(ItemLookup.FindItem(Zones.FirstSword));

    [Test]
    public void TheBigPortalTipLastsFromTheCapUntilAPortalOrTheWayOut()
    {
        StoryFlags.Load(null);
        Assert.IsFalse(TownPortal.HomeTipIn(Dungeon), "before the cap");
        TownPortal.NoteWhereHeIs(Town);
        StoryFlags.Set(GuardCap.Taken);
        TownPortal.NoteWhereHeIs(Dungeon);
        Assert.IsTrue(TownPortal.HomeTipIn(Dungeon));
        Assert.IsFalse(TownPortal.HomeTipIn(Town));

        var saved = StoryFlags.All();
        StoryFlags.Load(saved);
        Assert.IsTrue(TownPortal.HomeTipIn(Dungeon), "after saving and loading");

        StoryFlags.Set("Tip_TownPortal"); // he opened one
        Assert.IsFalse(TownPortal.HomeTipIn(Dungeon));

        StoryFlags.Load(saved);
        TownPortal.NoteWhereHeIs(Town); // he left
        Assert.IsFalse(TownPortal.HomeTipIn(Dungeon), "it does not come again");
    }

    [Test]
    public void TheQuestLineNamesTheKey()
    {
        var step = new QuestData.Step { text = "Return the cap", goals = new[] { new QuestData.Goal { flag = CapGuardScene.Over } } };
        Assert.AreEqual("Return the cap", QuestTracker.StepText(step, 0, null));
        StringAssert.Contains("[V]", QuestTracker.StepText(step, 0, "V"));
    }
}
