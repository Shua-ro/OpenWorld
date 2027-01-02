using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// He registers at the Adventurers Guild (Guild_Registration_Script.md): the clerk, the crystal that shows E and then D, and his card. Talks/Guild/Guild_1.
/// It begins by itself when he comes in. The flag comes only at the very end, so a game closed halfway starts it again; from then on
/// <see cref="GuildClerk"/> opens the map. Placed by Tools > OpenWorld > Ashford > Build Guild Hall.
/// </summary>
public class GuildHallScene : StoryScene
{
    static readonly Color LightE = new Color32(200, 215, 230, 255), LightD = new Color32(80, 130, 255, 255),
        WordE = new Color32(225, 232, 240, 255), WordD = new Color32(130, 180, 255, 255);

    public TownRoom room;
    [Tooltip("His root: inside the door, where the talk stops, at the desk, and where she calls him back.")]
    public Vector2 atDoor, seen, atDesk, leaving;
    [Header("The crystal")]
    public SpriteRenderer crystal;
    public SpriteRenderer glow, letter;
    public Sprite letterE, letterD;
    public Light2D shine;
    [Tooltip("Adventurer 1, who pushes his chair back.")]
    public Transform man;
    [Header("His card")]
    public CanvasGroup card;
    public RectTransform paper;
    public Image portrait;
    public TMP_Text heroName, rank;

    const float Pace = 1.6f * 1.5f, Strength = 1.1f;

    bool playing;

    static bool Due => Story.IsDue("Guild_Register");

    void Awake()
    {
        crystal.enabled = GuildGates.AtWork; // it stays on the desk
        card.gameObject.SetActive(false);
        Glow(0f, LightE);
        if (!Due) return;
        Talks.Prepare("Guild_1");
        Running = playing = true; // before the screen fades in
    }

    IEnumerator Start()
    {
        if (!playing) yield break;
        yield return Arrival(() => Waypoint.MovePlayer(atDoor));
        yield return Skippable(Play(), "Guild_1_Skip");
        StoryFlags.Set(GuildGates.Registered);
        card.gameObject.SetActive(false);
        crystal.enabled = true;
        Glow(0f, LightD);
        room.DoorIsOpen = false;
        if (Skipped)
        {
            Waypoint.MovePlayer(leaving);
            Stand(Vector2.up);
            yield return ScreenFade.To(0f, 0.4f);
        }
        GiveBack();
        SaveGame.Instance.Soon();
    }

    IEnumerator Play()
    {
        Stand(Vector2.up);
        yield return Wait(0.4f);
        yield return WalkHero(seen, Pace);
        Stand(Vector2.up);
        yield return Silence(1.1f); // the talk stops
        yield return Say("Guild_1_Seen");
        DialogueSystem.Instance.ForgetOther(); // the two at the table
        yield return Wait(0.3f);
        yield return WalkHero(atDesk, Pace);
        Stand(Vector2.up);
        yield return Wait(0.5f);
        yield return Say("Guild_1_Desk");
        yield return Silence(2.6f); // a long pause
        yield return Say("Guild_1_Blank");

        yield return Wait(0.5f);
        crystal.enabled = true;
        Sfx.Play(Sound.Cup);
        yield return Wait(0.5f);
        yield return Say("Guild_1_Stone");
        yield return Stone();
        yield return Say("Guild_1_Rank");

        yield return Wait(0.2f);
        Stand(Vector2.right); // at the seven by the fire
        yield return Silence(1.2f);
        Stand(Vector2.up);
        yield return To(1f, 0f, 0.5f, a => Glow(a, LightD));
        yield return Card();
        yield return Say("Guild_1_Gates");

        yield return Wait(0.3f);
        yield return WalkHero(leaving, Pace);
        Stand(Vector2.down);
        yield return Say("Guild_1_Name");
        yield return Silence(0.8f);
        Stand(Vector2.up);
        yield return Wait(0.3f);
        yield return Say("Guild_1_Welcome");
    }

    // E, it holds, then D. A chair scrapes behind him.
    IEnumerator Stone()
    {
        letter.sprite = letterE;
        letter.color = WordE;
        Sfx.Play(Sound.Arrive, 0.4f);
        yield return To(0f, 1f, 0.7f, a => { Glow(a, LightE); Letter(a, WordE); });
        yield return Silence(1.8f);
        for (int i = 0; i < 5; i++) // it can't decide
        {
            bool dim = i % 2 == 0;
            Glow(dim ? 0.45f : 1f, LightE);
            Letter(dim ? 0.45f : 1f, WordE);
            yield return Wait(0.09f);
        }
        letter.sprite = letterD;
        Sfx.Play(Sound.Learn, 0.6f);
        yield return To(0.3f, 1f, 0.35f, a => { Glow(a, Color.Lerp(LightE, LightD, a)); Letter(a, WordD); });
        yield return Wait(0.9f);
        Sfx.Play(Sound.Rummage, 0.7f);
        Vector3 sits = man.localPosition;
        yield return To(0f, 1f, 0.12f, a => man.localPosition = sits + Vector3.up * (Mathf.Round(a * 3f) / 32f));
        yield return Wait(0.5f);
        yield return To(1f, 0f, 0.4f, a => { man.localPosition = sits + Vector3.up * (Mathf.Round(a * 3f) / 32f); Letter(a, WordD); }); // the light stays
    }

    void Glow(float much, Color color)
    {
        glow.color = new Color(color.r, color.g, color.b, much);
        glow.enabled = much > 0f;
        shine.color = color;
        shine.intensity = much * Strength;
        shine.enabled = much > 0f;
        if (much <= 0f) Letter(0f, WordD);
    }

    void Letter(float much, Color color)
    {
        letter.color = new Color(color.r, color.g, color.b, much);
        letter.enabled = much > 0f;
    }

    // She stamps it and slides it across. A key closes it.
    IEnumerator Card()
    {
        portrait.sprite = Talks.FaceOf(Talks.Somebody("You"), "half_smile");
        heroName.text = HeroName.Fill("{name}");
        heroName.fontSize = heroName.text.Length > 9 ? 16f : 32f;
        rank.gameObject.SetActive(false);
        card.alpha = 0f;
        card.gameObject.SetActive(true);
        Sfx.Play(Sound.Page, 0.8f);
        yield return To(0f, 1f, 0.35f, a => { card.alpha = a; paper.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(40f, 0f, a))); });
        yield return Wait(0.5f);
        rank.gameObject.SetActive(true);
        yield return To(1.8f, 1f, 0.1f, a => rank.rectTransform.localScale = Vector3.one * a, false);
        Sfx.Play(Sound.Slam, 0.6f); // the stamp
        yield return Wait(0.6f);
        for (float t = 0f; t < 6f && !GameInput.AdvancePressed && !GameInput.ClickPressed; t += Time.unscaledDeltaTime) yield return null;
        yield return To(1f, 0f, 0.25f, a => card.alpha = a);
        card.gameObject.SetActive(false);
    }

    static IEnumerator To(float from, float to, float seconds, System.Action<float> show, bool soft = true)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            show(Mathf.Lerp(from, to, soft ? Mathf.SmoothStep(0f, 1f, t / seconds) : t / seconds));
            yield return null;
        }
        show(to);
    }

    static void Stand(Vector2 way)
    {
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(way);
    }

    void GiveBack()
    {
        playing = false;
        GiveControl();
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDestroy() { if (playing) GiveBack(); }
}
