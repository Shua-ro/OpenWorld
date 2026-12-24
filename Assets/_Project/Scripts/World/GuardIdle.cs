using UnityEngine;

/// <summary>A guard standing still: breathes and blinks now and then. Everybody starts at another moment.</summary>
public class GuardIdle : MonoBehaviour
{
    public SpriteRenderer body;
    public Sprite stand, breath, blink;

    const float Stand = 1f, Breath = 0.6f, Blink = 0.13f, Round = Stand + Breath + Stand + Blink;

    float start;

    void Start() => start = Random.value * Round;

    void Update()
    {
        float t = (Time.time + start) % Round;
        body.sprite = t < Stand ? stand : t < Stand + Breath ? breath : t < Round - Blink ? stand : blink;
    }
}
