using UnityEngine;

/// <summary>
/// How the special slimes see, walk and look: it replaces EnemyWalk and the Animator. The Splitter's small ones use it as it is;
/// SlimeSpit, SlimeDash, SlimeSplit and SlimeTrail add what each does.
/// </summary>
[RequireComponent(typeof(Enemy))]
public class SlimeMoves : MonoBehaviour
{
    [Tooltip("Rows Down, Right, Up (left = Right mirrored). Columns 0 and 1 are stand and step.")]
    public Sprite[] frames = new Sprite[0];
    public int columns = 2;
    public float stepTime = 0.25f;

    /// <summary>From the root down to the feet.</summary>
    public const float FeetDown = 0.1875f;
    const float HeroFeetDown = 0.65625f, LooksEvery = 0.2f, AfterStop = 0.6f;

    protected Enemy enemy;
    protected Health health;
    protected SpriteRenderer picture;
    protected Rigidbody2D rb;
    protected EnemyTouch attack;
    protected float ready, waitUntil;
    protected bool busy; // in an attack: it shows its own pictures
    Aggro aggro;
    SlimeLife life;
    Vector2 move, facing = Vector2.down;
    float beat, nextLook;
    bool free;

    public Vector2 Feet => (Vector2)transform.position + Vector2.down * FeetDown;
    protected static Vector2 HeroFeet => (Vector2)Player.Instance.transform.position + Vector2.down * HeroFeetDown;

    /// <summary>It stays where it is for this long.</summary>
    public void Rest(float seconds) => waitUntil = Time.time + seconds;

    public static bool HeroAlive => Player.Instance != null && Player.Instance.Health != null && !Player.Instance.Health.IsDead;

    protected bool Sees => aggro != null && aggro.inAggroZone && HeroAlive;

    /// <summary>No wall between its feet and his, looked up at most 5 times a second.</summary>
    protected bool FreeLine
    {
        get
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LooksEvery * Random.Range(1f, 1.3f);
                free = SkeletonFight.Free(Feet, HeroFeet);
            }
            return free;
        }
    }

    protected SlimeLife Life
    {
        get
        {
            if (life == null) TryGetComponent(out life); // HitFeedback adds it in its Start
            return life;
        }
    }

    protected virtual void Awake()
    {
        enemy = GetComponent<Enemy>();
        health = GetComponent<Health>();
        picture = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        aggro = GetComponentInChildren<Aggro>(true);
        attack = GetComponentInChildren<EnemyTouch>(true);
        beat = Random.Range(0f, 10f);
    }

    void Update()
    {
        move = Vector2.zero;
        if (health.IsDead) return;
        if (!HeroAlive)
        {
            if (busy) Stop();
            Show(0);
            return;
        }
        if (Time.time < waitUntil) return;
        move = Think();
        if (busy) return;
        if (move != Vector2.zero) Face(move);
        beat += Time.deltaTime;
        Show(move != Vector2.zero ? (int)(beat / stepTime) % 2 : 0);
    }

    protected virtual void FixedUpdate()
    {
        if (move != Vector2.zero) rb.MovePosition(rb.position + move * (enemy.data.walkSpeed * Time.fixedDeltaTime));
        else rb.linearVelocity = Vector2.zero;
    }

    /// <summary>The way to walk now (length 1), or zero to stand. Called every frame while he is alive.</summary>
    protected virtual Vector2 Think() => Sees && !Touching ? ToHero : Vector2.zero;

    protected bool Touching => attack != null && attack.inArea;

    protected Vector2 ToHero => ((Vector2)Player.Instance.transform.position - (Vector2)transform.position).normalized;

    protected void Face(Vector2 to)
    {
        if (to == Vector2.zero) return;
        facing = Mathf.Abs(to.x) >= Mathf.Abs(to.y) ? new Vector2(Mathf.Sign(to.x), 0f) : new Vector2(0f, Mathf.Sign(to.y));
    }

    protected Vector2 Facing => facing;

    protected void Show(int column)
    {
        int row = facing.x != 0f ? 1 : facing.y > 0f ? 2 : 0;
        int index = row * columns + column;
        if (index < frames.Length) picture.sprite = frames[index];
        picture.flipX = facing.x < 0f;
    }

    /// <summary>A hit pauses it for a moment, or it is switched off far away: a begun attack is over.</summary>
    protected virtual void Stop()
    {
        busy = false;
        if (Life != null) Life.Busy = false;
        ready = Mathf.Max(ready, Time.time + AfterStop);
    }

    protected void Hold(bool on)
    {
        busy = on;
        if (Life != null) Life.Busy = on;
    }

    protected virtual void OnDisable()
    {
        move = Vector2.zero;
        Stop();
    }

    protected virtual void OnDestroy() => Stop();

    /// <summary>The colours it bursts in, null for blue.</summary>
    protected Color32[] Splash => TryGetComponent(out SlimeColour colour) ? colour.splash : null;
}
