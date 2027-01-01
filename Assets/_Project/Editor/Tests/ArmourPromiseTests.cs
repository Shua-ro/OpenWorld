using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>"As in Earned" (card 102): the words are the locked ones, the gifts are real gear, and his look and portraits follow the flags.</summary>
public class ArmourPromiseTests
{
    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    [Test]
    public void EveryLineIsTheLockedOne()
    {
        string script = File.ReadAllText("Armour_Promise_Script.md").Replace("\r", "");
        var written = Regex.Matches(script, @"^> \*\*(.+?):\*\* (.+)$", RegexOptions.Multiline).Select(m => m.Groups[2].Value.Trim()).ToList();
        var spoken = new[] { "Armour", "Well", "Fits", "Else", "Nice", "Okay", "Why", "Dream", "Stopped" }.SelectMany(t => Talks.Get("AsInEarned_1_" + t).lines).Select(l => l.text).ToList();
        CollectionAssert.AreEqual(written, spoken);
    }

    [Test]
    public void TheGiftsAreGearNobodyBuysOrBreaks()
    {
        var gifts = ArmourPromiseScene.Gifts.Select(ArmourPromiseScene.Make).ToList();
        CollectionAssert.AreEqual(new[] { EquipSlot.Chest, EquipSlot.Legs, EquipSlot.Cape }, gifts.Select(g => g.equipSlot));
        foreach (var gift in gifts)
        {
            Assert.IsTrue(gift.IsArmour && gift.grade == Grade.E && gift.Rarity == Rarity.Magic && gift.Lines.Count == 1, gift.itemName);
            Assert.AreEqual(0, Trade.Bertram.Pays(gift), gift.itemName);
            Assert.AreEqual(0, Trade.Elda.Pays(gift), gift.itemName);
            Assert.IsNull(Crafting.BreaksInto(gift, out _), gift.itemName);
            CollectionAssert.Contains(LootRules.LinesFor(gift.equipSlot), gift.Lines[0].kind);
        }
        var sum = GearBonus.Of(gifts);
        Assert.AreEqual(0.14f, sum.armour, 0.0001f);
        Assert.AreEqual(8, (int)EquipSlot.Cape, "saves store the number");
    }

    [Test]
    public void HisLookAndTheWidePortraitsComeWithTheArmour()
    {
        var list = Resources.Load<HeroOutfits>("HeroOutfits");
        var armour = list.outfits.Single(o => o.name == "Armour");
        Person him = Talks.Somebody("You"), her = Talks.Somebody("Elda");
        StoryFlags.Load(new[] { BootsScene.BootsOn });
        Sprite hoodie = Talks.FaceOf(him, "serious"), hers = Talks.FaceOf(her, "sad");
        StoryFlags.Early.Add(ArmourPromiseScene.Dressed);
        Assert.AreEqual(armour.pictures[0], HeroOutfits.Dress(list.plain[0]), "while the scene plays");
        StoryFlags.Load(new[] { BootsScene.BootsOn });
        Assert.AreNotEqual(armour.pictures[0], HeroOutfits.Dress(list.plain[0]), "closed halfway");
        StoryFlags.Load(new[] { BootsScene.BootsOn, ArmourPromiseScene.Dressed, RankStory.Earned });
        Assert.AreEqual(armour.pictures[0], HeroOutfits.Dress(list.plain[0]));
        if (!GameSettings.NewPortraits) return; // classic stays classic
        Assert.AreNotEqual(hoodie.texture, Talks.FaceOf(him, "serious").texture);
        Assert.AreEqual("Elda_Wide_Faces", hers.texture.name, "hers are wide from the start");
        foreach (var (who, file) in new[] { (him, "Swordsman"), (her, "Elda") })
            foreach (var face in Resources.Load<TalkFaces>("Talks/Faces/" + file).faces)
                StringAssert.EndsWith("_Wide_Faces", Talks.FaceOf(who, face.name.Substring(file.Length + 1)).texture.name, face.name);
    }

    [Test]
    public void HeIsWideInHisHoodieBeforeTheArmour()
    {
        if (!GameSettings.NewPortraits) return;
        StoryFlags.Load(null);
        var file = Resources.Load<TalkFaces>("Talks/Faces/Swordsman");
        CollectionAssert.AreEqual(file.wide.Select(f => f.name), file.wideBefore.Select(f => f.name));
        foreach (var face in file.faces)
            Assert.AreEqual("Swordsman_Hoodie_Wide_Faces", Talks.FaceOf(Talks.Somebody("You"), face.name.Substring("Swordsman_".Length)).texture.name, face.name);
    }

    [Test]
    public void TheTownIsWideFromTheStart()
    {
        if (!GameSettings.NewPortraits) return;
        StoryFlags.Load(null);
        foreach (string who in new[] { "Bram", "Tilly", "Bertram", "Innkeeper" })
        {
            var file = Resources.Load<TalkFaces>("Talks/Faces/" + who);
            Assert.IsNotEmpty(file.wide, who);
            foreach (var face in file.faces)
            {
                Sprite shown = Talks.FaceOf(Talks.Somebody(who), face.name.Substring(who.Length + 1));
                Assert.AreEqual(who + "_Wide_Faces", shown.texture.name, face.name);
                if (file.wide.Any(w => w.name == face.name)) Assert.AreEqual(face.name, shown.name);
            }
        }
    }

    [Test]
    public void ListeningAtTheShopCountsForItself()
    {
        string listened = Affinity.ListenedFlag(Affinity.Elda, ArmourPromiseScene.Counts), skipped = Affinity.SkippedFlag(Affinity.Elda, ArmourPromiseScene.Counts);
        Assert.AreNotEqual(Affinity.SkippedFlag(Affinity.Elda, RankStory.RideCounts), skipped);
        var elda = Resources.Load<AffinityData>("Affinity/Elda");
        Assert.AreEqual(50, elda.rewards.Single(r => r.flag == listened).points);
        int before = Affinity.Of(elda);
        StoryFlags.Set(skipped);
        Assert.AreEqual(before, Affinity.Of(elda));
        StoryFlags.Set(listened);
        Assert.AreEqual(before + 50, Affinity.Of(elda));
    }

    [Test]
    public void ItComesAfterTheGate()
    {
        var part = Story.Parts.Single(p => p.id == "AsInEarned_Armour");
        StoryFlags.Load(StoryStart.SaveBefore(part).flags);
        Assert.IsTrue(part.IsDue && StoryFlags.Has(RankStory.Done) && !StoryFlags.Has(ArmourPromiseScene.Dressed));
    }
}
