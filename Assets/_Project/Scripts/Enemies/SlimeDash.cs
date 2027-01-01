using UnityEngine;

/// <summary>
/// The Dasher: it shows its line on the floor, dashes along it and is dizzy after. Touch Damage of its data file
/// (times hitTimes) is also what the dash does.
/// </summary>
public class SlimeDash : SlimeMoves
{
    public Material danger;

    [Header("In tiles and seconds")]
    public float reach = 4.5f;
    public float aim = 0.7f;
    public float length = 4f, halfWidth = 0.4f, speed = 12f;
    public float dizzy = 1f, pause = 2.5f;
    public float hitTimes = 2f, push = 7f;

    const int AimPose = 2, DashPose = 3;
    const float Shortest = 1.5f, RetryShort = 0.5f, WallGap = 0.1f;
    const string Name = "dashing slime";
    static readonly RaycastHit2D[] ahead = new RaycastHit2D[8];
    static readonly ContactFilter2D solids = new ContactFilter2D { useTriggers = false };

    DangerZone zone;
    AfterimageTrail ghost;
    Collider2D body;
    Vector2 way;
    float since, left, dizzyUntil;
    bool noticed, dashing, struck;

    protected override void Awake()
    {
        base.Awake();
        foreach (var c in GetComponents<Collider2D>())
            if (!c.isTrigger) { body = c; break; }
        ghost = gameObject.AddComponent<AfterimageTrail>();
        ghost.tint = new Color(1f, 1f, 1f, 0.45f);
    }

    protected override Vector2 Think()
    {
        if (dashing) return Vector2.zero;
        if (busy) { Aiming(); return Vector2.zero; }
        if (Time.time < dizzyUntil) return Vector2.zero;
        if (!Sees) { noticed = false; return Vector2.zero; }
        if (!noticed)
        {
            noticed = true;
            ready = Mathf.Max(ready, Time.time + Random.Range(0.3f, 1.2f));
        }

        Vector2 to = HeroFeet - Feet;
        if (Time.time >= ready && to.magnitude <= reach && FreeLine && Begin(to.normalized)) return Vector2.zero;
        return Touching ? Vector2.zero : ToHero;
    }

    // False: a wall is too close that way.
    bool Begin(Vector2 direction)
    {
        float far = length;
        for (int i = body.Cast(direction, solids, ahead, length) - 1; i >= 0; i--)
        {
            var hit = ahead[i].collider;
            if (!hit.CompareTag("Enemy") && hit.GetComponentInParent<Player>() == null)
                far = Mathf.Min(far, Mathf.Max(0f, ahead[i].distance - WallGap));
        }
        if (far < Shortest) { ready = Time.time + RetryShort; return false; }

        way = direction;
        left = far;
        since = 0f;
        Hold(true);
        Face(way);
        Show(AimPose);
        Sfx.Play(Sound.BossWarn, 0.4f);
        zone = DangerZone.Make(transform.parent, danger, DangerZone.Shape.Lane, Feet, new Vector2(far, halfWidth), -50);
        zone.way = way;
        attack.cooldown = aim + 1.5f; // its touch never adds to the dash
        return true;
    }

    void Aiming()
    {
        since += Time.deltaTime;
        if (zone != null) zone.fill = Mathf.Clamp01(since / aim);
        if (since < aim) return;

        EndZone();
        dashing = true;
        struck = false;
        body.isTrigger = true; // through the hero and other slimes; the cast has made sure of the walls
        Show(DashPose);
        Sfx.Play(Sound.Dash, 0.8f);
        ghost.Play(left / speed);
    }

    protected override void FixedUpdate()
    {
        if (!dashing) { base.FixedUpdate(); return; }
        if (!HeroAlive) return; // Update ends it

        float step = Mathf.Min(speed * Time.fixedDeltaTime, left);
        Vector2 at = rb.position;
        rb.MovePosition(at + way * step);
        if (!struck) Strike(at + Vector2.down * FeetDown, step);
        left -= step;
        if (left > 0.001f) return;

        End();
        Hold(false);
        dizzyUntil = Time.time + dizzy;
        ready = dizzyUntil + pause * enemy.PauseTimes;
        attack.cooldown = Mathf.Max(attack.cooldown, dizzy);
        SlimeStars.Over(this, dizzy);
    }

    // The nearest it came to him in this step, so it can't jump over him at a low frame rate.
    void Strike(Vector2 from, float step)
    {
        Vector2 hero = HeroFeet;
        Vector2 near = from + way * Mathf.Clamp(Vector2.Dot(hero - from, way), 0f, step);
        if ((hero - near).magnitude > halfWidth) return;
        var player = Player.Instance;
        if (player.Health.TakeDamage(enemy.TouchDamage * hitTimes, from, Name, enemy.TouchElement))
        {
            struck = true;
            player.Movement.ApplyKnockback(way * push);
        }
        else struck = player.Health.Dodged; // a dash of his own goes through it
    }

    void End()
    {
        dashing = false;
        if (body != null) body.isTrigger = false;
        if (ghost != null) ghost.Stop();
    }

    void EndZone()
    {
        if (zone != null) Destroy(zone.gameObject);
        zone = null;
    }

    protected override void Stop()
    {
        base.Stop();
        End();
        EndZone();
    }
}

/// <summary>Three pale yellow pixels circle over a dizzy slime, its eyes shut. They end by themselves, whatever pauses it.</summary>
public class SlimeStars : MonoBehaviour
{
    const float Up = 0.34f, Wide = 0.28f, High = 0.09f, Turns = 5f;
    static Sprite pixel;

    readonly Transform[] stars = new Transform[3];
    SlimeLife life;
    float until;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => pixel = null;

    public static void Over(Component slime, float seconds)
    {
        if (pixel == null) pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one / 2f, 128f); // 1 game pixel
        var it = new GameObject("Stars").AddComponent<SlimeStars>();
        it.transform.SetParent(slime.transform, false);
        it.until = Time.time + seconds;
        if (slime.TryGetComponent(out it.life)) it.life.Shut = true;
        for (int i = 0; i < it.stars.Length; i++)
        {
            var star = new GameObject("Star").AddComponent<SpriteRenderer>();
            star.transform.SetParent(it.transform, false);
            star.transform.localScale = Vector3.one * 2f;
            star.sprite = pixel;
            star.color = new Color32(255, 236, 150, 255);
            star.sortingLayerName = "Players";
            star.sortingOrder = 150;
            it.stars[i] = star.transform;
        }
        it.Update();
    }

    void Update()
    {
        if (Time.time >= until) { Destroy(gameObject); return; }
        for (int i = 0; i < stars.Length; i++)
        {
            float angle = Time.time * Turns + i * Mathf.PI * 2f / stars.Length;
            stars[i].localPosition = new Vector3(Mathf.Round(Mathf.Cos(angle) * Wide * 32f) / 32f, Up + Mathf.Round(Mathf.Sin(angle) * High * 32f) / 32f);
        }
    }

    void OnDestroy()
    {
        if (life != null) life.Shut = false;
    }
}
