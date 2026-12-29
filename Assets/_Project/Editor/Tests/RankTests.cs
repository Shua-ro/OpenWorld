using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>"Rank Unconfirmed" (card 50): the order of the steps, who stands where, the glare and the words.</summary>
public class RankTests
{
    [SetUp, TearDown] public void Empty() => StoryFlags.Load(null);

    static StoryPart Part(string id) => Story.Parts.First(p => p.id == id);

    [Test]
    public void ItBeginsTheMorningAfterTheInn()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("PlaceToStay_Bed")).flags);
        Assert.IsFalse(Part("RankUnconfirmed_Notice").IsDue);
        StoryFlags.Set(InnStay.Slept);
        Assert.IsTrue(Part("RankUnconfirmed_Notice").IsDue);
        Assert.IsFalse(Part("RankUnconfirmed_Meet").IsDue);
        StoryFlags.Set(RankStory.Read);
        Assert.IsTrue(Part("RankUnconfirmed_Notice").IsDue, "closed before he accepted: the notice still hangs");
        StoryFlags.Set(RankStory.Accepted);
        Assert.IsTrue(Part("RankUnconfirmed_Meet").IsDue);
        StoryFlags.Set(RankStory.Met);
        Assert.IsFalse(Part("RankUnconfirmed_Meet").IsDue);
    }

    [Test]
    public void NobodyIsInTwoPlaces()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("RankUnconfirmed_Notice")).flags);
        Assert.IsFalse(RankStory.EldaWaits || RankStory.InYard || RankStory.GuardGone || RankStory.EldaAtGate, "before he accepts");
        StoryFlags.Set(RankStory.Accepted);
        Assert.IsTrue(RankStory.EldaWaits && RankStory.InYard && RankStory.GuardGone);
        Assert.IsFalse(RankStory.EldaAtGate);
        StoryFlags.Set(RankStory.Met);
        Assert.IsTrue(RankStory.EldaWaits && RankStory.EldaAtGate && RankStory.GuardGone);
        Assert.IsFalse(RankStory.InYard);
        StoryFlags.Set(RankStory.Left);
        Assert.IsFalse(RankStory.EldaWaits || RankStory.EldaAtGate, "back in her shop, so that somebody buys his stones");
        Assert.IsTrue(RankStory.GuardGone, "Bram stays at the gate");
    }

    [Test]
    public void TheGlareIsOnHisLineAndGoneWithTheNext()
    {
        var lines = Talks.Get("RankUnconfirmed_2_Meet").lines;
        int at = lines.FindIndex(l => l.glare > 0f);
        Assert.AreEqual("You never asked, El...", lines[at].text);
        Assert.AreEqual("armour_glare", lines[at].listens);
        Assert.AreEqual("armour_smile", lines[at + 1].listens);
        Assert.AreEqual(0f, lines[at + 1].glare);
        var elda = lines.First(l => l.person.faces == "Elda").person;
        foreach (var face in new[] { "armour_glare", "armour_smile", "armour_quiet", "armour_dry" }) Assert.IsNotNull(Talks.FaceOf(elda, face), face);
    }

    [Test]
    public void EveryLineIsTheDrafts()
    {
        string draft = File.ReadAllText("Rank_Unconfirmed_Draft.md").Replace("\r", "");
        var written = Regex.Matches(draft, @"^> \*\*(.+?):\*\* (.+)$", RegexOptions.Multiline).Select(m => m.Groups[2].Value.Trim().Replace("[Name]", "{name}")).ToList();
        var spoken = new[] { "1_Notice", "2_Meet" }.SelectMany(t => Talks.Get("RankUnconfirmed_" + t).lines).Select(l => l.text).ToList();
        CollectionAssert.AreEqual(written, spoken);
    }
}
