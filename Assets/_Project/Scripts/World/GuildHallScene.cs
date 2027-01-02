using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// He registers at the Adventurers Guild (Guild_Registration_Script.md): the clerk, the crystal that shows E and then D (close up), the two who talk about him
/// in bubbles, and his card with its stamp. Talks/Guild/Guild_1.
/// It begins by itself when he comes in. The flag comes only at the very end, so a game closed halfway starts it again; from then on
/// <see cref="GuildClerk"/> opens the map. Placed by Tools > OpenWorld > Ashford > Build Guild Hall.
/// </summary>
public class GuildHallScene : StoryScene
{
    static readonly Color LightE = new Color32(200, 215, 230, 255), LightD = new Color32(80, 130, 255, 255);

    public TownRoom room;
    [Tooltip("His root: inside the door, where the talk stops, at the desk, and where she calls him back.")]
    public Vector2 atDoor, seen, atDesk, leaving;
    [Header("The crystal")]
    public SpriteRenderer crystal;
    public SpriteRenderer glow;
    public Light2D shine;
    [Header("The crystal close up")]
    public CanvasGroup close;
    public Image rings, rays, stone, letter, flash;
    public Sprite stonePale, stoneBlue, letterE, letterD;
    public Sprite[] breaking;
    [Header("The two who talk about him")]
    [Tooltip("Adventurer 1, who pushes his chair back, and Adventurer 2.")]
    public SpriteRenderer man;
    public SpriteRenderer woman;
    public SpeechBubble bubble;
    [Header("His card")]
    public CanvasGroup card;
    public RectTransform paper;
    public Image portrait;
    public TMP_Text heroName;
    public Image stamp;

    const float Pace = 1.6f * 1.5f, Strength = 1.1f;

    bool playing;

    static bool Due => Story.IsDue("Guild_Register");

    void Awake()
    {
        crystal.enabled = GuildGates.AtWork; // it stays on the desk
        card.gameObject.SetActive(false);
        close.gameObject.SetActive(false);
        bubble.Hide();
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
        close.gameObject.SetActive(false);
        bubble.Hide();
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
        yield return Overhear("Guild_1_Seen");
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
        yield return Overhear("Guild_1_Heard");
        yield return Wait(0.2f);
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

    // The view cuts to the stone. An E comes up inside it and holds, the stone cracks, the E breaks apart: D. Then the hall again, and a chair scrapes behind him.
    IEnumerator Stone()
    {
        Sfx.Play(Sound.Arrive, 0.4f);
        yield return To(0f, 1f, 0.3f, a => Glow(a, LightE));
        Look(stonePale, letterE, 0f, LightE, 0.35f);
        rays.enabled = false;
        close.alpha = 1f;
        close.gameObject.SetActive(true);
        yield return Wait(0.35f);
        yield return To(0f, 1f, 0.6f, a => Look(stonePale, letterE, a, LightE, 0.35f + 0.25f * a));
        yield return Silence(1.5f); // it holds
        for (int i = 0; i < breaking.Length; i++)
        {
            Look(breaking[i], null, 0f, Color.Lerp(LightE, LightD, i / 3f), 0.6f + 0.1f * i);
            if (i == 0) Sfx.Play(Sound.StoneCut, 0.5f);
            if (i == 2) Sfx.Play(Sound.StoneCut, 0.8f);
            for (int shake = 0; shake < 3; shake++)
            {
                stone.rectTransform.anchoredPosition = new Vector2(i == 0 ? 0f : shake % 2 == 0 ? 2f : -2f, 0f);
                yield return Wait(0.045f);
            }
        }
        stone.rectTransform.anchoredPosition = Vector2.zero;
        Sfx.Play(Sound.Learn, 0.6f);
        rays.enabled = flash.enabled = true;
        yield return To(1f, 0f, 0.45f, a =>
        {
            Look(stoneBlue, letterD, 1f, LightD, 1f);
            flash.color = new Color(0.86f, 0.93f, 1f, a * 0.55f);
            rays.color = new Color(LightD.r, LightD.g, LightD.b, 1f - a * 0.6f);
        });
        flash.enabled = false;
        yield return Silence(1.5f);
        Glow(1f, LightD); // it stays in the hall
        yield return To(1f, 0f, 0.15f, a => close.alpha = a);
        close.gameObject.SetActive(false);
        yield return Wait(0.35f);
        Sfx.Play(Sound.Rummage, 0.7f);
        Vector3 sits = man.transform.localPosition;
        void Rise(float a) => man.transform.localPosition = sits + Vector3.up * (Mathf.Round(a * 3f) / 32f);
        yield return To(0f, 1f, 0.12f, Rise);
        yield return Wait(0.5f);
        yield return To(1f, 0f, 0.4f, Rise);
    }

    // The close-up: this stone, this letter inside it so far, and so much light behind.
    void Look(Sprite which, Sprite inside, float much, Color color, float light)
    {
        stone.sprite = which;
        letter.enabled = inside != null && much > 0f;
        if (inside != null) letter.sprite = inside;
        letter.color = new Color(1f, 1f, 1f, much);
        rings.color = new Color(color.r, color.g, color.b, light);
    }

    void Glow(float much, Color color)
    {
        glow.color = new Color(color.r, color.g, color.b, much);
        glow.enabled = much > 0f;
        shine.color = color;
        shine.intensity = much * Strength;
        shine.enabled = much > 0f;
    }

    // The two at the table, in bubbles: he only overhears them.
    IEnumerator Overhear(string id) => bubble.Say(Talks.Pick(id), l => l.person.id == "Adventurer1" ? man : woman);

    // She stamps it and slides it across. A key closes it.
    IEnumerator Card()
    {
        portrait.sprite = Talks.FaceOf(Talks.Somebody("You"), "half_smile");
        heroName.text = HeroName.Fill("{name}");
        heroName.fontSize = heroName.text.Length > 9 ? 16f : 32f;
        stamp.enabled = false;
        card.alpha = 0f;
        card.gameObject.SetActive(true);
        Sfx.Play(Sound.Page, 0.8f);
        yield return To(0f, 1f, 0.35f, a => { card.alpha = a; paper.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(40f, 0f, a))); });
        yield return Wait(0.5f);
        stamp.enabled = true;
        yield return To(1.8f, 1f, 0.1f, a => { stamp.rectTransform.localScale = Vector3.one * a; stamp.color = new Color(1f, 1f, 1f, 2f - a); }, false);
        Sfx.Play(Sound.Slam, 0.6f); // it lands, and the card gives way
        foreach (float down in new[] { -3f, -2f, 1f, 0f })
        {
            paper.anchoredPosition = new Vector2(0f, down);
            yield return Wait(0.04f);
        }
        yield return Wait(0.5f);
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
