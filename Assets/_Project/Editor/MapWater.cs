using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > OpenWorld > Map > 3. Fix Water
/// Turns the water of WorldMap into one moving tile that draws its own banks (EdgeTile), rounds off the ponds in the swamp
/// and takes tree trunks out of the water. Run it again after Build Route.
/// </summary>
public static class MapWater
{
    const string Kit = "Assets/_Project/Tiles/WorldKit/", Art = "Assets/_Project/Art/World/Map/";
    const float Speed = 4f; // pictures per second

    // Cells that make the square ponds of the swamp rounder.
    static readonly Vector3Int[] MorePond =
    {
        new(7, -70), new(8, -70), new(9, -70), new(7, -69), new(8, -69), new(9, -69), new(7, -71), new(8, -71),
        new(12, -75), new(13, -75), new(14, -75), new(12, -74), new(13, -74), new(14, -74),
        new(8, -76), new(9, -76), new(10, -76), new(8, -75), new(9, -75), new(10, -75), new(8, -77), new(9, -77),
        new(14, -69), new(15, -69), new(16, -69), new(14, -68), new(15, -68), new(16, -68), new(15, -67)
    };

    [MenuItem("Tools/OpenWorld/Map/3. Fix Water")]
    static void Run()
    {
        var tile = Tile("WaterEdge", "Water", 8, Speed);
        MapSorting.InScene("Assets/_Project/Scenes/WorldMap.unity", scene => Paint(scene, tile));
        AssetDatabase.SaveAssets();
    }

    static void Paint(Scene scene, EdgeTile tile)
    {
        Tilemap detail = Map(scene, "GroundDetail"), collision = Map(scene, "Collision");
        var water = new HashSet<Vector3Int>(MorePond);
        foreach (var c in detail.cellBounds.allPositionsWithin)
        {
            var t = detail.GetTile(c);
            if (t != null && t.name.StartsWith("Water")) water.Add(c);
        }
        foreach (var c in water)
        {
            detail.SetTile(c, tile);
            collision.SetTile(c, WorldKit.BlockerTile());
        }
        detail.RefreshAllTiles();
        Rebuild(collision);

        // Trunks that stood in the water go to the nearer bank.
        int moved = 0;
        foreach (var t in MapSorting.All(scene).Where(t => t.name == "Tree" || t.name == "Spawn_Tree"))
        {
            float x = t.position.x, foot = t.position.y + t.position.z, up = 0f, down = 0f;
            bool Wet(float y) => new[] { -0.3f, 0f, 0.3f }.Any(dx => water.Contains(detail.WorldToCell(new Vector3(x + dx, y))));
            if (!Wet(foot) && !Wet(foot - 0.15f) && !Wet(foot + 0.6f)) continue;
            while (Wet(foot + up - 0.15f) || Wet(foot + up + 0.6f)) up += 0.1f;
            while (Wet(foot - down + 0.1f) || Wet(foot - down + 0.6f)) down += 0.1f;
            t.position += Vector3.up * (up <= down ? up : -down);
            moved++;
        }
        Debug.Log($"[Map] {water.Count} cells of water, {moved} trees moved to the bank.");
    }

    // ------------------------------------------------------------ used by MapGround too

    public static Tilemap Map(Scene scene, string name) => MapSorting.All(scene).First(t => t.name == name && t.parent != null && t.parent.name == "World").GetComponent<Tilemap>();

    /// <summary>Imports a sheet of 47 shapes (one row for each picture of the animation) and makes its tile.</summary>
    public static EdgeTile Tile(string name, string sheet, int pictures, float speed)
    {
        string png = Art + sheet + ".png";
        var frames = new List<(string, Rect)>();
        for (int f = 0; f < pictures; f++)
            for (int i = 0; i < EdgeTile.Shapes; i++)
                frames.Add(($"{sheet}_{f * EdgeTile.Shapes + i:000}", new Rect(i * 32, (pictures - 1 - f) * 32, 32, 32)));
        EldaArtBuilder.Slice(png, frames, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        string path = Kit + name + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<EdgeTile>(path);
        if (tile == null) { tile = ScriptableObject.CreateInstance<EdgeTile>(); AssetDatabase.CreateAsset(tile, path); }
        tile.sprites = AssetDatabase.LoadAllAssetsAtPath(png).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        tile.speed = speed;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    // The scene stores the finished collision shape, so it must be up to date before saving.
    static void Rebuild(Tilemap collision)
    {
        if (collision.TryGetComponent(out TilemapCollider2D tiles))
        {
            tiles.enabled = false; tiles.enabled = true;
            tiles.ProcessTilemapChanges();
        }
        if (collision.TryGetComponent(out CompositeCollider2D shape)) shape.GenerateGeometry();
    }
}
