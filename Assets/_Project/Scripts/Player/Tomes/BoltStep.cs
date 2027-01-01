using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A basic attack tome: a flash of lightning to an enemy near the mouse and one hit. Ready again at once if it dies within a
/// second, else after a wait. A small bolt marks the enemies that one hit kills.
/// </summary>
public class BoltStep : Tome
{
    const float Damage = 1.5f, Range = 5f, NearMouse = 2f, Flight = 0.08f, Between = 0.25f, KeepAway = 0.3f;
    const float Watch = 1f, Alive = 3f;
    const int Marks = 12;

    static readonly Color32 Yellow = new(255, 222, 84, 255), White = new(255, 255, 255, 255), Dark = new(196, 120, 20, 255);
    static readonly ContactFilter2D solids = new ContactFilter2D { useTriggers = false };
    static Sprite mark;

    readonly RaycastHit2D[] ahead = new RaycastHit2D[12];
    Health found, watched;
    int foundFrame = -1;
    float watchUntil, nextAt, markedAt;
    readonly List<Collider2D> marked = new List<Collider2D>();
    readonly SpriteRenderer[] marks = new SpriteRenderer[Marks];

    public BoltStep()
    {
        item = "TomeBoltStep"; label = "Bolt Step"; color = new Color32(255, 222, 84, 255);
        damage = Damage; element = Element.Lightning; basic = true; cooldown = Watch + Alive;
    }

    public override string Words(float power) => $"Flash to an enemy near the mouse,\n5 tiles: {Damage * power:0.##}x a normal swing";
    public override float WaitSeconds(float wait) => Watch + Alive * wait;

    public override bool CanStart => Target() != null;
    public override string CannotStart => "No enemy near";
    /// <summary>Just arrived: the attack button waits a moment and does not swing the sword instead.</summary>
    public override bool Holds => Time.time < nextAt;

    // The enemy nearest the mouse that he can get to. Looked for once a frame.
    Health Target()
    {
        if (foundFrame == Time.frameCount) return found;
        foundFrame = Time.frameCount;
        found = null;
        var cam = Camera.main;
        if (cam == null || !hero.Movement.TryGetComponent(out Collider2D body) || !hero.Movement.TryGetComponent(out Rigidbody2D rb)) return null;
        Vector2 mouse = cam.ScreenToWorldPoint(GameInput.PointerPosition);
        Vector2 from = body.bounds.center;
        float best = float.MaxValue;
        foreach (var c in Physics2D.OverlapCircleAll(mouse, NearMouse))
        {
            Health enemy = PlayerSkills.EnemyBody(c);
            if (enemy == null || enemy.IsDead) continue;
            Vector2 at = c.bounds.center;
            float far = Vector2.Distance(at, mouse);
            if (far >= best || Vector2.Distance(at, from) > Range || !Open(rb, at - from)) continue;
            best = far;
            found = enemy;
        }
        return found;
    }

    // No wall on the way. Other enemies don't count.
    bool Open(Rigidbody2D rb, Vector2 way)
    {
        int count = rb.Cast(way.normalized, solids, ahead, way.magnitude);
        for (int i = 0; i < count; i++)
            if (!ahead[i].collider.CompareTag("Enemy") && Vector2.Dot(ahead[i].normal, way) < 0f) return false;
        return true;
    }

    public override bool Press()
    {
        Health enemy = Target();
        if (enemy == null || Holds || !enemy.TryGetComponent(out Collider2D other)) return false;
        var movement = hero.Movement;
        var body = movement.GetComponent<Collider2D>();
        Vector2 way = (Vector2)other.bounds.center - (Vector2)body.bounds.center;
        float gap = body.Distance(other).distance - KeepAway;
        Vector2 start = movement.transform.position;
        Vector2 end = start + way.normalized * Mathf.Max(0f, gap);
        movement.Face(way);
        var picture = movement.GetComponent<SpriteRenderer>();
        hero.Fx.Leave(picture, SkillShow.Look, new Color(1f, 0.87f, 0.33f, 0.55f), 0.15f);
        Zigzag(start, end);
        Sfx.Play(Sound.Dash);
        movement.Flash(end, Flight, () => Arrive(enemy));
        return true;
    }

    void Arrive(Health enemy)
    {
        nextAt = Time.time + Between;
        hero.SetWait(this, WaitSeconds(Wait));
        if (enemy == null) { hero.SetWait(this, 0f); return; }
        watched = enemy;
        watchUntil = Time.time + Watch;
        hero.Skills.StartSkillHit();
        if (!enemy.IsDead) hero.Strike(enemy, Damage * Power, 1f, 1f, element);
    }

    public override void Update()
    {
        if (!ReferenceEquals(watched, null))
        {
            if (watched == null || watched.IsDead) { hero.SetWait(this, 0f); watched = null; } // destroyed counts as dead
            else if (Time.time > watchUntil) watched = null;
        }
        Mark();
    }

    public override void Stop()
    {
        watched = null;
        if (hero != null && hero.Movement != null) hero.Movement.StopFlash();
        marked.Clear();
        ShowMarks();
    }

    // Who one hit kills. Looked for ten times a second; the marks follow every frame.
    void Mark()
    {
        if (Time.time >= markedAt)
        {
            markedAt = Time.time + 0.1f;
            marked.Clear();
            Item held = Held();
            if (held != null && hero.SecondsLeft(this) <= 0f && hero.Movement.HasWeapon)
            {
                var stats = PlayerStats.Instance;
                float times = Damage * Support.PowerOf(held) * (stats != null ? stats.SwingPower : 1f);
                foreach (var c in Physics2D.OverlapCircleAll(hero.Middle, Range))
                {
                    Health enemy = PlayerSkills.EnemyBody(c);
                    if (enemy == null || enemy.IsDead || marked.Count >= Marks || marked.Contains(c)) continue;
                    if (!(enemy.TryGetComponent(out Enemy foe) && foe.Shielded) && enemy.CurrentHealth <= hero.Skills.NormalHit(enemy, times, element)) marked.Add(c);
                }
            }
        }
        ShowMarks();
    }

    // This tome, if it lies in the Basic attack spot or on the bar.
    Item Held()
    {
        if (BasicAttack.Item != null && BasicAttack.Item.itemName == item) return BasicAttack.Item;
        if (HotbarManager.Instance == null) return null;
        var slots = HotbarManager.Instance.Slots;
        for (int i = 0; i < slots.Count; i++)
            if (slots.GetItem(i) != null && slots.GetItem(i).itemName == item) return slots.GetItem(i);
        return null;
    }

    void ShowMarks()
    {
        for (int i = 0; i < Marks; i++)
        {
            bool on = i < marked.Count && marked[i] != null && marked[i].enabled;
            if (marks[i] == null)
            {
                if (!on) continue;
                marks[i] = new GameObject("BoltMark").AddComponent<SpriteRenderer>();
                marks[i].sprite = MarkSprite();
                marks[i].sharedMaterial = SkillShow.Look;
                marks[i].sortingLayerName = "Players";
                marks[i].sortingOrder = 150;
            }
            marks[i].enabled = on;
            if (!on) continue;
            Bounds b = marked[i].bounds;
            marks[i].transform.position = new Vector3(b.center.x, b.max.y + 0.45f, 0f);
        }
    }

    // 5 x 11 pixels, a bolt with a dark edge.
    static Sprite MarkSprite()
    {
        if (mark != null) return mark;
        string[] rows = { "..ooo", "..oyo", ".oyo.", ".oyo.", "oyooo", "oyyyo", "oooyo", ".oyo.", ".oyo.", "oyo..", "ooo.." };
        var texture = new Texture2D(5, 11, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < 5; x++)
            {
                char c = rows[10 - y][x];
                texture.SetPixel(x, y, c == 'y' ? (Color)new Color32(255, 226, 90, 255) : c == 'o' ? (Color)new Color32(60, 36, 10, 255) : Color.clear);
            }
        texture.Apply();
        return mark = Sprite.Create(texture, new Rect(0, 0, 5, 11), new Vector2(0.5f, 0.5f), 32f);
    }

    // From start to end, gone in a moment.
    static void Zigzag(Vector2 from, Vector2 to)
    {
        int points = Mathf.Max(3, Mathf.RoundToInt(Vector2.Distance(from, to) * 2.5f) + 1);
        Vector2 side = Vector2.Perpendicular((to - from).normalized);
        var at = new Vector3[points];
        for (int i = 0; i < points; i++)
        {
            float off = i == 0 || i == points - 1 ? 0f : (i % 2 == 0 ? -1f : 1f) * Random.Range(0.08f, 0.2f);
            at[i] = Vector2.Lerp(from, to, (float)i / (points - 1)) + side * off;
        }
        var all = new GameObject("Bolt");
        Line(all, at, 5f / 32f, Dark, 140);
        Line(all, at, 3f / 32f, Yellow, 141);
        Line(all, at, 1f / 32f, White, 142);
        Object.Destroy(all, 0.15f);
    }

    static void Line(GameObject parent, Vector3[] at, float width, Color color, int order)
    {
        var line = new GameObject("Line").AddComponent<LineRenderer>();
        line.transform.SetParent(parent.transform, false);
        line.sharedMaterial = SkillShow.Look;
        line.sortingLayerName = "Players";
        line.sortingOrder = order;
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        line.positionCount = at.Length;
        line.SetPositions(at);
    }
}
