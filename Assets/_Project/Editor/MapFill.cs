using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Map > 5. Fill Forest
/// Closes the bare gaps in the forest of WorldMap with more trees. Only where the hero can't walk, away from every open cell, and
/// never where a crown would cover ground he can stand on. The trees already there stay. Safe to run again: it owns WorldProps/ForestFill.
/// Bake the ground afterwards: the shade under the trees is part of that picture.
/// </summary>
public static class MapFill
{
    const string Holder = "ForestFill";

    [MenuItem("Tools/OpenWorld/Map/5. Fill Forest")]
    static void Run() => MapSorting.InScene("Assets/_Project/Scenes/WorldMap.unity", scene => Debug.Log($"[Map] {Fill(scene)} trees in the gaps."));

    public static int Fill(Scene scene)
    {
        Tilemap ground = MapWater.Map(scene, "Ground"), detail = MapWater.Map(scene, "GroundDetail"), a = MapWater.Map(scene, "Collision"), b = MapWater.Map(scene, "ForestCollision");
        var props = scene.GetRootGameObjects().First(g => g.name == "WorldProps").transform;
        var old = props.Find(Holder);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject(Holder).transform;
        holder.SetParent(props, false);

        var feet = MapSorting.All(scene).Where(t => t.name == "Tree" || t.name == "Spawn_Tree").Select(t => new Vector2(t.position.x, t.position.y + t.position.z)).ToList();
        bool Closed(int x, int y)
        {
            var c = new Vector3Int(x, y);
            return ground.HasTile(c) && !detail.HasTile(c) && (a.HasTile(c) || b.HasTile(c));
        }
        int n = 0;
        var area = ground.cellBounds;
        for (int y = area.yMax - 1; y >= area.yMin; y--)
            for (int x = area.xMin; x < area.xMax; x++)
            {
                bool room = true;
                for (int dx = -1; dx <= 1 && room; dx++) for (int dy = -1; dy <= 3 && room; dy++) room = Closed(x + dx, y + dy);
                if (!room) continue;
                int seed = x * 73 + y * 151;
                float jx = Mathf.Abs(seed * 37 % 100) / 100f, jy = Mathf.Abs(seed * 53 % 100) / 100f;
                var at = new Vector2(Mathf.Round((x + 0.15f + jx * 0.7f) * 32f) / 32f, Mathf.Round((y + 0.1f + jy * 0.7f) * 32f) / 32f);
                if (feet.Any(f => Mathf.Abs(f.x - at.x) < 1.35f && Mathf.Abs(f.y - at.y) < 1.15f)) continue;
                MapShadows.Place(MapShadows.Tree(seed, true), holder, "Tree", at, 1f);
                feet.Add(at);
                n++;
            }
        return n;
    }
}
