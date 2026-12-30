using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The drawn minimap: shows the baked map of the current zone (Resources/Minimaps/&lt;scene name&gt;), centred on the
/// player, with markers for the player, enemies, NPCs and dungeon portals.
/// In a zone with a <see cref="DungeonMap"/> only what he has explored shows, markers included.
/// Built by Tools > OpenWorld > Build Inventory UI; maps come from Bake Minimap.
/// </summary>
public class MinimapUI : MonoBehaviour
{
    public RawImage mapImage;
    [Tooltip("Parent for the marker dots (inside the mask, same size as the map view).")]
    public RectTransform markers;
    [Tooltip("Hidden when the current scene has no baked map.")]
    public GameObject frame;
    [Tooltip("Canvas units per map pixel (2 = chunky, crisp pixels).")]
    public float zoom = 2f;

    // Marker art (sizes include the 1px dark outline).
    static readonly Color32 Ink = new Color32(26, 20, 32, 255);
    Sprite playerDot, enemyDot, npcDot, portalDot, waypointDot;

    const float RescanInterval = 0.25f;

    readonly List<Image> pool = new List<Image>();
    readonly List<(Transform target, Sprite art, bool clamp)> tracked = new List<(Transform, Sprite, bool)>();
    Image playerMarker;
    RawImage fog; // over the map, under the markers
    MinimapData current;
    string currentZone;
    float rescanTimer;

    void Start()
    {
        playerDot = Dot(6, new Color32(255, 246, 224, 255), false, false);
        enemyDot = Dot(4, new Color32(255, 64, 64, 255), false, false);
        npcDot = Dot(7, new Color32(255, 216, 61, 255), true, false);
        portalDot = Dot(6, new Color32(190, 120, 255, 255), false, false);
        waypointDot = Dot(9, new Color32(92, 242, 255, 255), true, true);
        fog = new GameObject("Fog", typeof(RectTransform)).AddComponent<RawImage>();
        fog.raycastTarget = false;
        fog.enabled = false;
        fog.rectTransform.SetParent(mapImage.transform, false);
        fog.rectTransform.anchorMin = Vector2.zero;
        fog.rectTransform.anchorMax = Vector2.one;
        fog.rectTransform.offsetMin = fog.rectTransform.offsetMax = Vector2.zero;
        if (frame != null) DateBox.Make((RectTransform)frame.transform);
        playerMarker = NewMarker(playerDot);
        playerMarker.rectTransform.SetAsLastSibling();
    }

    void Update()
    {
        if (Zones.Current != currentZone && Zones.Current != null) // null = on the way: keep the old map behind the black
        {
            currentZone = Zones.Current;
            current = Resources.Load<MinimapData>("Minimaps/" + currentZone);
            if (current != null && current.map == null) current = null;
            if (frame != null) frame.SetActive(current != null);
            if (current != null) mapImage.texture = current.map;
            rescanTimer = 0f;
        }
        if (current == null || Player.Instance == null) return;

        // Centre on the player, snapped to whole map pixels so the art stays crisp.
        float ppu = current.pixelsPerUnit;
        Vector2 player = Player.Instance.transform.position;
        Vector2 centerPx = new Vector2(Mathf.Round((player.x - current.worldMin.x) * ppu),
                                       Mathf.Round((player.y - current.worldMin.y) * ppu));
        Vector2 viewPx = markers.rect.size / zoom;
        Vector2 mapPx = new Vector2(current.map.width, current.map.height);
        mapImage.uvRect = new Rect((centerPx - viewPx * 0.5f) / mapPx, viewPx / mapPx);
        DungeonMap plan = DungeonMap.Current;
        fog.enabled = plan != null;
        if (plan != null)
        {
            fog.texture = plan.FogFor(current);
            fog.uvRect = mapImage.uvRect;
        }

        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = RescanInterval;
            Rescan();
        }

        Vector2 centerWorld = current.worldMin + centerPx / ppu;
        int used = 0;
        foreach (var (target, art, clamp) in tracked)
        {
            if (target == null || (plan != null && !plan.Explored(target.position))) continue;
            Vector2 offset = ((Vector2)target.position - centerWorld) * ppu * zoom;
            Vector2 half = viewPx * zoom * 0.5f;
            if (clamp) // off the map: sit on the edge and point the way
            {
                Vector2 inner = half - Vector2.one * 5f;
                offset = new Vector2(Mathf.Clamp(offset.x, -inner.x, inner.x), Mathf.Clamp(offset.y, -inner.y, inner.y));
            }
            else if (Mathf.Abs(offset.x) > half.x || Mathf.Abs(offset.y) > half.y) continue;

            Image dot = used < pool.Count ? pool[used] : Pooled();
            used++;
            dot.sprite = art;
            dot.rectTransform.sizeDelta = art.rect.size;
            dot.rectTransform.anchoredPosition = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
            dot.enabled = true;
        }
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;

        // Player in the middle, nudged by the sub-pixel part so it never jitters against the map.
        Vector2 playerOffset = (player - centerWorld) * ppu * zoom;
        playerMarker.rectTransform.anchoredPosition = new Vector2(Mathf.Round(playerOffset.x), Mathf.Round(playerOffset.y));
        playerMarker.rectTransform.SetAsLastSibling();
    }

    void Rescan()
    {
        tracked.Clear();
        Health playerHealth = Player.Instance != null ? Player.Instance.Health : null;
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
            if (h != playerHealth && !h.IsDead) tracked.Add((h.transform, enemyDot, false));
        foreach (var npc in GameObject.FindGameObjectsWithTag("Npc"))
            tracked.Add((npc.transform, npcDot, false));
        foreach (var portal in FindObjectsByType<DungeonPortal>(FindObjectsSortMode.None))
            tracked.Add((portal.transform, portalDot, false));

        // Only the nearest waypoint sticks to the edge, so it always shows where to head.
        Waypoint nearest = null;
        float best = float.MaxValue;
        var waypoints = FindObjectsByType<Waypoint>(FindObjectsSortMode.None);
        foreach (var w in waypoints)
        {
            float d = (w.transform.position - Player.Instance.transform.position).sqrMagnitude;
            if (w.Leads && d < best) { best = d; nearest = w; }
        }
        foreach (var w in waypoints)
            if (w.Leads) tracked.Add((w.transform, waypointDot, w == nearest));
    }

    Image Pooled()
    {
        Image dot = NewMarker(enemyDot);
        pool.Add(dot);
        return dot;
    }

    Image NewMarker(Sprite art)
    {
        var go = new GameObject("Marker", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(markers, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = art.rect.size;
        var image = go.GetComponent<Image>();
        image.sprite = art;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>A tiny square or diamond with a 1px dark outline, so it reads on any ground colour.</summary>
    static Sprite Dot(int size, Color32 color, bool diamond, bool hollow)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        float mid = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Abs(x - mid), dy = Mathf.Abs(y - mid);
            float inset = mid - (diamond ? dx + dy : Mathf.Max(dx, dy)); // 0 = outermost pixels
            Color32 c = inset < 0f ? new Color32(0, 0, 0, 0) : inset < 1f || (hollow && inset > mid - 1.5f) ? Ink : color;
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f);
    }
}
