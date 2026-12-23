using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>A tile that picks its own edges and corners from its neighbours, and can be animated (water, patches of grass).
/// Paint it like any tile. The pictures come from Tools/Redesign/Map_Pass/make_map_art.py.</summary>
public class EdgeTile : TileBase
{
    public const int Shapes = 47;

    [Tooltip("47 shapes, then the same 47 for the next picture of the animation. Without speed the others are variations.")]
    public Sprite[] sprites;
    public float speed;

    static int[] shapeOf; // for each set of neighbours

    static readonly Vector3Int[] Around =
    {
        new(0, 1), new(1, 0), new(0, -1), new(-1, 0), new(1, 1), new(1, -1), new(-1, -1), new(-1, 1)
    };

    // A corner only matters between two sides.
    static int Tidy(int m)
    {
        if ((m & 3) != 3) m &= ~16;
        if ((m & 6) != 6) m &= ~32;
        if ((m & 12) != 12) m &= ~64;
        if ((m & 9) != 9) m &= ~128;
        return m;
    }

    int Shape(Vector3Int at, ITilemap map)
    {
        if (shapeOf == null)
        {
            var all = new int[256];
            int next = 0;
            for (int m = 0; m < 256; m++) all[m] = Tidy(m) == m ? next++ : -1;
            shapeOf = all;
        }
        int mask = 0;
        for (int i = 0; i < 8; i++) if (map.GetTile(at + Around[i]) == this) mask |= 1 << i;
        return shapeOf[Tidy(mask)];
    }

    public override void RefreshTile(Vector3Int at, ITilemap map)
    {
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) map.RefreshTile(at + new Vector3Int(x, y));
    }

    public override void GetTileData(Vector3Int at, ITilemap map, ref TileData data)
    {
        data.colliderType = Tile.ColliderType.None;
        if (sprites == null || sprites.Length < Shapes) return;
        int other = speed > 0f ? 0 : ((at.x * 7 + at.y * 13 + (at.x * at.y >> 2)) & 0x7fffffff) % (sprites.Length / Shapes);
        data.sprite = sprites[other * Shapes + Shape(at, map)];
        data.color = Color.white;
        data.transform = Matrix4x4.identity;
        data.flags = TileFlags.LockAll;
    }

    public override bool GetTileAnimationData(Vector3Int at, ITilemap map, ref TileAnimationData data)
    {
        if (sprites == null || sprites.Length < Shapes * 2 || speed <= 0f) return false;
        int shape = Shape(at, map);
        data.animatedSprites = new Sprite[sprites.Length / Shapes];
        for (int i = 0; i < data.animatedSprites.Length; i++) data.animatedSprites[i] = sprites[i * Shapes + shape];
        data.animationSpeed = speed;
        data.animationStartTime = 0f; // all of it moves together
        return true;
    }
}
