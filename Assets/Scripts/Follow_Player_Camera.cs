using UnityEngine;
using UnityEngine.UIElements;

public class Follow_Player_Camera : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed;
    public Vector3 offset; // (0,0,0)

    void LateUpdate()
    {
        Vector3 desiredPosition = target.position + offset;

        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        transform.position = smoothedPosition;
    }
}
