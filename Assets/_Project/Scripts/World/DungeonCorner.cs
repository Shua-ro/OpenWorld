using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// One corner of a dungeon that must be cleared: iron bars shut every way ahead until its slimes are dead. Then they sink into
/// the floor and stay open for the rest of the visit. The way back never has bars.
/// So that nobody can get stuck, the bars also open when the hero is already past them (a loaded game), and a slime
/// that ended up somewhere he can't reach no longer counts.
/// </summary>
public class DungeonCorner : MonoBehaviour
{
    [Tooltip("These must be dead.")]
    public Health[] guards = new Health[0];
    public Gate[] gates = new Gate[0];
    [Tooltip("The floor he can reach while the bars are shut, the bars' own tiles included.")]
    public Rect[] before = new Rect[0];

    /// <summary>One set of bars across a way.</summary>
    [System.Serializable]
    public class Gate
    {
        public Collider2D solid;
        public SpriteRenderer[] parts;
        public Sprite[] frames; // shut to open. The last one is what is left in the floor
    }

    const float FrameTime = 0.08f, Feet = 0.4375f, Edge = 0.3f;

    public bool IsOpen { get; private set; }
    bool looked; // cleared before he came (back through his town portal): open without a sound

    void Update()
    {
        if (IsOpen || Zones.Travelling || Player.Instance == null) return;
        if (!IsBefore(Player.Instance.transform.position + Vector3.down * Feet, Edge)) Open(false);
        else if (System.Array.TrueForAll(guards, g => g == null || g.IsDead || !IsBefore(g.transform.position, 2f * Edge))) Open(looked);
        looked = true;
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
        foreach (var g in gates) g.solid.enabled = false;
        if (!seen) { Show(int.MaxValue); return; }
        Sfx.Play(Sound.Steel);
        StartCoroutine(Sink());
    }

    IEnumerator Sink()
    {
        int frames = 0;
        foreach (var g in gates) frames = Mathf.Max(frames, g.frames.Length);
        for (int i = 1; i < frames; i++)
        {
            Show(i);
            yield return new WaitForSeconds(FrameTime);
        }
    }

    void Show(int frame)
    {
        foreach (var g in gates)
        {
            int last = g.frames.Length - 1;
            foreach (var part in g.parts)
            {
                part.sprite = g.frames[Mathf.Min(frame, last)];
                if (frame < last) continue;
                var group = part.GetComponentInParent<SortingGroup>(); // flat on the floor now: under his feet
                group.sortingLayerName = "Default";
                group.sortingOrder = -60;
            }
        }
    }
}
