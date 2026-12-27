using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A way round walls for the hero (<see cref="MouseWalk"/>). It asks the physics whether his body fits somewhere, so it needs no baked map and works
/// in every zone. The spots are half a tile apart, on the middles and edges of the tiles: he fits through a gap of one tile.
/// Finds it no way like that, it looks once more with spots a quarter apart: past people and stalls there are narrower gaps.
/// What it found out about a spot is kept for a moment, so asking again and again while the button is held costs little.
/// </summary>
public class PathFinder
{
    const float Wide = 0.5f, Fine = 0.25f;
    const int Reach = 48;             // spots to each side of where he starts: 24 tiles, or 12 with the fine ones
    const int Side = 2 * Reach + 1;
    const int GiveUp = 2500, GiveUpFine = 1000; // so many spots without coming nearer: there is no way
    const float KeepFor = 1.5f;       // seconds; gates open and people walk

    readonly Collider2D body;
    readonly Dictionary<Vector2Int, (bool free, float until)> known = new(); // counted in fine spots
    readonly List<Vector2> narrow = new();
    float Step = Wide;
    readonly List<Collider2D> touching = new();
    readonly RaycastHit2D[] hits = new RaycastHit2D[24];
    ContactFilter2D filter;
    float knownRadius;
    bool knownEnemies;

    // One search. Marked with the number of the search, so nothing needs clearing.
    readonly int[] seenIn = new int[Side * Side], doneIn = new int[Side * Side], from = new int[Side * Side];
    readonly float[] cost = new float[Side * Side];
    readonly List<(float rank, int spot)> heap = new();
    int search;

    /// <summary>Enemies are in the way too. Usually not: they move, and he may want to go to them.</summary>
    public bool AroundEnemies;

    public PathFinder(Collider2D body)
    {
        this.body = body;
        filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(body.gameObject.layer));
    }

    /// <summary>The middle of his body: what walks.</summary>
    public Vector2 Middle => body.attachedRigidbody.position + (Vector2)(body.transform.rotation * Vector3.Scale(body.offset, body.transform.lossyScale));
    float Radius => Mathf.Max(body.bounds.extents.x, body.bounds.extents.y);

    bool InTheWay(Collider2D c) => c.attachedRigidbody != body.attachedRigidbody && (AroundEnemies || !c.CompareTag("Enemy"));

    /// <summary>How far he can go straight on toward it. A little thinner than he is, so touching a wall doesn't count.</summary>
    float Clear(Vector2 a, Vector2 b, float thinner = 0.05f)
    {
        Vector2 way = b - a;
        float far = way.magnitude;
        if (far < 0.001f) return far;
        int count = Physics2D.CircleCast(a, Mathf.Max(0.05f, Radius - thinner), way / far, filter, hits, far);
        float free = far;
        for (int i = 0; i < count; i++) if (hits[i].distance < free && InTheWay(hits[i].collider)) free = hits[i].distance;
        return free;
    }

    public bool IsClear(Vector2 a, Vector2 b) => Clear(a, b) >= (b - a).magnitude - 0.001f;

    bool IsFree(Vector2Int spot)
    {
        if (Step == Wide) spot *= 2;
        if (known.TryGetValue(spot, out var k) && Time.time < k.until) return k.free;
        bool free = true;
        Physics2D.OverlapCircle((Vector2)spot * Fine, Radius + 0.01f, filter, touching);
        foreach (var c in touching) if (InTheWay(c)) { free = false; break; }
        known[spot] = (free, Time.time + KeepFor);
        return free;
    }

    /// <summary>Another zone, or things have moved.</summary>
    public void Forget() => known.Clear();

    /// <summary>
    /// The corners of the way to <paramref name="goal"/>, or to the nearest spot he can get to. Empty = he is as near as he can get.
    /// </summary>
    public void Find(Vector2 goal, List<Vector2> way)
    {
        way.Clear();
        Vector2 start = Middle;
        if (IsClear(start, goal)) { way.Add(goal); return; }
        if (known.Count > 40000 || knownRadius != Radius || knownEnemies != AroundEnemies) Forget();
        (knownRadius, knownEnemies) = (Radius, AroundEnemies);

        if (Search(start, goal, Wide, way)) return;
        narrow.Clear();
        Search(start, goal, Fine, narrow);
        if (Vector2.Distance(End(narrow, start), goal) > Vector2.Distance(End(way, start), goal) - 0.3f) return;
        way.Clear();
        way.AddRange(narrow);
    }

    static Vector2 End(List<Vector2> way, Vector2 start) => way.Count > 0 ? way[^1] : start;

    /// <summary>True = it gets there, otherwise the way ends as near as it can.</summary>
    bool Search(Vector2 start, Vector2 goal, float step, List<Vector2> way)
    {
        Step = step;
        search++;
        heap.Clear();
        Vector2Int origin = Vector2Int.RoundToInt(start / Step) - Vector2Int.one * Reach;
        Vector2 At(int i) => (Vector2)(origin + new Vector2Int(i % Side, i / Side)) * Step;
        float Left(Vector2 p) { float x = Mathf.Abs(goal.x - p.x), y = Mathf.Abs(goal.y - p.y); return Mathf.Max(x, y) + 0.414f * Mathf.Min(x, y); }

        // He seldom stands exactly on a spot: begin at those around him that he can reach.
        // Wedged between things: also a spot he only gets to by squeezing past them.
        for (int ring = 1; ring <= 2.5f / Step && heap.Count == 0; ring++)
            for (int y = -ring; y <= ring; y++)
                for (int x = -ring; x <= ring; x++)
                {
                    int i = (Reach + y) * Side + Reach + x;
                    Vector2 p = At(i);
                    if (!IsFree(origin + new Vector2Int(Reach + x, Reach + y)) || Clear(start, p, ring <= 1f / Step ? 0.05f : 0.25f) < (p - start).magnitude - 0.001f) continue;
                    seenIn[i] = search;
                    from[i] = -1;
                    cost[i] = Vector2.Distance(start, p);
                    Push(cost[i] + Left(p), i);
                }

        int best = -1, since = 0;
        float bestLeft = (goal - start).magnitude;
        while (heap.Count > 0 && since++ < (step == Wide ? GiveUp : GiveUpFine))
        {
            int i = Pop();
            if (doneIn[i] == search) continue;
            doneIn[i] = search;
            Vector2 p = At(i);
            float left = (goal - p).magnitude;
            if (left < bestLeft - 0.01f) { bestLeft = left; best = i; since = 0; }
            if (left < Step && IsClear(p, goal)) { best = i; break; }

            int cx = i % Side, cy = i / Side;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (dx == 0 && dy == 0 || x < 0 || y < 0 || x >= Side || y >= Side) continue;
                    int n = y * Side + x;
                    if (doneIn[n] == search || !IsFree(origin + new Vector2Int(x, y))) continue;
                    if (dx != 0 && dy != 0 && (!IsFree(origin + new Vector2Int(cx, y)) || !IsFree(origin + new Vector2Int(x, cy)))) continue; // not across a corner
                    float c = cost[i] + (dx != 0 && dy != 0 ? 1.414f : 1f) * Step;
                    if (seenIn[n] == search && c >= cost[n]) continue;
                    seenIn[n] = search;
                    cost[n] = c;
                    from[n] = i;
                    Push(c + Left(At(n)), n);
                }
        }

        Vector2 last = start;
        if (best >= 0)
        {
            for (int i = best; i >= 0; i = from[i]) way.Add(At(i));
            way.Reverse();
            last = way[^1];
        }
        // From the last spot on as far as it goes.
        float on = Clear(last, goal), far = (goal - last).magnitude;
        if (on < far - 0.001f) on -= 0.06f;
        if (on > 0.05f) way.Add(last + (goal - last) / far * on);
        return Vector2.Distance(End(way, start), goal) < 0.01f;
    }

    // ------------------------------------------------------------ the spot with the lowest rank first

    void Push(float rank, int spot)
    {
        heap.Add((rank, spot));
        int i = heap.Count - 1;
        while (i > 0 && heap[(i - 1) / 2].rank > heap[i].rank) { (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]); i = (i - 1) / 2; }
    }

    int Pop()
    {
        int spot = heap[0].spot, last = heap.Count - 1;
        heap[0] = heap[last];
        heap.RemoveAt(last);
        for (int i = 0; ;)
        {
            int child = 2 * i + 1;
            if (child >= last) break;
            if (child + 1 < last && heap[child + 1].rank < heap[child].rank) child++;
            if (heap[i].rank <= heap[child].rank) break;
            (heap[i], heap[child]) = (heap[child], heap[i]);
            i = child;
        }
        return spot;
    }
}
