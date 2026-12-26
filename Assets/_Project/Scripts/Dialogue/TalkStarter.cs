using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays the talks of Start_&lt;zone&gt;.txt by themselves, for a small talk without a scene: each one time, as soon as its @when holds and
/// nothing else is going on. At most one try per visit, so a talk that was broken off doesn't start again at once.
/// </summary>
public class TalkStarter : MonoBehaviour
{
    const float Settle = 1f; // seconds of quiet before one begins

    readonly HashSet<string> tried = new();
    string zone;
    TalkParser.File file;
    float quiet;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() => DontDestroyOnLoad(new GameObject("TalkStarter", typeof(TalkStarter)));

    static bool Busy => Player.Instance == null || DialogueSystem.Instance == null || DialogueSystem.Instance.IsOpen || StoryScene.HandsOff || GamePause.IsPaused
        || RespawnManager.IsDying || ScreenFade.IsDark || Subtitle.Showing || (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen);

    void Update()
    {
        if (Zones.Travelling || Zones.Current != zone)
        {
            zone = Zones.Travelling ? null : Zones.Current;
            file = string.IsNullOrEmpty(zone) ? null : Talks.FileOf("Start_" + zone);
            tried.Clear();
            quiet = 0f;
        }
        if (file == null) return;
        quiet = Busy ? 0f : quiet + Time.unscaledDeltaTime;
        if (quiet < Settle) return;
        var talk = file.talks.Find(t => t.Fits && !tried.Contains(t.id));
        if (talk == null) return;
        tried.Add(talk.id);
        DialogueSystem.Instance.StartDialogue(talk);
    }
}
