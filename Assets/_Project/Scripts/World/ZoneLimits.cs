using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The edges of a zone that is one closed picture (a town): the camera stops there, and nothing outside counts as a free spot.
/// Zones without this have no edges.
/// </summary>
public class ZoneLimits : MonoBehaviour
{
    public static ZoneLimits Current { get; private set; }

    public Rect area;
    [Tooltip("Where things reappear that were dropped on a spot that is solid now (saves from before a zone was rebuilt).")]
    public Vector2 lostThings;

    [Tooltip("How big the hero is here. 0 = as everywhere else.")]
    public float heroSize;

    [Tooltip("How many art pixels the screen shows here, for a room seen whole. 0 = as everywhere else.")]
    public Vector2Int view;

    Vector3 usualSize;
    PixelPerfectCamera lens;
    Vector2Int usualView;
    float usualFeet;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Current = null;

    // Zones come and go behind the black screen, so nobody sees him change.
    void Awake()
    {
        Current = this;
        if (view.x > 0 && Camera.main != null && Camera.main.TryGetComponent(out lens))
        {
            usualView = new Vector2Int(lens.refResolutionX, lens.refResolutionY);
            (lens.refResolutionX, lens.refResolutionY) = (view.x, view.y);
        }
        if (heroSize <= 0f || Player.Instance == null) return;
        usualSize = Player.Instance.transform.localScale;
        Player.Instance.transform.localScale = new Vector3(heroSize, heroSize, usualSize.z);
        if (!Player.Instance.TryGetComponent(out SortAtFeet sorting)) return;
        usualFeet = sorting.feet;
        sorting.feet *= heroSize; // measured on a hero of size 1
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (lens != null) (lens.refResolutionX, lens.refResolutionY) = (usualView.x, usualView.y);
        if (usualSize == Vector3.zero || Player.Instance == null) return;
        Player.Instance.transform.localScale = usualSize;
        if (usualFeet > 0f && Player.Instance.TryGetComponent(out SortAtFeet sorting)) sorting.feet = usualFeet;
    }

    /// <summary>The nearest spot for the middle of the camera at which it only sees the zone.</summary>
    public Vector3 Keep(Vector3 at, Camera lens)
    {
        Vector2 half = new Vector2(lens.orthographicSize * lens.aspect, lens.orthographicSize);
        at.x = Within(at.x, area.xMin + half.x, area.xMax - half.x);
        at.y = Within(at.y, area.yMin + half.y, area.yMax - half.y);
        return at;
    }

    // A window wider than the zone: the middle.
    static float Within(float at, float from, float to) => from > to ? (from + to) / 2f : Mathf.Clamp(at, from, to);

    void OnDrawGizmos() => Gizmos.DrawWireCube(area.center, area.size);
}
