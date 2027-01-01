using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// The tufts and flowers of a GroundDecor tilemap sway in gusts that travel to the right, and give way to the hero's feet.
/// Added by itself when a scene loads; the bent pictures are Resources/Decor_Sway (a column for each of Decor_00 to 15;
/// rows bent +1, +2, -1, -2 pixels; Tools/Redesign/Game_Feel/world/sway.py). Nothing of the scene is saved.
/// </summary>
public class PlantSway : MonoBehaviour
{
    /// <summary>How far under the hero's middle his feet are, in tiles.</summary>
    public const float HeroFeetDown = 0.65625f;
    const int Plants = 16, Cell = 32;
    const float Reach = 0.35f; // tiles from his feet

    Tilemap map;
    readonly Dictionary<Vector3Int, SwayTile> plants = new();
    readonly List<Vector3Int> pressed = new(), near = new();
    static SwayTile[] tiles;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Listen()
    {
        tiles = null; // Play without a domain reload keeps statics, but the pictures made in the last one are gone
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }

    static void Loaded(Scene scene, LoadSceneMode _)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var found in root.GetComponentsInChildren<Tilemap>(true))
                if (found.name == "GroundDecor" && !found.TryGetComponent(out PlantSway _)) found.gameObject.AddComponent<PlantSway>();
    }

    void Start()
    {
        map = GetComponent<Tilemap>();
        var bent = Resources.Load<Texture2D>("Decor_Sway");
        if (bent == null) return;
        if (tiles == null || tiles[0] == null) tiles = new SwayTile[Plants];

        foreach (var c in map.cellBounds.allPositionsWithin)
        {
            var sprite = map.GetSprite(c);
            if (sprite == null || !sprite.name.StartsWith("Decor_") || !int.TryParse(sprite.name.Substring(6), out int kind) || kind >= Plants) continue;
            if (tiles[kind] == null) tiles[kind] = SwayTile.Make(sprite, bent, kind);
            plants[c] = tiles[kind];
        }
        foreach (var plant in plants) map.SetTile(plant.Key, plant.Value);
    }

    void Update()
    {
        if (plants.Count == 0 || Player.Instance == null) return;
        Vector2 feet = (Vector2)Player.Instance.transform.position + Vector2.down * HeroFeetDown;
        Vector3Int here = map.WorldToCell(feet);

        near.Clear();
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                var c = here + new Vector3Int(x, y);
                if (plants.ContainsKey(c) && Vector2.Distance(map.GetCellCenterWorld(c), feet) < Reach) near.Add(c);
            }

        for (int i = pressed.Count - 1; i >= 0; i--)
        {
            if (near.Contains(pressed[i])) continue;
            map.SetTile(pressed[i], plants[pressed[i]]);
            pressed.RemoveAt(i);
        }
        foreach (var c in near)
        {
            if (pressed.Contains(c)) continue; // it stays bent the way it first gave way
            map.SetTile(c, plants[c].Pressed(map.GetCellCenterWorld(c).x >= feet.x));
            pressed.Add(c);
        }
    }

    class SwayTile : Tile
    {
        const float Fps = 4f, CellDelay = 0.2f; // seconds later for each cell further right
        Sprite[] frames;
        Tile left, right;

        public static SwayTile Make(Sprite rest, Texture2D bent, int kind)
        {
            Sprite Bent(int row) => Sprite.Create(bent, new Rect(kind * Cell, bent.height - (row + 1) * Cell, Cell, Cell),
                new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            Sprite one = Bent(0), two = Bent(1), back = Bent(2);
            var tile = CreateInstance<SwayTile>();
            tile.sprite = rest;
            tile.colliderType = ColliderType.None;
            tile.frames = new[] { rest, one, two, one, rest, back, rest, rest };
            tile.right = Still(two);
            tile.left = Still(Bent(3));
            return tile;
        }

        static Tile Still(Sprite sprite)
        {
            var tile = CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = ColliderType.None;
            return tile;
        }

        public Tile Pressed(bool toTheRight) => toTheRight ? right : left;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            data.animatedSprites = frames;
            data.animationSpeed = Fps;
            data.animationStartTime = Mathf.Repeat(-position.x * CellDelay, frames.Length / Fps);
            return true;
        }
    }
}
