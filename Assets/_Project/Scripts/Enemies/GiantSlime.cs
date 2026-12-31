using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The first boss: a giant slime, hard on purpose. Every attack is drawn on the floor first, and only the hero's feet count, against
/// exactly the shape that was drawn. Red = it will hurt here, acid green = it hurts while you stand in it, pale blue = safe.
/// Three phases (two lines on his life bar). Each adds an attack and makes the others longer: leaps and rushes come in chains,
/// more acid flies. Between phases he floods the room. After every attack he is tired: that is the time to hit him,
/// and longest when his bite closed on nothing.
/// BossRoom makes it, wakes it and cleans up after it. Whatever it makes goes under "things".
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class GiantSlime : Boss
{
    // Same order as the art (Art/Enemy/Boss/OldGulper.png).
    // Every pose is drawn facing right; mirrored he faces left.
    enum Pose { Idle0, Idle1, Idle2, Idle3, Sleep0, Sleep1, Squash, Rise, Fall, Land, Tired0, Tired1, Puff, Spit, Aim, Rush0, Rush1, Hurt }
    enum Attack { Leap, Volley, Rush, Swallow, Geysers, Spiral }

    static readonly Pose[] Idle = { Pose.Idle0, Pose.Idle1, Pose.Idle2, Pose.Idle3 }, Asleep = { Pose.Sleep0, Pose.Sleep1 },
                           Tired = { Pose.Tired0, Pose.Tired1 }, Rushing = { Pose.Rush0, Pose.Rush1 };

    // The story: a D boss takes four D ranks, and he meets one beginner (200 life at level 1). So the two attacks with the longest
    // warnings, bite and flood, kill him at once, and of the others two or three hits do. Warnings stay long enough to get away.
    // Numbers in threes: one for each phase.
    [Header("Phases, as shares of his life")]
    public float secondPhase = 0.7f;
    public float lastPhase = 0.35f;
    [Header("Leap")]
    public float leapDamage = 115f;
    public float waveDamage = 65f, waveSpeed = 9f, waveWait = 0.5f; // waveWait: from his landing to the wave, time to get ready for it
    public float[] leapCrouch = { 0.55f, 0.42f, 0.34f }, leapAir = { 0.85f, 0.75f, 0.68f };
    [Header("Acid")]
    public float globDamage = 60f;
    public float poolDamage = 15f, poolTick = 0.35f, poolTime = 7f, globFlight = 0.95f;
    public int[] globs = { 6, 9, 12 };
    [Header("Rush")]
    public float rushDamage = 105f;
    public float[] rushLock = { 0.7f, 0.58f, 0.5f }, rushSpeed = { 14f, 16f, 18f };
    [Header("Swallow")]
    public float biteDamage = 260f;
    public float inhaleTime = 2.4f, inhalePull = 3.2f, biteHeal = 0.05f;
    [Header("Geysers and spiral")]
    public float geyserDamage = 75f;
    public float geyserWarning = 0.8f, orbDamage = 50f, orbSpeed = 4.2f;
    [Header("Flood")]
    public float floodDamage = 240f;
    public float[] floodTime = { 2.4f, 1.9f, 1.7f };
    [Header("In between")]
    public float[] tiredTime = { 1.5f, 1.3f, 1.1f };
    public float pause = 0.25f, wakeTime = 0.6f, knockback = 9f;
    [Tooltip("After a hit nothing hurts him for this long, so two things at once never count double.")] public float mercy = 0.35f;
    public GameObject smallSlime;

    [Header("Set by the builder")]
    public SpriteRenderer body;
    public Collider2D solid;
    public Sprite[] withSword, withoutSword;
    public Sprite bigShadow;
    public Sprite[] blob;                  // drawn flying left
    public Sprite[] geyser, acidSplash;    // from Google Flow, cut by Tools/Redesign/Boss_Fight/cut.py
    public Material unlit, glow, danger;

    // Half the size of the drawn shapes, in tiles.
    static readonly Vector2 LeapSize = new(2.7f, 1.8f), GlobSize = new(1f, 0.67f), PoolSize = new(1.05f, 0.7f), GeyserSize = new(0.9f, 0.6f),
                            OrbSize = new(0.42f, 0.32f), BiteSize = new(3.5f, 2.4f), SafeSize = new(1.6f, 1.1f);
    const float LaneHalf = 28f / 32f, LaneMiddle = 0.45f; // the lane's middle, above the boss's feet
    const float RushReach = 1.7f, HalfWidth = 2f, WaveBand = 0.28f, Flat = 0.67f; // Flat: how much lower than wide an oval on the floor is
    const int MostPools = 14;
    const float LessonLeap = 5f, LessonNear = 0.9f; // WaveLesson: how far from him he lands, and how near the wave comes

    static readonly Vector2 Mouth = new Vector2(0.75f, 1.8f); // above his feet, to the front
    static readonly Vector2 Feet = new Vector2(0f, -0.4f);
    static readonly Color Red = new(1f, 0.32f, 0.16f), Green = new(0.55f, 1f, 0.35f);

    class Wave { public DangerZone zone; public float reach; public bool hit; }
    class Pool { public DangerZone zone; public float age, time; }
    class Orb { public DangerZone zone; public SpriteRenderer drop; public Vector2 at, speed; }

    BossRoom room;
    Transform things;
    Rigidbody2D rb;
    Health health;
    BossFx fx;
    WaveLesson lesson;
    float lessonSide; // 1 = he lands to the right of the hero
    Sprite[] frames;
    SpriteRenderer shadow;
    Pose[] loop = Asleep;
    float loopSpeed = 2f, loopAge, punch, nextTick, nextDrip;
    int phase; // 0, 1, 2
    readonly List<Wave> waves = new();
    readonly List<Pool> pools = new();
    readonly List<Orb> orbs = new();
    Material bodyMaterial; // a crit swaps it for a moment

    public override float[] Marks => new[] { secondPhase, lastPhase };

    /// <summary>The first time he has the sword in his lip.</summary>
    public override void Setup(BossRoom owner, Transform thingsParent, bool hasSword, float life = 1f)
    {
        room = owner;
        things = thingsParent;
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        if (life < 1f) health.Restore(health.maxHealth * life);
        phase = PhaseNow;
        frames = hasSword ? withSword : withoutSword;
        bodyMaterial = body.sharedMaterial;
        shadow = OnFloor("Shadow", bigShadow, -47);
        fx = BossFx.Make(things, unlit, glow);
        lesson = gameObject.AddComponent<WaveLesson>();
        health.Damaged += OnDamaged;
        Loop(Asleep, 1.2f);
    }

    public override void Wake()
    {
        StopAllCoroutines();
        StartCoroutine(Fight());
    }

    void OnDisable()
    {
        Pull(Vector2.zero);
        Sfx.Stop(Sound.BossRush);
        Sfx.Stop(Sound.BossInhale);
    }

    public override SpriteRenderer Leftover(Transform parent)
    {
        var copy = Instantiate(body, parent);
        copy.transform.position = transform.position;
        copy.sprite = frames[(int)Pose.Hurt];
        copy.color = Color.white;
        copy.sharedMaterial = bodyMaterial;
        copy.sortingLayerName = "Players";
        return copy;
    }

    // The body shivers, bursts, and what it had swallowed flies out.
    public override IEnumerator End(SpriteRenderer body)
    {
        Vector3 at = body.transform.position;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            body.transform.position = at + Vector3.right * (Mathf.Repeat(t, 0.1f) < 0.05f ? 1f : -1f) / 16f;
            yield return null;
        }
        Destroy(body.gameObject);
        SlimeSplash.Show(at + Vector3.up * 0.4f, new Vector2(8f, 4.5f), 70, SlimeSplash.Gulper);
        Sfx.Play(Sound.BossBurst);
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
        yield return Roar();

        // Until the wave lesson is learned he opens with these, while the hero remembers; then the leap with the wave, before any new phase.
        lesson.Remember();
        var opening = new Queue<Attack>(new[] { Attack.Volley, Attack.Rush });
        var bag = new List<Attack>();
        Attack? last = null;
        while (true)
        {
            Loop(Idle, 6f);
            yield return new WaitForSeconds(pause);

            if (phase < PhaseNow && !WaveLesson.Due)
            {
                phase++; // one at a time, however hard he was hit
                yield return NextPhase();
                bag.Clear();
                last = null;
                continue;
            }

            // Every attack comes once before any comes again, never the same one twice in a row. The leap opens, the newest attack opens a new phase.
            if (bag.Count == 0)
            {
                bag.AddRange(new[] { Attack.Leap, Attack.Volley, Attack.Rush, Attack.Swallow });
                if (phase >= 1) bag.Add(Attack.Geysers);
                if (phase >= 2) bag.Add(Attack.Spiral);
            }
            Attack pick;
            if (WaveLesson.Due) pick = opening.Count > 0 ? opening.Dequeue() : Attack.Leap;
            else
            {
                pick = last.HasValue ? bag[Random.Range(0, bag.Count)] : phase == 0 ? Attack.Leap : phase == 1 ? Attack.Geysers : Attack.Spiral;
                if (pick == last) pick = bag.Find(b => b != last);
            }
            bag.Remove(pick);
            last = pick;

            float rest = tiredTime[phase];
            switch (pick)
            {
                case Attack.Leap:
                    for (int i = 0; i <= phase; i++) yield return Leap(null, phase == 2 || i == phase);
                    break;
                case Attack.Volley: yield return Volley(); break;
                case Attack.Rush:
                    for (int i = 0; i <= phase; i++) yield return Rush(i == 0);
                    break;
                case Attack.Swallow:
                    yield return Swallow();
                    if (!swallowed) rest += 1f; // he choked on nothing
                    break;
                case Attack.Geysers: yield return Geysers(); break;
                case Attack.Spiral: yield return Spiral(); break;
            }
            Loop(Tired, 4f);
            yield return new WaitForSeconds(rest);
            // The attacks were faster than the lines: he stays tired, the wave waits.
            while (WaveLesson.Due && opening.Count == 0 && !lesson.Remembered) yield return null;
        }
    }

    IEnumerator Roar()
    {
        Show(Pose.Spit);
        Sfx.Play(Sound.BossRoar);
        CameraFollow.Shake(0.22f, 1.3f);
        fx.Flash(Chest, Red, 9f, 2.2f, 1.2f);
        for (float t = 0f, next = 0f; t < 1.2f; t += Time.deltaTime)
        {
            body.transform.localPosition = Shiver(t);
            if (t >= next) // stones fall from the ceiling
            {
                next += 0.05f;
                fx.Burst(Somewhere(0.5f), 3, new Vector2(0.5f, 0.3f), 1.1f, BossFx.Stone);
                fx.Sparks(MouthNow, 5, 9f, 0.6f, BossFx.Embers);
            }
            yield return null;
        }
        body.transform.localPosition = Vector3.zero;
    }

    // Everything on the floor goes, he leaps to the middle and roars; then the room floods, except where it is pale blue.
    IEnumerator NextPhase()
    {
        foreach (var p in pools) p.time = Mathf.Min(p.time, p.age + 0.4f);
        yield return Leap(new Vector2(room.floor.center.x, room.floor.center.y - 0.8f), false);
        yield return Roar();
        if (phase == 1) Split();
        for (int i = 0; i < (phase == 1 ? 1 : 3); i++) yield return Flood(i);
        Loop(Tired, 4f);
        yield return new WaitForSeconds(tiredTime[phase]);
    }

    // ------------------------------------------------------------ leap: a real arc, seen all the way

    IEnumerator Leap(Vector2? spot, bool wave)
    {
        float crouch = leapCrouch[phase], air = leapAir[phase];
        Show(Pose.Squash);
        Sfx.Play(Sound.BossWarn);
        bool teaches = wave && WaveLesson.Due;
        float off = transform.position.x - HeroFeet.x;
        lessonSide = Mathf.Abs(off) > 1f ? Mathf.Sign(off) : HeroFeet.x < room.floor.center.x ? 1f : -1f; // now, or it would jump from side to side
        Vector2 target = spot ?? LeapSpot(teaches);
        var ring = Zone(DangerZone.Shape.Oval, target, LeapSize);
        for (float t = 0f; t < crouch; t += Time.deltaTime)
        {
            if (!spot.HasValue) target = LeapSpot(teaches); // it follows him until the jump
            ring.at = target;
            ring.fill = 0.25f * t / crouch;
            body.transform.localPosition = Shiver(t);
            yield return null;
        }

        Vector2 start = transform.position;
        float dx = target.x - start.x, high = 2.6f + 0.13f * Vector2.Distance(start, target), nextGhost = 0f;
        bool? mirror = Mathf.Abs(dx) > 0.4f ? dx < 0f : null;
        Sfx.Play(Sound.BossJump);
        Show(Pose.Rise, mirror);
        solid.enabled = false;
        fx.Burst(start, 26, new Vector2(2.6f, 1.4f), 1.3f, BossFx.Acid, new Vector2(1.6f, 0.4f));
        CameraFollow.Shake(0.08f, 0.2f);
        for (float t = 0f; t < air; t += Time.deltaTime)
        {
            float p = t / air;
            MoveTo(Vector2.Lerp(start, target, Mathf.SmoothStep(0f, 1f, p)));
            // Up quickly, a moment of hanging, then down hard.
            float up = p < 0.62f ? Mathf.Sin(p / 0.62f * Mathf.PI / 2f) : 1f - Mathf.Pow((p - 0.62f) / 0.38f, 2f);
            if (p > 0.55f && loop[0] == Pose.Rise) Show(Pose.Fall, mirror);
            body.transform.localPosition = Snap(Vector2.up * (high * up));
            shadow.transform.localScale = Vector3.one * (1f - 0.45f * up);
            ring.fill = 0.25f + 0.75f * p;
            if (t >= nextGhost)
            {
                nextGhost += 0.045f;
                fx.Leave(body, unlit, p < 0.62f ? new Color(0.3f, 0.75f, 0.65f, 0.28f) : new Color(1f, 0.4f, 0.25f, 0.4f), 0.22f);
            }
            yield return null;
        }
        Destroy(ring.gameObject);

        solid.enabled = true;
        MoveTo(target);
        body.transform.localPosition = Vector3.zero;
        shadow.transform.localScale = Vector3.one;
        Show(Pose.Land, mirror);
        punch = 1f;
        Slam(target, LeapSize, 0.34f);
        if (InOval(HeroFeet, target, LeapSize)) Hurt(leapDamage, HeroFeet - target);
        if (wave)
        {
            // He stays down and trembles: it is coming.
            for (float t = 0f; t < waveWait; t += Time.deltaTime)
            {
                body.transform.localPosition = Shiver(t);
                yield return null;
            }
            body.transform.localPosition = Vector3.zero;
            // Not after the fight is over.
            if (!health.IsDead && Player.Instance != null && !Player.Instance.Health.IsDead && !RespawnManager.IsDying) SendWave(target, teaches);
        }
        yield return new WaitForSeconds(0.22f);
    }

    /// <summary>Something very heavy hit the floor.</summary>
    void Slam(Vector2 at, Vector2 size, float shake)
    {
        Sfx.Play(Sound.BossLand);
        CameraFollow.Shake(shake, 0.45f);
        if (PlayerStats.Instance != null) PlayerStats.Instance.Freeze(0.045f);
        fx.Flash(at, Red, 7f, 3f, 0.35f);
        fx.Burst(at, 60, size * 1.5f, 2.6f, BossFx.Acid, size * 0.5f);
        fx.Burst(at, 34, size * 1.9f, 1.8f, BossFx.Stone, size * 0.7f);
        fx.Sparks(at, 26, 9f, 0.45f, BossFx.Embers);
        StartCoroutine(Crack(at, size * 1.15f));
    }

    IEnumerator Crack(Vector2 at, Vector2 size)
    {
        var crack = Zone(DangerZone.Shape.Crack, at, size, -52);
        const float time = 3f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            crack.fill = t / time;
            crack.alpha = Mathf.Clamp01((time - t) / 0.8f);
            yield return null;
        }
        Destroy(crack.gameObject);
    }

    // It runs over the whole floor. He dashes through it: the band is thin.
    // teaches: from here on he can do nothing until the lesson stops it before him.
    void SendWave(Vector2 from, bool teaches)
    {
        float reach = LeapSize.x * 0.6f;
        if (teaches)
        {
            lesson.TakeControl();
            // He ran towards the landing: smaller, or it would begin behind him and could teach nothing.
            Vector2 to = HeroFeet - from;
            reach = Mathf.Clamp(new Vector2(to.x, to.y / Flat).magnitude - LessonNear, 0f, reach);
        }
        var zone = Zone(DangerZone.Shape.Wave, from, new Vector2(reach, reach * Flat), -48);
        zone.band = WaveBand;
        waves.Add(new Wave { zone = zone, reach = reach });
    }

    // On the hero, but the body must land inside the room. Away from him: so far that he sees the wave coming (WaveLesson).
    Vector2 LeapSpot(bool away)
    {
        Vector2 to = HeroFeet;
        if (away)
        {
            // More beside him than above or below, so the camera sees both; or the nearest direction where the room is long enough.
            float up = Mathf.Clamp(transform.position.y - to.y, -LessonLeap / 2f, LessonLeap / 2f);
            Vector2 side = new Vector2(lessonSide * Mathf.Sqrt(LessonLeap * LessonLeap - up * up), up) / LessonLeap;
            for (int turn = 0; turn <= 180; turn += 5)
                foreach (int way in new[] { turn, -turn })
                {
                    Vector2 at = to + (Vector2)(Quaternion.Euler(0f, 0f, way) * side) * LessonLeap;
                    if (at.x > room.floor.xMin + HalfWidth && at.x < room.floor.xMax - HalfWidth && at.y > room.floor.yMin + 1f && at.y < room.floor.yMax - 1.6f) return at;
                }
        }
        return new Vector2(Mathf.Clamp(to.x, room.floor.xMin + HalfWidth, room.floor.xMax - HalfWidth),
                           Mathf.Clamp(to.y, room.floor.yMin + 1f, room.floor.yMax - 1.6f));
    }

    // ------------------------------------------------------------ volley: acid rains, and stays

    IEnumerator Volley()
    {
        Show(Pose.Puff);
        Sfx.Play(Sound.BossWarn);
        yield return Shake(0.6f);

        int count = globs[phase];
        for (int i = 0; i < count; i++)
        {
            Show(i % 2 == 0 ? Pose.Spit : Pose.Puff);
            Sfx.Play(Sound.BossSpit, 0.8f);
            // Every third one right on him, so he has to keep moving; the others around him.
            Vector2 to = HeroFeet;
            if (i % 3 != 0) to += Vector2.Scale(Random.insideUnitCircle.normalized, new Vector2(1f, Flat)) * Random.Range(2.1f, 4.2f);
            StartCoroutine(Glob(Inside(to, GlobSize)));
            yield return new WaitForSeconds(0.17f);
        }
        Loop(Idle, 6f);
        yield return new WaitForSeconds(globFlight + 0.1f);
    }

    IEnumerator Glob(Vector2 to)
    {
        Vector2 from = MouthNow;
        var ring = Zone(DangerZone.Shape.Oval, to, GlobSize);
        var drop = OnFloor("Blob", blob[0], 150);
        drop.sortingLayerName = "Players";
        drop.transform.localScale = Vector3.one * 1.5f;
        float high = 3.2f, nextGhost = 0f;
        for (float t = 0f; t < globFlight; t += Time.deltaTime)
        {
            float p = t / globFlight;
            ring.fill = p;
            drop.transform.position = Snap(Vector2.Lerp(from, to, p) + Vector2.up * (high * 4f * p * (1f - p)));
            drop.sprite = blob[(int)(t * 14f) % blob.Length];
            // Its tail behind it, in steps of 45 degrees so the pixels stay clean.
            Vector2 way = to - from + Vector2.up * (high * 4f * (1f - 2f * p));
            drop.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Round(Mathf.Atan2(-way.y, -way.x) * Mathf.Rad2Deg / 45f) * 45f);
            if (t >= nextGhost) { nextGhost += 0.05f; fx.Leave(drop, unlit, new Color(0.6f, 1f, 0.4f, 0.35f), 0.2f); }
            yield return null;
        }
        Destroy(ring.gameObject);
        Destroy(drop.gameObject);
        Sfx.Play(Sound.Splat);
        fx.Play(acidSplash, to, 0.42f, -2);
        fx.Burst(to, 16, new Vector2(1.5f, 0.9f), 1.5f, BossFx.Acid);
        fx.Flash(to, Green, 3f, 1.4f, 0.3f);
        if (InOval(HeroFeet, to, GlobSize)) Hurt(globDamage, HeroFeet - to, 0.4f);
        AddPool(to, poolTime);
    }

    void AddPool(Vector2 at, float time)
    {
        if (pools.Count >= MostPools) { var oldest = pools[0]; oldest.time = Mathf.Min(oldest.time, oldest.age + 0.4f); }
        var zone = Zone(DangerZone.Shape.Pool, at, PoolSize, -51);
        zone.fill = 0.05f;
        pools.Add(new Pool { zone = zone, time = time });
    }

    // ------------------------------------------------------------ rush: wall to wall, back again in later phases

    IEnumerator Rush(bool first)
    {
        Rect floor = room.floor;
        float left = floor.xMin + HalfWidth, right = floor.xMax - HalfWidth;
        float dx = HeroFeet.x - transform.position.x;
        // Towards the hero; if the hero is above or below it, the long way.
        bool toRight = Mathf.Abs(dx) > 1.5f ? dx > 0f : transform.position.x < floor.center.x;

        // Line up with the hero's row.
        Show(Pose.Aim, !toRight);
        Sfx.Play(Sound.BossWarn);
        for (float t = 0f; t < (first ? 1.1f : 0.5f); t += Time.deltaTime)
        {
            float row = Mathf.Clamp(HeroFeet.y - LaneMiddle, floor.yMin + LaneHalf - LaneMiddle, floor.yMax - LaneHalf - LaneMiddle);
            Vector2 at = transform.position;
            at.y = Mathf.MoveTowards(at.y, row, (first ? 6f : 11f) * Time.deltaTime);
            MoveTo(at);
            if (t > (first ? 0.3f : 0.1f) && Mathf.Abs(at.y - row) < 0.05f) break;
            yield return null;
        }

        // The lane runs from the boss to the wall and fills up.
        Vector2 start = transform.position;
        float middle = start.y + LaneMiddle, wall = toRight ? floor.xMax : floor.xMin;
        var lane = Zone(DangerZone.Shape.Lane, new Vector2(start.x, middle), new Vector2(Mathf.Abs(wall - start.x), LaneHalf));
        lane.way = toRight ? Vector2.right : Vector2.left;
        for (float t = 0f; t < rushLock[phase]; t += Time.deltaTime)
        {
            lane.fill = t / rushLock[phase];
            body.transform.localPosition = Shiver(t);
            yield return null;
        }
        body.transform.localPosition = Vector3.zero;
        lane.fill = 1f;

        Sfx.Play(Sound.BossRush);
        solid.isTrigger = true; // it may not shove someone who stepped out of the lane
        Loop(Rushing, 14f, !toRight);
        float end = toRight ? right : left, nextGhost = 0f, nextPool = 1.2f, gone = 0f;
        bool hit = false;
        for (float x = start.x; !Mathf.Approximately(x, end);)
        {
            float step = Mathf.Min(rushSpeed[phase] * Time.deltaTime, Mathf.Abs(end - x));
            x = Mathf.MoveTowards(x, end, step);
            gone += step;
            MoveTo(new Vector2(x, start.y));
            if (gone >= nextGhost) { nextGhost += 0.55f; fx.Leave(body, unlit, new Color(1f, 0.4f, 0.25f, 0.4f), 0.2f); }
            fx.Burst(new Vector2(x + (toRight ? -1.2f : 1.2f), start.y + 0.2f), 3, new Vector2(1.2f, 0.8f), 1.2f, BossFx.Acid, new Vector2(0.4f, 0.5f));
            if (phase > 0 && gone >= nextPool) { nextPool += 2.4f; AddPool(new Vector2(x, middle), 3.5f); }
            Vector2 feet = HeroFeet;
            bool ahead = toRight ? feet.x > start.x : feet.x < start.x; // only where the lane was drawn
            // At the wall the body's front reaches it.
            if (!hit && ahead && Mathf.Abs(feet.y - middle) < LaneHalf && Mathf.Abs(feet.x - x) < RushReach + (x == end ? 0.4f : 0f))
                hit = Hurt(rushDamage, new Vector2(toRight ? 0.5f : -0.5f, feet.y >= middle ? 1f : -1f));
            yield return null;
        }
        Destroy(lane.gameObject);

        Sfx.Stop(Sound.BossRush);
        solid.isTrigger = false;
        Show(Pose.Land, !toRight);
        punch = 0.8f;
        var crash = new Vector2(end + (toRight ? 1.5f : -1.5f), middle);
        Slam(crash, new Vector2(1.2f, 1f), 0.26f);
        yield return new WaitForSeconds(0.2f);
    }

    // ------------------------------------------------------------ swallow: he breathes in, then bites

    bool swallowed;

    IEnumerator Swallow()
    {
        swallowed = false;
        Show(Pose.Puff);
        Sfx.Play(Sound.BossWarn);
        yield return Shake(0.45f);

        Show(Pose.Spit);
        Sfx.Play(Sound.BossInhale);
        Vector2 middle = (Vector2)transform.position + Vector2.up * 0.3f;
        var ring = Zone(DangerZone.Shape.Pull, middle, BiteSize);
        for (float t = 0f, next = 0f; t < inhaleTime; t += Time.deltaTime)
        {
            float p = t / inhaleTime;
            ring.fill = p;
            FaceHero();
            body.transform.localPosition = Shiver(t);
            Vector2 way = middle - HeroFeet;
            Pull(way.magnitude < 0.6f ? Vector2.zero : way.normalized * Mathf.Lerp(inhalePull * 0.4f, inhalePull, p));
            if (t >= next)
            {
                next += 0.03f;
                fx.Sucked(Somewhere(0f), MouthNow, Mathf.Lerp(7f, 15f, p), Random.value < 0.3f ? BossFx.Embers : BossFx.Acid);
            }
            yield return null;
        }
        Pull(Vector2.zero);
        Destroy(ring.gameObject);
        Sfx.Stop(Sound.BossInhale);
        Sfx.Play(Sound.BossChomp);
        body.transform.localPosition = Vector3.zero;
        Show(Pose.Squash);
        punch = 1f;
        CameraFollow.Shake(0.3f, 0.35f);
        fx.Flash(Chest, Red, 7f, 3f, 0.3f);
        fx.Burst(middle, 50, BiteSize * 1.2f, 1.8f, BossFx.Acid, BiteSize * 0.5f);
        fx.Sparks(MouthNow, 30, 10f, 0.4f, BossFx.Embers);
        if (InOval(HeroFeet, middle, BiteSize))
        {
            float before = Player.Instance.Health.CurrentHealth;
            Hurt(biteDamage, HeroFeet - middle, 1.4f);
            swallowed = Player.Instance.Health.CurrentHealth < before;
            if (swallowed) health.Heal(health.maxHealth * biteHeal);
        }
        yield return new WaitForSeconds(0.35f);
        if (phase > 0) // and out again, all around him
        {
            Show(Pose.Spit);
            Sfx.Play(Sound.BossSpit);
            int count = phase == 1 ? 14 : 20;
            for (int i = 0; i < count; i++) Shoot(360f * i / count);
            yield return new WaitForSeconds(0.4f);
        }
    }

    void Pull(Vector2 way)
    {
        if (Player.Instance != null && Player.Instance.Movement != null) Player.Instance.Movement.Pull = way;
    }

    // ------------------------------------------------------------ geysers: rows of them, from him past the hero

    IEnumerator Geysers()
    {
        Show(Pose.Squash);
        Sfx.Play(Sound.BossWarn);
        yield return Shake(0.5f);
        for (int round = 0; round < phase; round++)
        {
            Show(Pose.Land);
            punch = 0.6f;
            Sfx.Play(Sound.BossLand, 0.7f);
            CameraFollow.Shake(0.12f, 0.25f);
            Vector2 from = (Vector2)transform.position + Vector2.up * 0.3f, to = HeroFeet - from;
            float middle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            int side = phase == 1 ? 1 : 2;
            for (int row = -side; row <= side; row++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, middle + row * 27f) * Vector2.right;
                for (int i = 0; i < 10; i++)
                {
                    Vector2 at = from + way * (2.4f + i * 1.75f);
                    if (!room.floor.Contains(at)) break;
                    StartCoroutine(Geyser(at, i * 0.07f));
                }
            }
            yield return new WaitForSeconds(0.75f);
            Show(Pose.Squash);
        }
        yield return new WaitForSeconds(geyserWarning);
    }

    IEnumerator Geyser(Vector2 at, float wait)
    {
        yield return new WaitForSeconds(wait);
        var ring = Zone(DangerZone.Shape.Oval, at, GeyserSize);
        for (float t = 0f; t < geyserWarning; t += Time.deltaTime)
        {
            ring.fill = t / geyserWarning;
            yield return null;
        }
        Destroy(ring.gameObject);
        Sfx.Play(Sound.BossGeyser);
        CameraFollow.Shake(0.07f, 0.15f);
        fx.Play(geyser, at, 0.6f, 100);
        fx.Burst(at, 18, new Vector2(1.4f, 0.8f), 4.4f, BossFx.Acid, GeyserSize * 0.4f);
        fx.Flash(at, Green, 3.2f, 1.8f, 0.3f);
        if (InOval(HeroFeet, at, GeyserSize)) Hurt(geyserDamage, HeroFeet - at, 0.5f);
    }

    // ------------------------------------------------------------ spiral: drops in turning arms, he walks between them

    IEnumerator Spiral()
    {
        Show(Pose.Puff);
        Sfx.Play(Sound.BossRoar, 0.7f);
        yield return Shake(0.7f);
        float angle = Random.Range(0f, 360f), turn = Random.value < 0.5f ? 13f : -13f;
        const int times = 30, arms = 3;
        for (int i = 0; i < times; i++)
        {
            if (i == times / 2) turn = -turn;
            Show(i % 2 == 0 ? Pose.Spit : Pose.Puff);
            if (i % 2 == 0) Sfx.Play(Sound.BossSpit, 0.5f);
            for (int a = 0; a < arms; a++) Shoot(angle + a * 360f / arms);
            angle += turn;
            yield return new WaitForSeconds(0.16f);
        }
        Loop(Idle, 6f);
        yield return new WaitForSeconds(0.6f);
    }

    void Shoot(float angle)
    {
        Vector2 way = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
        Vector2 at = (Vector2)transform.position + Vector2.up * 0.4f + way * 1.3f;
        var zone = Zone(DangerZone.Shape.Oval, at, OrbSize);
        zone.fill = 0.7f;
        var drop = OnFloor("Orb", blob[0], 140);
        drop.sortingLayerName = "Players";
        drop.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Round((angle + 180f) / 45f) * 45f);
        orbs.Add(new Orb { zone = zone, drop = drop, at = at, speed = way * orbSpeed });
    }

    // ------------------------------------------------------------ flood: the whole room, except the pale blue places

    IEnumerator Flood(int turn)
    {
        float time = floodTime[Mathf.Min(turn, floodTime.Length - 1)];
        Show(Pose.Puff);
        Sfx.Play(Sound.BossWarn);
        var safe = SafePlaces(turn == 0 ? 3 : 2, 4.2f * (time - 0.6f));
        var zone = Zone(DangerZone.Shape.Room, room.floor.center, room.floor.size / 2f, -49);
        zone.safe = safe;
        for (float t = 0f, next = 0f; t < time; t += Time.deltaTime)
        {
            zone.fill = t / time;
            body.transform.localPosition = Shiver(t);
            if (t >= next) { next += 0.04f; fx.Burst(Somewhere(0f), 2, new Vector2(0.2f, 0.1f), 0.5f + t / time, BossFx.Acid); }
            yield return null;
        }
        body.transform.localPosition = Vector3.zero;
        Destroy(zone.gameObject);
        Show(Pose.Land);
        punch = 1f;
        Sfx.Play(Sound.BossBurst);
        CameraFollow.Shake(0.42f, 0.55f);
        fx.Flash(room.floor.center, Green, 14f, 3.2f, 0.55f);
        for (int i = 0; i < 90; i++)
        {
            Vector2 at = Somewhere(0f);
            if (!InAny(at, safe)) fx.Burst(at, 5, new Vector2(0.5f, 0.3f), 3f, BossFx.Acid);
        }
        if (!InAny(HeroFeet, safe)) Hurt(floodDamage, HeroFeet - (Vector2)transform.position);
        yield return new WaitForSeconds(0.45f);
    }

    // The first one is near enough to run to. None lies under him, none on another.
    Vector4[] SafePlaces(int count, float reach)
    {
        var found = new List<Vector4>();
        Vector2 hero = HeroFeet;
        for (int tries = 0; tries < 400 && found.Count < count; tries++)
        {
            Vector2 at = Inside(Somewhere(0f), SafeSize);
            float far = Vector2.Distance(at, hero);
            if (found.Count == 0 && (far > reach || (far < 2.2f && tries < 300))) continue;
            if (InOval(at, transform.position, new Vector2(4f, 2.8f)) || found.Exists(f => Vector2.Distance(at, new Vector2(f.x, f.y)) < 4.5f)) continue;
            found.Add(new Vector4(at.x, at.y, SafeSize.x, SafeSize.y));
        }
        if (found.Count == 0) found.Add((Vector4)Inside(hero, SafeSize) + new Vector4(0f, 0f, SafeSize.x, SafeSize.y)); // never without a way out
        return found.ToArray();
    }

    static bool InAny(Vector2 at, Vector4[] ovals)
    {
        foreach (var o in ovals) if (InOval(at, new Vector2(o.x, o.y), new Vector2(o.z, o.w))) return true;
        return false;
    }

    // ------------------------------------------------------------ small slimes

    void Split()
    {
        Sfx.Play(Sound.BossSplit);
        fx.Burst(transform.position, 40, new Vector2(3.5f, 1.4f), 2f, BossFx.Acid);
        foreach (float side in new[] { -2.8f, 2.8f })
        {
            Vector2 at = Inside((Vector2)transform.position + new Vector2(side, -0.4f), Vector2.one * 0.7f);
            var small = Instantiate(smallSlime, at, Quaternion.identity, things);
            small.name = "slime";
        }
    }

    // ------------------------------------------------------------ what goes on by itself: waves, pools, orbs

    void Hazards()
    {
        float dt = Time.deltaTime;
        Vector2 feet = HeroFeet;

        if (WaveLesson.CanBegin)
            foreach (Wave w in waves)
            {
                Vector2 to = feet - w.zone.at;
                float gap = new Vector2(to.x, to.y / Flat).magnitude - w.reach; // below 0 he is inside the ring
                if (w.hit || gap < -WaveBand || gap > Mathf.Max(LessonNear, WaveBand + 2f * waveSpeed * dt)) continue;
                lesson.Begin(transform, w.zone.at, unlit, () => w.hit = true);
                return;
            }

        for (int i = waves.Count - 1; i >= 0; i--)
        {
            Wave w = waves[i];
            float before = w.reach;
            w.reach += waveSpeed * dt;
            w.zone.size = new Vector2(w.reach, w.reach * Flat);
            Vector2 to = feet - w.zone.at;
            float far = new Vector2(to.x, to.y / Flat).magnitude;
            if (!w.hit && far > before - WaveBand && far < w.reach + WaveBand) w.hit = Hurt(waveDamage, to, 0.6f);
            if (w.reach < 20f) continue;
            Destroy(w.zone.gameObject);
            waves.RemoveAt(i);
        }

        bool burns = false;
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            Pool p = pools[i];
            p.age += dt;
            float left = p.time - p.age;
            p.zone.fill = Mathf.Min(Mathf.Lerp(0.3f, 1f, p.age / 0.3f), Mathf.Max(0.05f, left / 0.6f));
            p.zone.alpha = Mathf.Clamp01(left / 0.4f);
            if (p.age > 0.3f && left > 0.4f && InOval(feet, p.zone.at, PoolSize * 0.88f)) burns = true;
            if (left > 0f) continue;
            Destroy(p.zone.gameObject);
            pools.RemoveAt(i);
        }
        if (burns && Time.time >= nextTick && Player.Instance != null)
        {
            nextTick = Time.time + poolTick;
            Player.Instance.Health.TakeDamage(poolDamage, null, name);
            fx.Burst(feet, 6, new Vector2(0.6f, 0.3f), 0.9f, BossFx.Acid);
        }

        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            Orb o = orbs[i];
            o.at += o.speed * dt;
            o.zone.at = o.at;
            o.drop.transform.position = Snap(o.at + Vector2.up * 0.3f);
            o.drop.sprite = blob[(int)(Time.time * 12f + i) % blob.Length];
            bool hit = InOval(feet, o.at, OrbSize) && Hurt(orbDamage, o.speed, 0.35f);
            if (!hit && room.floor.Contains(o.at)) continue;
            fx.Burst(o.at, 5, new Vector2(0.7f, 0.4f), 0.8f, BossFx.Acid);
            Destroy(o.zone.gameObject);
            Destroy(o.drop.gameObject);
            orbs.RemoveAt(i);
        }

        // In his last phase he runs over.
        if (phase == 2 && Time.time >= nextDrip)
        {
            nextDrip = Time.time + 0.06f;
            fx.Burst((Vector2)body.transform.position + new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(0.4f, 2.2f)), 1, new Vector2(0.8f, 0.3f), 1f, BossFx.Embers);
        }
    }

    // ------------------------------------------------------------ helpers

    // By the life he has left.
    int PhaseNow => health.CurrentHealth <= health.maxHealth * lastPhase ? 2 : health.CurrentHealth <= health.maxHealth * secondPhase ? 1 : 0;

    Vector2 Chest => (Vector2)transform.position + Vector2.up;
    Vector2 MouthNow => (Vector2)body.transform.position + new Vector2(body.flipX ? -Mouth.x : Mouth.x, Mouth.y);

    Vector2 Somewhere(float rim) => new(Random.Range(room.floor.xMin + rim, room.floor.xMax - rim), Random.Range(room.floor.yMin + rim, room.floor.yMax - rim));

    // Still fully on the floor.
    Vector2 Inside(Vector2 at, Vector2 half) => new(Mathf.Clamp(at.x, room.floor.xMin + half.x, room.floor.xMax - half.x),
                                                    Mathf.Clamp(at.y, room.floor.yMin + half.y, room.floor.yMax - half.y));

    static Vector3 Shiver(float t) => Vector3.right * ((Mathf.Repeat(t, 0.08f) < 0.04f ? 1f : -1f) / 32f);

    IEnumerator Shake(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            body.transform.localPosition = Shiver(t);
            yield return null;
        }
        body.transform.localPosition = Vector3.zero;
    }

    DangerZone Zone(DangerZone.Shape shape, Vector2 at, Vector2 size, int order = -50)
    {
        var zone = DangerZone.Make(things, danger, shape, at, size, order);
        zone.floor = room.floor;
        return zone;
    }

    static Vector2 HeroFeet => Player.Instance != null ? (Vector2)Player.Instance.transform.position + Feet : Vector2.zero;

    static bool InOval(Vector2 point, Vector2 middle, Vector2 radius) => ((point - middle) / radius).sqrMagnitude <= 1f;

    /// <summary>False if it went past the hero (i-frames), so it may still hit. Dodged by luck = the attack is over.</summary>
    bool Hurt(float damage, Vector2 push, float force = 1f)
    {
        var hero = Player.Instance;
        if (hero == null || !hero.Health.TakeDamage(damage, transform.position, name)) return hero != null && hero.Health.Dodged;
        hero.Health.MakeInvulnerable(mercy);
        if (push.sqrMagnitude < 0.01f) push = Vector2.down;
        if (hero.Movement != null) hero.Movement.ApplyKnockback(push.normalized * (knockback * force));
        return true;
    }

    // The body follows the physics object; the shadow lies outside it, so a hit doesn't make it flash too.
    void MoveTo(Vector2 at)
    {
        rb.position = at;
        transform.position = at;
        LetHimPass();
    }

    // His body may never push the hero: between him and a wall there is no room, and physics would push the hero through the wall.
    // So every move makes it passable for the hero, and it is solid again once the hero is clear of it.
    bool passable;

    public override void LetHimPass() => Passable(true);

    void Passable(bool on)
    {
        if (Player.Instance == null || !Player.Instance.TryGetComponent(out Collider2D hero)) return;
        passable = on;
        Physics2D.IgnoreCollision(solid, hero, on);
    }

    void FixedUpdate()
    {
        if (!passable || Player.Instance == null || !Player.Instance.TryGetComponent(out Collider2D hero)) return;
        var gap = Physics2D.Distance(solid, hero); // not valid in the air, where he has no body
        Passable(!gap.isValid || gap.distance < 0f);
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
        // Squashed for a moment by a landing or a bite.
        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
        body.transform.localScale = new Vector3(1f + 0.16f * punch, 1f - 0.16f * punch, 1f);
        Hazards();
    }
}
