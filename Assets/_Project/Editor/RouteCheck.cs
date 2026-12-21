using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > World Kit > Check Route: flood-fills walkable cells from the spawn
/// (blocked = a solid tilemap or prop collider on the cell) and reports whether the village
/// gate is reachable and whether any forest cell can be entered.
/// </summary>
public static class RouteCheck
{
    [MenuItem("Tools/OpenWorld/World Kit/Check Route")]
    static void Check()
    {
        Physics2D.SyncTransforms();
        var area = GameObject.Find("World")?.transform.Find("ForestArea")?.GetComponent<Tilemap>();
        var start = new Vector2Int(20, 29);
        var goal = new Vector2Int(20, -100);
        var seen = new HashSet<Vector2Int> { start };
        var queue = new Queue<Vector2Int>(); queue.Enqueue(start);
        int forestHits = 0; Vector2Int firstHit = default;
        while (queue.Count > 0 && seen.Count < 20000)
        {
            var c = queue.Dequeue();
            if (area != null && area.HasTile(new Vector3Int(c.x, c.y, 0))) { if (forestHits++ == 0) firstHit = c; }
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var n = c + d;
                if (seen.Contains(n) || Blocked(n)) continue;
                seen.Add(n); queue.Enqueue(n);
            }
        }
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var s in seen) { minX = Mathf.Min(minX, s.x); maxX = Mathf.Max(maxX, s.x); minY = Mathf.Min(minY, s.y); maxY = Mathf.Max(maxY, s.y); }
        Debug.Log($"[RouteCheck] bounds x {minX}..{maxX} y {minY}..{maxY}, walkable cells {seen.Count}, village: {seen.Contains(goal)}, meadow: {seen.Contains(new Vector2Int(28, 9))}, swamp: {seen.Contains(new Vector2Int(11, -72))}, camp: {seen.Contains(new Vector2Int(17, -49))}, forest cells entered: {forestHits}" +
                  (forestHits > 0 ? $" (first at {firstHit})" : ""));
    }

    // Player-sized box (0.6) at the cell centre; only world geometry counts.
    static Tilemap solid;
    static bool Blocked(Vector2Int c)
    {
        if (solid == null) solid = GameObject.Find("World")?.transform.Find("Collision")?.GetComponent<Tilemap>();
        if (solid != null && solid.HasTile(new Vector3Int(c.x, c.y, 0))) return true;
        foreach (var col in Physics2D.OverlapBoxAll(new Vector2(c.x + 0.5f, c.y + 0.5f), new Vector2(0.6f, 0.6f), 0f))
        {
            if (col.isTrigger || col.name == "RoadGate") continue;
            if (col is TilemapCollider2D || col is CompositeCollider2D) return true;
            if (col.transform.root.name == "WorldProps" && (col.attachedRigidbody == null || col.attachedRigidbody.bodyType != RigidbodyType2D.Dynamic)) return true;
        }
        return false;
    }
}
