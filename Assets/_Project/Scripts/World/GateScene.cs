using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Part 8 of Ashford_Script.md, in the square: people have moved aside, the guards stand in a row, Elda drags him past them to the gate
/// and lets go, and the blue screen gives him the main quest. It follows right after her shop (<see cref="EldaShopScene"/> sets
/// <see cref="Dragged"/>); <see cref="Over"/> is set at its end. Closed halfway, it starts again from the square.
/// Afterwards Elda stands beside the gate and <see cref="ClosedGate"/> offers the way in.
/// The quest is only shown: nothing is given, and affinity does not exist yet.
/// The words are in Dialogue/Ashford_8_*, everything is placed by Tools > OpenWorld > Ashford > Build Story.
/// </summary>
public class GateScene : StoryScene
{
    /// <summary>She has him by the hood: from now on the rest of part 8 waits in the square.</summary>
    public const string Dragged = "Ashford_Dragged";
    /// <summary>Part 8 is over. Part 9 starts from here.</summary>
    public const string Over = "Ashford_AtTheGate";

    [Serializable] public struct Guard { public Transform who; public Vector2 at; }
    [Serializable] public struct Watcher { public Townsperson who; public int stop, look; } // one of the stops of their own way

    [Header("Elda beside the gate. Her place is where the last way point is.")]
    public NpcSprite elda;
    public Sprite withSword;

    [Header("Where she drags him (her feet)")]
    public DragPair pair;
    public Vector2[] way;
    [Tooltip("From this point of the way on he has given up.")]
    public int givesUp = 1;
    public Vector2 heStands; // his root, when she has let go

    [Header("So both can be seen in the dark by the gate, only while the scene plays")]
    public Town town;
    public Light2D onThem;
    public float strength = 0.8f;

    [Header("The others, meanwhile")]
    public Guard[] guards;
    public Watcher[] watchers;
    public CrowdNoise crowd;

    [Header("The blue screen")]
    public LevelScreen levelScreen;
    public ScreenBox screenBox;
    public string questTitle;
    public string[] questLines;

    [Header("Words")]
    public DialogueData gateTalk;
    public DialogueData affinityTalk;

    bool mine; // Running is for all story scenes
    Vector3[] posts;

    GameObject Her => elda.transform.parent.gameObject; // elda is only the picture

    void Awake()
    {
        elda.look = Vector2.right; // never mirrored
        elda.pose = withSword;
        Her.SetActive(StoryFlags.Has(Over));
        mine = StoryFlags.Has(Dragged) && !StoryFlags.Has(Over);
        if (mine) Running = true; // before the screen fades in
    }

    IEnumerator Start()
    {
        if (!mine) yield break;
        posts = Array.ConvertAll(guards, g => g.who.position);
        foreach (var g in guards) g.who.position = new Vector3(g.at.x, g.at.y, g.who.position.z);
        foreach (var w in watchers) w.who.StandAt(w.stop, w.look);
        crowd.Silence(0f);
        pair.Show(1);
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null) pair.Put(way[0]);
            yield return null;
        }
        yield return Careful(Play());
        yield return Finish();
    }

    void OnDestroy() { if (mine && Running) GiveBack(); }

    void LateUpdate()
    {
        onThem.enabled = mine && Running;
        if (!onThem.enabled) return;
        HideHud();
        if (Hero == null) return;
        // It comes up on the last stretch of the way: before that it would light the tree they pass, and the lamps are enough.
        float x = Hero.transform.position.x;
        onThem.intensity = strength * town.Dark * Mathf.InverseLerp(way[^2].x, heStands.x, x);
        onThem.transform.position = Hero.transform.position + Vector3.left * 0.5f;
    }

    IEnumerator Play()
    {
        while (GamePause.IsPaused) yield return null;
        pair.Put(way[0]);
        for (int i = 1; i < way.Length; i++)
            yield return i <= givesUp ? pair.Drag(way[i], 1, 4) : pair.Drag(way[i], 5, 2);
        pair.Show(0);
        yield return Wait(0.5f);

        // She lets go.
        pair.End();
        Her.SetActive(true);
        yield return WalkHero(heStands, 1.6f);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.left);
        yield return Wait(0.3f);
        yield return Say(gateTalk);
        yield return Wait(0.4f);

        // Only he can see it. It stays open until he says it is nothing.
        Hero.Movement.Face(Vector2.right);
        yield return levelScreen.Open(startled: false);
        yield return screenBox.Play(questTitle, questLines);
        yield return Say(affinityTalk);
        yield return levelScreen.Close();
    }

    // A moment of black, in which everybody goes back to what they do.
    IEnumerator Finish()
    {
        yield return ScreenFade.To(1f, 0.4f);
        levelScreen.Stop();
        screenBox.Hide();
        pair.End();
        Her.SetActive(true);
        Waypoint.MovePlayer(heStands);
        for (int i = 0; i < guards.Length; i++) guards[i].who.position = posts[i];
        crowd.Return(0.5f);
        StoryFlags.Set(Over); // only now: a save made before starts from the square
        yield return Wait(0.2f);
        GiveBack();
        yield return ScreenFade.To(0f, 0.4f);
    }

    void GiveBack()
    {
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Running = false;
    }
}
