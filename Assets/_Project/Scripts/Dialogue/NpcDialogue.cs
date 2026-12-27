using UnityEngine;

/// <summary>
/// Put on an NPC (tagged "Npc"): F beside them plays their talk. What they say changes with the story in the text file alone:
/// the versions Baker, Baker-Gate... with @when and @once.
/// </summary>
public class NpcDialogue : MonoBehaviour, IClickable
{
    [Tooltip("The id of the talk, for example Ashford_People_Baker. Empty = has nothing to say: F does nothing.")] public string talkId;

    /// <summary>The talk for pressing F right now, or null.</summary>
    public Talk Current => string.IsNullOrEmpty(talkId) ? null : Talks.Pick(talkId);

    Collider2D area;
    Collider2D Area => area != null ? area : area = GetComponentInChildren<Collider2D>();
    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    bool IClickable.CanClick => Current != null;
    bool IClickable.IsUnder(Vector2 point) => Area != null && Clickables.Standing(point, new Vector2(Area.bounds.center.x, Area.bounds.min.y), 0.6f, 1.9f);
    Vector2 IClickable.Spot => Area != null ? (Vector2)Area.bounds.center : (Vector2)transform.position;
    bool IClickable.InReach => PlayerInteractor.Reaches(Area);
    void IClickable.Use() { if (DialogueSystem.Instance != null) DialogueSystem.Instance.EnterDialogue(Area); }
}
