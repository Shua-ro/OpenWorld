using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>The speech bubbles in talks (@emote): how they are written, and that every picture is a row of whole cells.</summary>
public class EmoteTests
{
    static TalkParser.File Read(params string[] rows) => TalkParser.Read("T", string.Join("\n", rows),
        new Dictionary<string, Person> { ["You"] = new() { id = "You" }, ["Elda"] = new() { id = "Elda" } });

    [Test]
    public void ABubbleBelongsToTheSpeakerOrToSomebodyNamed()
    {
        var file = Read("== A", "You: Hm.", "@emote sweat", "@emote Elda glare", "Elda: Yes.");
        Assert.IsEmpty(file.problems);
        CollectionAssert.AreEqual(new[] { ("You", "sweat"), ("Elda", "glare") }, file.talks[0].lines[0].emotes);
        Assert.IsEmpty(file.talks[0].lines[1].emotes);
    }

    [Test]
    public void ABubbleNeedsALineAboveAndAName()
    {
        Assert.AreEqual(1, Read("== A", "@emote sweat", "You: Hm.").problems.Count);
        Assert.AreEqual(1, Read("== A", "You: Hm.", "@emote").problems.Count);
    }

    [Test]
    public void EveryPictureIsARowOfCells()
    {
        var all = Resources.LoadAll<Texture2D>("Emotes");
        Assert.GreaterOrEqual(all.Length, 9);
        foreach (var one in all)
        {
            Assert.AreEqual(24, one.height, one.name);
            Assert.AreEqual(0, one.width % 24, one.name);
            Assert.GreaterOrEqual(one.width / 24, 3, one.name + ": two for coming in, then at least one");
            Assert.AreEqual(FilterMode.Point, one.filterMode, one.name);
        }
    }
}
