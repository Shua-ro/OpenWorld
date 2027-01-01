using UnityEngine;

/// <summary>
/// The Spitter: it keeps away and spits a glob in an arc at where the hero stands. The glob leaves a puddle that hurts for a while.
/// Touch Damage of its data file also says what the spit (times spitTimes) and the puddle (times puddleTimes) do.
/// </summary>
public class SlimeSpit : SlimeMoves
{
    [Tooltip("The flying spit: round, stretched.")]
    public Sprite[] spit = new Sprite[0];
    public Material danger;

    [Header("In tiles and seconds")]
    public float reach = 6f;
    public float keepAway = 2.5f;
    public float puff = 0.5f, flight = 0.6f, pause = 2.6f;
    [Tooltip("Half the size of the circle and the puddle.")]
    public Vector2 area = new Vector2(0.6f, 0.4f);
    public float spitTimes = 1.4f, puddleTimes = 0.3333f, puddleTime = 3f, puddleTick = 0.5f;

    const int PuffPose = 2, SpitPose = 3;
    const float SpitShows = 0.25f;

    DangerZone zone;
    Vector2 target;
    float since;
    bool noticed, spat;

    protected override Vector2 Think()
    {
        if (busy) { Spitting(); return Vector2.zero; }
        if (!Sees) { noticed = false; return Vector2.zero; }
        if (!noticed)
        {
            noticed = true;
            ready = Mathf.Max(ready, Time.time + Random.Range(0.3f, 1.2f)); // so two do not spit together
        }

        Vector2 to = HeroFeet - Feet;
        float far = to.magnitude;
        bool free = FreeLine;
        if (far <= reach && free && Time.time >= ready) { Begin(to); return Vector2.zero; }
        if (far < keepAway) return -to.normalized;
        if (far > reach * 0.85f || !free) return to.normalized;
        Face(to);
        return Vector2.zero;
    }

    void Begin(Vector2 to)
    {
        Hold(true);
        since = 0f;
        spat = false;
        target = HeroFeet;
        Face(to);
        Show(PuffPose);
        zone = DangerZone.Make(transform.parent, danger, DangerZone.Shape.Oval, target, area, -50);
    }

    void Spitting()
    {
        since += Time.deltaTime;
        if (!spat)
        {
            Show(PuffPose);
            if (zone != null) zone.fill = Mathf.Clamp01(since / (puff + flight));
            if (since < puff) return;
            spat = true;
            Show(SpitPose);
            Sfx.Play(Sound.BossSpit, 0.6f);
            Vector2 face = Facing;
            Vector2 mouth = (Vector2)transform.position + (face.x != 0f ? new Vector2(face.x * 0.28f, 0.15f) : new Vector2(0f, 0.1f));
            SlimeGlob.Start(this, mouth, target, zone);
            zone = null; // the circle is the glob's now
        }
        else if (since >= puff + SpitShows)
        {
            Hold(false);
            ready = Time.time + pause * enemy.PauseTimes;
        }
    }

    protected override void Stop()
    {
        base.Stop();
        if (zone != null) Destroy(zone.gameObject);
        zone = null;
    }

    /// <summary>What the glob needs from the Spitter: it may be dead when the glob lands.</summary>
    public float Damage => enemy.TouchDamage;
    public Element DamageElement => enemy.TouchElement;
    public Color32[] Colours => Splash;
}

/// <summary>The spit in the air and the puddle it leaves. Its own object, so it outlives the Spitter.</summary>
public class SlimeGlob : MonoBehaviour
{
    const float High = 1.6f, PuddleGrows = 0.3f, PuddleFades = 0.4f, Inner = 0.88f;
    const string Name = "spitting slime";

    static float nextTick; // all puddles together: standing in two never hurts twice

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => nextTick = 0f;

    SpriteRenderer drop;
    Sprite[] spit;
    Material danger;
    DangerZone ring, puddle;
    Vector2 from, to, area;
    Element element;
    Color32[] colours;
    float damage, spitTimes, puddleTimes, puddleTime, puddleTick, puff, flight, age;

    public static void Start(SlimeSpit by, Vector2 from, Vector2 to, DangerZone ring)
    {
        var glob = new GameObject("SlimeGlob").AddComponent<SlimeGlob>();
        glob.transform.SetParent(by.transform.parent, false);
        glob.from = from;
        glob.to = to;
        glob.ring = ring;
        (glob.spit, glob.danger, glob.area, glob.puff, glob.flight) = (by.spit, by.danger, by.area, by.puff, by.flight);
        (glob.damage, glob.element, glob.colours) = (by.Damage, by.DamageElement, by.Colours);
        (glob.spitTimes, glob.puddleTimes, glob.puddleTime, glob.puddleTick) = (by.spitTimes, by.puddleTimes, by.puddleTime, by.puddleTick);

        glob.drop = new GameObject("Spit").AddComponent<SpriteRenderer>();
        glob.drop.transform.SetParent(glob.transform, false);
        glob.drop.sprite = glob.spit[0];
        glob.drop.sortingLayerName = "Players";
        glob.drop.sortingOrder = 150;
        glob.Fly(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (drop != null)
        {
            if (ring != null) ring.fill = Mathf.Clamp01((puff + age) / (puff + flight));
            if (age < flight) Fly(age / flight);
            else Land();
        }
        else Lie();
    }

    void Fly(float p)
    {
        Vector2 at = Vector2.Lerp(from, to, p) + Vector2.up * (High * 4f * p * (1f - p));
        drop.transform.position = new Vector3(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f);
        bool steep = p < 0.25f || p > 0.75f;
        drop.sprite = spit[steep ? 1 : 0];
        // Its tail behind it, in steps of 45 degrees so the pixels stay clean.
        Vector2 way = to - from + Vector2.up * (High * 4f * (1f - 2f * p));
        drop.transform.rotation = Quaternion.Euler(0f, 0f, steep ? Mathf.Round(Mathf.Atan2(-way.y, -way.x) * Mathf.Rad2Deg / 45f) * 45f : 0f);
    }

    void Land()
    {
        age = 0f;
        if (ring != null) Destroy(ring.gameObject);
        Destroy(drop.gameObject);
        drop = null;
        Sfx.Play(Sound.Splat, 0.6f);
        SlimeSplash.Show(to, new Vector2(1.2f, 0.8f), 12, colours);
        if (SlimeMoves.HeroAlive && InOval(1f)) Player.Instance.Health.TakeDamage(damage * spitTimes, to, Name, element);
        puddle = DangerZone.Make(transform.parent, danger, DangerZone.Shape.Pool, to, area, -51);
        puddle.fill = 0.3f;
    }

    void Lie()
    {
        float left = puddleTime - age;
        if (left <= 0f || puddle == null)
        {
            Destroy(gameObject);
            return;
        }
        puddle.fill = Mathf.Min(Mathf.Lerp(0.3f, 1f, age / PuddleGrows), Mathf.Max(0.05f, left / 0.6f));
        puddle.alpha = Mathf.Clamp01(left / PuddleFades);
        if (age <= PuddleGrows || left <= PuddleFades || Time.time < nextTick || !SlimeMoves.HeroAlive || !InOval(Inner)) return;
        nextTick = Time.time + puddleTick;
        Player.Instance.Health.TakeDamage(damage * puddleTimes, null, Name, element);
    }

    bool InOval(float times)
    {
        Vector2 feet = (Vector2)Player.Instance.transform.position + Vector2.down * 0.65625f;
        return ((feet - to) / (area * times)).sqrMagnitude <= 1f;
    }

    void OnDestroy()
    {
        if (ring != null) Destroy(ring.gameObject);
        if (puddle != null) Destroy(puddle.gameObject);
    }
}
