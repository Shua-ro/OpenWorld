using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The boss of the E Rank dungeon (card 72): weak on purpose, clearly below Old Gulper. He keeps away and raises skeletons: first a
/// wall of them that fills two thirds of the room and stands guard around him, then three hunters at a time, and after ten of those the holes in the
/// wall fill again. The wall is many but frail and hits for half. Enough hits while he chants for three and it fails. Grave fire comes in three marked ovals, bone hands along a marked line. Hurt enough, he fades to another place in the
/// room and stands there tired: the time to hit him. At half life one giant rises, once. Nothing of his kills at once.
/// Only the hero's feet count, against exactly the shape that was drawn. The raised skeletons are the usual ones, without EXP or loot.
/// BossRoom makes him, wakes him and cleans up after him. NecromancerBuilder builds the prefab; life and loot are in necromancer.asset.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Necromancer : Boss
{
    // Same order as the art (Art/Enemy/Boss/Necromancer.png, made by Tools/Redesign/Necromancer/sheet.py). Drawn facing left.
    static readonly int[] Idle = { 0, 1 }, Walk = { 2, 3, 4, 3 }, ChantStart = { 5 }, Chant = { 6, 7 }, Point = { 8 }, Slam = { 9 }, Tired = { 10, 11 }, HurtPose = { 12 };
    static readonly int[] Dying = { 12, 13, 14, 15 };
    const int BonesFrom = 24; // in a skeleton's sheet: three pictures of falling apart. Backwards they are the rising

    [Header("Life")]
    [Tooltip("The share of his life where the giant rises and the hands come twice.")]
    public float secondPhase = 0.5f;
    [Header("Raising the dead")]
    public float chantTime = 2.2f;
    [Tooltip("So much damage while he chants and it fails.")]
    public float chantBreaks = 1000f;
    [Tooltip("The wall he opens with stands on this share of the places in the room: 0.92 covers about three quarters of the floor. It can't be broken off.")]
    [Range(0f, 1f)] public float wallCovers = 0.92f;
    [Tooltip("Tiles between two of the wall.")]
    public float wallApart = 1.3f;
    [Tooltip("They strike when the hero is this near, and hit for this share of the usual damage.")]
    public float wallGuards = 2.6f, wallDamage = 0.5f;
    [Tooltip("What he raises is frail: this share of the life and damage of the skeletons in the dungeon.")]
    public float raisedLife = 0.25f, raisedDamage = 0.4f;
    [Tooltip("One in so many of the wall is an archer.")]
    public int wallArcherEvery = 14;
    [Tooltip("Never more than this many standing, for the frame rate.")]
    public int mostStanding = 100;
    [Tooltip("After so many groups of three that came up, the wall is filled again.")]
    public int groupsToHorde = 10;
    [Header("Grave fire")]
    public float fireDamage = 75f;
    public float fireWarning = 0.9f, fireEvery = 0.45f;
    public int fires = 3;
    [Header("Bone hands")]
    public float handsDamage = 100f;
    public float handsWarning = 0.9f, handsAgain = 0.75f, handsLength = 9f;
    [Header("In between")]
    [Tooltip("So much damage since the last time and he fades away after his attack.")]
    public float fadesAfter = 1800f;
    public float tiredTime = 4f, walkTime = 1.1f, walkSpeed = 1.6f, wakeTime = 0.8f, knockback = 5f;
    [Tooltip("After a hit nothing hurts the hero for this long, so two things at once never count double.")] public float mercy = 0.35f;

    [Header("Set by the builder")]
    public SpriteRenderer body;
    public Collider2D solid;
    public Sprite[] frames = new Sprite[0], fire = new Sprite[0], hands = new Sprite[0];
    public GameObject warrior, archer, giant;
    public Material danger, unlit, glow;

    static readonly Vector2 FireSize = new(0.7f, 0.45f);
    const float LaneHalf = 0.55f, HandsApart = 1.1f, HandsEvery = 0.07f, LaneStarts = 0.7f;
    const float HeroFeetDown = 0.65625f, SkeletonFeetDown = 0.65625f, RiseFrame = 0.14f, FadeTime = 0.35f, KeepAway = 4f, Rim = 1.2f;

    enum Attack { Fire, Hands }

    BossRoom room;
    Transform things;
    Rigidbody2D rb;
    Health health;
    BossFx fx;
    int[] loop = Idle;
    float loopSpeed = 1.6f, loopAge, hurtSince, hurtInChant;
    bool giantCame, cameUp;
    readonly List<GameObject> raised = new();
    readonly Dictionary<(GameObject, bool), EnemyData> poor = new(); // the skeletons' numbers without EXP and loot

    public override float[] Marks => new[] { secondPhase };

    public override void Setup(BossRoom owner, Transform thingsParent, bool firstTime, float life = 1f)
    {
        room = owner;
        things = thingsParent;
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        if (life < 1f) health.Restore(health.maxHealth * life);
        fx = BossFx.Make(things, unlit, glow);
        health.Damaged += OnDamaged;
        // The hero can walk through him: a body that moves by itself would push him through a wall.
        if (Player.Instance != null && Player.Instance.TryGetComponent(out Collider2D hero)) Physics2D.IgnoreCollision(solid, hero);
        Loop(Idle, 1.6f);
    }

    public override void Wake()
    {
        StopAllCoroutines();
        StartCoroutine(Fight());
    }

    void OnDestroy()
    {
        foreach (var data in poor.Values) Destroy(data);
    }

    void OnDamaged(float amount, Vector2? from)
    {
        hurtSince += amount;
        hurtInChant += amount;
        Vector2 middle = Feet + Vector2.up * 1.35f;
        fx.Burst(from.HasValue ? Vector2.MoveTowards(from.Value, middle, 0.8f) : middle, 4, new Vector2(1f, 0.8f), 1f, Bone);
    }

    // ------------------------------------------------------------ the fight

    IEnumerator Fight()
    {
        Loop(ChantStart, 1f);
        yield return new WaitForSeconds(wakeTime);

        // The wall, then in turn one attack and one group of three.
        yield return RaiseWall();
        int groups = 0;
        bool raises = false;
        Attack next = Random.value < 0.5f ? Attack.Fire : Attack.Hands;
        while (true)
        {
            if (!giantCame && health.CurrentHealth <= health.maxHealth * secondPhase)
            {
                giantCame = true;
                yield return Raise(new[] { giant }, false);
                yield return Rest(tiredTime);
                continue;
            }
            yield return StepBack();

            if (raises && groups >= groupsToHorde)
            {
                groups = 0;
                yield return RaiseWall();
            }
            else if (raises && Standing + 3 <= mostStanding)
            {
                yield return Raise(new[] { warrior, warrior, archer }, true);
                if (cameUp) groups++;
            }
            else if (next == Attack.Fire)
            {
                yield return GraveFire();
                next = Attack.Hands;
            }
            else
            {
                yield return BoneHands(handsWarning);
                if (giantCame) yield return BoneHands(handsAgain);
                next = Attack.Fire;
            }
            raises = !raises;
            if (hurtSince < fadesAfter) continue;
            yield return FadeAway();
            yield return Rest(tiredTime);
        }
    }

    int Standing
    {
        get
        {
            raised.RemoveAll(r => r == null);
            return raised.Count;
        }
    }

    // The places nearest to him first, until enough of the floor is covered. Places where one still stands, and those beside the hero, stay free.
    IEnumerator RaiseWall()
    {
        int free = mostStanding - Standing; // counted first: it also forgets the fallen
        Rect f = room.floor;
        int across = Mathf.Max(1, Mathf.FloorToInt((f.width - 1f) / wallApart)), up = Mathf.Max(1, Mathf.FloorToInt((f.height - 1f) / wallApart));
        var places = new List<Vector2>();
        for (int y = 0; y < up; y++)
            for (int x = 0; x < across; x++)
                places.Add(new Vector2(f.xMin + 0.5f + (x + 0.5f) * (f.width - 1f) / across, f.yMin + 0.5f + (y + 0.5f) * (f.height - 1f) / up) + Random.insideUnitCircle * 0.2f);
        var wall = places.OrderBy(p => (p - Feet).sqrMagnitude).Take(Mathf.CeilToInt(places.Count * wallCovers))
            .Where(p => (p - Feet).magnitude > 0.9f && (p - HeroFeet).magnitude > 1.8f && !raised.Any(r => ((Vector2)r.transform.position + Vector2.down * SkeletonFeetDown - p).magnitude < wallApart * 0.7f))
            .Take(Mathf.Max(0, free)).ToArray();
        if (wall.Length > 0) yield return Raise(wall.Select((_, i) => i % wallArcherEvery == wallArcherEvery - 1 ? archer : warrior).ToArray(), false, wall);
    }

    IEnumerator Rest(float seconds)
    {
        Loop(Tired, 2.5f);
        yield return new WaitForSeconds(seconds);
    }

    // A slow walk away from the hero, along the wall if there is one. Far enough away he stands.
    IEnumerator StepBack()
    {
        for (float t = 0f; t < walkTime; t += Time.fixedDeltaTime)
        {
            Vector2 away = Feet - HeroFeet;
            bool near = away.magnitude < KeepAway;
            Loop(near ? Walk : Idle, near ? 6f : 1.6f);
            FaceHero();
            if (near)
            {
                Vector2 to = Inside(Feet + (away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up) * (walkSpeed * Time.fixedDeltaTime), Rim);
                rb.MovePosition(to);
            }
            yield return new WaitForFixedUpdate();
        }
    }

    // ------------------------------------------------------------ raising the dead: cracks in the floor, then bones, then they stand

    IEnumerator Raise(GameObject[] kinds, bool canFail, Vector2[] wall = null)
    {
        FaceHero();
        Loop(ChantStart, 1f);
        Sfx.Play(Sound.BossWarn);
        yield return new WaitForSeconds(0.3f);

        Vector2[] spots = wall ?? Graves(kinds.Length);
        var cracks = spots.Select(s => Crack(s)).ToArray();
        hurtInChant = 0f;
        Loop(Chant, 5f);
        bool failed = false;
        for (float t = 0f, dust = 0f; t < chantTime && !failed; t += Time.deltaTime)
        {
            float done = t / chantTime;
            foreach (var c in cracks)
            {
                c.sprite = hands[done < 0.55f ? 4 : 0]; // the crack, then finger tips in it
                c.color = new Color(1f, 1f, 1f, Mathf.Clamp01(done * 5f));
            }
            if (t >= dust)
            {
                dust += 0.14f;
                for (int i = Random.Range(0, 1 + spots.Length / 8); i < spots.Length; i += 1 + spots.Length / 8) fx.Burst(spots[i], 1, new Vector2(0.5f, 0.25f), 0.8f, BossFx.Stone);
            }
            failed = canFail && hurtInChant >= chantBreaks;
            yield return null;
        }
        foreach (var c in cracks) Destroy(c.gameObject);
        cameUp = !failed;

        if (failed)
        {
            Loop(HurtPose, 1f);
            foreach (var s in spots) fx.Burst(s, 5, new Vector2(0.8f, 0.4f), 0.8f, BossFx.Stone);
            Sfx.Play(Sound.EnemyDeath);
            yield return new WaitForSeconds(0.35f);
            hurtSince = 0f; // he doesn't fade away right after: this is the reward
            yield return Rest(tiredTime);
            yield break;
        }
        Loop(ChantStart, 1f);
        Sfx.Play(Sound.Slam);
        CameraFollow.Shake(0.1f, 0.25f);
        for (int i = 0; i < kinds.Length; i++)
        {
            StartCoroutine(Rise(kinds[i], spots[i] + Vector2.up * SkeletonFeetDown, wall != null));
            if (i % 4 == 3) yield return null; // not all in one frame: they rise outwards from him
        }
        yield return new WaitForSeconds(RiseFrame * 3f + 0.2f);
    }

    IEnumerator Rise(GameObject kind, Vector2 at, bool guard)
    {
        var look = kind.GetComponent<SpriteRenderer>();
        Sprite[] sheet = kind.GetComponent<SkeletonFight>().frames;
        var up = new[] { sheet[BonesFrom + 2], sheet[BonesFrom + 1], sheet[BonesFrom] };
        SkeletonFx.Show("Rising", things, look, up, at, RiseFrame, 0f, 0.01f, SkeletonFeetDown);
        fx.Burst(at + Vector2.down * SkeletonFeetDown, guard ? 2 : 6, new Vector2(0.9f, 0.5f), 1f, BossFx.Stone);
        yield return new WaitForSeconds(RiseFrame * 3f);

        // Its numbers must be there before it wakes: Health takes its EXP from them then.
        var cradle = new GameObject("Cradle");
        cradle.SetActive(false);
        cradle.transform.SetParent(things, false);
        var one = Instantiate(kind, at, Quaternion.identity, cradle.transform);
        one.name = kind.GetComponent<SkeletonFight>().way == SkeletonFight.Way.Slam ? "Skeleton Giant" : kind == archer ? "Skeleton Archer" : "Skeleton Warrior"; // shown if it kills the hero
        one.GetComponent<Enemy>().data = Poor(kind, guard);
        if (guard && kind != archer) one.GetComponent<SkeletonFight>().guards = wallGuards;
        one.transform.SetParent(things, true);
        Destroy(cradle);
        raised.Add(one);
    }

    EnemyData Poor(GameObject kind, bool guard)
    {
        if (poor.TryGetValue((kind, guard), out var data)) return data;
        data = Instantiate(kind.GetComponent<Enemy>().data);
        data.exp = 0;
        data.dropsNothing = true;
        data.life *= raisedLife;
        data.touchDamage *= raisedDamage * (guard ? wallDamage : 1f);
        return poor[(kind, guard)] = data;
    }

    // Around the middle between him and the hero, apart from each other and never under the hero.
    Vector2[] Graves(int count)
    {
        var spots = new List<Vector2>();
        Vector2 middle = Vector2.Lerp(Feet, HeroFeet, 0.4f);
        for (int tries = 0; spots.Count < count && tries < 600; tries++)
        {
            Vector2 at = Inside(middle + Random.insideUnitCircle * (1.6f + count * 0.2f + tries * 0.02f), Rim);
            float apart = tries < 450 ? 1.4f : 0.7f;
            if ((at - HeroFeet).magnitude < 1.6f || (at - Feet).magnitude < 1f || spots.Any(s => (s - at).magnitude < apart)) continue;
            spots.Add(at);
        }
        while (spots.Count < count) spots.Add(Somewhere());
        return spots.ToArray();
    }

    SpriteRenderer Crack(Vector2 at)
    {
        var r = new GameObject("Grave").AddComponent<SpriteRenderer>();
        r.transform.SetParent(things, false);
        r.transform.position = at;
        r.sprite = hands[4];
        r.color = Color.clear;
        r.sharedMaterial = unlit;
        r.sortingOrder = -48; // on the floor
        return r;
    }

    // ------------------------------------------------------------ grave fire: ovals under him, one after another

    IEnumerator GraveFire()
    {
        FaceHero();
        Loop(Point, 1f);
        Sfx.Play(Sound.BossWarn);
        yield return new WaitForSeconds(0.25f);
        for (int i = 0; i < fires; i++)
        {
            StartCoroutine(OneFire(Inside(HeroFeet, 0.5f)));
            yield return new WaitForSeconds(fireEvery);
            FaceHero();
        }
        yield return new WaitForSeconds(fireWarning);
    }

    IEnumerator OneFire(Vector2 at)
    {
        var zone = Zone(DangerZone.Shape.Oval, at, FireSize);
        for (float t = 0f; t < fireWarning; t += Time.deltaTime)
        {
            zone.fill = t / fireWarning;
            yield return null;
        }
        Destroy(zone.gameObject);
        Sfx.Play(Sound.BossSpit);
        SkeletonFx.Show("Grave Fire", things, body, fire, at, 0.09f, 0f, 0.1f, 0f);
        if (((HeroFeet - at) / FireSize).sqrMagnitude <= 1f) Hurt(fireDamage, HeroFeet - at, Element.Fire);
    }

    // ------------------------------------------------------------ bone hands: a marked line, then they break out along it

    IEnumerator BoneHands(float warning)
    {
        FaceHero();
        Loop(Point, 1f);
        Sfx.Play(Sound.BossWarn);
        Vector2 way = HeroFeet - Feet;
        way = way.sqrMagnitude > 0.01f ? way.normalized : Vector2.down;
        Vector2 from = Feet + way * LaneStarts;
        float length = InRoom(from, way, handsLength);
        var zone = Zone(DangerZone.Shape.Lane, from, new Vector2(length, LaneHalf));
        zone.way = way;
        for (float t = 0f; t < warning; t += Time.deltaTime)
        {
            zone.fill = t / warning;
            yield return null;
        }
        Loop(Slam, 1f);
        Sfx.Play(Sound.Slam);
        CameraFollow.Shake(0.12f, 0.3f);
        bool hit = false;
        for (float far = HandsApart / 2f; far < length; far += HandsApart)
        {
            Vector2 at = from + way * far;
            SkeletonFx.Show("Bone Hands", things, body, hands, at, 0.09f, 0f, 0.1f, 0f);
            Vector2 to = HeroFeet - from;
            float along = Vector2.Dot(to, way), side = Mathf.Abs(to.x * way.y - to.y * way.x);
            if (!hit && side <= LaneHalf && Mathf.Abs(along - far) <= HandsApart / 2f + 0.1f && along >= 0f && along <= length) hit = Hurt(handsDamage, way, Element.Physical);
            yield return new WaitForSeconds(HandsEvery);
        }
        Destroy(zone.gameObject);
        yield return new WaitForSeconds(0.45f);
    }

    // How far a line goes before it leaves the floor.
    float InRoom(Vector2 from, Vector2 way, float most)
    {
        Rect f = room.floor;
        if (Mathf.Abs(way.x) > 0.001f) most = Mathf.Min(most, ((way.x > 0f ? f.xMax : f.xMin) - from.x) / way.x);
        if (Mathf.Abs(way.y) > 0.001f) most = Mathf.Min(most, ((way.y > 0f ? f.yMax : f.yMin) - from.y) / way.y);
        return Mathf.Max(HandsApart, most);
    }

    // ------------------------------------------------------------ fading away

    IEnumerator FadeAway()
    {
        Loop(Idle, 1.6f);
        yield return new WaitForSeconds(0.12f); // the last hit's flash is over
        solid.enabled = false; // nothing can hit him now
        Sfx.Play(Sound.Swing);
        yield return Fade(1f, 0f);

        // Of some places the one nearest to six tiles from the hero: far enough to be away, near enough to be caught while he is tired.
        Vector2 best = Feet;
        float off = float.MaxValue;
        for (int i = 0; i < 24; i++)
        {
            Vector2 at = Somewhere();
            float here = Mathf.Abs((at - HeroFeet).magnitude - 6f) + ((at - Feet).magnitude < 3f ? 3f : 0f);
            if (here < off) (off, best) = (here, at);
        }
        rb.position = best;
        transform.position = best;
        Loop(Tired, 2.5f);
        FaceHero();
        yield return Fade(0f, 1f);
        solid.enabled = true;
        hurtSince = 0f;
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < FadeTime; t += Time.deltaTime)
        {
            body.color = new Color(1f, 1f, 1f, Mathf.Lerp(from, to, t / FadeTime));
            yield return null;
        }
        body.color = new Color(1f, 1f, 1f, to);
    }

    // ------------------------------------------------------------ his end

    public override SpriteRenderer Leftover(Transform parent)
    {
        var copy = new GameObject("Necromancer's end");
        copy.transform.SetParent(parent, false);
        copy.transform.position = transform.position;
        SpriteRenderer picture = SkeletonFx.Picture(copy, body);
        picture.sprite = frames[Dying[0]];
        picture.flipX = body.flipX;
        return picture;
    }

    // He sinks to his knees, the robe falls empty. It stays there a while.
    public override IEnumerator End(SpriteRenderer copy)
    {
        for (int i = 0; i < Dying.Length; i++)
        {
            copy.sprite = frames[Dying[i]];
            if (i == Dying.Length - 1) Sfx.Play(Sound.EnemyDeath);
            yield return new WaitForSeconds(i == Dying.Length - 1 ? 0.2f : 0.35f);
        }
        Destroy(copy.gameObject, 20f);
    }

    // ------------------------------------------------------------ helpers

    static readonly Color32[] Bone = { new(232, 220, 190, 255), new(190, 172, 140, 255), new(120, 100, 84, 255), new(248, 240, 220, 255) };

    Vector2 Feet => transform.position;
    static Vector2 HeroFeet => Player.Instance != null ? (Vector2)Player.Instance.transform.position + Vector2.down * HeroFeetDown : Vector2.zero;

    Vector2 Inside(Vector2 at, float rim) => new(Mathf.Clamp(at.x, room.floor.xMin + rim, room.floor.xMax - rim), Mathf.Clamp(at.y, room.floor.yMin + rim, room.floor.yMax - rim));
    Vector2 Somewhere() => new(Random.Range(room.floor.xMin + Rim, room.floor.xMax - Rim), Random.Range(room.floor.yMin + Rim, room.floor.yMax - Rim));

    DangerZone Zone(DangerZone.Shape shape, Vector2 at, Vector2 size)
    {
        var zone = DangerZone.Make(things, danger, shape, at, size, -50);
        zone.floor = room.floor;
        return zone;
    }

    /// <summary>False if it went past the hero (dash), so it may still hit. Dodged by luck = the attack is over.</summary>
    bool Hurt(float damage, Vector2 push, Element element)
    {
        var hero = Player.Instance;
        if (hero == null) return false;
        if (!hero.Health.TakeDamage(damage, transform.position, name, element)) return hero.Health.Dodged;
        hero.Health.MakeInvulnerable(mercy);
        if (hero.Movement != null) hero.Movement.ApplyKnockback((push.sqrMagnitude > 0.01f ? push.normalized : Vector2.down) * knockback);
        return true;
    }

    void Loop(int[] poses, float perSecond)
    {
        if (loop != poses) loopAge = 0f;
        (loop, loopSpeed) = (poses, perSecond);
    }

    // Not while the hero is right above or below, or he would flicker.
    void FaceHero()
    {
        float dx = HeroFeet.x - transform.position.x;
        if (Player.Instance != null && Mathf.Abs(dx) > 0.4f) body.flipX = dx > 0f;
    }

    void Update()
    {
        if (loop == Tired || loop == Idle) FaceHero();
        loopAge += Time.deltaTime;
        body.sprite = frames[loop[(int)(loopAge * loopSpeed) % loop.Length]];
    }
}
