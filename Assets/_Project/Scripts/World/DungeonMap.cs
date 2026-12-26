using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The floor plan of a dungeon, written into its scene by the builder: its rooms and ways as areas. It remembers which of them the
/// hero has stepped into, and MinimapUI shows only those (fog of war). A zone without this has no fog.
/// It lives in the scene: dying keeps what he found, leaving the dungeon forgets it.
/// It also knows what is floor, for games saved before the dungeon was rebuilt.
/// </summary>
public class DungeonMap : MonoBehaviour
{
    public static DungeonMap Current { get; private set; }

    [Tooltip("Rooms and ways, in tiles. Together they are all of the floor.")]
    public RectInt[] areas = new RectInt[0];
    [Tooltip("Which of them is the boss door: it shows as a door as soon as he stands before it. -1 = none.")]
    public int bossDoor = -1;
    [Tooltip("Where things reappear that were dropped where there is no floor any more.")]
    public Vector2 lostThings;

    static readonly Color32 Unknown = new Color32(8, 10, 14, 255), Untried = new Color32(66, 78, 92, 255), Door = new Color32(148, 94, 48, 255), Clear = new Color32(0, 0, 0, 0);
    const float Feet = 0.4375f, Near = 0.6f;

    bool[] seen;
    Texture2D fog;
    MinimapData drawnFor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Current = null;

    void Awake()
    {
        Current = this;
        seen = new bool[areas.Length];
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (fog != null) Destroy(fog);
    }

    void Update()
    {
        if (Zones.Travelling || Player.Instance == null) return;
        int here = AreaAt(Player.Instance.transform.position + Vector3.down * Feet);
        if (here < 0 || seen[here]) return;
        seen[here] = true;
        drawnFor = null;
    }

    /// <summary>The areas he has explored, for the town portal.</summary>
    public System.Collections.Generic.List<int> Seen()
    {
        var list = new System.Collections.Generic.List<int>();
        for (int i = 0; i < seen.Length; i++) if (seen[i]) list.Add(i);
        return list;
    }

    public void SeeAgain(System.Collections.Generic.List<int> before)
    {
        foreach (int i in before) if (i >= 0 && i < seen.Length) seen[i] = true;
        drawnFor = null;
    }

    int AreaAt(Vector2 at) => System.Array.FindIndex(areas, a => a.Contains(Vector2Int.FloorToInt(at)));

    public bool IsFloor(Vector2 at) => AreaAt(at) >= 0;

    /// <summary>Whether a marker here may show. In the wall between two areas, the explored one must be close.</summary>
    public bool Explored(Vector2 at)
    {
        int here = AreaAt(at);
        if (here >= 0) return seen[here];
        for (int i = 0; i < areas.Length; i++)
            if (seen[i] && at.x > areas[i].xMin - Near && at.x < areas[i].xMax + Near && at.y > areas[i].yMin - Near && at.y < areas[i].yMax + Near) return true;
        return false;
    }

    /// <summary>A picture to lay over the baked map, the same size: see-through where he has been.</summary>
    public Texture2D FogFor(MinimapData map)
    {
        if (drawnFor == map && fog != null) return fog;
        drawnFor = map;
        int w = map.map.width, h = map.map.height;
        if (fog == null || fog.width != w || fog.height != h)
        {
            if (fog != null) Destroy(fog);
            fog = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }

        var area = new int[w * h]; // -1 = no floor
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) area[y * w + x] = AreaAt(map.worldMin + new Vector2(x + 0.5f, y + 0.5f) / map.pixelsPerUnit);

        // One tile of a way he hasn't tried shows, and all of the boss door.
        int tile = Mathf.Max(1, Mathf.RoundToInt(map.pixelsPerUnit));
        bool SeenAt(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && area[y * w + x] >= 0 && seen[area[y * w + x]];
        var stub = new bool[w * h];
        bool atDoor = false;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int a = area[y * w + x];
                if (a < 0 || seen[a]) continue;
                for (int d = 1; d <= tile && !stub[y * w + x]; d++)
                    stub[y * w + x] = SeenAt(x + d, y) || SeenAt(x - d, y) || SeenAt(x, y + d) || SeenAt(x, y - d);
                atDoor |= stub[y * w + x] && a == bossDoor;
            }

        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, a = area[i];
                if (a >= 0 && a == bossDoor && (seen[a] || atDoor)) pixels[i] = Door;
                else if (a >= 0) pixels[i] = seen[a] ? Clear : stub[i] ? Untried : Unknown;
                else
                {
                    bool rim = false; // the wall around what he has seen
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) rim |= SeenAt(x + dx, y + dy);
                    pixels[i] = rim ? Clear : Unknown;
                }
            }
        fog.SetPixels32(pixels);
        fog.Apply();
        return fog;
    }
}
