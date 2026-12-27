using UnityEngine;

/// <summary>
/// Brings an NPC sprite to life: breathes, blinks, and turns to face the player when near.
/// Each array is idle, breathe, blink. The side sprites face right; without own ones for the left they are mirrored.
/// Uses unscaled time, so a talk that pauses the game never freezes a blink.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class NpcSprite : MonoBehaviour
{
    public Sprite[] front, side, back, left;
    public float breatheSeconds = 0.5f;
    public float faceRadius = 4f;

    /// <summary>A story scene turns them this way. Zero = by themselves, to the player when near.</summary>
    [System.NonSerialized] public Vector2 look;
    /// <summary>Shown instead of the usual pictures, turned like the side ones.</summary>
    [System.NonSerialized] public Sprite pose;
    /// <summary>A story scene holds her to this small face ("shadow"), see <see cref="SmallFaces"/>. Null: it goes by the portrait.</summary>
    [System.NonSerialized] public string keepsFace;

    const float BlinkSeconds = 0.12f;
    const float TurnBias = 0.25f; // how much the other axis must win by, so diagonals don't flicker

    SpriteRenderer body;
    bool sideways, breathing;
    float breatheTimer, blinkTimer, blinkLeft;

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        blinkTimer = Random.Range(3f, 6f);
    }

    void Update()
    {
        breatheTimer += Time.unscaledDeltaTime;
        if (breatheTimer >= breatheSeconds)
        {
            breatheTimer = 0f;
            breathing = !breathing;
        }

        if (blinkLeft > 0f) blinkLeft -= Time.unscaledDeltaTime;
        else
        {
            blinkTimer -= Time.unscaledDeltaTime;
            if (blinkTimer <= 0f)
            {
                blinkLeft = BlinkSeconds;
                blinkTimer = Random.Range(3f, 6f);
            }
        }

        Sprite[] frames = front;
        bool flip = false;
        Vector2 to = Player.Instance != null ? (Vector2)(Player.Instance.transform.position - transform.position) : Vector2.zero;
        bool told = look != Vector2.zero;
        if (told) to = look;
        if (told || (Player.Instance != null && to.sqrMagnitude <= faceRadius * faceRadius))
        {
            float x = Mathf.Abs(to.x), y = Mathf.Abs(to.y);
            sideways = sideways ? y <= x + TurnBias : x > y + TurnBias;
            if (sideways && to.x < 0f && left != null && left.Length > 0) frames = left;
            else if (sideways) { frames = side; flip = to.x < 0f; }
            else if (to.y > 0f) frames = back;
        }
        else sideways = false;

        Show(frames, flip);
    }

    void Show(Sprite[] frames, bool flip)
    {
        if (frames == null || frames.Length == 0) { frames = front; flip = false; }
        if (frames == null || frames.Length == 0) return;

        int i = blinkLeft > 0f ? 2 : breathing ? 1 : 0;
        Sprite sprite = pose != null ? pose : frames[i < frames.Length ? i : 0];
        if (pose == null) sprite = SmallFaces.Over(sprite, keepsFace, look != Vector2.zero, back, i, ref flip);
        if (sprite != null && body.sprite != sprite) body.sprite = sprite;
        if (body.flipX != flip) body.flipX = flip;
    }
}
