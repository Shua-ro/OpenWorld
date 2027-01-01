using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Nine Days Late", outside the gate: one of its guards sees the cap in his hands (<see cref="GuardCap"/>), asks, and takes it. It begins when he
/// comes near him. At the end <see cref="Over"/>; then <see cref="BootsScene"/> waits in Elda's shop. Closed halfway, they talk again.
/// The words are in Talks/NineDays/NineDays_2. Placed by Tools > OpenWorld > Ashford > Build Nine Days Late.
/// </summary>
public class CapGuardScene : StoryScene
{
    /// <summary>The guard has the cap.</summary>
    public const string Over = "NineDays_GaveCap";

    public GuardIdle guard;
    [Tooltip("Standing, breathing, blinking: turned to him.")]
    public Sprite[] turned;
    [Tooltip("In front of his chest, only while he holds it.")]
    public SpriteRenderer capInHands;
    [Tooltip("The hero's root, beside the guard, and how near his feet must come to that place.")]
    public Vector2 heStands;
    public float near = 2f;
    public CrowdNoise crowd;

    bool playing; // Running is for all story scenes

    static bool Due => Story.IsDue("NineDays_Guard");

    void Awake()
    {
        capInHands.enabled = false;
        if (!StoryFlags.Has(Over)) Talks.Prepare("NineDays_2");
    }

    IEnumerator Start()
    {
        if (!Due) yield break; // the cap is taken in another zone
        yield return Arrival();
        while (!NothingElse || Running || Vector2.Distance(Hero.transform.position, heStands) > near) yield return null;
        Running = playing = true;
        Hero.Movement.Lead(Vector2.zero);
        yield return Careful(Play());
        yield return Finish();
    }

    IEnumerator Play()
    {
        guard.Instead = turned;
        crowd.Silence(0.8f);
        Music.Silence(this, 0.8f);
        yield return WalkHero(heStands, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.left);
        yield return Wait(0.8f);
        yield return Say("NineDays_2_Ask", who: guard.transform);
        yield return Wait(0.4f);
        yield return HeShakesHisHead();
        yield return Silence(1f);
        capInHands.enabled = true;
        Sfx.Play(Sound.Page, 0.5f); // cloth
        yield return Silence(2f); // he holds it a moment
        yield return Say("NineDays_2_Thanks", who: guard.transform);
        yield return Silence(1f);
    }

    // A moment of black, in which he puts it away.
    IEnumerator Finish()
    {
        Whole();
        yield return ScreenFade.To(1f, 0.4f);
        capInHands.enabled = false;
        guard.Instead = null;
        crowd.Return(0.8f);
        Music.Return(2f);
        StoryFlags.Set(Over);
        yield return Wait(0.2f);
        GiveBack();
        yield return ScreenFade.To(0f, 0.4f);
    }

    void GiveBack()
    {
        Whole();
        playing = false;
        GiveControl();
    }

    void OnDestroy() { if (playing) GiveBack(); }

    // ------------------------------------------------------------ his head

    const int HeadRows = 56; // of his picture, from the top

    SpriteRenderer body, head;
    Sprite before;
    readonly Dictionary<Sprite, (Sprite head, Sprite rest)> cut = new();
    float turn; // the head, in his pixels to the side
    bool shaking;

    IEnumerator HeShakesHisHead()
    {
        var sword = Hero.GetComponentInChildren<HeldSword>(true);
        if (sword == null) yield break;
        body = sword.body;
        head = new GameObject("Head").AddComponent<SpriteRenderer>();
        head.transform.SetParent(body.transform, false);
        head.sharedMaterial = body.sharedMaterial;
        head.sortingLayerID = body.sortingLayerID;
        head.sortingOrder = body.sortingOrder;
        shaking = true;
        foreach (float to in new[] { -1f, 1f, -1f, 1f })
        {
            turn = to;
            yield return Wait(0.2f);
        }
        turn = 0f;
        yield return Wait(0.1f);
        Whole();
    }

    // The Animator writes the body every frame, so it is cut in two here, after it.
    void CutHead()
    {
        var now = body.sprite;
        if (now != null && (before == null || now != cut[before].rest))
        {
            before = now;
            if (!cut.ContainsKey(now))
            {
                Rect r = now.rect;
                float under = r.height - HeadRows;
                Sprite Part(float y, float height) => Sprite.Create(now.texture, new Rect(r.x, r.y + y, r.width, height), new Vector2(now.pivot.x / r.width, (now.pivot.y - y) / height), now.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                cut[now] = (Part(under, HeadRows), Part(0f, under));
            }
        }
        if (before == null) return;
        body.sprite = cut[before].rest;
        head.sprite = cut[before].head;
        head.color = body.color;
        head.enabled = body.enabled;
        head.transform.localPosition = Vector3.right * (turn / before.pixelsPerUnit);
    }

    void Whole()
    {
        shaking = false;
        if (head != null) Destroy(head.gameObject);
        if (body != null && before != null && body.sprite == cut[before].rest) body.sprite = before;
        foreach (var (top, rest) in cut.Values) { Destroy(top); Destroy(rest); }
        cut.Clear();
        before = null;
    }

    void LateUpdate()
    {
        if (!playing) return;
        HideHud();
        if (shaking) CutHead();
    }
}
