using UnityEngine;

/// <summary>
/// A group of enemies (its children). When all are dead or gone: sets a story flag
/// and switches off the blockers (e.g. an invisible wall on the road). They stay dead when the
/// player leaves the zone and comes back; enemies outside a group return.
/// </summary>
public class EnemyGroup : MonoBehaviour
{
    public string flagWhenCleared = "SlimesCleared";
    public GameObject[] disableWhenCleared = new GameObject[0];

    bool cleared;

    void Awake()
    {
        if (!StoryFlags.Has(flagWhenCleared)) return;
        cleared = true;
        foreach (Transform enemy in transform) enemy.gameObject.SetActive(false);
        Open();
    }

    void Update()
    {
        if (cleared) return;
        foreach (var h in GetComponentsInChildren<Health>())
            if (!h.IsDead) return;
        cleared = true;
        StoryFlags.Set(flagWhenCleared);
        Open();
    }

    void Open()
    {
        foreach (var go in disableWhenCleared) if (go != null) go.SetActive(false);
    }
}
