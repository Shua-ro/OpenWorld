using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The drawn minimap: shows the baked map of the current scene, centred on the
/// player, with markers for the player, enemies, NPCs and dungeon portals.
/// Built by Tools > OpenWorld > Build Inventory UI; maps come from Bake Minimap.
/// </summary>
public class MinimapUI : MonoBehaviour
{
    public MinimapData[] maps;
    public RawImage mapImage;
    [Tooltip("Parent for the marker dots (inside the mask, same size as the map view).")]
    public RectTransform markers;
    [Tooltip("Hidden when the current scene has no baked map.")]
    public GameObject frame;
    [Tooltip("Canvas units per map pixel (2 = chunky, crisp pixels).")]
    public float zoom = 2f;

    public Color playerColor = new Color32(245, 236, 226, 255);
    public Color enemyColor = new Color32(190, 60, 60, 255);
    public Color npcColor = new Color32(230, 190, 70, 255);
    public Color portalColor = new Color32(150, 90, 200, 255);

    const float RescanInterval = 0.25f;

    readonly List<Image> pool = new List<Image>();
    readonly List<(Transform target, Color color, float size)> tracked = new List<(Transform, Color, float)>();
    Image playerMarker;
    MinimapData current;
    float rescanTimer;

    void Start()
    {
        playerMarker = NewMarker(6, playerColor);
        playerMarker.rectTransform.SetAsLastSibling();
    }

    void Update()
    {
        MinimapData data = MapForLoadedScene();
        if (data != current)
        {
            current = data;
            if (frame != null) frame.SetActive(data != null);
            if (data != null) mapImage.texture = data.map;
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

        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = RescanInterval;
            Rescan();
        }

        Vector2 centerWorld = current.worldMin + centerPx / ppu;
        int used = 0;
        foreach (var (target, color, size) in tracked)
        {
            if (target == null) continue;
            Vector2 offset = ((Vector2)target.position - centerWorld) * ppu * zoom;
            if (Mathf.Abs(offset.x) > viewPx.x * zoom * 0.5f || Mathf.Abs(offset.y) > viewPx.y * zoom * 0.5f) continue;

            Image dot = used < pool.Count ? pool[used] : Pooled();
            used++;
            dot.color = color;
            dot.rectTransform.sizeDelta = new Vector2(size, size);
            dot.rectTransform.anchoredPosition = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
            dot.enabled = true;
        }
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;

        // Player in the middle, nudged by the sub-pixel part so it never jitters against the map.
        Vector2 playerOffset = (player - centerWorld) * ppu * zoom;
        playerMarker.rectTransform.anchoredPosition = new Vector2(Mathf.Round(playerOffset.x), Mathf.Round(playerOffset.y));
        playerMarker.rectTransform.SetAsLastSibling();
    }

    MinimapData MapForLoadedScene()
    {
        if (maps == null) return null;
        foreach (var data in maps)
            if (data != null && data.map != null && SceneManager.GetSceneByName(data.sceneName).isLoaded)
                return data;
        return null;
    }

    void Rescan()
    {
        tracked.Clear();
        Health playerHealth = Player.Instance != null ? Player.Instance.Health : null;
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
            if (h != playerHealth && !h.IsDead) tracked.Add((h.transform, enemyColor, 4));
        foreach (var npc in GameObject.FindGameObjectsWithTag("Npc"))
            tracked.Add((npc.transform, npcColor, 4));
        foreach (var portal in FindObjectsByType<DungeonPortal>(FindObjectsSortMode.None))
            tracked.Add((portal.transform, portalColor, 6));
    }

    Image Pooled()
    {
        Image dot = NewMarker(4, enemyColor);
        pool.Add(dot);
        return dot;
    }

    Image NewMarker(float size, Color color)
    {
        var go = new GameObject("Marker", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(markers, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        // Thin dark outline so dots read on any ground colour.
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color32(40, 30, 25, 255);
        outline.effectDistance = new Vector2(1, -1);
        return image;
    }
}
