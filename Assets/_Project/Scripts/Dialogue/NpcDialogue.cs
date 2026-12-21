using UnityEngine;

/// <summary>Put on an NPC (tagged "Npc") to give it a name, portrait and conversation.</summary>
public class NpcDialogue : MonoBehaviour
{
    public string npcName;
    [Tooltip("Empty = the NPC's own sprite.")] public Sprite portrait;
    public DialogueData dialogue;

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
