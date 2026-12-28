using System.Collections;
using UnityEngine;

/// <summary>
/// "Nine Days Late", the end, in Elda's shop: a pair of boots stands before her on the counter. He puts them on, and with <see cref="BootsOn"/> she
/// and Bertram begin to trade (<see cref="Trade.IsOpen"/>). Begins when he comes to the counter; it can't be skipped (the user's choice).
/// The boots are only this flag: no item, no slot, no numbers. Whoever draws him with boots asks for it.
/// Closed after he has put them on, it goes on from there. The words are in Talks/NineDays/NineDays_3.
/// Placed by Tools > OpenWorld > Ashford > Build Nine Days Late.
/// </summary>
public class BootsScene : StoryScene
{
    /// <summary>He wears the boots, for good. Trading is open from this moment on.</summary>
    public const string BootsOn = "NineDays_BootsOn";
    /// <summary>The scene is over, and with it the quest.</summary>
    public const string Over = "NineDays_Done";

    public EldaShopScene shop; // where she and he stand
    [Tooltip("On the counter until he puts them on.")]
    public SpriteRenderer boots;
    [Tooltip("So near to his place before the counter, and it begins.")]
    public float near = 2.4f;
    public string questTitle = "Nine Days Late";

    bool playing; // Running is for all story scenes

    static bool Due => Story.IsDue("NineDays_Shop");

    void Awake()
    {
        boots.enabled = Due && !StoryFlags.Has(BootsOn);
        if (Due) Talks.Prepare("NineDays_3");
    }

    IEnumerator Start() // after the Awake of EldaShopScene, which has put her behind the counter
    {
        if (!Due) yield break;
        if (boots.enabled) LooksDown();
        yield return Arrival();
        while (!NothingElse || Running || !HeIsThere()) yield return null;
        Running = playing = true;
        Hero.Movement.Lead(Vector2.zero);
        yield return Careful(Play());
        PutOn(); // whatever happened before
        shop.elda.pose = null;
        shop.elda.look = Vector2.zero;
        StoryFlags.Set(Over);
        GiveBack();
        GainBox.Quest(questTitle);
    }

    // Before the counter, not behind it with her.
    bool HeIsThere() => Vector2.Distance(Hero.transform.position, shop.heTalks) < near && Hero.transform.position.y < shop.heTalks.y + 0.3f;

    // She doesn't look up: her eyes are down.
    void LooksDown()
    {
        shop.elda.look = Vector2.down;
        shop.elda.pose = shop.elda.front[2];
    }

    IEnumerator Play()
    {
        yield return WalkHero(shop.heTalks, 2.4f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        yield return Wait(0.6f);
        if (!StoryFlags.Has(BootsOn))
        {
            yield return Say("NineDays_3_PutOn");
            yield return Wait(0.5f);
            yield return ScreenFade.To(1f, 0.5f);
            Sfx.Play(Sound.Rummage);
            yield return Wait(1.1f);
            PutOn();
            shop.elda.pose = null; // now she looks
            yield return Wait(0.3f);
            yield return ScreenFade.To(0f, 0.5f);
            yield return Wait(0.8f);
        }
        yield return Say("NineDays_3_Fit");
        yield return Silence(4f);
        yield return Say("NineDays_3_Thanks");
        yield return Wait(0.9f);
        yield return Say("NineDays_3_Buy");
        yield return Wait(0.3f);
    }

    void PutOn()
    {
        boots.enabled = false;
        StoryFlags.Set(BootsOn);
    }

    void GiveBack()
    {
        ScreenFade.Set(0f);
        playing = false;
        GiveControl();
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDestroy()
    {
        if (!playing) return;
        playing = false; // left in the middle: whoever took him away has the screen
        GiveControl();
    }
}
