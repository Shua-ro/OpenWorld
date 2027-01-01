using UnityEngine;

/// <summary>
/// Smoothly follows a target (the player by default). Used by the main camera
/// and the minimap camera. (This used to be "Follow_Player_Camera".)
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Tooltip("Leave empty to follow the player automatically (needed across scenes).")]
    public Transform target;
    public float smoothSpeed;
    public Vector3 offset;

    static float shakeSize, shakeTime, shakeLeft; // tiles, seconds
    Vector3 glide, put; // where the soft following is, and where that put the camera (on a whole art pixel)
    const float Grid = 32f; // art pixels per tile (PixelPerfectSetup)

    /// <summary>The main camera trembles and calms down. A weaker one never cuts a stronger one short.</summary>
    public static void Shake(float tiles, float seconds)
    {
        if (shakeLeft > 0f && tiles < shakeSize * Now * Now) return;
        shakeSize = tiles;
        shakeTime = shakeLeft = seconds;
    }

    static float Now => shakeTime > 0f ? Mathf.Clamp01(shakeLeft / shakeTime) : 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => shakeSize = shakeTime = shakeLeft = 0f;

    Camera lens; // only the main camera stops at the edges of a zone, the minimap's doesn't

    void Awake() { if (CompareTag("MainCamera")) lens = GetComponent<Camera>(); }

    Vector3 Goal
    {
        get
        {
            Vector3 at = target.position + offset;
            return lens != null && ZoneLimits.Current != null ? ZoneLimits.Current.Keep(at, lens) : at;
        }
    }

    void Start()
    {
        if (target == null && Player.Instance != null)
            target = Player.Instance.transform;
    }

    /// <summary>Jump every following camera straight to its target (after a teleport).</summary>
    public static void SnapAll()
    {
        foreach (var c in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
            if (c.target != null) c.MoveTo(c.Goal, c.Goal);
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Time.deltaTime <= 0f) return; // paused: it stays as it is
        if (transform.position != put) glide = transform.position; // somebody else moved it
        glide = Vector3.Lerp(glide, Goal, smoothSpeed * Time.deltaTime);
        Vector3 shaken = Vector3.zero;
        if (lens != null && shakeLeft > 0f)
        {
            shaken = Random.insideUnitCircle.normalized * (shakeSize * Now * Now);
            shakeLeft -= Time.deltaTime;
        }
        MoveTo(glide, glide + shaken);
    }

    // The main camera only stands on whole art pixels, or the ground and the figures tremble against each other.
    void MoveTo(Vector3 unrounded, Vector3 at)
    {
        glide = unrounded;
        if (lens != null) at = new Vector3(Mathf.Round(at.x * Grid) / Grid, Mathf.Round(at.y * Grid) / Grid, at.z);
        transform.position = put = at;
    }
}
