using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>
/// The first story scene in Ashford, parts 1 to 4 of Ashford_Script.md: he walks out of the courtyard into the square,
/// recognises it, and Elda finds him. It plays once, on the evening he arrives from the clearing; the flag <see cref="Met"/> is
/// set at its end. Closed halfway, it starts again from the warp stone. Saves that know Ashford by day never get it.
/// The words are in Dialogue/Ashford_*, everything is placed by Tools > OpenWorld > Ashford > Build Story.
///
/// PART 5 (her shop) goes into <see cref="AfterTheSquare"/>.
/// </summary>
public class AshfordScene : StoryScene
{
    /// <summary>Parts 1 to 4 are over: she told him to come to her shop. Part 5 starts from here.</summary>
    public const string Met = "Ashford_MetElda";

    [Serializable]
    public class Guard
    {
        public GuardIdle who;
        public Sprite[] turned;      // stand, breath, blink, facing the hero
        public Vector2 firstStep, secondStep;
        [NonSerialized] public Vector3 post;
        [NonSerialized] public Sprite[] usual;
    }

    [Header("Where he walks (his root), from the warp stone to the first view of the square")]
    public Vector2[] way;
    public float strollSpeed = 2.3f;

    [Header("Elda (switched off outside the scene)")]
    public NpcSprite elda;
    public Sprite handRaised;
    public Vector2 heardFrom, besideHim; // she stands at the first from the start and watches him
    public float herSpeed = 1.5f;

    public Guard[] guards;
    public CrowdNoise crowd;

    [Header("Words")]
    public DialogueData squareTalk;
    public DialogueData shockTalk, voiceTalk, nameTalk, scaredTalk, wordTalk, angerTalk, waitTalk, stoneTalk;

    const float Pixel = 1f / 48f;

    Transform Her => elda.transform.parent; // elda is only the picture

    static bool Due => StoryFlags.Has(Town.Evening) && !StoryFlags.Has(Town.Day) && !StoryFlags.Has(Met);

    void Awake()
    {
        Her.gameObject.SetActive(false);
        Running = Due; // before the screen fades in
        if (!Running) return;
        townspeople = FindObjectsByType<Townsperson>().Where(p => p.name == "Sprite").Select(p => p.transform.parent.gameObject).ToArray();
        ShowTownspeople(false);
        crowd.Silence(0f);
    }

    // The square is empty while the two of them talk (the user, 2026-12-24). The guards and the trader in his stall stay:
    // he is part of the stall and not called "Sprite".
    GameObject[] townspeople = Array.Empty<GameObject>();

    void ShowTownspeople(bool there)
    {
        foreach (var one in townspeople) one.SetActive(there);
    }

    IEnumerator Start()
    {
        if (!Running) yield break;
        // A save made halfway: back to the stone while the screen is still black.
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null) Waypoint.MovePlayer(way[0]);
            yield return null;
        }
        yield return Careful(Play());
        yield return Finish();
    }

    void OnDestroy()
    {
        LetGoOfCamera();
        if (Running) GiveBack();
    }

    void LateUpdate() { if (Running) HideHud(); }

    void GiveBack()
    {
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Running = false;
    }

    // ------------------------------------------------------------ the scene

    IEnumerator Play()
    {
        while (GamePause.IsPaused) yield return null; // the light he arrives in
        PlaceElda(heardFrom);
        yield return Wait(0.7f);

        // 1. The square
        for (int i = 1; i < way.Length; i++) yield return WalkHero(way[i]);
        Hero.Movement.Lead(Vector2.zero);
        elda.look = Vector2.left;
        yield return Wait(0.6f);
        yield return Say(squareTalk);
        StartCoroutine(PushIn(2.4f));
        yield return Wait(2.6f);
        yield return Say(shockTalk);

        // 2. The woman. She stood there all along.
        LetGoOfCamera();
        yield return Say(voiceTalk);
        Hero.Movement.Face(Vector2.right);
        yield return Walk(besideHim, herSpeed);
        yield return Wait(0.3f);
        yield return Say(nameTalk);
        yield return Flinch();
        yield return Say(scaredTalk);

        // 3. The blocked word
        yield return Wait(0.3f);
        yield return Say(wordTalk);
        yield return Wait(0.35f);
        yield return Walk(besideHim + Vector2.left * 0.15f, 1.6f); // up to him, angry
        yield return Say(angerTalk);
        yield return GuardsStep(g => g.firstStep, 2.2f, turn: true);
        yield return Say(waitTalk);

        // 4. Why she listens
        StartCoroutine(GuardsStep(g => g.secondStep, 1.2f, turn: false));
        yield return Wait(0.25f);
        elda.pose = handRaised;
        Sfx.Play(Sound.Dash, 0.35f);
        yield return Wait(1.1f);
        elda.pose = null;
        yield return Wait(0.3f);
        yield return Say(stoneTalk);
    }

    IEnumerator Finish()
    {
        yield return ScreenFade.To(1f, 0.6f);
        LetGoOfCamera();
        ShowTownspeople(true); // while the screen is black
        crowd.Return(0.5f);
        elda.pose = null;
        Her.gameObject.SetActive(false);
        foreach (var g in guards) BackToPost(g);
        yield return AfterTheSquare();
        StoryFlags.Set(Met); // only now: a save made before starts from the beginning
        yield return Wait(0.4f);
        GiveBack();
        yield return ScreenFade.To(0f, 0.6f);
    }

    /// <summary>
    /// The screen is black, she is gone and the player still has no control. PART 5 STARTS HERE: take him into her shop.
    /// Until her shop is drawn nothing happens and he stays in the evening square. Saves made after this have the flag
    /// <see cref="Met"/>, so give those a way into part 5 as well (for example at her door).
    /// </summary>
    IEnumerator AfterTheSquare() { yield break; }

    // ------------------------------------------------------------ people moving

    IEnumerator WalkHero(Vector2 to)
    {
        float left = Vector2.Distance(Hero.transform.position, to) / strollSpeed * 1.5f + 1f;
        while (true)
        {
            Vector2 d = to - (Vector2)Hero.transform.position;
            if (d.magnitude < 0.05f) yield break;
            if ((left -= Time.deltaTime) < 0f) { Waypoint.MovePlayer(to); yield break; } // something stands in his way: never stuck
            Hero.Movement.Lead(d / 0.12f, strollSpeed); // slower over the last bit
            yield return null;
        }
    }

    void PlaceElda(Vector2 at)
    {
        Her.gameObject.SetActive(true);
        elda.pose = null;
        elda.look = Vector2.zero;
        Her.position = Standing(at);
    }

    // z makes them count from their feet, like the hero.
    static Vector3 Standing(Vector2 at) => new Vector3(at.x, at.y, -SortAtFeetDepth);
    const float SortAtFeetDepth = 0.4375f;

    // She has no steps drawn: her skirt hides the feet, so she only goes up and down a pixel.
    IEnumerator Walk(Vector2 to, float speed)
    {
        elda.look = to - (Vector2)Her.position;
        var body = elda.transform;
        float walked = 0f;
        int steps = 0;
        while ((Vector2)Her.position != to)
        {
            float step = speed * Time.unscaledDeltaTime;
            Her.position = Standing(Vector2.MoveTowards(Her.position, to, step));
            walked += step;
            body.localPosition = new Vector3(0f, (int)(walked / 0.35f) % 2 * Pixel);
            if ((int)(walked / 0.7f) > steps) { steps++; Sfx.Play(Zones.StepSound, 0.5f); }
            yield return null;
        }
        body.localPosition = Vector3.zero;
    }

    // A small jump back.
    IEnumerator Flinch()
    {
        elda.look = Vector2.left;
        Vector2 from = Her.position, to = from + Vector2.right * 0.3f;
        var body = elda.transform;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.18f)
        {
            Her.position = Standing(Vector2.Lerp(from, to, t));
            body.localPosition = new Vector3(0f, Mathf.Round(Mathf.Sin(t * Mathf.PI) * 5f) * Pixel);
            yield return null;
        }
        Her.position = Standing(to);
        body.localPosition = Vector3.zero;
        yield return Wait(0.35f);
    }

    IEnumerator GuardsStep(Func<Guard, Vector2> to, float speed, bool turn)
    {
        foreach (var g in guards)
        {
            if (!turn) continue;
            g.post = g.who.transform.position;
            g.usual = new[] { g.who.stand, g.who.breath, g.who.blink };
            Turn(g, g.turned);
        }
        if (turn) yield return Wait(0.25f);
        for (bool moving = true; moving;)
        {
            moving = false;
            foreach (var g in guards)
            {
                var t = g.who.transform;
                Vector2 next = Vector2.MoveTowards(t.position, to(g), speed * Time.unscaledDeltaTime);
                moving |= next != to(g);
                t.position = new Vector3(next.x, next.y, t.position.z);
            }
            yield return null;
        }
        Sfx.Play(Zones.StepSound, 0.7f);
    }

    static void Turn(Guard g, Sprite[] cells) { g.who.stand = cells[0]; g.who.breath = cells[1]; g.who.blink = cells[2]; }

    static void BackToPost(Guard g)
    {
        if (g.usual == null) return;
        g.who.transform.position = g.post;
        Turn(g, g.usual);
    }
}
