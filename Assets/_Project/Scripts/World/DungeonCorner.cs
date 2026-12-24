using System.Collections;
using UnityEngine;

/// <summary>
/// One corner of a dungeon that must be cleared: iron bars shut every way ahead until its slimes are dead. Then they lift and
/// stay open for the rest of the visit. The way back never has bars.
/// So that nobody can get stuck, the bars also lift when the hero is already past them (a loaded game), and a slime
/// that ended up somewhere he can't reach no longer counts.
/// </summary>
public class DungeonCorner : MonoBehaviour
{
    [Tooltip("These must be dead.")]
    public Health[] guards = new Health[0];
    [Tooltip("The bars, each with its collider. Their first child is the picture.")]
    public Collider2D[] bars = new Collider2D[0];
    [Tooltip("The floor he can reach while the bars are shut, the bars' own tiles included.")]
    public Rect[] before = new Rect[0];
    [Tooltip("How far the picture lifts, in world units.")]
    public float height = 1.875f;

    const float LiftTime = 0.45f, Feet = 0.4375f, Edge = 0.3f;

    public bool IsOpen { get; private set; }

    void Update()
    {
        if (IsOpen || Zones.Travelling || Player.Instance == null) return;
        if (!IsBefore(Player.Instance.transform.position + Vector3.down * Feet, Edge)) Open(false);
        else if (System.Array.TrueForAll(guards, g => g == null || g.IsDead || !IsBefore(g.transform.position, 2f * Edge))) Open(true);
    }

    bool IsBefore(Vector2 at, float edge)
    {
        foreach (var r in before)
            if (at.x > r.xMin - edge && at.x < r.xMax + edge && at.y > r.yMin - edge && at.y < r.yMax + edge) return true;
        return false;
    }

    void Open(bool seen)
    {
        IsOpen = true;
        foreach (var b in bars) b.enabled = false;
        if (!seen) { foreach (var b in bars) b.gameObject.SetActive(false); return; }
        Sfx.Play(Sound.Steel);
        StartCoroutine(Lift());
    }

    // Up into the wall: the picture gets shorter from below.
    IEnumerator Lift()
    {
        for (float t = 0f; t < LiftTime; t += Time.deltaTime)
        {
            float gone = t / LiftTime;
            foreach (var b in bars)
            {
                Transform picture = b.transform.GetChild(0);
                picture.localScale = new Vector3(1f, 1f - gone, 1f);
                picture.localPosition = new Vector3(0f, height * gone, 0f);
            }
            yield return null;
        }
        foreach (var b in bars) b.gameObject.SetActive(false);
    }
}
