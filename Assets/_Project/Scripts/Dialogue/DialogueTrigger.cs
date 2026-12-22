using System.Collections;
using UnityEngine;

/// <summary>
/// Starts a conversation by itself (a story beat / cutscene), no F press needed.
/// Put on an NPC: when = scene start, or when a story flag gets set (e.g. "SlimesCleared").
/// </summary>
public class DialogueTrigger : MonoBehaviour
{
    public enum When { SceneStart, FlagSet }

    public DialogueData dialogue;
    public When when = When.SceneStart;
    [Tooltip("For FlagSet: the story flag that starts it.")] public string flag;
    [Tooltip("Seconds to wait first (real time).")] public float delay = 1f;
    public bool playOnce = true;

    string PlayedFlag => "Played_" + (dialogue != null ? dialogue.name : name);

    void Start()
    {
        if (when == When.SceneStart) StartCoroutine(Play());
        else if (StoryFlags.Has(flag)) StartCoroutine(Play());
        else StoryFlags.Changed += OnFlag;
    }

    void OnDestroy() => StoryFlags.Changed -= OnFlag;

    void OnFlag(string f)
    {
        if (f != flag || !StoryFlags.Has(flag)) return;
        StoryFlags.Changed -= OnFlag;
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        if (dialogue == null || (playOnce && StoryFlags.Has(PlayedFlag))) yield break;
        yield return new WaitForSecondsRealtime(delay);
        // The dialogue box lives in the UI scene (loaded alongside): wait for it, and for any open conversation.
        while (DialogueSystem.Instance == null || DialogueSystem.Instance.IsOpen || RespawnManager.IsDying || Zones.Travelling) yield return null;
        var npc = GetComponent<NpcDialogue>();
        DialogueSystem.Instance.StartDialogue(dialogue, npc != null ? npc.DisplayName : name, npc != null ? npc.Portrait : null);
        if (playOnce) StoryFlags.Set(PlayedFlag);
    }
}
