using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something a quest can point at. Put it on the thing or person (or on an empty object) and write the same id in the quest's goal.
/// The arrow shows only while a quest asks for it and this object is switched on; it moves along with it.
/// </summary>
public class QuestTarget : MonoBehaviour
{
    public string id;
    [Tooltip("The tip of the arrow, seen from this object, in tiles.")]
    public Vector2 offset;

    static readonly List<QuestTarget> here = new List<QuestTarget>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => here.Clear();

    public Vector2 Tip => (Vector2)transform.position + offset;

    public static QuestTarget Find(string id)
    {
        foreach (var t in here) if (t.id == id) return t;
        return null;
    }

    void OnEnable() => here.Add(this);
    void OnDisable() => here.Remove(this);

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(Tip, Tip + new Vector2(-0.2f, 0.3f));
        Gizmos.DrawLine(Tip, Tip + new Vector2(0.2f, 0.3f));
    }
}
