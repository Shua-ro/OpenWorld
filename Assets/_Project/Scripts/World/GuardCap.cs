using System.Collections;
using UnityEngine;

/// <summary>
/// "Nine Days Late" (Nine_Days_Late_Script.md), the beginning: the purple cap of a dead guard lies where Old Gulper fell, once part 11 is over.
/// F or a click, he thinks one line, and has it. It is only the story flag <see cref="Taken"/>, no item: it needs no room in the bag and can't be
/// dropped, sold or lost. If he left it behind and the boss is back, it lies just inside the door, where nobody has to fight for it.
/// While it lies there nothing leads out of the dungeon (<see cref="Keeps"/>): the boss room's door stays shut behind him, the altar and the town
/// portal refuse, and dying doesn't send him to Ashford.
/// Next: <see cref="CapGuardScene"/>. Placed by Tools > OpenWorld > Ashford > Build Nine Days Late.
/// </summary>
public class GuardCap : StoryScene, IClickable
{
    /// <summary>He has picked it up.</summary>
    public const string Taken = "NineDays_HasCap";

    public BossRoom room;
    [Tooltip("The picture, with the quest's arrow on it.")]
    public GameObject cap;
    [Tooltip("His feet must be in this oval around it.")]
    public Vector2 reach = new Vector2(1.2f, 0.9f);
    public string prompt = "Pick up";
    [Tooltip("From BossRoom.Entry, when the boss is back: so near the door that he does not wake.")]
    public Vector2 besideDoor = new Vector2(0.6f, -0.3f);

    const float Feet = 0.4375f; // under his root, at size 1
    const float DeepInside = 0.75f; // his body ends 0.68 under his root: from here the door cannot shut on him

    bool playing; // Running is for all story scenes
    bool showing;

    /// <summary>Its tip is up: the portal's waits.</summary>
    public static bool HeroIsAtIt { get; private set; }

    static bool Due => Story.IsDue("NineDays_Cap");

    /// <summary>What a way out says while it is locked: the words of the quest step.</summary>
    public const string SearchFirst = "Search the boss room first";

    /// <summary>He is in this zone and may not leave it: the cap still lies in the boss room. The one rule for every way out.</summary>
    public static bool Keeps(string zone) => zone == Zones.Dungeon && Due;

    /// <summary>
    /// The door stays shut for the cap: only once Old Gulper is dead, and only with him in the room, or he would stand before a shut door. It shuts when
    /// he is past the doorway (<paramref name="deep"/>) and stays so until he has the cap or is somewhere else (<paramref name="inside"/>).
    /// </summary>
    public static bool ShutsDoor(bool shut, bool beaten, bool inside, bool deep) => Due && beaten && inside && (shut || deep);

    bool doorShut; // by this, not by the fight or a story scene

    Vector2 At => cap.transform.position;

    void Awake()
    {
        cap.SetActive(false);
        if (!StoryFlags.Has(Taken)) Talks.Prepare("NineDays_1");
    }

    void OnEnable() => Clickables.Add(this);

    void OnDisable()
    {
        Clickables.Remove(this);
        Tip(false);
    }

    bool Free => cap.activeSelf && !playing && !StoryScene.Running && NothingElse && !room.Fighting;

    bool IClickable.CanClick => Free;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, At, 0.6f, 0.8f);
    Vector2 IClickable.Spot => At;
    bool IClickable.InReach => HeroIsHere();
    void IClickable.Use() => Take();

    void Update()
    {
        if (playing) return;
        KeepDoor();
        if (cap.activeSelf != Due)
        {
            if (!cap.activeSelf) cap.transform.position = Place();
            cap.SetActive(!cap.activeSelf);
        }
        bool here = Free && HeroIsHere();
        Tip(here);
        if (here && GameInput.InteractPressed && PlayerInteractor.KeyTarget == null && DialogueSystem.Instance.ClosedFrame != Time.frameCount) Take();
    }

    // Only on a change: DungeonStory and AfterBossScene hold the door too, both done before the cap is there.
    void KeepDoor()
    {
        if (Hero == null || Zones.Travelling || StoryScene.Running) return;
        Vector2 at = Hero.transform.position;
        bool inside = room.floor.Contains(at);
        bool shut = ShutsDoor(doorShut, room.IsBeaten, inside, inside && at.y > room.floor.yMin + DeepInside);
        if (shut == doorShut) return;
        doorShut = shut;
        if (shut) room.HoldDoor(true);
        else if (!Due) StartCoroutine(room.OpenDoor()); // he has it
        else room.HoldDoor(false); // he is somewhere else
    }

    Vector2 Place()
    {
        if (!room.IsBeaten) return room.Entry + besideDoor;
        return room.floor.Contains(BossRoom.Fell) ? BossRoom.Fell : room.floor.center;
    }

    bool HeroIsHere()
    {
        if (Hero == null) return false;
        Vector2 feet = Hero.transform.position + Vector3.down * (Feet * Hero.transform.localScale.y);
        return ((feet - At) / reach).sqrMagnitude < 1f;
    }

    void Tip(bool on)
    {
        if (on) TipBox.Show(new[] { GameInput.InteractKey }, prompt);
        else if (showing) TipBox.Hide();
        showing = HeroIsAtIt = on;
    }

    void Take()
    {
        if (!Free) return;
        Running = playing = true;
        Tip(false);
        StartCoroutine(HeTakesIt());
    }

    IEnumerator HeTakesIt()
    {
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.down);
        cap.SetActive(false);
        Sfx.Play(Sound.Pickup);
        yield return Wait(0.5f);
        yield return Careful(Say("NineDays_1_Cap"));
        StoryFlags.Set(Taken); // closed before this, it lies there again
        playing = false;
        GiveControl();
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDestroy() { if (playing) GiveControl(); }
}
