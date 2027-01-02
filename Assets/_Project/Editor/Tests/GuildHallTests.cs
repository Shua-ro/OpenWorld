using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>He registers at the Adventurers Guild (card 103): the words are the locked ones, every face is there, and it comes after Elda's armour.</summary>
public class GuildHallTests
{
    static readonly string[] Spoken = { "Seen", "Desk", "Blank", "Stone", "Heard", "Rank", "Gates", "Name", "Welcome" };

    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    [Test]
    public void EveryLineIsTheLockedOne()
    {
        string script = File.ReadAllText("Guild_Registration_Script.md").Replace("\r", "");
        var written = Regex.Matches(script, @"^> \*\*(.+?):\*\* (.+)$", RegexOptions.Multiline).Select(m => m.Groups[2].Value.Trim().Replace("[Name]", "{name}")).ToList();
        CollectionAssert.AreEqual(written, Spoken.SelectMany(t => Talks.Get("Guild_1_" + t).lines).Select(l => l.text).ToList());
    }

    [Test]
    public void EverybodyHasHisFace()
    {
        foreach (var line in Spoken.SelectMany(t => Talks.Get("Guild_1_" + t).lines)) Assert.IsNotNull(Talks.FaceOf(line), line.text);
    }

    [Test]
    public void OnlyTheTwoAtTheTableTalkInBubbles()
    {
        foreach (var line in new[] { "Seen", "Heard" }.SelectMany(t => Talks.Get("Guild_1_" + t).lines))
            Assert.IsTrue(line.person.id is "Adventurer1" or "Adventurer2" && line.choices.Count == 0 && !line.askName, line.text);
    }

    [Test]
    public void ItComesAfterTheArmourAndThenTheGuildSendsHim()
    {
        var part = Story.Parts.Single(p => p.id == "Guild_Register");
        StoryFlags.Load(StoryStart.SaveBefore(part).flags);
        Assert.IsTrue(part.IsDue && StoryFlags.Has(RankStory.Earned) && !GuildGates.AtWork);
        var quest = Resources.LoadAll<QuestData>("Quests").Single(q => q.id == "Guild");
        Assert.AreEqual(RankStory.Earned, quest.startsWith.Single());
        Assert.AreEqual(GuildGates.Registered, quest.steps.Single().goals.Single().flag);
        StoryFlags.Set(GuildGates.Registered);
        Assert.IsTrue(!part.IsDue && GuildGates.AtWork);
    }

    [Test]
    public void TheHallIsPartOfTheTown() => Assert.IsTrue(TownPortal.IsTown(Town.Guild));
}
