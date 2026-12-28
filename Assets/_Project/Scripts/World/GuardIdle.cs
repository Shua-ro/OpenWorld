using UnityEngine;

/// <summary>A guard standing still: breathes and blinks now and then. Everybody starts at another moment.</summary>
public class GuardIdle : MonoBehaviour
{
    public SpriteRenderer body;
    public Sprite stand, breath, blink;

    const float Stand = 1f, Breath = 0.6f, Blink = 0.13f, Round = Stand + Breath + Stand + Blink;

    /// <summary>A story scene turns him: his pictures for that, in the same order. Null = as usual.</summary>
    [System.NonSerialized] public Sprite[] Instead;

    float start;

    void Start() => start = Random.value * Round;

    void Update()
    {
        float t = (Time.time + start) % Round;
        int now = t < Stand ? 0 : t < Stand + Breath ? 1 : t < Round - Blink ? 0 : 2;
        body.sprite = Instead != null ? Instead[now] : now == 0 ? stand : now == 1 ? breath : blink;
    }
}
