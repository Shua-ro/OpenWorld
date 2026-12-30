using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "A Place to Stay", his bed: "Sleep" with F or a click. He lies down (a picture of him in the bed, the real one hidden beside it), the bed gives,
/// his thought, black, and it is the next morning (<see cref="DayClock.Sleep"/>). Closed in between, "Sleep" is asked again.
/// After that first night the bed is his: he can sleep there whenever he likes, free, without the thought.
/// </summary>
public class InnBedScene : StoryScene, IClickable
{
    [Tooltip("His root beside the bed, and where he stands in the morning.")]
    public Vector2 beside, wake;
    [Tooltip("Where his feet are when he is at the bed.")]
    public Rect reach;
    public SpriteRenderer bed, blanket, sleeper;
    public Sprite bedMade, bedSlept, eyesClosed;
    public string questTitle = "A Place to Stay";

    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();
    bool playing, tip, first, justUp; // first: the night of the story. justUp: not asked again before he has stepped away from the bed

    static bool Due => Story.IsDue("PlaceToStay_Bed");
    bool InReach => Hero != null && reach.Contains(Hero.transform.position + Vector3.down * (0.4375f * Hero.transform.localScale.y));
    bool Offers => (Due || StoryFlags.Has(InnStay.Slept) && !justUp) && !Running;

    void Awake()
    {
        sleeper.enabled = blanket.enabled = false;
        bed.sprite = bedMade;
        if (Due) Talks.Prepare("PlaceToStay_1");
    }

    IEnumerator Sleep()
    {
        Running = playing = true;
        first = Due;
        Hero.Movement.Lead(Vector2.zero);
        yield return Careful(Night());
        yield return Morning(); // whatever happened before
    }

    IEnumerator Night()
    {
        yield return WalkHero(beside, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.down);
        yield return ScreenFade.To(1f, 0.35f);
        foreach (var r in Hero.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
        bed.sprite = bedSlept;
        sleeper.sprite = HeroOutfits.Dress(eyesClosed);
        sleeper.enabled = blanket.enabled = true;
        yield return ScreenFade.To(0f, 0.35f);
        yield return Wait(0.5f);
        yield return Give(); // the creak: there is no sound of it yet
        yield return Wait(1.2f);
        if (first)
        {
            yield return Say("PlaceToStay_1_Sleep");
            yield return Wait(1f);
        }
        yield return ScreenFade.To(1f, 1.2f);
        yield return Wait(1f);
    }

    // The bed, he and the blanket one pixel down and back.
    IEnumerator Give()
    {
        Move(Vector3.down / 32f);
        yield return Wait(0.18f);
        Move(Vector3.up / 32f);
    }

    void Move(Vector3 by)
    {
        bed.transform.position += by;
        sleeper.transform.position += by;
        blanket.transform.position += by;
    }

    IEnumerator Morning()
    {
        yield return ScreenFade.To(1f, 0.1f);
        DayClock.Sleep();
        StoryFlags.Set(InnStay.Slept);
        sleeper.enabled = blanket.enabled = false;
        bed.sprite = bedMade;
        Waypoint.Show(hidden);
        hidden.Clear();
        Waypoint.MovePlayer(wake);
        Hero.Movement.Face(Vector2.down);
        yield return Wait(0.8f);
        yield return ScreenFade.To(0f, 1.2f);
        playing = false;
        justUp = true;
        GiveControl();
        SaveGame.Instance.Soon();
        if (first) GainBox.Quest(questTitle);
    }

    void OnEnable() => Clickables.Add(this);
    bool IClickable.CanClick => Offers && Player.Instance != null;
    bool IClickable.IsUnder(Vector2 point) => Mathf.Abs(point.x - bed.transform.position.x) < 1f && point.y > bed.transform.position.y && point.y < bed.transform.position.y + 3f;
    Vector2 IClickable.Spot => Clickables.OverFeet(beside + Vector2.down * 0.66f);
    bool IClickable.InReach => InReach;
    void IClickable.Use() => StartCoroutine(Sleep());

    void Update()
    {
        justUp &= InReach;
        bool show = Offers && NothingElse && InReach;
        if (show) TipBox.Show(new[] { GameInput.InteractKey }, Due ? "Sleep" : "Sleep until morning");
        else if (tip) TipBox.Hide();
        tip = show;
        if (show && !GamePause.JustEnded && GameInput.InteractPressed && PlayerInteractor.KeyTarget == null) StartCoroutine(Sleep());
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDisable()
    {
        Clickables.Remove(this);
        if (tip) TipBox.Hide();
        tip = false;
    }

    void OnDestroy()
    {
        if (!playing) return;
        playing = false;
        GiveControl();
    }
}
