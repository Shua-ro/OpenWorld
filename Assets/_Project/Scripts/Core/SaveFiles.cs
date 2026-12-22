using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Everything a saved game remembers. Plain data; SaveGame fills it in and puts it back.</summary>
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    [Serializable] public struct Stack { public int slot; public string item; public int count; }
    [Serializable] public struct Drop { public string zone, item; public Vector3 at; }

    public int version = CurrentVersion;
    public string savedAt;              // sortable date, to find the newest slot
    public float seconds;               // played
    public string zone;
    public Vector2 position;
    public int level = 1;
    public float exp, life;
    public int strength, dexterity, intellect;
    public List<string> skills = new();
    public List<Stack> bag = new(), hotbar = new(), craft = new(), worn = new();
    public List<Stack> unknown = new(); // items this version of the game doesn't have: kept in case they return
    public List<string> flags = new();
    public List<Drop> drops = new();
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
            if (ReadFile(path, out _) == State.Good) File.Replace(path + ".tmp", path, path + ".bak");
            else { File.Delete(path); File.Move(path + ".tmp", path); }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] Couldn't save to {path}: {e.Message}");
            return false;
        }
    }

    public static void Delete(int slot)
    {
        string path = PathOf(slot);
        try { foreach (string end in new[] { ".tmp", ".bak", "" }) File.Delete(path + end); }
        catch (Exception e) { Debug.LogError($"[Save] Couldn't delete {path}: {e.Message}"); }
    }
}
