using UnityEngine;

/// <summary>
/// A group of enemies (its children). When all are dead or gone: sets a story flag
/// and switches off the blockers (e.g. an invisible wall on the road).
/// </summary>
public class EnemyGroup : MonoBehaviour
{
    public string flagWhenCleared = "SlimesCleared";
    public GameObject[] disableWhenCleared = new GameObject[0];

    bool cleared;

    void Update()
    {
        if (cleared) return;
        foreach (var h in GetComponentsInChildren<Health>())
            if (!h.IsDead) return;
        cleared = true;
        StoryFlags.Set(flagWhenCleared);
        foreach (var go in disableWhenCleared) if (go != null) go.SetActive(false);
    }
}
