using System.Collections.Generic;
using UnityEngine;
using Twist = Elites.Twist;

/// <summary>
/// An elite enemy's twist and look, added by Enemy.MakeElite: a coloured edge, a light tint and a light on the floor; Fast leaves
/// ghosts, Burst explodes when it dies, Shield takes no damage until the bubble has been hit 5 times. Numbers in <see cref="Elites"/>.
/// </summary>
[DefaultExecutionOrder(110)] // after SlimeLife has changed the slime's picture
public class Elite : MonoBehaviour
{
    const float Pixel = 1f / 32f, TintAlpha = 0.25f, LightAlpha = 0.3f;
    static readonly Vector2[] Sides = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
    static readonly Color32[] PaleBlues = { new(150, 215, 255, 255), new(205, 238, 255, 255), new(100, 170, 230, 255) };
    static Sprite dot;

    Enemy enemy;
    Health health;
    SpriteRenderer body, tint, ground, bubble;
    readonly List<SpriteRenderer> edges = new(), embers = new();
    AfterimageTrail trail;
    Vector3 lastSpot;
    float movedAt = -1f, age;
    int size, hits;

    public bool Shielded { get; private set; }

    Vector2 Middle => (Vector2)transform.position + Vector2.up * enemy.data.bodyMiddle;
    Color Colour => Elites.Colour(enemy.Twist);

    /// <summary>Right away, also while it is still switched off: what it does. The look is made in Start.</summary>
    public void Arm(Enemy of, Health its)
    {
        enemy = of;
        health = its;
        if (enemy.Twist == Twist.Shield) { Shielded = true; health.Defence = Block; }
        if (enemy.Twist == Twist.Burst) health.Died += Explode;
    }

    float Block(float amount, Element element)
    {
        hits++;
        var hero = Player.Instance;
        if (bubble != null && hero != null)
            PixelFx.Star(Middle + ((Vector2)hero.transform.position - Middle).normalized * (bubble.sprite.rect.width * Pixel / 2f));
        if (hits < Elites.ShieldHits)
        {
            if (bubble != null) { Sfx.Play(Sound.Steel); ShowBubble(); }
            return 0f;
        }
        Shielded = false;
        health.Defence = null;
        if (bubble != null)
        {
            SlimeSplash.Show(Middle, enemy.data.bodySize * 2f, 16, PaleBlues);
            Sfx.Play(Sound.StoneCut);
            Destroy(bubble.gameObject);
        }
        return 0f; // the one that breaks it does no damage either
    }

    void ShowBubble() => bubble.sprite = EliteLook.Get.bubbles[size * 3 + (hits >= 4 ? 2 : hits >= 2 ? 1 : 0)];

    void Explode(Health _) => EliteBurst.Show(enemy, Feet);

    Vector2 Feet => enemy.Feet;

    void Start()
    {
        var look = EliteLook.Get;
        body = System.Array.Find(GetComponentsInChildren<SpriteRenderer>(true), r => r.name != "Shadow" && r.name != "InTheDark");
        if (look == null || body == null) { Debug.LogError($"[Elite] No EliteLook or no picture on '{name}'.", this); enabled = false; return; }

        size = SizeFor(look, enemy.data.bodySize);
        foreach (var side in Sides)
        {
            var edge = Over("Edge", look.flat, -1);
            Vector3 scale = body.transform.lossyScale;
            edge.transform.localPosition = new Vector3(side.x * Pixel / Mathf.Abs(scale.x), side.y * Pixel / Mathf.Abs(scale.y));
            edges.Add(edge);
        }
        tint = Over("Tint", look.flat, 2);

        ground = new GameObject("Elite Light").AddComponent<SpriteRenderer>();
        ground.transform.SetParent(transform.parent, false); // not under the SortingGroup: the light would lie over the figures behind
        ground.sprite = look.lights[size];
        ground.sharedMaterial = look.glow;
        ground.sortingLayerName = "FrontObjects"; // over the ground, under everything that stands
        ground.color = Alpha(Colour, LightAlpha);
        ground.transform.position = Feet;

        if (enemy.Twist == Twist.Shield && Shielded)
        {
            bubble = Made("Bubble", transform, look.plain, 3);
            bubble.transform.position = Middle;
            bubble.color = Colour;
            ShowBubble();
        }
        if (enemy.Twist == Twist.Fast)
        {
            trail = body.gameObject.AddComponent<AfterimageTrail>();
            trail.tint = Alpha(Colour, 0.5f);
            trail.look = look.flat;
        }
        if (enemy.Twist == Twist.Burst)
        {
            if (dot == null) dot = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one / 2f, 128f); // 1 game pixel
            for (int i = 0; i < 5; i++)
            {
                var ember = Made("Ember", transform, look.flat, 4);
                ember.sprite = dot;
                ember.color = BossFx.Embers[i % BossFx.Embers.Length];
                ember.transform.localScale *= 1 + i % 2;
                embers.Add(ember);
            }
        }
        lastSpot = transform.position;
        LateUpdate();
    }

    /// <summary>The smallest bubble that is at least 8 pixels wider and higher than the body, else the largest.</summary>
    static int SizeFor(EliteLook look, Vector2 bodySize)
    {
        int count = look.lights.Length;
        for (int i = 0; i < count - 1; i++)
        {
            Rect r = look.bubbles[i * 3].rect;
            if (r.width >= bodySize.x * 32f + 8f && r.height >= bodySize.y * 32f + 8f) return i;
        }
        return count - 1;
    }

    // Exactly over the body, and it grows and hops with it.
    SpriteRenderer Over(string label, Material look, int order)
    {
        var r = new GameObject(label).AddComponent<SpriteRenderer>();
        r.transform.SetParent(body.transform, false);
        r.sharedMaterial = look;
        r.sortingLayerID = body.sortingLayerID;
        r.sortingOrder = body.sortingOrder + order;
        return r;
    }

    // In game pixels, whatever the enemy's scale.
    SpriteRenderer Made(string label, Transform parent, Material look, int order)
    {
        var r = Over(label, look, order);
        r.transform.SetParent(parent, false);
        Vector3 scale = parent.lossyScale;
        r.transform.localScale = new Vector3(1f / Mathf.Abs(scale.x), 1f / Mathf.Abs(scale.y), 1f);
        return r;
    }

    static Color Alpha(Color c, float a) { c.a = a; return c; }

    void LateUpdate()
    {
        if (body == null) return;
        age += Time.deltaTime;
        float edge = enemy.Twist == Twist.Burst ? 0.8f + 0.2f * Mathf.Sin(age * Mathf.PI * 2f / 1.2f) : 1f;
        foreach (var r in edges) Copy(r, Alpha(Colour, edge));
        Copy(tint, Alpha(Colour, TintAlpha));
        ground.transform.position = Feet;

        if (trail != null)
        {
            // Physics moves it, so not every frame shows it moved.
            if ((transform.position - lastSpot).sqrMagnitude > 0.000001f) movedAt = Time.time;
            lastSpot = transform.position;
            if (Time.time - movedAt < 0.1f && !health.IsDead) trail.Play(0.1f);
        }
        for (int i = 0; i < embers.Count; i++)
        {
            float t = (age + i * 0.16f) % 0.8f;
            float across = (i * 0.37f % 1f - 0.5f) * enemy.data.bodySize.x;
            Vector2 at = Middle + new Vector2(across, t * 0.5f);
            embers[i].transform.position = new Vector2(Mathf.Round(at.x * 32f) * Pixel, Mathf.Round(at.y * 32f) * Pixel);
        }
    }

    void Copy(SpriteRenderer to, Color colour)
    {
        to.sprite = body.sprite;
        to.flipX = body.flipX;
        to.enabled = body.enabled;
        to.color = colour;
    }

    void OnEnable() { if (ground != null) ground.enabled = true; }

    void OnDisable()
    {
        if (ground != null) ground.enabled = false;
        if (trail != null) trail.Clear();
    }

    void OnDestroy()
    {
        if (health != null) health.Died -= Explode;
        if (ground != null) Destroy(ground.gameObject);
    }
}

/// <summary>What is left of an exploding elite: a red circle fills, then it bursts and hurts the hero and other enemies in it.</summary>
public class EliteBurst : MonoBehaviour
{
    const float HeroFeetDown = 0.65625f;

    Vector2 at;
    float damage, life, age;
    Element element;
    string attacker;
    DangerZone zone;

    public static void Show(Enemy from, Vector2 feet)
    {
        var burst = new GameObject("Elite Burst").AddComponent<EliteBurst>();
        burst.transform.SetParent(from.transform.parent, false);
        burst.transform.position = feet;
        burst.at = feet;
        burst.damage = from.TouchDamage * Elites.BurstDamage;
        burst.element = from.TouchElement;
        burst.life = from.data.life;
        burst.attacker = from.name;
        var look = EliteLook.Get;
        if (look != null) burst.zone = DangerZone.Make(burst.transform.parent, look.danger, DangerZone.Shape.Oval, feet, Elites.BurstArea, -50);
        Sfx.Play(Sound.BossWarn);
    }

    bool Inside(Vector2 feet) => ((feet - at) / Elites.BurstArea).sqrMagnitude <= 1f;

    void Update()
    {
        age += Time.deltaTime;
        if (zone != null) zone.fill = Mathf.Clamp01(age / Elites.Fuse);
        if (age < Elites.Fuse) return;

        Sfx.Play(Sound.BossBurst);
        CameraFollow.Shake(0.12f, 0.2f);
        SlimeSplash.Show(at, new Vector2(2.6f, 1.8f), 22, BossFx.Embers);
        HurtHero();
        foreach (var other in GameObject.FindGameObjectsWithTag("Enemy"))
            if (other.TryGetComponent(out Enemy enemy) && !enemy.IsBoss && other.TryGetComponent(out Health its) && Inside(enemy.Feet))
                its.TakeDamage(life, at, attacker, element);
        Destroy(gameObject);
    }

    void HurtHero()
    {
        var hero = Player.Instance;
        if (hero == null || !hero.TryGetComponent(out Health its)) return;
        Vector2 feet = (Vector2)hero.transform.position + Vector2.down * HeroFeetDown;
        if (!Inside(feet) || !its.TakeDamage(damage, at, attacker, element)) return;
        Vector2 away = feet - at;
        if (hero.TryGetComponent(out PlayerMovement legs))
            legs.ApplyKnockback((away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down) * Elites.BurstPush);
    }

    void OnDestroy()
    {
        if (zone != null) Destroy(zone.gameObject);
    }
}
