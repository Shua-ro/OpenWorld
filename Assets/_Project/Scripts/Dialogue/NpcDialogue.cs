using UnityEngine;

/// <summary>Put on an NPC (tagged "Npc") to give it a name, portrait and conversation.</summary>
public class NpcDialogue : MonoBehaviour
{
    public string npcName;
    [Tooltip("Empty = the NPC's own sprite.")] public Sprite portrait;
    [Tooltip("Empty = has nothing to say: F does nothing.")] public DialogueData dialogue;
    [Tooltip("Later conversations: the LAST one whose flag is set plays instead of the default.")]
    public FlagDialogue[] byFlag = new FlagDialogue[0];

    [System.Serializable]
    public class FlagDialogue { public string requiredFlag; public DialogueData dialogue; }

    /// <summary>The conversation for pressing F right now.</summary>
    public DialogueData Current
    {
        get
        {
            for (int i = byFlag.Length - 1; i >= 0; i--)
                if (byFlag[i].dialogue != null && StoryFlags.Has(byFlag[i].requiredFlag)) return byFlag[i].dialogue;
            return dialogue;
        }
    }

    public string DisplayName => string.IsNullOrEmpty(npcName) ? "???" : npcName;

    public Sprite Portrait
    {
        get
        {
            if (portrait != null) return portrait;
            var sr = GetComponentInChildren<SpriteRenderer>();
            return sr != null ? sr.sprite : null;
        }
    }
}
