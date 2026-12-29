using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Which quests get the glint in the list (card 59): a new one does; a loaded one, a known one and a next step don't.</summary>
public class NewQuestTests
{
    [SetUp]
    public void Watch()
    {
        StoryFlags.Load(null);
        Quests.Watch();
    }

    [TearDown] public void Empty() => StoryFlags.Load(null);

    static QuestData Quest(string id) => Resources.Load<QuestData>("Quests/" + id);

    static string[] Before(string part) => StoryStart.SaveBefore(Story.Parts.First(p => p.id == part)).flags.ToArray();

    [Test]
    public void OnlyAQuestThatStartsNowIsNew()
    {
        var inn = Quest("APlaceToStay");
        var rank = Quest("RankUnconfirmed");
        StoryFlags.Load(Before("PlaceToStay_Bed"));
        Assert.IsNotNull(Quests.Find(inn));
        Assert.IsFalse(Quests.IsNew(inn), "it came with the save");

        StoryFlags.Set(InnStay.Slept);
        Assert.IsTrue(Quests.IsNew(rank), "it has just started");
        StoryFlags.Set(RankStory.Read);
        Assert.IsTrue(Quests.IsNew(rank), "done a step before he could look: still to be shown");

        Quests.Seen(rank);
        StoryFlags.Set(RankStory.Accepted);
        StoryFlags.Set(RankStory.Met);
        Assert.IsFalse(Quests.IsNew(rank), "a next step is not a new quest");
    }

    [Test]
    public void ALoadedGameHasNothingNew()
    {
        var rank = Quest("RankUnconfirmed");
        StoryFlags.Load(Before("PlaceToStay_Bed"));
        StoryFlags.Set(InnStay.Slept);
        StoryFlags.Load(StoryFlags.All());
        Assert.IsNotNull(Quests.Find(rank));
        Assert.IsFalse(Quests.IsNew(rank));
    }
}
