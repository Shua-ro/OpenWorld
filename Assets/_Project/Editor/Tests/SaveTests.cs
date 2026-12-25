using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Saved games on the disk. Always in a throw-away folder, never the real saves.</summary>
public class SaveTests
{
    const string Key = "SaveFolder";
    string before, folder;
    string File1 => Path.Combine(folder, "slot1.json");

    [SetUp]
    public void ThrowAwayFolder()
    {
        before = SessionState.GetString(Key, "");
        folder = Path.GetFullPath("Temp/SaveTests");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        SessionState.SetString(Key, folder);
    }

    [TearDown]
    public void PutBack()
    {
        if (before == "") SessionState.EraseString(Key); else SessionState.SetString(Key, before);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    static SaveData Game(int level) => new SaveData { zone = "Village", level = level, heroName = "Tester" };

    [Test]
    public void ReadingGivesBackWhatWasWritten()
    {
        var game = Game(7);
        game.position = new Vector2(1.5f, -2f);
        game.skills = new List<string> { "KB0", "KW0" };
        game.flags = new List<string> { "Boss_OldGulper" };
        var roll = new SaveData.Roll { rarity = (int)Rarity.Rare, element = (int)Element.Ice, title = "Grim Edge", lines = new List<ItemLine> { new ItemLine { kind = LineKind.Life, strength = LineStrength.Good, value = 20 } } };
        game.worn.Add(new SaveData.Stack { slot = (int)EquipSlot.Weapon, item = "Sword Level 1", count = 1, roll = roll });
        game.drops.Add(new SaveData.Drop { zone = "DGrade", item = "SlimeGel", at = Vector3.one, count = 3, roll = new SaveData.Roll { title = "", lines = new List<ItemLine>() } });

        Assert.IsTrue(SaveFiles.Write(0, game));
        Assert.AreEqual(SaveFiles.State.Good, SaveFiles.Read(0, out SaveData read));
        Assert.AreEqual(JsonUtility.ToJson(game), JsonUtility.ToJson(read));
    }

    [Test]
    public void EverySlotIsItsOwnFile()
    {
        for (int i = 0; i < SaveFiles.Slots; i++) SaveFiles.Write(i, Game(i + 1));
        SaveFiles.Delete(1);
        Assert.AreEqual(SaveFiles.State.Good, SaveFiles.Read(0, out SaveData first));
        Assert.AreEqual(1, first.level);
        Assert.AreEqual(SaveFiles.State.Empty, SaveFiles.Read(1, out _));
        Assert.AreEqual(SaveFiles.State.Good, SaveFiles.Read(2, out _));
    }

    [Test]
    public void ADamagedFileFallsBackToTheOneBefore()
    {
        SaveFiles.Write(0, Game(3));
        SaveFiles.Write(0, Game(4));
        File.WriteAllText(File1, "{ half a sa");
        Assert.AreEqual(SaveFiles.State.Good, SaveFiles.Read(0, out SaveData read));
        Assert.AreEqual(3, read.level);

        // Saving over the damage must not push the good backup out.
        SaveFiles.Write(0, Game(5));
        File.WriteAllText(File1, "");
        SaveFiles.Read(0, out read);
        Assert.AreEqual(3, read.level);
    }

    [Test]
    public void ANewerVersionIsRefused()
    {
        var game = Game(3);
        game.version = SaveData.CurrentVersion + 1;
        SaveFiles.Write(0, game);
        Assert.AreEqual(SaveFiles.State.Newer, SaveFiles.Read(0, out SaveData read));
        Assert.IsNull(read);
    }

    [Test]
    public void AVersion1FileLoadsAndIsKept()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(File1, "{\"version\":1,\"zone\":\"WorldMap\",\"level\":2,\"worn\":[{\"slot\":4,\"item\":\"Sword Level 1\",\"count\":1}]}");
        Assert.AreEqual(SaveFiles.State.Good, SaveFiles.Read(0, out SaveData read));
        Assert.AreEqual("Sword Level 1", read.worn[0].item);
        Assert.AreEqual((int)Hero.Swordsman, read.hero);
        SaveFiles.Write(0, Game(3));
        Assert.IsTrue(File.Exists(File1 + ".v1"));
    }
}
