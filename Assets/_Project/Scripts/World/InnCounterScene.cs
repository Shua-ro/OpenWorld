using System.Collections;
using UnityEngine;

/// <summary>
/// "A Place to Stay" at the counter of the inn: he walks up and asks for a room (Talks/PlaceToStay/PlaceToStay_1, Ask), then "Pay 5 bronze" with F or
/// a click takes the money once (Pay). With less than 5 bronze a tip sends him to sell something. Once paid it does nothing more.
/// </summary>
public class InnCounterScene : StoryScene, IClickable
{
    [Tooltip("Where he stands to talk (his root).")]
    public Vector2 heTalks;
    [Tooltip("Where his feet are when he is at the counter.")]
    public Rect reach;
    [Tooltip("The innkeeper's feet.")]
    public Vector2 herFeet;

    bool playing, tip;

    static bool Due => Story.IsDue("PlaceToStay_Room");
    bool InReach => Hero != null && reach.Contains(Hero.transform.position + Vector3.down * (0.4375f * Hero.transform.localScale.y));
    bool Offers => Due && StoryFlags.Has(InnStay.Asked) && !Running;

    void Awake()
    {
        if (StoryFlags.Has(InnStay.Out)) StoryFlags.Set(InnStay.Found);
        if (Due) Talks.Prepare("PlaceToStay_1");
    }

    IEnumerator Start()
    {
        if (!Due || StoryFlags.Has(InnStay.Asked)) yield break;
        yield return Arrival();
        while (!NothingElse || Running || !InReach) yield return null;
        yield return Scene(Ask());
    }

    IEnumerator Scene(IEnumerator part)
    {
        Running = playing = true;
        Hero.Movement.Lead(Vector2.zero);
        yield return Careful(part);
        ScreenFade.Set(0f);
        playing = false;
        GiveControl();
    }

    IEnumerator ToTheCounter()
    {
        yield return WalkHero(heTalks, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        yield return Wait(0.3f);
    }

    IEnumerator Ask()
    {
        yield return ToTheCounter();
        yield return Say("PlaceToStay_1_Ask");
        StoryFlags.Set(InnStay.Asked);
    }

    IEnumerator Pay()
    {
        yield return ToTheCounter();
        if (!StoryFlags.Has(InnStay.Taken))
        {
            Money.Add(-InnStay.Price);
            StoryFlags.Set(InnStay.Taken);
            Sfx.Play(Sound.Pickup);
        }
        yield return Say("PlaceToStay_1_Pay");
        StoryFlags.Set(InnStay.Paid);
        SaveGame.Instance.Soon();
    }

    bool Short => !StoryFlags.Has(InnStay.Taken) && Money.Amount < InnStay.Price;

    void TryToPay()
    {
        if (Short) Sfx.Play(Sound.Refused);
        else StartCoroutine(Scene(Pay()));
    }

    void OnEnable() => Clickables.Add(this);
    bool IClickable.CanClick => Offers && Player.Instance != null;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, herFeet, 1f, 2.4f);
    Vector2 IClickable.Spot => Clickables.OverFeet(reach.center);
    bool IClickable.InReach => InReach;
    void IClickable.Use() => TryToPay();

    void Update()
    {
        bool show = Offers && NothingElse && InReach;
        if (show) TipBox.Show(Short ? null : new[] { GameInput.InteractKey }, Short ? "A room is 5 bronze. Sell something to Elda." : "Pay 5 bronze");
        else if (tip) TipBox.Hide();
        tip = show;
        if (show && !GamePause.JustEnded && GameInput.InteractPressed && PlayerInteractor.KeyTarget == null) TryToPay();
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
        playing = false; // left in the middle: whoever took him away has the screen
        GiveControl();
    }
}
