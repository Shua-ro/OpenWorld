using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Story > Start From...: plays from any part of the story, with a save of its own in Library/StoryTestGame.
/// The real saves are never opened: they are back as soon as Play stops. In the title menu choose Load game.
/// </summary>
[InitializeOnLoad]
public class StoryStart : EditorWindow
{
    const string Key = "SaveFolder";
    static string Folder => Path.GetFullPath("Library/StoryTestGame").Replace('\\', '/');

    Vector2 scroll;

    static StoryStart() => EditorApplication.playModeStateChanged += state =>
    {
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetString(Key, "") == Folder) SessionState.EraseString(Key);
    };

    [MenuItem("Tools/OpenWorld/Story/Start From...", priority = 1)]
    static void Open() => GetWindow<StoryStart>("Start From");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Plays from here with a save of its own. In the title menu choose Load game. Your real saves are not touched.", MessageType.Info);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        string file = null;
        foreach (var part in StoryCheck.InOrder(Story.Parts))
        {
            if (part.file != file) GUILayout.Label(file = part.file, EditorStyles.boldLabel);
            if (GUILayout.Button(new GUIContent($"{part.id[(part.file.Length + 1)..]}: {part.words}", part.id), EditorStyles.miniButton)) { Play(part); GUIUtility.ExitGUI(); }
        }
        EditorGUILayout.EndScrollView();
    }

    static void Play(StoryPart part)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Story] Stop the game first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        SessionState.SetString(Key, Folder);
        if (!SaveFiles.Write(0, SaveBefore(part))) { SessionState.EraseString(Key); return; }
        Debug.Log($"[Story] {part.id}: choose Load game in the title menu.");
        EditorApplication.EnterPlaymode();
    }

    /// <summary>A saved game in which this part comes next: everything on the way to it is over.</summary>
    public static SaveData SaveBefore(StoryPart part)
    {
        var flags = StoryCheck.WayTo(part).Append(part).SelectMany(p => p.when.Where(w => w.flag != null && !w.not).Select(w => w.flag).Concat(p == part ? new string[0] : p.flags.Append(p.done).ToArray())).Distinct().ToList();
        // The first evening, the morning after it, or the latest date something on the way waits for.
        bool evening = !flags.Contains(Town.Day);
        int day = StoryCheck.WayTo(part).Append(part).SelectMany(p => p.when).Where(w => w.date != null && !w.below).Select(w => w.date.Value.Index).Append(DayClock.FirstDay.Index + (evening ? 0 : 1)).Max();
        // What he has by then goes by the flags of the clearing.
        bool armed = flags.Contains("Taken_" + ClearingScene.SwordId), grown = flags.Contains(ClearingScene.Slimes), won = flags.Contains(BossRoom.FirstBoss);
        var plain = new SaveData.Roll { title = "", lines = new List<ItemLine>() };
        return new SaveData
        {
            savedAt = System.DateTime.Now.ToString("s"), seconds = 60f, heroName = flags.Contains(ClearingScene.Done) ? "Tester" : "", zone = part.fromZone ?? part.zone, position = part.fromZone != null ? part.from : part.at,
            level = won ? 8 : grown ? 2 : 1, gold = won ? 200 : 0, // what the first win brings; something to spend at the shops
            exp = 0f, life = 9999f, strength = flags.Contains("Tip_Level") ? 1 : 0,
            skills = flags.Contains("Tip_Skill") ? new List<string> { "KB0" } : new List<string>(),
            worn = armed ? new List<SaveData.Stack> { new() { item = "Sword Level 1", slot = 4, count = 1, roll = plain } } : new List<SaveData.Stack>(),
            potions = new List<SaveData.Stack> { new() { item = "Health Potion", slot = 0, count = 3, roll = plain } },
            flags = flags, day = day, minute = evening ? DayClock.Evening : DayClock.Morning,
        };
    }
}
