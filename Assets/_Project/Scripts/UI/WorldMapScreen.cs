using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The world map an altar opens: choose a found place with the mouse or WASD, click or F travels.
/// What is on it comes from <see cref="WorldPlaces"/>. The altar's own path is chosen first, so F, F
/// takes the way it leads. Lives in the UI scene; built by Tools > OpenWorld > Build World Map.
/// </summary>
public class WorldMapScreen : MonoBehaviour
{
    public static WorldMapScreen Instance { get; private set; }
    /// <summary>The map is up (or closed this very frame).</summary>
    public static bool IsOpen => Instance != null && Instance.open;

    [Header("Set by the builder")]
    public CanvasScaler scaler;
    public GameObject panel;
    public RectTransform trails, placeRoot, closeBox;
    public WorldMapPlace template;
    public TMP_Text chooseHint, action;

    static readonly Color Trail = new Color32(104, 70, 50, 255), FaintTrail = new Color32(146, 116, 88, 255),
        Hot = new Color32(214, 250, 255, 255), Dim = new Color32(150, 146, 150, 255);

    readonly List<WorldMapPlace> places = new List<WorldMapPlace>();
    readonly List<WorldMapPlace> goals = new List<WorldMapPlace>(); // where you can go
    WorldMapPlace chosen, overLocked;
    Waypoint altar;
    Vector2 lastPointer;
    int openedFrame;
    bool open;

    void Awake()
    {
        Instance = this;
        template.gameObject.SetActive(false);
        panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (open) GamePause.Release(this);
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ open and close

    /// <summary>False if there is nowhere to go from here (the altar then does without the map).</summary>
    public bool Show(Waypoint from)
    {
        if (open) return true;
        foreach (var old in places) Destroy(old.gameObject);
        places.Clear();
        goals.Clear();
        chosen = overLocked = null;

        foreach (var place in WorldPlaces.All)
        {
            if (!Zones.CanTravelTo(place.Scene)) continue; // not built yet
            var view = Instantiate(template, placeRoot);
            view.name = place.Scene;
            view.gameObject.SetActive(true);
            view.Set(place);
            places.Add(view);
            if (!view.IsFound || place.Scene == Zones.Current) continue;
            goals.Add(view);
            if (place.Scene == from.destinationScene) chosen = view;
        }
        if (chosen == null) return false; // this altar's own path must always be there

        altar = from;
        open = true;
        openedFrame = Time.frameCount;
        lastPointer = GameInput.PointerPosition;
        GamePause.Request(this);
        Fit();
        panel.SetActive(true);
        DrawTrails();
        Draw();
        Sfx.Play(Sound.WindowOpen);
        return true;
    }

    public void Close()
    {
        if (!open || !panel.activeSelf) return;
        panel.SetActive(false);
        altar = null;
        if (isActiveAndEnabled) StartCoroutine(LetGo());
        else { open = false; GamePause.Release(this); }
    }

    IEnumerator LetGo()
    {
        yield return null; // or the click or key that closed it would also swing or use the altar
        open = false;
        GamePause.Release(this);
    }

    // ------------------------------------------------------------ input

    void Update()
    {
        if (!open || !panel.activeSelf) return;
        Fit();
        if (Time.frameCount == openedFrame) return; // the F or click that opened it

        bool clicked = GameInput.ClickPressed;
        if (GameInput.CancelPressed || (clicked && RectTransformUtility.RectangleContainsScreenPoint(closeBox, GameInput.PointerPosition, null)))
        {
            Sfx.Play(Sound.WindowClose);
            Close();
            return;
        }

        var (chosenBefore, lockedBefore) = (chosen, overLocked);
        bool go = false;

        // The mouse only chooses when it moves or clicks, so it doesn't fight the keys.
        if (clicked || GameInput.PointerPosition != lastPointer)
        {
            lastPointer = GameInput.PointerPosition;
            WorldMapPlace over = places.Find(p => p.Has(lastPointer));
            overLocked = over != null && !over.IsFound ? over : null;
            if (goals.Contains(over)) { chosen = over; go = clicked; }
            if (clicked && overLocked != null) Sfx.Play(Sound.Refused);
        }

        Vector2 way = GameInput.MenuUpPressed ? Vector2.up : GameInput.MenuDownPressed ? Vector2.down
            : GameInput.MenuLeftPressed ? Vector2.left : GameInput.MenuRightPressed ? Vector2.right : Vector2.zero;
        if (way != Vector2.zero) { overLocked = null; Step(way); }

        if (chosen != chosenBefore || overLocked != lockedBefore)
        {
            Draw();
            if (chosen != chosenBefore && !go) Sfx.Play(Sound.MenuMove);
        }

        if (go || (GameInput.AdvancePressed && overLocked == null)) Travel();
    }

    // The nearest one that way; a bit to the side counts double.
    void Step(Vector2 way)
    {
        WorldMapPlace best = null;
        float least = float.MaxValue;
        foreach (var goal in goals)
        {
            Vector2 d = goal.Place.at - chosen.Place.at;
            d.y = -d.y;
            float along = Vector2.Dot(d, way), aside = Mathf.Abs(d.x * way.y) + Mathf.Abs(d.y * way.x);
            if (goal == chosen || along <= 0f || along + 2f * aside >= least) continue;
            least = along + 2f * aside;
            best = goal;
        }
        if (best != null) chosen = best;
    }

    void Travel()
    {
        Waypoint from = altar;
        PlaceData to = chosen.Place;
        Close();
        if (from != null) from.TravelTo(to);
    }

    // ------------------------------------------------------------ drawing

    // Whole screen pixels per art pixel, like the pixel-perfect camera.
    void Fit() => scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));

    void Draw()
    {
        foreach (var p in places) p.Draw(p.Place.Scene == Zones.Current, p == chosen && overLocked == null);
        chooseHint.enabled = goals.Count > 1;
        action.text = overLocked != null ? "Not found yet" : GameInput.MenuKey + "  Travel to " + chosen.Place.label;
        action.color = overLocked != null ? Dim : Hot;
    }

    void DrawTrails()
    {
        foreach (Transform old in trails) Destroy(old.gameObject);
        foreach (var to in places)
        {
            var from = places.Find(p => p.Place.Scene == to.Place.trailFrom);
            if (from == null || (!from.IsFound && !to.IsFound)) continue;
            bool known = from.IsFound && to.IsFound;
            Vector2 a = End(from), b = End(to);
            float length = Vector2.Distance(a, b);
            for (float s = 0f; s < length; s += 9f)
            {
                float t = s / length;
                Vector2 at = Vector2.Lerp(a, b, t) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 8f);
                Dot(new Vector2(Mathf.Round(at.x), -Mathf.Round(at.y)), known);
            }
        }
    }

    static Vector2 End(WorldMapPlace p) => p.Place.at + (p.IsFound ? new Vector2(0f, 18f) : Vector2.zero);

    void Dot(Vector2 at, bool known)
    {
        var rect = (RectTransform)new GameObject("Dot", typeof(RectTransform)).transform;
        rect.SetParent(trails, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = at;
        rect.sizeDelta = new Vector2(known ? 4f : 3f, 2f);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = known ? Trail : FaintTrail;
        image.raycastTarget = false;
    }
}
