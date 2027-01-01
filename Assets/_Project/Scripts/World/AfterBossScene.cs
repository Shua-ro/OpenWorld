using System.Collections;
using UnityEngine;

/// <summary>
/// Part 11 of Ashford_Script.md, right after the first win over Old Gulper: the room goes quiet, the door grinds open and Elda stands in it.
/// They talk, she goes, the player gets an achievement and the hero his blue screen, and after the fade he is still in the room with the loot.
/// The win itself is saved before this begins (BossRoom). Closed halfway, it starts again from the door as soon as the game is loaded.
/// Later wins don't concern it. The words are in Talks/Ashford/Ashford_11. Placed by Tools > OpenWorld > Ashford > Build Dungeon Story.
/// </summary>
public class AfterBossScene : StoryScene
{
    /// <summary>The scene is over, and with it the sub quest.</summary>
    public const string Over = "Ashford_AfterFight";

    public BossRoom room;
    public NpcSprite elda;
    [Tooltip("Six steps toward the viewer: away from him.")]
    public Sprite[] steps;
    [Tooltip("Her feet: in the doorway, where she stops once more, and out of sight.")]
    public Vector2 inDoor, stopsAt, goneAt;
    [Tooltip("His root: before her, and where he is when a saved game begins with this.")]
    public Vector2 heStands, heStarts;
    [Header("The blue screen")]
    public ScreenBox screenBox;
    public string questTitle;
    public string[] questLines;

    const float Stride = 28f / 48f, StepSeconds = 0.13f; // her walk: ground in one round of six
    const float HisPace = 2.4f;

    const float LensOver = 1.6f; // the middle of the view over her feet: she stands clear of the talk box

    Transform lensSpot; // what the camera follows while she is there
    bool playing; // Running is for all story scenes
    Coroutine drips;

    Transform Her => elda.transform.parent; // elda is only the picture

    void Awake()
    {
        Her.gameObject.SetActive(false);
        if (Story.IsDone("Ashford_After")) return;
        Talks.Prepare("Ashford_11");
        room.Beaten += OnBeaten;
        if (Story.IsDue("Ashford_After") && room.IsBeaten) Begin(); // before the screen fades in
    }

    void Begin()
    {
        Running = playing = true;
        GainBox.Hold = true; // the title and what Elda thinks of him come after the fade
    }

    IEnumerator Start()
    {
        if (!playing) yield break;
        room.HoldDoor(true); // not in Awake: DungeonStory says there who holds it
        yield return Arrival(() => Waypoint.MovePlayer(heStarts));
        Waypoint.MovePlayer(heStarts);
        CameraFollow.SnapAll();
        Hero.Movement.Face(Vector2.down);
        yield return Careful(Play(1.5f));
        yield return Finish();
    }

    void OnBeaten()
    {
        if (playing || !Story.IsDue("Ashford_After")) return;
        Begin();
        room.HoldDoor(true);
        StartCoroutine(FromTheWin());
    }

    IEnumerator FromTheWin()
    {
        yield return Careful(Play(4f)); // he bursts, the loot lands, "LEVEL 8" goes, and then nothing
        yield return Finish();
    }

    IEnumerator Play(float quiet)
    {
        Hero.Movement.Lead(Vector2.zero);
        yield return Wait(quiet);
        Her.position = inDoor;
        elda.look = Vector2.up;
        elda.keepsFace = null;
        Her.gameObject.SetActive(true);
        Hero.Movement.Face(inDoor - (Vector2)Hero.transform.position);
        Sfx.Air(Sound.CaveAir, 2.5f); // the small sounds of the quiet, from the opening door to the black
        Music.Silence(this, 2.5f);
        drips = StartCoroutine(Drips());
        yield return room.OpenDoor();
        yield return Wait(1f);
        lensSpot = new GameObject("CameraSpot").transform;
        lensSpot.SetParent(transform, false);
        lensSpot.position = Her.position + Vector3.up * LensOver;
        Follow(lensSpot);
        yield return WalkHero(heStands, HisPace);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.down);
        yield return Wait(0.6f);

        yield return Say("Ashford_11_Door", mark =>
        {
            if (mark != "turn") return;
            elda.look = Vector2.right;
            elda.keepsFace = "shadow"; // from here her eyes stay hidden until she is gone, also as she walks
        });
        yield return Silence(2.5f);
        yield return Say("Ashford_11_Answer");
        yield return Wait(0.5f);
        yield return SheWalks(stopsAt, lensToo: true);
        yield return Wait(0.5f);
        yield return Say("Ashford_11_Leave");
        yield return Silence(1.3f);
        yield return Say("Ashford_11_Glad");
        yield return Wait(0.3f);
        yield return SheWalks(goneAt);
        Her.gameObject.SetActive(false);
        Follow(Hero.transform);
        yield return Silence(2.5f); // he doesn't answer

        yield return AchievementBox.Show("Tutorial Completed"); // for the player, not for him
        yield return Wait(0.4f);
        yield return screenBox.Play(questTitle, questLines); // he doesn't look at it
        yield return Wait(0.8f);
        yield return Say("Ashford_11_Npc");
        yield return Silence(1.4f);
        yield return Say("Ashford_11_Right");
        yield return Wait(2f);
    }

    // Speed and pictures belong together, or her feet slide.
    IEnumerator SheWalks(Vector2 to, bool lensToo = false)
    {
        elda.look = Vector2.down;
        int heard = 0;
        for (float t = 0f; (Vector2)Her.position != to; t += Time.unscaledDeltaTime)
        {
            int n = (int)(t / StepSeconds);
            var step = steps[n % steps.Length];
            elda.pose = elda.keepsFace == "shadow" ? SmallFaces.InShadow(step) : step;
            if (n / 3 > heard) { heard = n / 3; Sfx.Play(Zones.StepSound, StepLoudness()); }
            Her.position = Vector2.MoveTowards(Her.position, to, Stride * Her.localScale.y / (6f * StepSeconds) * Time.unscaledDeltaTime);
            if (lensToo) lensSpot.position = Her.position + Vector3.up * LensOver;
            yield return null;
        }
        elda.pose = null;
    }

    // Quieter with every step away from the door.
    float StepLoudness()
    {
        float gone = Mathf.Clamp01(Vector2.Distance(inDoor, Her.position) / Vector2.Distance(inDoor, goneAt));
        return Mathf.Pow(1f - gone, 1.5f) * 0.95f + 0.05f;
    }

    // Now and then, never in a beat.
    IEnumerator Drips()
    {
        yield return new WaitForSecondsRealtime(2.5f);
        while (true)
        {
            Sfx.Play(Sound.Drip);
            yield return new WaitForSecondsRealtime(Random.Range(2.2f, 5.5f));
        }
    }

    void Hush(float seconds)
    {
        if (drips != null) StopCoroutine(drips);
        drips = null;
        Sfx.AirOff(seconds);
        Music.Return(2f);
    }

    // Whatever happened before: she is gone, the door is open, he has control in the room.
    IEnumerator Finish()
    {
        Hush(1.2f);
        yield return ScreenFade.To(1f, 1.2f);
        Sfx.Stop(Sound.Drip);
        screenBox.Hide();
        Her.gameObject.SetActive(false);
        room.HoldDoor(false);
        yield return Wait(0.5f);
        StoryFlags.Set(Over);
        GiveBack();
        yield return ScreenFade.To(0f, 0.8f);
    }

    static void Follow(Transform target)
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow follow)) follow.target = target;
    }

    void GiveBack()
    {
        if (Hero != null) Follow(Hero.transform);
        playing = false;
        GainBox.Hold = false;
        GiveControl();
    }

    // As big as he is, like in DungeonStory.
    void Update()
    {
        if (playing && Hero != null) Her.localScale = new Vector3(Hero.transform.localScale.x, Hero.transform.localScale.y, 1f);
    }

    void LateUpdate()
    {
        if (!playing) return;
        HideHud();
        if (Hero != null) Hero.Health.MakeInvulnerable(0.3f); // the world goes on between the talks, and the door is open
    }

    void OnDestroy()
    {
        room.Beaten -= OnBeaten;
        if (!playing) return;
        Hush(0.3f); // left in the middle
        Sfx.Stop(Sound.Drip);
        GiveBack();
    }
}
