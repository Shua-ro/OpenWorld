using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>"A Place to Stay": the inn's lock, the 5 bronze kept for the room, the order of the steps and the words.</summary>
public class InnTests
{
    long before;
    [SetUp] public void Empty() { before = Money.Amount; Money.Set(0); StoryFlags.Load(null); }
    [TearDown] public void Forget() { Money.Set(before); StoryFlags.Load(null); }

    static StoryPart Part(string id) => Story.Parts.First(p => p.id == id);

    [Test]
    public void TheInnIsLockedUntilHeLooksForARoom()
    {
        // The door as it stands in the town's file.
        string town = File.ReadAllText("Assets/_Project/Scenes/Village.unity");
        Assert.AreEqual(InnStay.Out, Regex.Match(town, @"zone: Inn\r?\n(?:.*\r?\n)*?  opensWith: (\S*)").Groups[1].Value);
        StoryFlags.Load(StoryStart.SaveBefore(Part("PlaceToStay_Out")).flags);
        Assert.IsFalse(StoryFlags.Has(InnStay.Out));
        StoryFlags.Load(StoryStart.SaveBefore(Part("PlaceToStay_Room")).flags);
        Assert.IsTrue(StoryFlags.Has(InnStay.Out));
    }

    [Test]
    public void NoTradeTakesTheRoomsBronze()
    {
        Money.Set(12);
        var sword = ItemLookup.FindItem("Sword Level 1"); // 10 bronze
        Assert.AreEqual(12, InnStay.Spendable, "before the boots");
        StoryFlags.Set(BootsScene.BootsOn);
        Assert.AreEqual(7, InnStay.Spendable);
        Assert.AreEqual(0, Trade.Bertram.MostOf(sword, new ItemSlots(1, 32)));
        Assert.IsFalse(Trade.Bertram.Buy(sword, 1, new ItemSlots(1, 32)));
        Assert.AreEqual(12, Money.Amount);
        Money.Set(3);
        Assert.AreEqual(0, InnStay.Spendable);
        StoryFlags.Set(InnStay.Taken);
        Money.Set(12);
        Assert.IsTrue(Trade.Bertram.Buy(sword, 1, new ItemSlots(1, 32)), "the room is paid");
    }

    [Test]
    public void OneStepComesAfterTheOther()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("PlaceToStay_Out")).flags);
        Assert.IsTrue(Part("PlaceToStay_Out").IsDue);
        Assert.IsFalse(Part("PlaceToStay_Room").IsDue);
        Assert.IsFalse(Story.Night);
        StoryFlags.Set(InnStay.Out);
        Assert.IsTrue(Part("PlaceToStay_Room").IsDue);
        Assert.IsFalse(Part("PlaceToStay_Bed").IsDue);
        Assert.IsTrue(Story.Night, "the evening is held");
        StoryFlags.Set(InnStay.Paid);
        Assert.IsTrue(Part("PlaceToStay_Bed").IsDue);
        Assert.IsTrue(Story.Night);
        StoryFlags.Set(InnStay.Slept);
        Assert.IsFalse(Story.Night, "the next morning");
    }

    [Test]
    public void EveryLineIsTheDrafts()
    {
        string script = File.ReadAllText("A_Place_to_Stay_Draft.md").Replace("\r", "");
        var written = Regex.Matches(script, @"^> \*\*(.+?):\*\* (.+)$", RegexOptions.Multiline).Select(m => m.Groups[2].Value.Trim()).ToList();
        var spoken = new[] { "Ask", "Pay", "Sleep" }.SelectMany(t => Talks.Get("PlaceToStay_1_" + t).lines).Select(l => l.text).ToList();
        CollectionAssert.AreEqual(written, spoken);
    }
}
