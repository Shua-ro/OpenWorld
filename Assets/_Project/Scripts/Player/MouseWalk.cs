using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Walking with the mouse, like Path of Exile 2: a click walks there, held on he follows the pointer, and on a person, item, chest, stone or portal he
/// walks to it and uses it. It never attacks. <see cref="PlayerMovement"/> asks for <see cref="Way"/> once a frame instead of the walking keys.
/// He goes round walls (<see cref="PathFinder"/>); where there is no way he goes as near as he can and stands still.
/// Player adds this itself; in WASD mode it only walks to a clicked loot name (<see cref="LootNames"/>).
/// </summary>
public class MouseWalk : MonoBehaviour
{
    const float Arrived = 0.07f, SlowFrom = 0.14f, Again = 0.35f; // tiles. Again: so far must the pointer be before he sets off after having arrived
    const float LookAgain = 0.15f;                               // seconds between two searches while the goal moves
    const float StuckTime = 0.35f, StuckWay = 0.12f;             // so little in this time: something is in the way
    const int LooksAtEnd = 6;                                    // so often he looks for a new way where the old one ended short: people have moved on
    const float LastPush = 0.3f;                                 // seconds straight at a thing he can't quite reach

    PlayerMovement hero;
    PathFinder paths;
    Camera cam;

    readonly List<Vector2> way = new();
    int next;
    Vector2 goal;
    bool going, held, resting;       // resting: held on, but he has arrived
    IClickable target;
    Object targetAlive;              // the same, to see whether it is gone
    List<ItemPickup> line;           // sent to a loot name: everything on that line
    bool wasInReach, ranAfter;       // ranAfter: only the dash key was down
    float lookAt, push;
    Vector2 stuckFrom;
    float stuckAt;
    int stuckTimes, endLooks;
    WalkMark mark;

    void Awake()
    {
        hero = GetComponent<PlayerMovement>();
        paths = new PathFinder(GetComponent<Collider2D>());
    }

    void OnDestroy() { if (mark != null) Destroy(mark.gameObject); }

    /// <summary>He is on his way somewhere.</summary>
    public bool Going => going;
    /// <summary>What he is on his way to use, or null.</summary>
    public IClickable Target => going ? target : null;

    /// <summary>Forget where he was going. A button that is still down does nothing until it is pressed again.</summary>
    public void Stop()
    {
        going = held = resting = false;
        target = null;
        targetAlive = null;
        line = null;
        way.Clear();
    }

    /// <summary>He strikes: that ends a walk to a clicked spot, but not one with the button held on.</summary>
    public void Struck() { if (!held) Stop(); }

    /// <summary>He dashes this way. If that isn't about where he was going, he forgets it.</summary>
    public void Dashed(Vector2 to)
    {
        if (!held && going && Vector2.Angle(to, goal - paths.Middle) > 60f) Stop();
        lookAt = 0f;
    }

    static bool Taken => GamePause.IsPaused || StoryScene.Running || WaveLesson.Coming || WaveLesson.Frozen || Zones.Travelling || RespawnManager.IsDying || GameMenu.IsOpen;

    Vector2 Pointer
    {
        get
        {
            if (cam == null) cam = Camera.main;
            return cam != null ? (Vector2)cam.ScreenToWorldPoint(GameInput.PointerPosition) : paths.Middle;
        }
    }

    /// <summary>Where to walk now, at most 1 long. <paramref name="running"/>: the dash key is held on, he runs after the pointer without a click too.</summary>
    public Vector2 Way(bool running)
    {
        if (Taken) { Stop(); return Vector2.zero; }
        bool mouse = GameSettings.MouseMode;
        if (mouse)
        {
            if (GameInput.WalkPressed) Click(Pointer);
            else if (held && !GameInput.WalkHeld) held = false; // he goes on to where he let go
        }
        else
        {
            if (StoryScene.HandsOff) Stop();
            else if (GameInput.ClickPressed && !GamePause.JustEnded && LootNames.TakesClick) { Click(Pointer); held = false; }
            running = false;
            if (GameInput.Up || GameInput.Down || GameInput.Left || GameInput.Right)
            {
                if (going && target != null && target.CanClick && target.InReach) Reached(); // clicked in reach while walking
                else Stop();
                return Vector2.zero;
            }
        }
        bool follows = (held || running) && target == null;
        if (follows) Follow(Pointer);
        else if (resting || ranAfter && !held && target == null) Stop(); // let go of the dash key: he stands
        ranAfter = follows && !held;
        if (!going) return Vector2.zero;

        if (target != null)
        {
            if (targetAlive == null || !target.CanClick) // gone, or picked up by walking over it
            {
                if (target is ItemPickup gone && (gone == null || gone.IsTaken)) PlayerInteractor.TakeLine(line);
                Stop();
                return Vector2.zero;
            }
            if (target.InReach) { Reached(); return Vector2.zero; }
            if ((target.Spot - goal).sqrMagnitude > 0.01f && Time.time >= lookAt) { goal = target.Spot; Look(); } // a person who walks
        }
        return Steer();
    }

    void Click(Vector2 at)
    {
        Stop();
        held = going = true;
        var under = StoryScene.HandsOff ? null : Clickables.At(at);
        // On a stroll through a story he can only walk, also through a door.
        if (StoryScene.HandsOff && Clickables.At(at) is Door door) under = door;
        paths.AroundEnemies = false;
        stuckTimes = endLooks = 0;
        if (under != null)
        {
            target = under;
            if (under is ItemPickup item) line = LootNames.LineOf(item);
            targetAlive = under as Object;
            wasInReach = under.InReach;
            goal = under.Spot;
        }
        else
        {
            goal = at;
            if (mark == null) mark = WalkMark.Make();
            mark.Show(at);
        }
        Look();
    }

    void Follow(Vector2 at)
    {
        float far = Vector2.Distance(at, paths.Middle);
        if (resting && (Vector2.Distance(at, goal) < 0.2f || far < Again)) return;
        if (!going || resting) { going = true; resting = false; stuckTimes = endLooks = 0; lookAt = 0f; NotStuck(); }
        if (Time.time < lookAt && Vector2.Distance(at, goal) < 3f)
        {
            // Between two searches the last bit moves with the pointer, if he is on it already.
            if (way.Count - next == 1 && paths.IsClear(paths.Middle, at)) { goal = at; way[next] = at; }
            return;
        }
        if (Vector2.Distance(at, goal) < 0.05f && way.Count > 0) return;
        goal = at;
        Look();
    }

    void Look()
    {
        lookAt = Time.time + LookAgain;
        paths.Find(goal, way);
        next = 0;
        push = 0f;
        NotStuck();
    }

    void NotStuck()
    {
        stuckFrom = paths.Middle;
        stuckAt = Time.time + StuckTime;
    }

    Vector2 Steer()
    {
        Vector2 here = paths.Middle;
        // As far along the way as he can see: straight lines instead of steps.
        while (next < way.Count - 1 && (paths.IsClear(here, way[next + 1]) || Vector2.Distance(here, way[next]) < 0.05f)) next++;

        if (next >= way.Count || next == way.Count - 1 && Vector2.Distance(here, way[next]) < Arrived)
        {
            if (target == null)
            {
                if (Vector2.Distance(here, goal) < 0.5f || !LooksAgain(here)) Rest();
                return Vector2.zero;
            }
            // As near as the way goes. Straight at it for a moment: he may stand a hair too far away.
            push += Time.deltaTime;
            if (push > LastPush)
            {
                if (!LooksAgain(here)) { if (endLooks >= LooksAtEnd) Stop(); else push = 0f; }
                return Vector2.zero;
            }
            return (goal - here).normalized;
        }

        if (hero.IsBusy || hero.SkillSpeed != 1f || hero.Pull != Vector2.zero) NotStuck();
        else if (Vector2.Distance(here, stuckFrom) > StuckWay) NotStuck();
        else if (Time.time > stuckAt)
        {
            if (++stuckTimes > 2) { if (target != null) Stop(); else Rest(); return Vector2.zero; }
            paths.AroundEnemies = true;
            paths.Forget();
            Look();
            if (next >= way.Count) return Vector2.zero;
        }

        Vector2 to = way[next] - here;
        return next == way.Count - 1 && target == null ? Vector2.ClampMagnitude(to / SlowFrom, 1f) : to.normalized;
    }

    // The way ended short of the goal. Is there a better one by now?
    bool LooksAgain(Vector2 here)
    {
        if (endLooks >= LooksAtEnd) return false;
        endLooks++;
        paths.Forget();
        Look();
        return way.Count > 0 && Vector2.Distance(way[^1], goal) < Vector2.Distance(here, goal) - 0.3f;
    }

    // Held on he stays there until the pointer goes elsewhere, or he would tremble around it.
    void Rest()
    {
        way.Clear();
        next = 0;
        going = false;
        resting = true;
    }

    void Reached()
    {
        var what = target;
        var rest = line;
        bool picksItself = what is ItemPickup { NeedsKey: false } && !wasInReach; // walking up to it took it, or said why not
        Stop();
        if (!picksItself) what.Use();
        // If it stayed, the bag said why already.
        if (what is ItemPickup item && item.IsTaken) PlayerInteractor.TakeLine(rest);
    }
}

/// <summary>The small ring on the ground where he was sent. Drawn here.</summary>
public class WalkMark : MonoBehaviour
{
    const float Life = 0.35f;
    static Sprite ring;
    SpriteRenderer look;
    float age = Life;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => ring = null;

    public static WalkMark Make()
    {
        var mark = new GameObject("WalkMark").AddComponent<WalkMark>();
        DontDestroyOnLoad(mark.gameObject);
        mark.look = mark.gameObject.AddComponent<SpriteRenderer>();
        mark.look.sharedMaterial = SkillShow.Look; // as bright at night
        mark.look.sprite = Ring();
        mark.look.sortingLayerName = "Players";
        mark.look.sortingOrder = -5;
        return mark;
    }

    public void Show(Vector2 at)
    {
        transform.position = new Vector3(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f);
        age = 0f;
        Draw();
    }

    void Update() { if (age < Life) { age += Time.deltaTime; Draw(); } }

    void Draw()
    {
        float t = Mathf.Clamp01(age / Life);
        look.enabled = t < 1f;
        look.color = new Color(0.96f, 0.93f, 0.89f, 0.85f * (1f - t));
        transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, t); // it closes in on the spot
    }

    static Sprite Ring()
    {
        if (ring != null) return ring;
        const int W = 16, H = 10;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - W / 2f) / (W / 2f), dy = (y + 0.5f - H / 2f) / (H / 2f), r = dx * dx + dy * dy;
                t.SetPixel(x, y, r <= 1f && r > 0.55f ? Color.white : Color.clear);
            }
        t.Apply();
        return ring = Sprite.Create(t, new Rect(0, 0, W, H), Vector2.one / 2f, 24f, 0, SpriteMeshType.FullRect);
    }
}
