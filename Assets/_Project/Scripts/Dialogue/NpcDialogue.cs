using UnityEngine;

/// <summary>
/// Put on an NPC (tagged "Npc"): F beside them plays their talk. What they say changes with the story in the text file alone:
/// the versions Baker, Baker-Gate... with @when and @once.
/// </summary>
public class NpcDialogue : MonoBehaviour
{
    [Tooltip("The id of the talk, for example Ashford_People_Baker. Empty = has nothing to say: F does nothing.")] public string talkId;

    /// <summary>The talk for pressing F right now, or null.</summary>
    public Talk Current => string.IsNullOrEmpty(talkId) ? null : Talks.Pick(talkId);
}
