using UnityEngine;

/// <summary>
/// How a skeleton moves and fights: sees the hero, comes near (or keeps away), winds up, strikes. Four ways: sword swing, arrow, fire
/// under his feet, slam. It also shows its pictures; there is no Animator. Life, damage, speed and pause between two attacks are in its EnemyData.
/// Built by SkeletonBuilder.
/// </summary>
[RequireComponent(typeof(Enemy))]
public class SkeletonFight : MonoBehaviour
{
    public enum Way { Swing, Arrow, Fire, Slam }

    // The columns of the sheets (Tools/Redesign/Skeletons/sheets.py): rows Down, Right, Up, then three pictures of falling apart.
    const int Columns = 8, Stand = 0, Breath = 1, Walk = 2, WindUp = 5, Strike = 6, HurtPose = 7;
    static readonly int[] Steps = { 0, 1, 2, 1 };

    public Way way;
    public Sprite[] frames = new Sprite[0];
    [Tooltip("The arrow, or the five pictures of the fire.")]
    public Sprite[] shot = new Sprite[0];
    public Material danger;

    [Header("In tiles and seconds")]
    [Tooltip("It attacks from this far.")]
    public float reach = 1f;
    [Tooltip("It backs off when he is nearer than this. 0 = never.")]
    public float keepAway;
    [Tooltip("From raising the weapon to the hit.")]
    public float windUp = 0.45f;
    [Tooltip("How long it stands in the strike.")]
    public float strike = 0.35f;
    [Tooltip("Half the size of the marked oval (fire, slam).")]
    public Vector2 area = new Vector2(0.7f, 0.45f);
    public float stepTime = 0.15f;
    [Tooltip("It stands guard: it only moves and strikes when he comes this near, and goes back to its place when he leaves. 0 = it hunts him.")]
    public float guards;

    const float FeetDown = 0.65625f, HeroFeetDown = 0.65625f, SwingHits = 1.3f, ArrowLocks = 0.25f, SlamAhead = 0.95f, LooksEvery = 0.2f, Remembers = 3f;
    static readonly Vector2 Sees = new Vector2(8.5f, 5.5f); // inside the screen
    static readonly RaycastHit2D[] between = new RaycastHit2D[8];
    static ContactFilter2D solid;

    enum Doing { Nothing, Winding, Striking }

    Enemy enemy;
    Health health;
    SpriteRenderer picture;
    Rigidbody2D rb;
    Doing doing;
    DangerZone zone;
    Vector2 facing = Vector2.down, aim, target, move, lastSeen;
    float since, ready, nextLook, seenUntil, beat;
    bool sees, roused;
    Vector2 post;

    Vector2 Feet => (Vector2)transform.position + Vector2.down * FeetDown;
    static Vector2 HeroFeet => (Vector2)Player.Instance.transform.position + Vector2.down * HeroFeetDown;

    void Awake()
    {
        enemy = GetComponent<Enemy>();
        health = GetComponent<Health>();
        picture = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        beat = Random.Range(0f, 10f); // so a pack does not breathe as one
        health.Died += FallApart;
        solid = new ContactFilter2D { useTriggers = false };
    }

    void OnDestroy() => health.Died -= FallApart;

    void OnEnable()
    {
        doing = Doing.Nothing;
        ready = Mathf.Max(ready, Time.time + 0.25f);
        Show(Stand);
    }

    /// <summary>Hit (HitFeedback pauses it for a moment) or far away: a begun attack is over.</summary>
    void OnDisable()
    {
        EndZone();
        doing = Doing.Nothing;
        move = Vector2.zero;
        if (health.IsDead) return;
        seenUntil = Time.time + Remembers; // it knows now where he is
        if (Player.Instance != null) lastSeen = HeroFeet;
        Show(HurtPose);
    }

    void Update()
    {
        var hero = Player.Instance;
        move = Vector2.zero;
        if (hero == null || health.IsDead) return;
        since += Time.deltaTime;

        if (doing == Doing.Winding) Winding();
        else if (doing == Doing.Striking)
        {
            Show(Strike);
            if (since >= strike) { doing = Doing.Nothing; ready = Time.time + enemy.TouchEvery; }
        }
        else Think(hero);
    }

    void FixedUpdate()
    {
        if (move != Vector2.zero) rb.MovePosition(rb.position + move * (enemy.WalkSpeed * Time.fixedDeltaTime));
        else rb.linearVelocity = Vector2.zero;
    }

    void Think(Player hero)
    {
        Vector2 to = HeroFeet - Feet;
        if (guards > 0f)
        {
            if (post == Vector2.zero) post = Feet;
            roused = to.magnitude < (roused ? guards * 1.6f : guards);
            if (!roused)
            {
                sees = false;
                seenUntil = 0f;
                if ((post - Feet).sqrMagnitude > 0.16f) move = (post - Feet).normalized;
                Face(move != Vector2.zero ? move : to);
                beat += Time.deltaTime;
                Show(move != Vector2.zero ? Walk + Steps[(int)(beat / stepTime) % Steps.Length] : beat % 1f < 0.55f ? Stand : Breath);
                return;
            }
        }
        if (Time.time >= nextLook)
        {
            nextLook = Time.time + LooksEvery * Random.Range(0.8f, 1.2f);
            sees = Mathf.Abs(to.x) < Sees.x && Mathf.Abs(to.y) < Sees.y && Free(Feet, HeroFeet);
            if (hero.TryGetComponent(out Health life) && life.IsDead) { sees = false; seenUntil = 0f; }
        }
        if (sees) { seenUntil = Time.time + Remembers; lastSeen = HeroFeet; }

        float far = to.magnitude;
        if (sees && far <= reach && Time.time >= ready) { Begin(to); return; }

        if (sees && far < keepAway) move = -to.normalized;
        else if (sees && far > reach * 0.85f) move = to.normalized;
        else if (!sees && Time.time < seenUntil && (lastSeen - Feet).sqrMagnitude > 0.1f) move = (lastSeen - Feet).normalized;

        if (sees) Face(to);
        else if (move != Vector2.zero) Face(move);
        beat += Time.deltaTime * (move != Vector2.zero && enemy.Twist == Elites.Twist.Fast ? 1.5f : 1f);
        if (move != Vector2.zero) Show(Walk + Steps[(int)(beat / stepTime) % Steps.Length]);
        else Show(beat % 1f < 0.55f ? Stand : Breath);
    }

    void Begin(Vector2 to)
    {
        doing = Doing.Winding;
        since = 0f;
        aim = to.sqrMagnitude > 0.0001f ? to.normalized : facing;
        Face(aim);
        Show(WindUp);
        if (way == Way.Fire) target = HeroFeet;
        else if (way == Way.Slam) target = Feet + aim * SlamAhead;
        else return;
        zone = DangerZone.Make(transform.parent, danger, DangerZone.Shape.Oval, target, area, -50);
    }

    void Winding()
    {
        Show(WindUp);
        if (way == Way.Arrow && since < windUp - ArrowLocks) // it follows him, then holds still for a moment: now step aside
        {
            aim = (HeroFeet - Feet).normalized;
            Face(aim);
        }
        if (zone != null) zone.fill = Mathf.Clamp01(since / windUp);
        if (since < windUp) return;

        doing = Doing.Striking;
        since = 0f;
        Show(Strike);
        EndZone();
        switch (way)
        {
            case Way.Swing:
                Sfx.Play(Sound.Swing);
                Vector2 to = HeroFeet - Feet;
                if (to.magnitude <= SwingHits && Vector2.Dot(to.normalized, aim) > 0.35f) Hurt(to);
                break;
            case Way.Arrow:
                Sfx.Play(Sound.Swing);
                SkeletonArrow.Shoot(enemy, shot[0], picture, (Vector2)transform.position + aim * 0.4f, aim);
                break;
            case Way.Fire:
                Sfx.Play(Sound.BossSpit);
                SkeletonFx.Show("Skeleton Fire", transform.parent, picture, shot, target, 0.09f, 0f, 0.1f, 0f);
                if (InArea()) Hurt(HeroFeet - target);
                break;
            case Way.Slam:
                Sfx.Play(Sound.Slam);
                CameraFollow.Shake(0.12f, 0.2f);
                if (InArea()) Hurt(HeroFeet - Feet);
                break;
        }
    }

    bool InArea() => ((HeroFeet - target) / area).sqrMagnitude <= 1f;

    void Hurt(Vector2 push) => Hurt(enemy.data, enemy.name, transform.position, push.sqrMagnitude > 0.0001f ? push.normalized : aim);

    /// <summary>Hurts the hero and pushes him that way. False: it went past him (dash).</summary>
    public static bool Hurt(EnemyData data, string attacker, Vector2 from, Vector2 push)
    {
        var hero = Player.Instance;
        if (hero == null || !hero.TryGetComponent(out Health life)) return false;
        if (!life.TakeDamage(data.touchDamage, from, attacker, data.touchElement)) return life.Dodged; // dodged by luck: this attack is over
        if (data.knockback > 0f && hero.TryGetComponent(out PlayerMovement legs)) legs.ApplyKnockback(push * data.knockback);
        return true;
    }

    /// <summary>No wall or big thing between two places on the floor. Figures don't count.</summary>
    public static bool Free(Vector2 from, Vector2 to)
    {
        int found = Physics2D.Linecast(from, to, solid, between);
        for (int i = 0; i < found; i++)
            if (!between[i].collider.CompareTag("Enemy") && between[i].collider.GetComponentInParent<Player>() == null) return false;
        return true;
    }

    void Face(Vector2 to) => facing = Mathf.Abs(to.x) >= Mathf.Abs(to.y) * 0.9f ? new Vector2(Mathf.Sign(to.x), 0f) : new Vector2(0f, Mathf.Sign(to.y));

    void Show(int column)
    {
        int row = facing.x != 0f ? 1 : facing.y > 0f ? 2 : 0;
        picture.sprite = frames[row * Columns + column];
        picture.flipX = facing.x < 0f;
    }

    void EndZone()
    {
        if (zone != null) Destroy(zone.gameObject);
        zone = null;
    }

    void FallApart(Health _)
    {
        EndZone();
        Sfx.Play(Sound.EnemyDeath);
        var fall = new[] { frames[Columns * 3], frames[Columns * 3 + 1], frames[Columns * 3 + 2] };
        SkeletonFx.Show(name + " Bones", transform.parent, picture, fall, transform.position, 0.12f, BonesStay, 1f, FeetDown, facing.x < 0f);
    }

    /// <summary>Seconds the pile of bones lies there before it fades.</summary>
    const float BonesStay = 5f;
}
