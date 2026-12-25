using UnityEngine;

/// <summary>Plays sprites in a loop on something in the world.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    public const float Speed = 8f; // pictures per second

    public Sprite[] frames;
    [Tooltip("Stays put while its parent bobs up and down.")]
    public bool holdStill;

    [Tooltip("1 = 8 pictures per second.")]
    public float pace = 1f;
    [Tooltip("Starts at a random picture, so that many of them don't move alike.")]
    public bool anyStart;

    SpriteRenderer body;
    float ahead;
    Vector3 place;

    public static Sprite At(Sprite[] frames, float time) => frames[(int)(time * Speed) % frames.Length];

    void Start()
    {
        body = GetComponent<SpriteRenderer>();
        if (anyStart) ahead = Random.value * 60f;
        // A dropped item may still be flying to its place.
        place = transform.parent != null && transform.parent.TryGetComponent(out ItemPickup item) ? item.Home + transform.localPosition : transform.position;
    }

    void LateUpdate()
    {
        body.sprite = At(frames, Time.time * pace + ahead);
        if (holdStill) transform.position = place;
    }
}
