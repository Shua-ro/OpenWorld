using UnityEngine;

/// <summary>
/// Things are drawn from top to bottom by where they stand (y + z of their root, see MapSorting). A character's root is at
/// its waist, so without this it counts as standing higher up than its feet are, and stones at its feet cover it.
/// </summary>
[DefaultExecutionOrder(500)] // after everything that moves it
public class SortAtFeet : MonoBehaviour
{
    [Tooltip("How far the feet are under the root.")]
    public float feet = 0.44f;

    void LateUpdate()
    {
        Vector3 at = transform.position;
        if (Mathf.Approximately(at.z, -feet)) return;
        at.z = -feet;
        transform.position = at;
    }
}
