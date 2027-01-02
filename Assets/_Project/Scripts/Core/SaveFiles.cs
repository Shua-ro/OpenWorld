using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Everything a saved game remembers. Plain data; SaveGame fills it in and puts it back.</summary>
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 2; // 2: gear has a rarity and lines. A field an older file lacks is just empty.

    /// <summary>What one piece of gear rolled. Empty = Common and physical (also in version 1 files, where lines may be null).</summary>
    [Serializable]
    public struct Roll
    {
        public int rarity, element;
        public string title;
        public List<ItemLine> lines;

        public List<string> supports; // a skill tome's support tomes; older files: null
        public static Roll Of(Item item) => new Roll { rarity = (int)item.Rarity, element = (int)item.Element, title = item.Title, lines = new List<ItemLine>(item.Lines), supports = new List<string>(item.Supports) };
    }

    [Serializable] public struct Stack { public int slot; public string item; public int count; public Roll roll; }
    [Serializable] public struct Drop { public string zone, item; public Vector3 at; public Roll roll; public int count; public bool putDown; } // count 0 (older files) = 1

    public int version = CurrentVersion;
    public string savedAt;              // sortable date, to find the newest slot
    public float seconds;               // played
    public string heroName = "";        // empty: not asked yet, or a save from before there were names
    public int hero;                    // enum Hero; an older file lacks it: 0 = Swordsman, right for all of them
    public string zone;
    public Vector2 position;
    public PortalTrip portal = new();   // the way back from town, see TownPortal. No zone = none
    public int level = 1;
    public float exp, life;
    public int strength, dexterity, intellect;
    public List<string> skills = new();
    public List<Stack> bag = new(), hotbar = new(), worn = new();
    public List<Stack> potions = new(), basic = new(); // the potion slots, and the tome in the basic attack spot
    public List<Stack> craft = new();   // only in older files: the crafting grid there used to be
    public List<Stack> unknown = new(); // items this version of the game doesn't have: kept in case they return
    public List<string> flags = new();
    public string followed = "";        // id of the quest he follows
    public List<Drop> drops = new();
    public int day = 4;                 // GameDate.Index: January 5, the first morning
    public float minute = DayClock.Morning; // of that day
    public int winsWithoutTooth;        // see SaveGame.WinsWithoutTooth
    public Vector2 bossFell;            // see BossRoom.Fell
    public GuildBook guild = new();     // the Guild's gates and points: GuildGates
    public long gold;                   // all his money, in bronze: see Money
}

/// <summary>What the town portal remembers of the place he left through it.</summary>
[Serializable]
public class PortalTrip
{
    public string zone = "";
    public Vector2 at, door;            // where he stood, and the portal's foot
    public List<string> gone = new();   // killed enemies and taken items, see TownPortal.Key
    public List<int> seen = new();      // DungeonMap
    public List<string> flags = new();  // of that visit: cleared if he never goes back
    public int elites;                  // Elites.Seed: the same ones when he is back
}

/// <summary>
/// The save slots on disk: one JSON file each, in Unity's folder for this game
/// (AppData/LocalLow/...). The file before the last one is kept as a .bak in case a write goes wrong.
/// </summary>
public static class SaveFiles
{
    public const int Slots = 3;
    public enum State { Empty, Good, Unreadable, Newer }

    static string Folder
    {
        get
        {
#if UNITY_EDITOR
            string test = UnityEditor.SessionState.GetString("SaveFolder", ""); // tests stay away from the real saves
            if (test != "") return test;
#endif
            return Path.Combine(Application.persistentDataPath, "saves");
        }
    }

    static string PathOf(int slot) => Path.Combine(Folder, $"slot{slot + 1}.json");

    public static State Read(int slot, out SaveData data)
    {
        string path = PathOf(slot);
        State state = ReadFile(path, out data);
        if (state == State.Good || state == State.Newer) return state;
        State backup = ReadFile(path + ".bak", out data);
        return backup != State.Empty ? backup : state;
    }

    static State ReadFile(string path, out SaveData data)
    {
        data = null;
        if (!File.Exists(path)) return State.Empty;
        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data != null && data.version > SaveData.CurrentVersion) { data = null; return State.Newer; }
            if (data != null && data.level > 0 && !string.IsNullOrEmpty(data.zone)) return State.Good;
        }
        catch (Exception e) { Debug.LogWarning($"[Save] Can't read {path}: {e.Message}"); }
        data = null;
        return State.Unreadable;
    }

    public static bool Write(int slot, SaveData data)
    {
        string path = PathOf(slot);
        try
        {
            Directory.CreateDirectory(Folder);
            // Whole file first, then swap: a crash halfway never leaves half a save.
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data, true));
            // A damaged file must not push the good backup out.
            State state = ReadFile(path, out SaveData old);
            if (state == State.Good && old.version < SaveData.CurrentVersion) KeepOldVersion(path, old.version);
            if (state == State.Good) File.Replace(path + ".tmp", path, path + ".bak");
            else { File.Delete(path); File.Move(path + ".tmp", path); }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] Couldn't save to {path}: {e.Message}");
            return false;
        }
    }

    // The .bak is soon a new one too. This copy (slot1.json.v1) is only for getting an old save back by hand.
    static void KeepOldVersion(string path, int version)
    {
        try { File.Copy(path, path + ".v" + version, true); }
        catch (Exception e) { Debug.LogWarning($"[Save] Couldn't keep a copy of the old save {path}: {e.Message}"); }
    }

    public static void Delete(int slot)
    {
        string path = PathOf(slot);
        try
        {
            for (int v = 1; v < SaveData.CurrentVersion; v++) File.Delete(path + ".v" + v);
            foreach (string end in new[] { ".tmp", ".bak", "" }) File.Delete(path + end);
        }
        catch (Exception e) { Debug.LogError($"[Save] Couldn't delete {path}: {e.Message}"); }
    }
}
