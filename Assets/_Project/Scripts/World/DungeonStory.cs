using System.Collections;
using UnityEngine;

/// <summary>
/// Parts 9 and 10 of Ashford_Script.md, in the dungeon behind the gate of Ashford. Just inside, the two of them talk in subtitles while the
/// player already walks (<see cref="Entered"/>). Elda goes ahead unseen and waits at the boss room; when he comes near, they talk in the
/// usual box, the boss room video plays, and he is inside alone (<see cref="Over"/>). BossRoom starts the fight, and one line lies over its
/// start. After that, and after a death, the boss room is an ordinary one. Placed by Tools > OpenWorld > Ashford > Build Dungeon Story.
/// </summary>
public class DungeonStory : StoryScene
{
    /// <summary>The talk just inside the gate is over.</summary>
    public const string Entered = "Ashford_InsideTalk";
    /// <summary>The video was seen; he is alone with the boss.</summary>
    public const string Over = "Ashford_BossVideo";

    // Not in a box, so not in Dialogue/. The recordings are Resources/Voice/Ashford_9_Entrance_1 to _5 and Ashford_10_Fight_1; Tools/Voice/lines.py has the words too.
    static readonly (bool his, string words)[] Entrance =
    {
        (true, "(...It's cold.)"),
        (false, "It looks like an E."),
        (true, "It always does."),
        (false, "Then lead the way. You claim to know this place."),
    };
    const string FightLine = "(Sorry, Elda. I have to beat this one alone.)";
    const string Video = "Videos/BossRoom"; // in Resources

    static readonly Color32 HisColor = new(150, 200, 240, 255), HerColor = new(246, 160, 176, 255);

    public BossRoom room;
    public NpcSprite elda;
    public Sprite withSword;
    [Tooltip("Her feet: just inside the gate, and beside the door of the boss room.")]
    public Vector2 atEntrance, atDoor;
    [Tooltip("So near to her at the door, and the talk begins.")]
    public float near = 3.5f;
    [Tooltip("Where he stands after the video.")]
    public Vector2 insideRoom;
    public DialogueData doorTalk;

    bool playing; // Running is for all story scenes
    bool ahead;   // she is at the door

    Transform Her => elda.transform.parent; // elda is only the picture

    bool Due => StoryFlags.Has(GateScene.Over) && !StoryFlags.Has(Over) && !StoryFlags.Has(room.beatenFlag);

    static bool Busy => Hero == null || DialogueSystem.Instance == null || Zones.Travelling || RespawnManager.IsDying || GamePause.IsPaused;

    void Awake()
    {
        elda.look = Vector2.right; // never mirrored
        elda.pose = withSword;
        ahead = StoryFlags.Has(Entered);
        Her.position = ahead ? atDoor : atEntrance;
        Her.gameObject.SetActive(Due);
        room.HoldDoor(Due); // it opens after their talk
    }

    IEnumerator Start()
    {
        if (!Due) yield break;
        while (Busy) yield return null;
        // Loaded near the boss room: she is there at once, or he would stand alone before a shut door.
        if (!ahead && Vector2.Distance(Hero.transform.position, atDoor) < Vector2.Distance(Hero.transform.position, atEntrance)) GoAhead();

        var talk = StoryFlags.Has(Entered) ? null : StartCoroutine(TalkInside());
        while (Busy || !ahead || Vector2.Distance(Hero.transform.position, atDoor) > near) yield return null;

        if (talk != null) StopCoroutine(talk);
        Subtitle.Clear();
        StoryFlags.Set(Entered);
        StoryFlags.Set(BossRoom.Found);
        Running = playing = true;
        yield return Careful(AtTheDoor());
        yield return Alone();
    }

    void Update()
    {
        // As big as he is: outside the town he is larger than the pictures. Every frame, because the zone he leaves gives him his size back late.
        if (Hero != null) Her.localScale = new Vector3(Hero.transform.localScale.x, Hero.transform.localScale.y, 1f);

        // She goes ahead only while neither place is on the screen.
        if (ahead || Busy || !Her.gameObject.activeSelf || OnScreen(atEntrance) || OnScreen(atDoor)) return;
        GoAhead();
    }

    void GoAhead()
    {
        ahead = true;
        Her.position = atDoor;
    }

    static bool OnScreen(Vector2 feet)
    {
        var lens = Camera.main;
        if (lens == null) return true;
        Vector2 off = feet + Vector2.up - (Vector2)lens.transform.position;
        float half = lens.orthographicSize;
        return Mathf.Abs(off.x) < half * lens.aspect + 2f && Mathf.Abs(off.y) < half + 2f;
    }

    // ------------------------------------------------------------ part 9

    IEnumerator TalkInside()
    {
        while (Busy) yield return null;
        yield return new WaitForSeconds(1.5f);
        for (int i = 0; i < Entrance.Length; i++)
        {
            while (Busy) yield return null;
            Speak("Ashford_9_Entrance", i, Entrance[i].his, Entrance[i].words);
            while (Subtitle.Showing) yield return null;
            yield return new WaitForSeconds(0.5f);
        }
        StoryFlags.Set(Entered); // only now: closed halfway, they talk again
    }

    static void Speak(string talk, int line, bool his, string words) =>
        Subtitle.Say(Sfx.Recording(talk, line), words, his ? HeroName.Speaker : "Elda", his ? HisColor : HerColor, thought: words.StartsWith("("));

    IEnumerator AtTheDoor()
    {
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(atDoor - (Vector2)Hero.transform.position);
        yield return Say(doorTalk);
        yield return Silence(1.2f); // he doesn't answer
        yield return room.OpenDoor();
        yield return Wait(0.6f);

        // ---- part 10
        GamePause.Request(this); // no slime reaches him behind the video
        yield return ScreenFade.To(1f, 0.6f);
        yield return Prologue.Play(Video);
    }

    // Whatever happened before: he is inside, she is out.
    IEnumerator Alone()
    {
        Her.gameObject.SetActive(false);
        room.HoldDoor(false);
        Waypoint.MovePlayer(insideRoom);
        Hero.Movement.Face(Vector2.up);
        CameraFollow.SnapAll();
        StoryFlags.Set(Over);
        GiveBack();
        Speak("Ashford_10_Fight", 0, true, FightLine); // as soon as the video ends, over the start of the fight
        yield return ScreenFade.To(0f, 0.4f);
    }

    void GiveBack()
    {
        GamePause.Release(this);
        ShowHud();
        playing = Running = false;
    }

    void LateUpdate() { if (playing && Running) HideHud(); }

    void OnDestroy() { if (playing) GiveBack(); }
}
