using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Elda drags the hero along by his hood: one picture of both, used in her shop and in the square (part 8 of Ashford_Script.md).
/// She walks left and must never be mirrored. This object's place is where her feet stand. While it is on, the real hero is hidden and
/// comes along, so the camera follows. Its scale is the size of the people there. Times and speed belong together: Tools/Redesign/Elda_Actions/PROGRESS.md.
/// </summary>
public class DragPair : MonoBehaviour
{
    public SpriteRenderer picture;
    [Tooltip("0 holds his hood, 1 to 4 he struggles, 5 and 6 he has given up.")]
    public Sprite[] cells;

    /// <summary>The hero's root, seen from her feet, at size 1.</summary>
    public static readonly Vector2 HisPlace = new Vector2(30f, 19f) / 48f;

    const float Step = 0.15f, Stride = 8f / 48f; // seconds a picture, and the ground in it

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();

    float Size => transform.localScale.x;

    public void Show(int cell) => picture.sprite = cells[cell];

    /// <summary>Both stand here now, instead of the hero. She herself must be hidden by the scene.</summary>
    public void Put(Vector2 at)
    {
        transform.position = at;
        gameObject.SetActive(true);
        var hero = Player.Instance;
        hero.Movement.Lead(Vector2.zero);
        foreach (var r in hero.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
        Waypoint.MovePlayer(at + HisPlace * Size);
    }

    /// <summary>To this spot, left of here, with these pictures round and round.</summary>
    public IEnumerator Drag(Vector2 to, int first, int count)
    {
        int heard = 0;
        for (float t = 0f; (Vector2)transform.position != to; t += Time.unscaledDeltaTime)
        {
            int n = (int)(t / Step);
            Show(first + n % count);
            if (n / 2 > heard) { heard = n / 2; Sfx.Play(Zones.StepSound, 0.5f); }
            Put(Vector2.MoveTowards(transform.position, to, Stride * Size / Step * Time.unscaledDeltaTime));
            yield return null;
        }
    }

    /// <summary>She lets go: the hero is back where he was in the picture.</summary>
    public void End() => gameObject.SetActive(false);

    // Also when the zone goes away.
    void OnDisable()
    {
        Waypoint.Show(hidden);
        hidden.Clear();
    }
}
