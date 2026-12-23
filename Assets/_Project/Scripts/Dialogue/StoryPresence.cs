using UnityEngine;

/// <summary>
/// Somebody who is only here during a part of the story. Looked at once, when the zone is entered,
/// so nobody appears or vanishes in front of the player.
/// </summary>
public class StoryPresence : MonoBehaviour
{
    [Tooltip("Story flag that must be set for this to be here. Empty = from the start.")] public string needs;
    [Tooltip("Gone once this story flag is set. Empty = stays.")] public string goneAfter;
    [Tooltip("Story flag set when the player enters the zone and this is here (optional).")] public string setWhenHere;

    void Awake()
    {
        bool early = !string.IsNullOrEmpty(needs) && !StoryFlags.Has(needs);
        if (early || StoryFlags.Has(goneAfter)) gameObject.SetActive(false); // so nothing on it starts either
    }

    void Start() => StoryFlags.Set(setWhenHere);
}
