using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The first boss: a giant slime. It takes its three attacks in a random order, each with a warning on the floor,
/// and is tired afterwards. Only the hero's feet count for being hit, against exactly the shape that was drawn.
/// At half life two small slimes break off, once, and from then on it jumps twice in a row.
/// BossRoom makes it, wakes it and cleans up after it. Whatever it makes goes under "things".
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class GiantSlime : MonoBehaviour
{
    // Same order as the art (Art/Enemy/Boss/OldGulper.png).
    // Every pose is drawn facing right; mirrored he faces left.
    enum Pose { Idle0, Idle1, Idle2, Idle3, Sleep0, Sleep1, Squash, Rise, Fall, Land, Tired0, Tired1, Puff, Spit, Aim, Rush0, Rush1, Hurt }

    static readonly Pose[] Idle = { Pose.Idle0, Pose.Idle1, Pose.Idle2, Pose.Idle3 }, Asleep = { Pose.Sleep0, Pose.Sleep1 },
                           Tired = { Pose.Tired0, Pose.Tired1 }, Rushing = { Pose.Rush0, Pose.Rush1 };

    [Header("Jump")]
    public float jumpDamage = 35f;
    public float jumpSquash = 0.5f, jumpFollow = 0.6f, jumpLock = 0.7f;
    [Header("Spit")]
    public float spitDamage = 15f;
    public float spitPuff = 0.6f, spitFlight = 0.9f, spitRest = 1f;
    [Header("Rush")]
    public float rushDamage = 30f;
    public float rushLineUp = 1.2f, rushLock = 0.6f, rushSpeed = 13f;
    [Header("In between")]
    public float tiredTime = 1.5f;
    public float pause = 0.35f, wakeTime = 1.2f, knockback = 9f;
    public GameObject smallSlime;
    public float smallSlimeLife = 40f;

    [Header("Set by the builder")]
    public SpriteRenderer body;
    public Collider2D solid;
    public Sprite[] withSword, withoutSword;
    public Sprite[] jumpRing, spitRing;    // empty to full
    public Sprite lane, laneFull;          // one piece, repeated along the room; points right
    public Sprite bigShadow, smallShadow;
    public Sprite[] blob, splash;          // drawn flying left; crown to puddle
    public Material unlit;

    // Half the size of the drawn shapes, in world units.
    static readonly Vector2 JumpRadius = new Vector2(74f, 49f) / 32f, SpitRadius = new Vector2(30f, 20f) / 32f;
    const float LaneHalf = 28f / 32f, LaneMiddle = 0.45f; // the lane's middle, above the boss's feet
    const float RushReach = 1.7f, HalfWidth = 2f, Sky = 9f;

    static readonly Vector2 Mouth = new Vector2(0.75f, 1.8f); // above his feet, to the front

    static readonly Vector2 Feet = new Vector2(0f, -0.4f);

    BossRoom room;
    Transform things;
    Rigidbody2D rb;
    Health health;
    Sprite[] frames;
    SpriteRenderer shadow;
    Pose[] loop = Asleep;
    float loopSpeed = 2f, loopAge;
    bool split;
    Material bodyMaterial; // a crit swaps it for a moment

    /// <summary>Called right after it is made.</summary>
    public void Setup(BossRoom owner, Transform thingsParent, bool hasSword)
    {
        room = owner;
        things = thingsParent;
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        frames = hasSword ? withSword : withoutSword;
        bodyMaterial = body.sharedMaterial;
        shadow = OnFloor("Shadow", bigShadow, -49);
        health.Damaged += OnDamaged;
        Loop(Asleep, 1.2f);
    }

    public void Wake()
    {
        StopAllCoroutines();
        StartCoroutine(Fight());
    }

    /// <summary>A copy of the body to burst, since the boss itself is removed when it dies.</summary>
    public SpriteRenderer Leftover(Transform parent)
    {
        var copy = Instantiate(body, parent);
        copy.transform.position = transform.position;
        copy.sprite = frames[(int)Pose.Hurt];
        copy.color = Color.white;
        copy.sharedMaterial = bodyMaterial;
        copy.sortingLayerName = "Players";
        return copy;
    }

    void OnDamaged(float amount, Vector2? from)
    {
        Sfx.Play(Sound.BossHit);
        Vector2 middle = (Vector2)transform.position + Vector2.up * 0.9f;
        Vector2 at = from.HasValue ? Vector2.MoveTowards(from.Value, middle, 0.8f) : middle;
        SlimeSplash.Show(at, new Vector2(1.4f, 1f), 5, SlimeSplash.Gulper);
    }

    // ------------------------------------------------------------ the fight

    IEnumerator Fight()
    {
        Show(Pose.Hurt); // wide eyes
        yield return new WaitForSeconds(wakeTime);

        var bag = new List<int>();
        int last = -1;
        while (true)
        {
            Loop(Idle, 6f);
            yield return new WaitForSeconds(pause);

            if (!split && health.CurrentHealth <= health.maxHealth / 2f) yield return Split();

            // Every attack comes once before any comes again, never the same one twice in a row. The jump opens.
            if (bag.Count == 0) bag.AddRange(new[] { 0, 1, 2 });
            int pick = last < 0 ? 0 : bag[Random.Range(0, bag.Count)];
            if (pick == last) pick = bag.Find(b => b != last);
            bag.Remove(pick);
            last = pick;

            if (pick == 0)
            {
                yield return Jump();
                if (split) yield return Jump();
                yield return Rest();
            }
            else if (pick == 1) yield return Spit();
            else
            {
                yield return Rush();
                yield return Rest();
            }
        }
    }

    IEnumerator Rest()
    {
        Loop(Tired, 4f);
        yield return new WaitForSeconds(tiredTime);
    }

    // ------------------------------------------------------------ attack 1: jump

    IEnumerator Jump()
    {
        Show(Pose.Squash);
        Sfx.Play(Sound.BossWarn);
        yield return new WaitForSeconds(jumpSquash);

        Sfx.Play(Sound.BossJump);
        Show(Pose.Rise);
        solid.enabled = false;
        shadow.sprite = smallShadow;
        var ring = OnFloor("JumpRing", jumpRing[0], -50);
        float air = jumpFollow + jumpLock;
        const float up = 0.3f, down = 0.2f;
        Vector2 start = transform.position, target = start;
        for (float t = 0f; t < air; t += Time.deltaTime)
        {
            if (t < jumpFollow) target = JumpSpot();
            ring.transform.position = Snap(target);
            ring.sprite = Frame(jumpRing, (t - jumpFollow) / jumpLock);

            Vector2 at = Vector2.Lerp(start, target, t / jumpFollow);
            MoveTo(at);
            shadow.transform.position = Snap(at);
            if (t > air - down) Show(Pose.Fall);
            float height = t < up ? Sky * Mathf.Sin(t / up * Mathf.PI / 2f) : t > air - down ? Sky * (air - t) / down : Sky;
            body.transform.localPosition = Snap(Vector2.up * height);
            yield return null;
        }
        Destroy(ring.gameObject);

        Sfx.Play(Sound.BossLand);
        MoveTo(target);
        body.transform.localPosition = Vector3.zero;
        shadow.sprite = bigShadow;
        solid.enabled = true;
        Show(Pose.Land);
        SlimeSplash.Show(target, JumpRadius * 2f, 34, SlimeSplash.Gulper);
        if (InOval(HeroFeet, target, JumpRadius)) Hurt(jumpDamage, HeroFeet - target);
        yield return new WaitForSeconds(0.2f);
    }

    // On the hero, but the body must land inside the room.
    Vector2 JumpSpot()
    {
        Vector2 to = HeroFeet;
        return new Vector2(Mathf.Clamp(to.x, room.floor.xMin + HalfWidth, room.floor.xMax - HalfWidth),
                           Mathf.Clamp(to.y, room.floor.yMin + 1f, room.floor.yMax - 1.6f));
    }

    // ------------------------------------------------------------ attack 2: spit

    IEnumerator Spit()
    {
        Show(Pose.Puff);
        Sfx.Play(Sound.BossWarn);
        yield return new WaitForSeconds(spitPuff);

        Sfx.Play(Sound.BossSpit);
        Show(Pose.Spit);
        Vector2 mouth = (Vector2)transform.position + new Vector2(body.flipX ? -Mouth.x : Mouth.x, Mouth.y);
        Vector2[] targets = SpitSpots();
        var rings = new SpriteRenderer[targets.Length];
        var blobs = new SpriteRenderer[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            rings[i] = OnFloor("SpitRing", spitRing[0], -50);
            rings[i].transform.position = Snap(targets[i]);
            blobs[i] = OnFloor("Blob", blob[0], 150);
            blobs[i].transform.position = Snap(mouth);
            blobs[i].sortingLayerName = "Players";
        }

        for (float t = 0f; t < spitFlight; t += Time.deltaTime)
        {
            float p = t / spitFlight;
            if (t > 0.35f) Loop(Idle, 6f);
            for (int i = 0; i < targets.Length; i++)
            {
                rings[i].sprite = Frame(spitRing, p);
                blobs[i].transform.position = Snap(Vector2.Lerp(mouth, targets[i], p) + Vector2.up * (2.5f * 4f * p * (1f - p)));
                blobs[i].sprite = blob[(int)(t * 14f + i) % blob.Length];
                // Its tail behind it, in steps of 45 degrees so the pixels stay clean.
                Vector2 way = targets[i] - mouth + Vector2.up * (2.5f * 4f * (1f - 2f * p));
                blobs[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Round(Mathf.Atan2(-way.y, -way.x) * Mathf.Rad2Deg / 45f) * 45f);
            }
            yield return null;
        }

        Sfx.Play(Sound.Splat);
        bool hit = false; // one volley hurts once
        for (int i = 0; i < targets.Length; i++)
        {
            Destroy(rings[i].gameObject);
            Destroy(blobs[i].gameObject);
            SlimeSplash.Show(targets[i], SpitRadius * 2f, 12, SlimeSplash.Gulper, splash);
            if (!hit && InOval(HeroFeet, targets[i], SpitRadius)) hit = Hurt(spitDamage, HeroFeet - targets[i], 0.5f);
        }
        Loop(Idle, 6f);
        yield return new WaitForSeconds(spitRest);
    }

    // One on the hero, two beside it, not overlapping.
    Vector2[] SpitSpots()
    {
        Vector2 hero = HeroFeet;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        var spots = new Vector2[3];
        spots[0] = hero;
        for (int i = 1; i < 3; i++)
        {
            float a = angle + (i - 1) * Mathf.PI + Random.Range(-0.5f, 0.5f);
            spots[i] = hero + new Vector2(Mathf.Cos(a) * 2.8f, Mathf.Sin(a) * 1.8f);
        }
        for (int i = 0; i < 3; i++) // still fully on the floor
            spots[i] = new Vector2(Mathf.Clamp(spots[i].x, room.floor.xMin + SpitRadius.x, room.floor.xMax - SpitRadius.x),
                                   Mathf.Clamp(spots[i].y, room.floor.yMin + SpitRadius.y, room.floor.yMax - SpitRadius.y));
        return spots;
    }

    // ------------------------------------------------------------ attack 3: rush

    IEnumerator Rush()
    {
        Rect floor = room.floor;
        float left = floor.xMin + HalfWidth, right = floor.xMax - HalfWidth;
        float dx = HeroFeet.x - transform.position.x;
        // Towards the hero; if the hero is above or below it, the long way.
        bool toRight = Mathf.Abs(dx) > 1.5f ? dx > 0f : transform.position.x < floor.center.x;

        // Line up with the hero's row.
        Show(Pose.Aim, !toRight);
        Sfx.Play(Sound.BossWarn);
        for (float t = 0f; t < rushLineUp; t += Time.deltaTime)
        {
            float row = Mathf.Clamp(HeroFeet.y - LaneMiddle, floor.yMin + LaneHalf - LaneMiddle, floor.yMax - LaneHalf - LaneMiddle);
            Vector2 at = transform.position;
            at.y = Mathf.MoveTowards(at.y, row, 5f * Time.deltaTime);
            MoveTo(at);
            if (t > 0.35f && Mathf.Abs(at.y - row) < 0.05f) break;
            yield return null;
        }

        // The lane runs from the boss to the wall and fills up.
        Vector2 start = transform.position;
        float middle = start.y + LaneMiddle, wall = toRight ? floor.xMax : floor.xMin, length = Mathf.Abs(wall - start.x);
        var back = Lane("Lane", lane, toRight, -50);
        var full = Lane("LaneFull", laneFull, toRight, -49);
        for (float t = 0f; t < rushLock; t += Time.deltaTime)
        {
            StretchLane(back, start.x, middle, length, toRight);
            StretchLane(full, start.x, middle, length * t / rushLock, toRight);
            yield return null;
        }

        Sfx.Play(Sound.BossRush);
        solid.isTrigger = true; // it may not shove someone who stepped out of the lane
        Loop(Rushing, 10f, !toRight);
        StretchLane(full, start.x, middle, length, toRight);
        float end = toRight ? right : left;
        bool hit = false;
        for (float x = start.x; !Mathf.Approximately(x, end);)
        {
            x = Mathf.MoveTowards(x, end, rushSpeed * Time.deltaTime);
            MoveTo(new Vector2(x, start.y));
            Vector2 feet = HeroFeet;
            bool ahead = toRight ? feet.x > start.x : feet.x < start.x; // only where the lane was drawn
            // At the wall the body's front reaches it.
            if (!hit && ahead && Mathf.Abs(feet.y - middle) < LaneHalf && Mathf.Abs(feet.x - x) < RushReach + (x == end ? 0.4f : 0f))
                hit = Hurt(rushDamage, new Vector2(toRight ? 0.5f : -0.5f, feet.y >= middle ? 1f : -1f));
            yield return null;
        }
        Destroy(back.gameObject);
        Destroy(full.gameObject);

        Sfx.Stop(Sound.BossRush);
        Sfx.Play(Sound.BossLand);
        solid.isTrigger = false;
        Show(Pose.Land, !toRight);
        SlimeSplash.Show(new Vector2(end + (toRight ? 1.6f : -1.6f), middle), new Vector2(2f, 2.4f), 18, SlimeSplash.Gulper);
        yield return new WaitForSeconds(0.2f);
    }

    SpriteRenderer Lane(string name, Sprite piece, bool toRight, int order)
    {
        var r = OnFloor(name, piece, order);
        r.drawMode = SpriteDrawMode.Tiled;
        r.flipX = !toRight;
        r.size = new Vector2(0f, piece.bounds.size.y);
        return r;
    }

    static void StretchLane(SpriteRenderer r, float from, float y, float length, bool toRight)
    {
        length = Mathf.Max(1f / 32f, Mathf.Round(length * 32f) / 32f);
        r.size = new Vector2(length, r.size.y);
        r.transform.position = Snap(new Vector2(from + (toRight ? length : -length) / 2f, y));
    }

    // ------------------------------------------------------------ half life

    IEnumerator Split()
    {
        split = true;
        Sfx.Play(Sound.BossSplit);
        Show(Pose.Hurt);
        yield return new WaitForSeconds(0.4f);
        Show(Pose.Land);
        SlimeSplash.Show(transform.position, new Vector2(7f, 2.5f), 34, SlimeSplash.Gulper);
        foreach (float side in new[] { -2.8f, 2.8f })
        {
            Vector2 at = (Vector2)transform.position + new Vector2(side, -0.4f);
            at.x = Mathf.Clamp(at.x, room.floor.xMin + 0.7f, room.floor.xMax - 0.7f);
            at.y = Mathf.Clamp(at.y, room.floor.yMin + 0.7f, room.floor.yMax - 0.7f);
            var small = Instantiate(smallSlime, at, Quaternion.identity, things);
            small.name = "slime";
            var life = small.GetComponent<Health>();
            life.SetMaxHealth(smallSlimeLife);
            life.expWhenKilled = 0;
            if (small.TryGetComponent(out MobDrops drops)) drops.enabled = false;
        }
        yield return new WaitForSeconds(0.4f);
    }

    // ------------------------------------------------------------ helpers

    static Vector2 HeroFeet => Player.Instance != null ? (Vector2)Player.Instance.transform.position + Feet : Vector2.zero;

    static bool InOval(Vector2 point, Vector2 middle, Vector2 radius) => ((point - middle) / radius).sqrMagnitude <= 1f;

    /// <summary>False if it went past the hero (i-frames), so it may still hit. Dodged by luck = the attack is over.</summary>
    bool Hurt(float damage, Vector2 push, float force = 1f)
    {
        var hero = Player.Instance;
        if (hero == null || !hero.Health.TakeDamage(damage, transform.position, name)) return hero != null && hero.Health.Dodged;
        if (push.sqrMagnitude < 0.01f) push = Vector2.down;
        if (hero.Movement != null) hero.Movement.ApplyKnockback(push.normalized * (knockback * force));
        return true;
    }

    // The body follows the physics object; the shadow lies outside it, so a hit doesn't make it flash too.
    void MoveTo(Vector2 at)
    {
        rb.position = at;
        transform.position = at;
    }

    SpriteRenderer OnFloor(string name, Sprite sprite, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(things, false);
        r.transform.position = transform.position;
        r.sprite = sprite;
        r.sharedMaterial = unlit;
        r.sortingOrder = order;
        return r;
    }

    // Whole game pixels, so nothing shimmers.
    static Vector3 Snap(Vector2 at) => new Vector3(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f);

    static Sprite Frame(Sprite[] set, float share) => set[Mathf.Clamp(Mathf.FloorToInt(share * set.Length), 0, set.Length - 1)];

    // Without a side given, some poses turn to the hero and the rest keep the side he has.
    void Show(Pose pose, bool? mirror = null) => Loop(new[] { pose }, 1f, mirror);

    void Loop(Pose[] poses, float perSecond, bool? mirror = null)
    {
        if (loop != poses) loopAge = 0f;
        loop = poses;
        loopSpeed = perSecond;
        if (mirror.HasValue) body.flipX = mirror.Value;
        else if (poses == Idle || poses == Tired || poses[0] is Pose.Puff or Pose.Spit or Pose.Hurt) FaceHero();
        body.sprite = frames[(int)poses[(int)(loopAge * perSecond) % poses.Length]];
    }

    // Not while the hero is right above or below, or he would flicker.
    void FaceHero()
    {
        float dx = HeroFeet.x - transform.position.x;
        if (Player.Instance != null && Mathf.Abs(dx) > 0.4f) body.flipX = dx < 0f;
    }

    void Update()
    {
        if (frames == null) return;
        if (loop == Idle || loop == Tired) FaceHero();
        loopAge += Time.deltaTime;
        body.sprite = frames[(int)loop[(int)(loopAge * loopSpeed) % loop.Length]];
        shadow.transform.position = Snap(transform.position);
    }
}
