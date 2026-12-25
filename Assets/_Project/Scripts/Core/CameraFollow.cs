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
    Vector3 shaken; // how far the shake has moved it right now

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
            if (c.target != null) { c.transform.position = c.Goal; c.shaken = Vector3.zero; }
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Time.deltaTime <= 0f) return; // paused: it stays as it is
        Vector3 at = Vector3.Lerp(transform.position - shaken, Goal, smoothSpeed * Time.deltaTime);
        shaken = Vector3.zero;
        if (lens != null && shakeLeft > 0f)
        {
            shaken = Random.insideUnitCircle.normalized * (shakeSize * Now * Now);
            shakeLeft -= Time.deltaTime;
        }
        transform.position = at + shaken;
    }
}
