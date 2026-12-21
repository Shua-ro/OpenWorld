using UnityEngine;

/// <summary>Visible while editing, hidden in game (the Collision tilemap).</summary>
public class HideInPlay : MonoBehaviour
{
    void Awake()
    {
        var r = GetComponent<Renderer>();
        if (r != null) r.enabled = false;
    }
}
