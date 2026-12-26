using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The first story scene in Ashford, parts 1 to 4 of Ashford_Script.md. He strolls from the warp stone into the square: the player walks,
/// slowly, and nothing else. The well, the bakery and the crooked lamp give him a thought each, in any order. After the third he sees the
/// square as he remembers it, by day and full of people; then it is night again, empty, and Elda stands behind him.
/// At the end she walks ahead to her shop and waits beside the door, and the player walks there himself, still slowly.
/// It plays once, on the evening he arrives from the clearing; the flag <see cref="Met"/> is set when she has said her last word. Every thought has a flag of
/// its own, so a game closed halfway goes on with what is missing. Saves that know Ashford by day never get it.
/// The words are in Dialogue/Ashford_*, everything is placed by Tools > OpenWorld > Ashford > Build Story.
///
/// Behind the shop's door <see cref="EldaShopScene"/> goes on with part 5.
/// </summary>
public class AshfordScene : StoryScene
{
    /// <summary>Parts 1 to 4 are over: she told him to come to her shop. From now on her door is open, she waits beside it, and part 5 waits behind it.</summary>
    public const string Met = "Ashford_MetElda";

    [Serializable]
    public class Spot
    {
        public string flag;          // he has had this thought
        public Rect at;              // the thing, on the ground
        public float near;           // his feet, so far from it
        public string talkId;        // what he thinks there
    }

    [Header("1. The square")]
    public Vector2 start;            // his root, beside the warp stone
    public float strollSpeed = 2.2f;
    public Spot[] spots;
    public Transform[] inTheWay;     // their pictures can hide somebody who stands behind them

    [Header("Elda (switched off outside the scene)")]
    public NpcSprite elda;
    [Tooltip("Four rows of six steps: down, left, right, up.")]
    public Sprite[] steps;
    public float behindHim = 1.15f, closeToHim = 0.75f;
    [Tooltip("Beside the shop's door, not in front of it.")]
    public Vector2 waitsAt;
    [Tooltip("The height of the free way along the houses, from one end of the square to her shop.")]
    public float laneY;
    public float herPace = 2.1f;

    [Header("3. The guard who looks over")]
    public GuardIdle guard;
    public Sprite[] guardLeft, guardRight; // stand, breath, blink

    public CrowdNoise crowd;
    public Town town;

    [Header("The memory: he stands still and the world changes around him (seconds)")]
    public float crowdGoesQuiet = 1.2f;
    public float intoTheDay = 1.6f, dayStays = 4f, backToNight = 0.9f, silenceAfter = 0.8f;
    [Tooltip("The crowd is heard so much before the day is seen, and gone so much before the night.")] public float crowdFirst = 0.25f;
    [Tooltip("When in the clear day his thought comes.")] public float thoughtAfter = 0.4f;
    [Tooltip("The light over the picture halfway into the day.")] [Range(0f, 1f)] public float glare = 0.1f;

    [Header("Words")]

    const float Feet = 0.4375f;          // his root is this far over them
    const float Stride = 28f / 48f, StepSeconds = 0.12f; // her walk: ground in one round of six

    bool mine; // Running is for all story scenes, and GateScene is in this zone too

    Transform Her => elda.transform.parent; // elda is only the picture

    static bool Due => StoryFlags.Has(Town.Evening) && !StoryFlags.Has(Town.Day) && !StoryFlags.Has(Met);

    // She has gone ahead. A game loaded here goes on with her at the door.
    static bool WaitsAtShop => StoryFlags.Has(Met) && !EldaShopScene.LampIsOut && !StoryFlags.Has(EldaShopScene.LeftForGate);

    void Awake()
    {
        Her.gameObject.SetActive(false);
        mine = Due || WaitsAtShop;
        if (!mine) return;
        Running = true; // before the screen fades in
        if (Due) Talks.Prepare("Ashford_1", "Ashford_2", "Ashford_3", "Ashford_4");
        townspeople = FindObjectsByType<Townsperson>().Where(p => p.name == "Sprite").Select(p => p.transform.parent.gameObject).ToArray();
        if (!StoryFlags.Has(Met) && Missing() == 0) ShowTownspeople(false);
    }

    // The square is empty while the two of them talk (the user, 2026-12-24). The guards and the trader in his stall stay:
    // he is part of the stall and not called "Sprite".
    GameObject[] townspeople = Array.Empty<GameObject>();

    void ShowTownspeople(bool there)
    {
        foreach (var one in townspeople) one.SetActive(there);
    }

    int Missing() => spots.Count(s => !StoryFlags.Has(s.flag));

    IEnumerator Start()
    {
        if (!mine) yield break;
        // A save made before the first thought: back to the stone while the screen is still black. Later he stays where he was.
        bool fromTheStone = !StoryFlags.Has(Met) && Missing() == spots.Length;
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null && fromTheStone) Waypoint.MovePlayer(start);
            yield return null;
        }
        bool now = !StoryFlags.Has(Met);
        if (now)
        {
            yield return Careful(Play());
            EndMemory(); // only if something went wrong in it
            StoryFlags.Set(Met); // a save made before starts this scene again
            yield return Careful(SheGoesAhead());
            crowd.Return(0.5f);
        }
        ShowTownspeople(true);
        SheWaits();
        Walks(true);
        if (!Town.IsFirstEvening) GiveBack(); // he has left town in between: he walks as always
        // Until he goes in at her door: OnDestroy gives everything back.
    }

    void OnDestroy() { if (mine) GiveBack(); }

    void LateUpdate() { if (mine) HideHud(); }

    void GiveBack()
    {
        mine = false;
        PeopleWalk = false;
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Stroll = 0f;
        Running = false;
    }

    // ------------------------------------------------------------ the scene

    IEnumerator Play()
    {
        while (GamePause.IsPaused) yield return null; // the light he arrives in

        // 1. The square
        while (Missing() > 0)
        {
            Walks(true);
            Spot here;
            while ((here = Reached()) == null) yield return null;
            Walks(false);
            Hero.Movement.Face(here.at.center - HisFeet);
            yield return Wait(0.45f);
            yield return Say(here.talkId);
            StoryFlags.Set(here.flag);
            yield return Wait(0.25f);
        }
        yield return MakeRoom();
        crowd.Silence(crowdGoesQuiet);
        yield return Wait(crowdGoesQuiet * 0.6f);
        yield return Wait(crowdGoesQuiet * 0.4f);
        yield return Memory();
        yield return Wait(silenceAfter);
        yield return Say("Ashford_1_Shock");
        yield return Wait(1.6f);

        // 2. The woman. He doesn't turn around until she speaks of the lamp.
        yield return Say("Ashford_2_Elda");
        yield return Wait(0.9f);
        Hero.Movement.Face(ToHer);
        yield return Wait(0.9f);
        yield return Say("Ashford_2_Name");
        yield return Wait(1f);
        yield return StepClose();
        yield return Wait(0.35f);
        yield return Say("Ashford_2_Cold");
        yield return Wait(0.7f);

        // 3. The blocked word
        yield return Say("Ashford_3_Word");
        yield return Wait(0.5f);
        yield return TheGuard();
        yield return Say("Ashford_3_Question");
        yield return Wait(1f);

        // 4. Why she listens
        yield return Say("Ashford_4_Stone");
        yield return Wait(0.3f);
    }

    MemoryLight memory;

    // The square as he knows it: a bright day, everybody about. Then what is really there: night, nobody, and somebody behind him.
    // Nothing jumps and nothing ever covers the picture (the user, 2026-12-24: the cut and the full light felt clunky).
    IEnumerator Memory()
    {
        memory = MemoryLight.Open(town.look.gameObject.layer);
        crowd.Return(intoTheDay);
        yield return Wait(crowdFirst);

        // Into the day: the people of the evening go, the light comes, the people he remembers come with it.
        bool day = false;
        for (float t = 0f; t < 1f; t = Mathf.Min(t + Step / intoTheDay, 1f))
        {
            float there = Mathf.SmoothStep(0f, 1f, t);
            town.Show(1f - there);
            memory.Show(there, glare * Mathf.Sin(there * Mathf.PI));
            if (!day && t >= 0.4f)
            {
                day = true; // nobody can be seen now
                GatherTownspeople();
                PeopleWalk = true;
            }
            Fade(townspeople, day ? Part(t, 0.42f, 1f) : 1f - Part(t, 0f, 0.38f));
            yield return null;
        }
        town.Show(0f);
        memory.Show(1f, 0f);
        Fade(townspeople, 1f);

        float until = Time.unscaledTime + dayStays;
        yield return Wait(thoughtAfter);
        yield return Say("Ashford_1_Memory"); // goes on by itself
        while (Time.unscaledTime < until - crowdFirst) yield return null;

        // Back: the sound first, then the people, then the light. She is there when it is night again.
        crowd.SlipAway(crowdFirst + backToNight * 0.5f);
        yield return Wait(crowdFirst);
        Her.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t = Mathf.Min(t + Step / backToNight, 1f))
        {
            float there = 1f - Part(t, 0.1f, 1f);
            town.Show(1f - there);
            memory.Show(there, 0f);
            Fade(townspeople, 1f - Part(t, 0f, 0.6f));
            Fade(new[] { Her.gameObject }, Part(t, 0.5f, 1f));
            yield return null;
        }
        EndMemory();
        ShowTownspeople(false);
    }

    // A slow frame makes it a little longer, not jump.
    static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.05f);
    static float Part(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    readonly Dictionary<SpriteRenderer, float> full = new Dictionary<SpriteRenderer, float>(); // how solid each picture and shadow really is

    void Fade(GameObject[] who, float there)
    {
        foreach (var one in who)
            foreach (var picture in one.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Color c = picture.color;
                if (!full.TryGetValue(picture, out float solid)) full[picture] = solid = c.a;
                c.a = solid * there;
                picture.color = c;
            }
    }

    // Everything as it is outside the memory, wherever it stopped.
    void EndMemory()
    {
        if (memory == null) return;
        memory.Close();
        memory = null;
        PeopleWalk = false;
        crowd.Cut();
        town.Show(1f);
        Fade(townspeople, 1f);
        Fade(new[] { Her.gameObject }, 1f);
    }

    // Everybody at the stop of their way that is nearest to him, but not on top of him or each other, and going on from there.
    void GatherTownspeople()
    {
        var taken = new List<Vector2> { HisFeet };
        foreach (var one in townspeople)
        {
            one.SetActive(true);
            var person = one.GetComponentInChildren<Townsperson>();
            if (person.way.Length < 2) { taken.Add(one.transform.position); continue; }
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < person.way.Length; i++)
            {
                Vector2 at = person.way[i].at;
                float far = Vector2.Distance(at, HisFeet);
                if (far > nearest || taken.Any(t => Vector2.Distance(t, at) < 1.3f)) continue;
                (best, nearest) = (i, far);
            }
            if (best >= 0) person.StandAt(best, person.way[best].look, 0f);
            taken.Add(one.transform.position);
        }
    }

    IEnumerator TheGuard()
    {
        var usual = new[] { guard.stand, guard.breath, guard.blink };
        Vector2 toHim = guard.transform.position - Her.position;
        Turn(toHim.x > 0f ? guardLeft : guardRight);
        yield return Wait(0.7f);
        yield return Say("Ashford_3_Guard", mark =>
        {
            if (mark != "turn") return;
            elda.look = toHim;
            Hero.Movement.Face(guard.transform.position - Hero.transform.position);
        }, guard.transform);
        yield return Wait(0.3f);
        Turn(usual);
        yield return Wait(0.35f);
        elda.look = -ToHer; // and her smile is gone
        Hero.Movement.Face(ToHer);
        yield return Wait(0.35f);
    }

    void Turn(Sprite[] cells) { guard.stand = cells[0]; guard.breath = cells[1]; guard.blink = cells[2]; }

    // She walks ahead, and while she goes the people are back. He may follow as soon as she has a start.
    IEnumerator SheGoesAhead()
    {
        var way = WayToShop();
        elda.look = Vector2.right;
        yield return Wait(0.4f);
        crowd.Return(2f);
        MakeSpace();
        ShowTownspeople(true);
        Fade(townspeople, 0f);
        StartCoroutine(FadePeopleIn(1.4f));
        bool free = false;
        float gone = 0f;
        foreach (var to in way)
        {
            int row = Mathf.Abs(to.x - Her.position.x) > Mathf.Abs(to.y - Her.position.y) ? (to.x < Her.position.x ? 1 : 2) : to.y < Her.position.y ? 0 : 3;
            elda.look = to - (Vector2)Her.position;
            for (float t = 0f; (Vector2)Her.position != to; t += Time.deltaTime)
            {
                Pose(steps[row * 6 + (int)(t / HurriedStep) % 6]);
                Her.position = Vector2.MoveTowards(Her.position, to, herPace * Time.deltaTime);
                gone += herPace * Time.deltaTime;
                if (!free && gone > 3f) { free = true; Walks(true); }
                yield return null;
            }
        }
    }

    const float HurriedStep = 0.065f;

    IEnumerator FadePeopleIn(float seconds)
    {
        for (float t = 0f; t < 1f; t = Mathf.Min(t + Step / seconds, 1f))
        {
            Fade(townspeople, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Fade(townspeople, 1f);
    }

    void SheWaits()
    {
        Her.gameObject.SetActive(true);
        Her.position = waitsAt;
        elda.look = Vector2.zero; // to him, when he is near
        Pose(null);
    }

    // Straight to the free lane along the houses, a little aside first if something is in the way.
    Vector2[] WayToShop()
    {
        Vector2 from = Her.position;
        for (float far = 0f; far <= 5f; far += 0.25f)
            foreach (float dx in new[] { far, -far })
            {
                Vector2 aside = from + Vector2.right * dx, lane = new Vector2(aside.x, laneY);
                if ((far == 0f || CanWalk(from, aside)) && CanWalk(aside, lane)) return new[] { aside, lane, new Vector2(waitsAt.x, laneY), waitsAt };
            }
        return new[] { new Vector2(from.x, laneY), new Vector2(waitsAt.x, laneY), waitsAt };
    }

    // Nobody comes back on top of the two of them.
    void MakeSpace()
    {
        foreach (var one in townspeople)
        {
            var person = one.GetComponentInChildren<Townsperson>(true);
            if (Free(one.transform.position)) continue;
            for (int i = 0; i < person.way.Length; i++)
                if (Free(person.way[i].at)) { person.StandAt(i, person.way[i].look); break; }
        }
        bool Free(Vector2 at) => Vector2.Distance(at, HisFeet) > 1.1f && Vector2.Distance(at, Her.position) > 1.1f;
    }

    // ------------------------------------------------------------ him

    static Vector2 HisFeet => (Vector2)Hero.transform.position + Vector2.down * Feet;
    Vector2 ToHer => (Vector2)Her.position - HisFeet;

    // The player walks him, or he stands.
    void Walks(bool free)
    {
        Hero.Movement.Lead(Vector2.zero);
        Stroll = free ? strollSpeed : 0f;
        Running = !free;
    }

    Spot Reached()
    {
        if (GamePause.IsPaused) return null;
        foreach (var s in spots)
        {
            Vector2 feet = HisFeet, nearest = new Vector2(Mathf.Clamp(feet.x, s.at.xMin, s.at.xMax), Mathf.Clamp(feet.y, s.at.yMin, s.at.yMax));
            if (Vector2.Distance(feet, nearest) < s.near && !StoryFlags.Has(s.flag)) return s;
        }
        return null;
    }

    // ------------------------------------------------------------ where the two of them stand

    // She will stand beside him, behind his back. He stays where he stopped if there is room for her and nothing in front of them;
    // otherwise he walks to the nearest place that has both, before the memory: he is never moved while he can be seen.
    // She is put there, but is only switched on when the memory ends.
    IEnumerator MakeRoom()
    {
        Vector2 feet = HisFeet;
        float faces = Hero.Movement.lastDirection.x < 0f ? -1f : 1f;
        Vector2 his = feet;
        float side = -faces;
        for (float far = 0f; far < 4f; far += 0.25f)
        {
            int around = far == 0f ? 1 : 16;
            for (int i = 0; i < around; i++)
            {
                float turn = i * 2f * Mathf.PI / around;
                Vector2 at = feet + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
                if (!IsClear(at) || far > 0f && !CanWalk(feet, at)) continue;
                foreach (float s in new[] { -faces, faces })
                {
                    if (!IsClear(at + Vector2.right * (s * behindHim))) continue;
                    (his, side, far) = (at, s, 99f);
                    break;
                }
                if (far > 4f) break;
            }
        }
        yield return Wait(0.3f);
        if (his != feet)
        {
            yield return WalkHero(his + Vector2.up * Feet, strollSpeed);
            Hero.Movement.Lead(Vector2.zero);
        }
        Hero.Movement.Face(Vector2.left * side);
        Her.position = his + Vector2.right * (side * behindHim);
        elda.look = Vector2.left * side;
        Pose(null);
    }

    static bool CanWalk(Vector2 from, Vector2 to)
    {
        float step = Mathf.Min(0.25f, 0.25f / Mathf.Max(Vector2.Distance(from, to), 0.01f));
        for (float t = step; t <= 1f; t += step)
            foreach (var c in Physics2D.OverlapBoxAll(Vector2.Lerp(from, to, t) + Vector2.up * 0.1f, new Vector2(0.5f, 0.3f), 0f))
                if (!c.isTrigger && !c.transform.IsChildOf(Hero.transform)) return false;
        return true;
    }

    bool IsClear(Vector2 feet)
    {
        foreach (var c in Physics2D.OverlapBoxAll(feet + Vector2.up * 0.1f, new Vector2(0.5f, 0.3f), 0f))
            if (!c.isTrigger && !c.transform.IsChildOf(Hero.transform) && !townspeople.Any(p => c.transform.IsChildOf(p.transform))) return false; // they will be gone
        var body = new Bounds(feet + Vector2.up * 0.5f, new Vector3(0.4f, 0.8f, 100f));
        foreach (var group in inTheWay)
            foreach (var picture in group.GetComponentsInChildren<SpriteRenderer>())
                if (picture.transform.position.y < feet.y && picture.bounds.Intersects(body)) return false;
        return true;
    }

    // ------------------------------------------------------------ her

    IEnumerator StepClose()
    {
        Vector2 to = HisFeet + ToHer.normalized * closeToHim;
        int row = to.x < Her.position.x ? 1 : 2;
        elda.look = to - (Vector2)Her.position;
        Sfx.Play(Zones.StepSound, 0.5f);
        for (float t = 0f; (Vector2)Her.position != to; t += Time.unscaledDeltaTime)
        {
            Pose(steps[row * 6 + (int)(t / StepSeconds) % 6]);
            Her.position = Vector2.MoveTowards(Her.position, to, Stride / (6f * StepSeconds) * Time.unscaledDeltaTime);
            yield return null;
        }
        Pose(null);
    }

    void Pose(Sprite cell) => elda.pose = cell;
}
