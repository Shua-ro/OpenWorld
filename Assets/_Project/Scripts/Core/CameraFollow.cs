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

    void Start()
    {
        if (target == null && Player.Instance != null)
            target = Player.Instance.transform;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}
