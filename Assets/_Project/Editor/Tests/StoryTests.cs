using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

/// <summary>The list of the story, and the rule for whose turn it is.</summary>
public class StoryTests
{
    /// <summary>The same as Tools > OpenWorld > Story > Check Story.</summary>
    [Test]
    public void CheckStoryFindsNothing() => Assert.IsEmpty(string.Join("\n", StoryCheck.Find()));

    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    [Test]
    public void OnTheMainWayOnePartComesAfterTheOther()
    {
        StoryFlags.Load(null);
        foreach (var part in StoryCheck.InOrder(Story.Parts).Where(p => p.file is "Clearing" or "Ashford" or "NineDays" or "PlaceToStay"))
        {
            StoryFlags.Load(StoryStart.SaveBefore(part).flags);
            Assert.IsTrue(part.IsDue, part.id + " after everything before it");
            StoryFlags.Set(part.done);
            Assert.IsFalse(part.IsDue, part.id + " when it is over");
        }
    }

    static List<StoryPart> Read(params string[] rows)
    {
        var problems = new List<string>();
        var parts = StoryParser.Read(new[] { ("T", string.Join("\n", rows)) }, problems);
        Assert.IsEmpty(problems);
        return parts;
    }

    [Test]
    public void AChoiceOpensOneWayAndBothWaysMeetAgain()
    {
        var parts = Read("== T_Ask", "after: start", "time: clock", "== T_Yes", "time: clock", "when: Yes", "== T_No", "after: T_Ask", "time: clock", "when: not Yes", "== T_On", "after: T_Yes, T_No", "time: clock");
        string Due() => string.Join(" ", parts.Where(p => p.IsDue).Select(p => p.id));
        StoryFlags.Load(null);
        Assert.AreEqual("T_Ask", Due());
        StoryFlags.Load(new[] { "T_Ask" });
        Assert.AreEqual("T_No", Due());
        StoryFlags.Set("Yes");
        Assert.AreEqual("T_Yes", Due());
        StoryFlags.Set("T_Yes");
        Assert.AreEqual("T_On", Due());
    }

    [Test]
    public void MistakesAreNamedWithTheirLine()
    {
        var problems = new List<string>();
        StoryParser.Read(new[] { ("T", "== T_A\nplase: Village 1 2\n== Other\nafter: T_Nobody\ntime: noon") }, problems);
        foreach (string word in new[] { "T.txt:2", "needs \"after:\"", "\"Other\" must begin with T_", "no part \"T_Nobody\"", "time: noon" })
            Assert.IsTrue(problems.Exists(p => p.Contains(word)), word + " in: " + string.Join("\n", problems));
    }
}
