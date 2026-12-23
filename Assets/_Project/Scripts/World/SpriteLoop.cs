using UnityEngine;

/// <summary>Plays sprites in a loop on something in the world.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    public const float Speed = 8f; // pictures per second

    public Sprite[] frames;
    [Tooltip("Stays put while its parent bobs up and down.")]
    public bool holdStill;

    SpriteRenderer body;
    Vector3 place;

    public static Sprite At(Sprite[] frames, float time) => frames[(int)(time * Speed) % frames.Length];

    void Start()
    {
        body = GetComponent<SpriteRenderer>();
        place = transform.position;
    }

    void LateUpdate()
    {
        body.sprite = At(frames, Time.time);
        if (holdStill) transform.position = place;
    }
}
