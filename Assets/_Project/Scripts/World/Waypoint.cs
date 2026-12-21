using UnityEngine;

/// <summary>
/// A waypoint: stand on it and press F to teleport to <see cref="destination"/>.
/// Needs a trigger collider on this object. The crystal child bobs up and down.
/// </summary>
public class Waypoint : MonoBehaviour
{
    public Transform destination;
    [Tooltip("Optional: the floating crystal, bobs while idle.")]
    public Transform crystal;
    public float bobHeight = 0.12f, bobSpeed = 2f;

    bool playerInRange;
    Vector3 crystalBase;

    void Start()
    {
        if (crystal != null) crystalBase = crystal.localPosition;
    }

    void OnTriggerEnter2D(Collider2D other) { if (other.CompareTag("Player")) playerInRange = true; }
    void OnTriggerExit2D(Collider2D other) { if (other.CompareTag("Player")) playerInRange = false; }

    void Update()
    {
        if (crystal != null)
            crystal.localPosition = crystalBase + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);

        if (!playerInRange || destination == null || GamePause.IsPaused || !GameInput.InteractPressed) return;
        var dialogue = DialogueSystem.Instance;
        if (dialogue != null && (dialogue.IsOpen || dialogue.ClosedFrame == Time.frameCount)) return;
        Teleport();
    }

    void Teleport()
    {
        var player = Player.Instance != null ? Player.Instance.transform : GameObject.FindGameObjectWithTag("Player").transform;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = destination.position; rb.linearVelocity = Vector2.zero; }
        player.position = destination.position;
        playerInRange = false;
        Physics2D.SyncTransforms();
        CameraFollow.SnapAll();
    }
}
