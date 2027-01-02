using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The ride to the gate (Ride_To_The_Gate_Script.md): the four trot on the spot and the land rolls past, while Elda and he talk
/// (Talks/RankUnconfirmed/RankUnconfirmed_3); then the gate place. The real hero is hidden in his picture on the horse. Zone AshfordRide,
/// built by Tools > OpenWorld > Ashford > Build Ride To The Gate; art and numbers: Tools/Redesign/Ride/ART.md.
/// </summary>
public class RankRideScene : StoryScene
{
    /// <summary>A horse and who sits on it. They only ever move together, or he leaves the saddle.</summary>
    [Serializable] public class Pair { public SpriteRenderer horse, rider; public Sprite[] trot; public int first; }

    public Pair[] pairs;
    [Tooltip("Elda's picture, and the two of her: looking ahead, looking at him.")]
    public SpriteRenderer elda;
    public Sprite ahead, atHim;
    [Tooltip("Pieces of the road, side by side, and what stands beside it. Each goes back to the right end when it is past.")]
    public Transform[] road, trees;
    public float roadLength, treesLength;
    [Tooltip("His root, hidden, where he sits.")]
    public Vector2 heSits;

    internal const float Frame = 0.08f, Pixel = 1f / 32f, PixelsASecond = 6f / Frame; // together: the hooves don't slide
    const float Behind = -20f; // left of this a piece is past

    internal static readonly int[] Lift = { 1, 0, 0, 1, 0, 0 };

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    float time;
    float[] roadAt, treesAt;
    bool playing;

    /// <summary>He rides alone to one of the Guild's gates (<see cref="GuildGates"/>): short, no words.</summary>
    bool alone;
    /// <summary>He rode to the gate place just now: there he looks at the gate.</summary>
    public static bool RodeThere;
    const float AloneSeconds = 3f;

    static bool Due => Story.IsDue("RankUnconfirmed_Ride");

    void Awake()
    {
        roadAt = Array.ConvertAll(road, t => t.position.x);
        treesAt = Array.ConvertAll(trees, t => t.position.x);
        alone = !Due && GuildGates.CanEnter(GuildGates.Chosen);
        if (alone)
            for (int i = 1; i < pairs.Length; i++) pairs[i].horse.transform.parent.gameObject.SetActive(false); // the first pair is his
        Show();
        if (alone) { Running = playing = true; return; }
        if (!Due) return;
        Running = playing = true;
        Talks.Prepare("RankUnconfirmed_3");
    }

    IEnumerator Start()
    {
        yield return Arrival(Hide);
        Hide();
        if (alone) yield return RideAlone();
        else
        {
            if (playing) yield return Careful(Ride());
            StoryFlags.Set(RankStory.Rode);
        }
        if (!Zones.Travel("AshfordGate", hiddenHero: hidden)) GiveBack(); // else control comes back when this zone goes
    }

    // F, Space, Enter, Esc or a click ends it at once.
    IEnumerator RideAlone()
    {
        for (float t = 0f; t < AloneSeconds; t += Time.unscaledDeltaTime)
        {
            if (t > 0.3f && (GameInput.AdvancePressed || GameInput.CancelPressed || GameInput.ClickPressed)) break;
            yield return null;
        }
        yield return ScreenFade.To(1f, 0.3f);
        RodeThere = true;
    }

    IEnumerator Ride()
    {
        yield return Skippable(Talk(RankStory.WearsArmour), "RankUnconfirmed_3_Skip", costs: Affinity.Elda, scene: RankStory.RideCounts);
        if (!Skipped) yield return ScreenFade.To(1f, 0.8f);
        yield return Wait(0.3f);
    }

    IEnumerator Talk(bool vest)
    {
        yield return Wait(1.6f);
        yield return Say("RankUnconfirmed_3_Why");
        // She looks him over, then looks again.
        yield return Silence(0.4f);
        elda.sprite = atHim;
        yield return Silence(0.8f);
        elda.sprite = ahead;
        yield return Silence(0.6f);
        elda.sprite = atHim;
        yield return Silence(0.6f);
        yield return Say(vest ? "RankUnconfirmed_3_Vest" : "RankUnconfirmed_3_Bare");
        // She rides on for a moment without speaking.
        elda.sprite = ahead;
        yield return Silence(2f);
        elda.sprite = atHim;
        yield return Say(vest ? "RankUnconfirmed_3_PromiseVest" : "RankUnconfirmed_3_PromiseBare");
        yield return Say("RankUnconfirmed_3_Earned");
        elda.sprite = ahead;
        yield return Wait(1.2f);
    }

    // A talk stops the game's clock, the ride goes on.
    void Update()
    {
        if (SkipBox.IsOpen) return;
        time += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Show();
    }

    void Show()
    {
        int frame = (int)(time / Frame);
        foreach (var p in pairs)
        {
            int now = (frame + p.first) % p.trot.Length;
            p.horse.sprite = p.trot[now];
            p.horse.transform.localPosition = p.rider.transform.localPosition = Vector3.up * (Lift[now] * Pixel);
        }
        float gone = Mathf.Floor(time * PixelsASecond) * Pixel;
        Roll(road, roadAt, roadLength, gone);
        Roll(trees, treesAt, treesLength, gone);
    }

    static void Roll(Transform[] pieces, float[] from, float length, float gone)
    {
        float left = Behind - 20f; // a piece of road is 20 long
        for (int i = 0; i < pieces.Length; i++)
        {
            var at = pieces[i].position;
            at.x = left + Mathf.Repeat(from[i] - gone - left, length);
            pieces[i].position = at;
        }
    }

    void Hide()
    {
        Waypoint.MovePlayer(heSits);
        foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; if (!hidden.Contains(r)) hidden.Add(r); }
    }

    void LateUpdate() { if (playing) HideHud(); }

    void GiveBack()
    {
        playing = false;
        Waypoint.Show(hidden);
        ScreenFade.Set(0f);
        GiveControl();
    }

    void OnDestroy()
    {
        if (!playing) return;
        playing = false;
        GiveControl();
    }
}
