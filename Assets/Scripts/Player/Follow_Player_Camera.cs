using UnityEngine;

public class Follow_Player_Camera : MonoBehaviour
{
    public Transform target; // keep this - Main Camera and MinimapCamera (same-scene) still use it normally
    public float smoothSpeed;
    public Vector3 offset;

    void Start()
    {
        // NEW: if target wasn't manually assigned (cross-scene case), fetch it automatically via the Singleton
        if (target == null)
        {
            target = Player.Instance.transform;
        }
    }

    void LateUpdate()
    {
        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
    }
}