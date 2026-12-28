using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>"Nine Days Late": both shops open with the boots, not before, and the words are the locked ones.</summary>
public class NineDaysTests
{
    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    static StoryPart Part(string id) => Story.Parts.First(p => p.id == id);

    [Test]
    public void TradingAndBertramsDoorOpenWithTheBoots()
    {
        // The door as it stands in the town's file.
        string town = File.ReadAllText("Assets/_Project/Scenes/Village.unity");
        string opensWith = Regex.Match(town, @"zone: ArmourShop\r?\n(?:.*\r?\n)*?  opensWith: (\S*)").Groups[1].Value;
        var door = new GameObject("Door").AddComponent<Door>();
        door.opensWith = opensWith;
        try
        {
            foreach (string id in new[] { "NineDays_Cap", "NineDays_Guard", "NineDays_Shop" })
            {
                StoryFlags.Load(StoryStart.SaveBefore(Part(id)).flags);
                Assert.IsTrue(StoryFlags.Has(AfterBossScene.Over), "Old Gulper is over");
                Assert.IsFalse(Trade.IsOpen, "trading before " + id);
                Assert.IsTrue(door.IsShut, "Bertram's door before " + id);
            }
            StoryFlags.Set(BootsScene.BootsOn);
            Assert.IsTrue(Trade.IsOpen);
            Assert.IsFalse(door.IsShut);
        }
        finally { Object.DestroyImmediate(door.gameObject); }
    }

    [Test]
    public void EveryLineIsTheLockedOne()
    {
        string script = File.ReadAllText("Nine_Days_Late_Script.md").Replace("\r", "");
        var locked = Regex.Matches(script, @"^> \*\*(.+?):\*\* (.+)$", RegexOptions.Multiline).Select(m => m.Groups[2].Value.Trim()).ToList();
        var spoken = new[] { "NineDays_1_Cap", "NineDays_2_Ask", "NineDays_2_Thanks", "NineDays_3_PutOn", "NineDays_3_Fit", "NineDays_3_Thanks", "NineDays_3_Buy" }
            .SelectMany(id => Talks.Get(id).lines).Select(l => l.text).ToList();
        CollectionAssert.AreEqual(locked, spoken);
    }

    [Test]
    public void TheCapsPlaceIsKeptInTheSave()
    {
        var game = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { bossFell = new Vector2(33.5f, 29f) }));
        Assert.AreEqual(new Vector2(33.5f, 29f), game.bossFell);
    }
}
