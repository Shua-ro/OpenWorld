using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// The floor plan of a dungeon for its builder: read from the areas.txt that plan.py writes (Tools/Redesign/Dungeon2, Dungeon_Large).
/// It also finds places for torches and props: along the walls, never before the mouth of a way.
/// </summary>
public class DungeonPlan
{
    public class Spot { public string kind, name; public RectInt area; }

    public List<Spot> spots;
    readonly HashSet<Vector2Int> floor = new();
    /// <summary>Where something stands already.</summary>
    public readonly List<Vector2> taken = new();

    public static DungeonPlan Read(string path, params Vector2[] taken)
    {
        var plan = new DungeonPlan
        {
            spots = File.ReadAllLines(path).Where(l => l != "" && l[0] != '#').Select(l =>
            {
                var part = l.Split('|');
                var n = part[2].Split(' ').Select(int.Parse).ToArray();
                return new Spot { kind = part[0], name = part[1], area = new RectInt(n[0], n[1], n[2] - n[0] + 1, n[3] - n[1] + 1) };
            }).ToList(),
        };
        foreach (var s in plan.spots) foreach (var p in s.area.allPositionsWithin) plan.floor.Add(p);
        plan.taken.AddRange(taken);
        return plan;
    }

    public RectInt[] Areas => spots.Select(s => s.area).ToArray();
    public int Door => spots.FindIndex(s => s.kind == "door");
    public RectInt Room(string name) => spots.First(s => s.name == name).area;
    public bool IsFloor(Vector2Int at) => floor.Contains(at);

    /// <summary>Torches, fire bowls, crystals and props in every room but the boss room, and their pictures. It adds to the lists. icy: more crystals, no torches in side rooms.</summary>
    public void Dress(Transform props, List<Vector2> torches, List<Vector2> bowls, List<(string, Vector2, float, float)> cold, bool icy)
    {
        // Torches mark the way on: one or two in each of its rooms. In a cold dungeon the side rooms have none, only the crystals' light.
        foreach (var s in spots.Where(s => (s.kind == "room" || !icy && s.kind == "side") && s.name != "BOSS"))
        {
            var wall = Enumerable.Range(s.area.x, s.area.width - 1).Where(x => Wall(x, s.area.yMax, 2)).Select(x => x + 1f).ToList();
            if (wall.Count == 0) { Debug.LogWarning($"[Dungeon] No wall for a torch in {s.name}."); continue; }
            torches.Add(new Vector2(wall[0], s.area.yMax + 0.8f));
            if (s.area.width >= 9 && wall[^1] - wall[0] > 5f) torches.Add(new Vector2(wall[^1], s.area.yMax + 0.8f));
        }

        var safe = Room("Safe");
        foreach (float x in new[] { safe.x + 1f, safe.xMax - 1f })
        {
            var at = new Vector2(x, safe.y + 0.4f);
            if (Free(at)) { bowls.Add(at); taken.Add(at); }
        }

        // What stands in each room. Back = along the wall behind, corner = in front, low.
        int turn = 0;
        string[] back = { "statue", "pillar", "banner_stand", "pillar_broken", "bowl_unlit" };
        foreach (var s in spots.Where(s => s.kind is "room" or "side" && s.name is not ("BOSS" or "Safe" or "Entrance")))
        {
            bool side = s.kind == "side", crystals = icy ? side || turn % 2 == 0 : turn % 5 == 0;
            if (crystals && Pick(s.area, true, turn) is { } gem)
            {
                Stand(props, "crystals", gem);
                cold.Add(("Crystal light", gem + Vector2.up * 0.4f, side && icy ? 1.3f : 0.9f, side && icy ? 4.5f : 2.5f));
            }
            if (s.area.width >= 5 && Pick(s.area, true, turn + 1) is { } at) Stand(props, back[turn % back.Length], at);
            if (s.area.width >= 7 && Pick(s.area, false, turn) is { } low) Stand(props, turn % 3 == 1 ? "pillar_broken" : "rubble", low);
            turn++;
        }

        foreach (var at in torches) DungeonBuilder.Burning(DungeonBuilder.Flat(props, "Torch", DungeonBuilder.Picture("wall_torch", 8), at + Vector2.down * 0.6f, -60), "wall_torch");
        foreach (var at in bowls) DungeonBuilder.Burning(DungeonBuilder.Solid(props, "FireBowl", DungeonBuilder.Picture("fire_bowl", 8), at, new Vector2(1f, 0.45f)), "fire_bowl");
    }

    /// <summary>A tile of a room, counted from its lower left one.</summary>
    public Vector2Int Inside(string room, int x, int y) => Room(room).min + new Vector2Int(x, y);

    bool Wall(int x, int y, int width) => Enumerable.Range(x, width).All(i => !floor.Contains(new Vector2Int(i, y)) && !floor.Contains(new Vector2Int(i, y + 1)));

    void Stand(Transform parent, string art, Vector2 at)
    {
        var (width, deep) = art switch { "statue" => (1.1f, 0.5f), "pillar" => (0.8f, 0.4f), "pillar_broken" => (1f, 0.45f), "rubble" => (1.5f, 0.5f),
            "crystals" => (0.7f, 0.35f), "bowl_unlit" => (1f, 0.45f), _ => (0.6f, 0.3f) };
        DungeonBuilder.Solid(parent, art, DungeonBuilder.Picture(art), at, new Vector2(width, deep));
        taken.Add(at);
    }

    // A free spot along the wall behind, or in a front corner. turn: which end it starts from.
    Vector2? Pick(RectInt room, bool back, int turn)
    {
        var places = back
            ? Enumerable.Range(0, room.width - 1).Select(i => new Vector2(room.x + 1f + i, room.yMax - 0.8f)).Where(p => Wall(Mathf.FloorToInt(p.x) - 1, room.yMax, 2)).ToList()
            : new List<Vector2> { new(room.x + 1f, room.y + 0.2f), new(room.xMax - 1f, room.y + 0.2f) };
        if (turn % 2 == 1) places.Reverse();
        foreach (var p in places) if (Free(p)) return p;
        return null;
    }

    // Not beside the mouth of a way, and not on top of something else.
    bool Free(Vector2 at) =>
        taken.All(t => (t - at).magnitude > 1.9f)
        && !spots.Any(s => s.kind is "way" or "door" && at.x > s.area.xMin - 1.1f && at.x < s.area.xMax + 1.1f && at.y > s.area.yMin - 1.3f && at.y < s.area.yMax + 1.1f);
}
