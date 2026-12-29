using System.Linq;
using NUnit.Framework;

/// <summary>While the purple cap lies in the boss room nothing leads out of the dungeon (<see cref="GuardCap"/>).</summary>
public class CapLockTests
{
    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    static StoryPart Part(string id) => Story.Parts.First(p => p.id == id);

    [Test]
    public void TheDungeonKeepsHimUntilHeHasTheCap()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("Ashford_After")).flags);
        Assert.IsFalse(GuardCap.Keeps(Zones.Dungeon), "the scene after the boss is not over");

        StoryFlags.Load(StoryStart.SaveBefore(Part("NineDays_Cap")).flags);
        Assert.IsTrue(GuardCap.Keeps(Zones.Dungeon));
        Assert.IsFalse(GuardCap.Keeps(TownPortal.Town), "a save from before this may be in town without it");

        StoryFlags.Set(GuardCap.Taken);
        Assert.IsFalse(GuardCap.Keeps(Zones.Dungeon));
    }

    [Test]
    public void TheDoorShutsOnlyWithHimInTheRoomOfTheDeadBoss()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("NineDays_Cap")).flags);
        Assert.IsTrue(GuardCap.ShutsDoor(shut: false, beaten: true, inside: true, deep: true));
        Assert.IsFalse(GuardCap.ShutsDoor(shut: false, beaten: true, inside: true, deep: false), "not on him in the doorway");
        Assert.IsTrue(GuardCap.ShutsDoor(shut: true, beaten: true, inside: true, deep: false), "it stays shut when he walks up to it");
        Assert.IsFalse(GuardCap.ShutsDoor(shut: true, beaten: true, inside: false, deep: false), "never before him from outside");
        Assert.IsFalse(GuardCap.ShutsDoor(shut: false, beaten: false, inside: true, deep: true), "the boss is back: his door works as usual");

        StoryFlags.Set(GuardCap.Taken);
        Assert.IsFalse(GuardCap.ShutsDoor(shut: true, beaten: true, inside: true, deep: true));
    }
}
