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
            if (c.target != null) c.transform.position = c.Goal;
    }

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.Lerp(transform.position, Goal, smoothSpeed * Time.deltaTime);
    }
}
