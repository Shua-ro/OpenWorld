using System.Collections.Generic;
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
    public void TheGlareIsHerSilenceAndGoneWithTheNext()
    {
        var lines = Talks.Get("RankUnconfirmed_2_Meet").lines;
        int at = lines.FindIndex(l => l.face == "armour_glare");
        Assert.AreEqual("You never asked, El...", lines[at - 1].text);
        Assert.AreEqual("...", lines[at].text);
        Assert.AreEqual("armour_smile", lines[at + 1].listens);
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

    [Test]
    public void TheRideFollowsTheMeetingThenTheArrival()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("RankUnconfirmed_Ride")).flags);
        Assert.IsTrue(StoryFlags.Has(RankStory.Met) && Part("RankUnconfirmed_Ride").IsDue);
        Assert.IsFalse(Part("RankUnconfirmed_Arrive").IsDue);
        StoryFlags.Set(RankStory.Rode);
        Assert.IsTrue(Part("RankUnconfirmed_Arrive").IsDue);
        StoryFlags.Set(RankStory.Arrived);
        Assert.IsFalse(Part("RankUnconfirmed_Arrive").IsDue);
        Assert.IsTrue(RankStory.EldaAtGate);
    }

    [Test]
    public void AfterTheBossTheyComeOutAndTheNextQuestBegins()
    {
        StoryFlags.Load(StoryStart.SaveBefore(Part("RankUnconfirmed_Boss")).flags);
        Assert.IsFalse(Part("RankUnconfirmed_After").IsDue);
        StoryFlags.Set("Boss_Necromancer");
        Assert.IsTrue(Part("RankUnconfirmed_After").IsDue);
        StoryFlags.Set(RankStory.Found);
        Assert.IsTrue(Part("RankUnconfirmed_Leave").IsDue);
        var quests = UnityEngine.Resources.LoadAll<QuestData>("Quests");
        Assert.AreEqual(RankStory.Done, quests.Single(q => q.id == "RankUnconfirmed").steps[^1].goals.Single().flag);
        Assert.AreEqual(RankStory.Done, quests.Single(q => q.id == "AsInEarned").startsWith.Single());
        StoryFlags.Set(RankStory.Done);
        Assert.IsFalse(Part("RankUnconfirmed_Leave").IsDue);
        Assert.IsFalse(RankStory.EldaAtGate || RankStory.EldaWaits, "she has ridden home and trades again");
    }

    [Test]
    public void EveryLineAfterTheGateIsTheScripts()
    {
        var talks = new[] { "5_Found", "5_Alone", "5_Bones", "6_Colour", "6_Bones", "6_Post", "6_Well" };
        CollectionAssert.AreEqual(Lines(File.ReadAllText("After_The_Gate_Script.md").Replace("\r", "")).ToList(),
            talks.SelectMany(t => Talks.Get("RankUnconfirmed_" + t).lines).Select(l => l.text).ToList());
    }

    [Test]
    public void ListeningOnTheRideCountsForItself()
    {
        string listened = Affinity.ListenedFlag(Affinity.Elda, RankStory.RideCounts), skipped = Affinity.SkippedFlag(Affinity.Elda, RankStory.RideCounts);
        Assert.AreNotEqual(Affinity.SkippedFlag(Affinity.Elda), skipped);
        var elda = UnityEngine.Resources.Load<AffinityData>("Affinity/Elda");
        Assert.AreEqual(50, elda.rewards.Single(r => r.flag == listened).points);
        Assert.IsFalse(elda.rewards.Any(r => r.flag == skipped));
    }

    [TestCase("no armour", "Bare")]
    [TestCase("with armour", "Vest")]
    public void EveryLineOfTheRideIsTheScripts(string heading, string version)
    {
        string script = File.ReadAllText("Ride_To_The_Gate_Script.md").Replace("\r", "");
        string Chapter(string name) => Regex.Match(script, $@"^## {name}$(.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline).Groups[1].Value;
        var written = Lines(Chapter("Ride, " + heading)).Concat(Lines(Chapter("Arrival"))).ToList();
        if (version == "Vest")
            written[written.IndexOf("You have no armour. One claw is all it would take.")] = "In that? One claw and you are wearing a shirt.";
        var talks = new[] { "3_Why", "3_" + version, "3_Promise" + version, "3_Earned", "4_Here", "4_Colour", "4_Roles", "4_" + version, "4_Rear", "4_Stones", "4_Edge" };
        CollectionAssert.AreEqual(written, talks.SelectMany(t => Talks.Get("RankUnconfirmed_" + t).lines).Select(l => l.text).ToList());
    }

    static IEnumerable<string> Lines(string chapter) => Regex.Matches(chapter, @"^> \*\*(.+?):\*\* (.+)$", RegexOptions.Multiline)
        .Select(m => Regex.Replace(m.Groups[2].Value.Trim().Replace("[Name]", "{name}"), @"\*(\w+)\*", "</i>$1<i>")); // a word that stands out in a thought
}
