using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Once in a game, at Old Gulper's first wave: the player loses control as the wave starts, and just before it reaches the hero everything
/// stands still. He remembers how players of the old game got past it; only then the dash works, and the fight goes on when the player
/// dashes through it. That one dash always works. GiantSlime says when (<see cref="TakeControl"/> as the wave starts, <see cref="Begin"/>
/// as it is near) and lands far enough away as long as the lesson is <see cref="Due"/>. It is over with the dash, not before:
/// dying or quitting earlier brings it again.
/// </summary>
public class WaveLesson : MonoBehaviour
{
    const string Learned = "Ashford_WaveLesson";
    const float Between = 0.35f, WithoutVoice = 2.5f; // seconds after a thought, and for one without a recording
    const float After = 0.5f;                         // from the dash to "Still works."
    const float TimeToSee = 0.25f;                    // a dash pressed sooner after the tip came was meant for before
    const float LongestWait = 2f;                     // without control before it stops; the wave needs about half a second

    /// <summary>He hasn't dashed through it yet.</summary>
    public static bool Due => !StoryFlags.Has(Learned);

    /// <summary>Everything waits for his dash. Only that and the pause menu work.</summary>
    public static bool Frozen { get; private set; }

    /// <summary>The wave is on its way: the player has no control and nothing hurts him.</summary>
    public static bool Coming { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Frozen = Coming = false; chevron = null; }

    float waiting; // seconds left of Coming
    bool held;  // the pause menu is open: the voice waits
    bool told;  // the thoughts are over
    float asked; // seconds the tip has been on the screen
    readonly List<SpriteRenderer> arrow = new();

    /// <summary>He could dash now. In the middle of something it has to wait.</summary>
    public static bool CanBegin
    {
        get
        {
            var hero = Player.Instance;
            return Due && !Frozen && hero != null && !hero.Health.IsDead && hero.Movement != null && !hero.Movement.IsBusy
                && hero.Movement.SkillSpeed == 1f && !hero.Movement.Spinning // a tome
                && !GamePause.IsPaused && !StoryScene.Running && !Zones.Travelling && !RespawnManager.IsDying;
        }
    }

    /// <summary>Whatever he is doing ends, and he can do nothing until <see cref="Begin"/>.</summary>
    public void TakeControl()
    {
        var hero = Player.Instance;
        if (!Due || Frozen || hero == null || hero.Movement == null || hero.Health.IsDead) return;
        hero.Movement.Halt(false);
        Coming = true;
        waiting = LongestWait;
        Update();
    }

    void Update()
    {
        if (!Coming) return;
        waiting -= Time.deltaTime;
        var hero = Player.Instance;
        if (waiting <= 0f || hero == null || hero.Health.IsDead || RespawnManager.IsDying) Coming = false;
        else hero.Health.MakeInvulnerable(0.2f);
    }

    /// <summary>passed: he goes through it, so it can't hit him any more.</summary>
    public void Begin(Transform boss, Vector2 wave, Material unlit, Action passed) => StartCoroutine(Teach(boss, wave, unlit, passed));

    IEnumerator Teach(Transform boss, Vector2 wave, Material unlit, Action passed)
    {
        Frozen = true;
        Coming = false;
        told = held = false;
        asked = 0f;
        GamePause.Request(this);
        Sfx.Quiet(true);
        Talks.Prepare("Ashford_10");
        StartCoroutine(Thoughts());

        while (true)
        {
            if (held != GameMenu.IsOpen)
            {
                held = GameMenu.IsOpen;
                Sfx.HoldVoice(held);
            }
            if (!held && asked > TimeToSee && GameInput.DashPressed) break;
            if (told && !held) TipBox.Show(new[] { GameInput.DashKey }, "Dash through it!");
            else TipBox.Hide();
            if (told && !held) asked += Time.unscaledDeltaTime;
            if (told) Point(boss, unlit);
            yield return null;
        }

        GoOn();
        passed();
        StoryFlags.Set(Learned);
        var hero = Player.Instance;
        hero.Movement.DashThrough(wave - (Vector2)hero.transform.position);

        yield return new WaitForSeconds(After);
        if (!hero.Health.IsDead) Subtitle.Say(Talks.Get("Ashford_10_Through"), 0);
    }

    IEnumerator Thoughts()
    {
        while (held || Sfx.Speaking) yield return null; // what he said as the fight began
        var talk = Talks.Get("Ashford_10_Wave");
        for (int i = 0; i < talk?.lines.Count; i++)
        {
            Subtitle.Say(talk, i);
            float left = Sfx.Recording(talk.id, i) == null ? WithoutVoice : 0f;
            for (; held || Sfx.Speaking || left > 0f; left -= held ? 0f : Time.unscaledDeltaTime) yield return null;
            for (left = Between; left > 0f; left -= held ? 0f : Time.unscaledDeltaTime) yield return null;
        }
        Subtitle.Clear();
        told = true;
    }

    // Also when the boss or the zone goes away in the middle.
    void GoOn()
    {
        foreach (var part in arrow) if (part != null) Destroy(part.gameObject);
        arrow.Clear();
        Coming = false;
        if (!Frozen) return;
        Frozen = false;
        Subtitle.Clear();
        TipBox.Hide();
        Sfx.Quiet(false);
        GamePause.Release(this);
    }

    void OnDisable() => GoOn();

    // ------------------------------------------------------------ the arrow, on the floor from him to the boss

    const float Step = 0.7f, FromHero = 0.9f, ToBoss = 1.5f; // tiles
    static readonly Color Gold = new Color32(255, 214, 84, 255);
    static readonly string[] Picture =
    {
        "###....",
        "#oo#...",
        ".#oo#..",
        "..#oo#.",
        "...#oo#",
        "..#oo#.",
        ".#oo#..",
        "#oo#...",
        "###....",
    };
    static Sprite chevron;

    void Point(Transform boss, Material unlit)
    {
        Vector2 from = (Vector2)Player.Instance.transform.position + Vector2.up * 0.1f, way = (Vector2)boss.position + Vector2.up * 0.5f - from;
        if (arrow.Count == 0)
        {
            int count = Mathf.Max(1, Mathf.FloorToInt((way.magnitude - FromHero - ToBoss) / Step) + 1);
            for (int i = 0; i < count; i++)
            {
                var part = new GameObject("Arrow").AddComponent<SpriteRenderer>();
                part.transform.SetParent(transform.parent, false);
                part.transform.position = from + way.normalized * (FromHero + i * Step);
                part.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                part.transform.localScale = Vector3.one * 2f;
                part.sprite = Chevron();
                part.sharedMaterial = unlit;
                part.sortingOrder = -40; // over the wave, under everybody
                arrow.Add(part);
            }
        }
        // A light runs along it, towards the boss.
        for (int i = 0; i < arrow.Count; i++)
        {
            float light = Mathf.Repeat(Time.unscaledTime * 1.6f - i * 0.18f, 1f);
            arrow[i].color = Color.Lerp(Gold, new Color(Gold.r, Gold.g, Gold.b, 0.45f), light);
        }
    }

    static Sprite Chevron()
    {
        if (chevron != null) return chevron;
        int w = Picture[0].Length, h = Picture.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, Picture[y][x] switch { 'o' => Color.white, '#' => new Color(0.2f, 0.14f, 0.08f), _ => Color.clear });
        tex.Apply();
        return chevron = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
    }
}
