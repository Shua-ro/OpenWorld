using UnityEngine;

/// <summary>The Sticky: it circles the hero and leaves spots of slime behind that slow him. The spots never hurt.</summary>
public class SlimeTrail : SlimeMoves
{
    [Tooltip("The three pictures of a spot.")]
    public Sprite[] spots = new Sprite[0];

    [Header("In tiles and seconds")]
    public float ring = 1.8f;
    public float every = 0.4f, spotTime = 5f;
    [Tooltip("Half the size of a spot.")]
    public Vector2 spotArea = new Vector2(0.3f, 0.16f);
    [Tooltip("What his speed is multiplied by while he stands in one.")]
    public float slow = 0.5f;

    const float Straight = 3f, LooksBlocked = 0.3f;

    Vector2 lastSpot, checkedFrom;
    float turn, checkAt;
    bool circling;

    protected override void Awake()
    {
        base.Awake();
        turn = Random.value < 0.5f ? -1f : 1f;
        lastSpot = Feet;
    }

    protected override Vector2 Think()
    {
        if ((Feet - lastSpot).magnitude >= every)
        {
            lastSpot = Feet;
            SlimeSpot.Leave(this);
        }
        if (!Sees) { circling = false; return Vector2.zero; }

        Vector2 to = HeroFeet - Feet;
        float far = to.magnitude;
        if (far > Straight) { circling = false; return to / far; }

        // Blocked by a wall or a slime: the other way round.
        if (!circling || Time.time >= checkAt)
        {
            if (circling && (Feet - checkedFrom).magnitude < enemy.data.walkSpeed * LooksBlocked * 0.25f) turn = -turn;
            circling = true;
            checkedFrom = Feet;
            checkAt = Time.time + LooksBlocked;
        }
        Vector2 toward = far > 0.01f ? to / far : Vector2.right;
        Vector2 along = new Vector2(-toward.y, toward.x) * turn;
        return (along + toward * Mathf.Clamp(far - ring, -1f, 1f)).normalized;
    }

    protected override void Stop()
    {
        base.Stop();
        circling = false;
    }
}

/// <summary>One spot of slime on the floor: while he stands in it he is slow. Its own object, so it outlives the Sticky.</summary>
public class SlimeSpot : MonoBehaviour
{
    const float Fades = 0.5f;

    SpriteRenderer picture;
    Vector2 area;
    float left, slow;

    public static void Leave(SlimeTrail by)
    {
        if (by.spots.Length == 0) return;
        var spot = new GameObject("SlimeSpot").AddComponent<SlimeSpot>();
        spot.transform.SetParent(by.transform.parent, false);
        spot.transform.position = by.Feet;
        (spot.area, spot.left, spot.slow) = (by.spotArea, by.spotTime, by.slow);
        spot.picture = spot.gameObject.AddComponent<SpriteRenderer>();
        spot.picture.sprite = by.spots[Random.Range(0, by.spots.Length)];
        spot.picture.flipX = Random.value < 0.5f;
        spot.picture.sortingOrder = -49;
    }

    void Update()
    {
        left -= Time.deltaTime;
        if (left <= 0f) { Destroy(gameObject); return; }
        if (left < Fades)
        {
            picture.color = new Color(1f, 1f, 1f, left / Fades);
            return;
        }
        if (!SlimeMoves.HeroAlive) return;
        Vector2 feet = (Vector2)Player.Instance.transform.position + Vector2.down * 0.65625f;
        if (((feet - (Vector2)transform.position) / area).sqrMagnitude <= 1f) Player.Instance.Movement.Slow(slow, 0.1f);
    }
}
