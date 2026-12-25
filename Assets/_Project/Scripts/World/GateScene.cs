using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The end of part 8 of Ashford_Script.md, in the square: Elda waits at the gate with her sword, by day, and the player walks there himself.
/// When he reaches her, from any side, people have moved aside and the guards stand in a row, the two of them talk, and the blue screen
/// gives him a sub quest. She has left her shop with <see cref="EldaShopScene.LeftForGate"/>; <see cref="Reached"/> is set when he comes to
/// her, <see cref="Over"/> at the end. Closed halfway, the talk starts again.
/// Afterwards she stands beside the gate and <see cref="ClosedGate"/> offers the way in.
/// The words are in Dialogue/Ashford_8_*, everything is placed by Tools > OpenWorld > Ashford > Build Story.
/// </summary>
public class GateScene : StoryScene
{
    /// <summary>He has followed her to the gate.</summary>
    public const string Reached = "Ashford_FollowedElda";
    /// <summary>Part 8 is over. Part 9 starts from here.</summary>
    public const string Over = "Ashford_AtTheGate";

    [Serializable] public struct Guard { public Transform who; public Vector2 at; }
    [Serializable] public struct Watcher { public Townsperson who; public int stop, look; } // one of the stops of their own way

    [Header("Elda beside the gate")]
    public NpcSprite elda;
    public Sprite withSword;
    [Tooltip("So near to her, his feet from hers, and the talk begins.")]
    public float near = 1.7f;
    public Vector2 heStands; // his root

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
    public DialogueData aloneTalk;

    const string GateSummary = "Elda only wants to see what is inside, not fight it. You ask what she will do if the gate really is a D. She has no answer.";

    Vector3[] posts;

    GameObject Her => elda.transform.parent.gameObject; // elda is only the picture

    static bool Due => StoryFlags.Has(EldaShopScene.LeftForGate) && !StoryFlags.Has(Over);

    void Awake()
    {
        elda.look = Vector2.right; // never mirrored
        elda.pose = withSword;
        Her.SetActive(StoryFlags.Has(EldaShopScene.LeftForGate) || StoryFlags.Has(Over));
        if (Due && StoryFlags.Has(Reached)) Running = playing = true; // before the screen fades in
    }

    bool playing; // Running is for all story scenes

    IEnumerator Start()
    {
        if (!Due) yield break;
        posts = Array.ConvertAll(guards, g => g.who.position);
        while (Zones.Travelling || Hero == null || DialogueSystem.Instance == null)
        {
            if (Hero != null && playing) Waypoint.MovePlayer(heStands);
            yield return null;
        }
        while (!playing)
        {
            Vector2 feet = (Vector2)Hero.transform.position + Vector2.down * TownFeet;
            if (!GamePause.IsPaused && !RespawnManager.IsDying && !Zones.Travelling && Vector2.Distance(feet, Her.transform.position) < near) break;
            yield return null;
        }
        Running = playing = true;
        Hero.Movement.Lead(Vector2.zero);
        StoryFlags.Set(Reached);
        yield return Careful(Play());
        yield return Finish();
    }

    const float TownFeet = 0.4375f; // under his root

    void OnDestroy() { if (playing && Running) GiveBack(); }

    void LateUpdate()
    {
        onThem.enabled = playing && Running;
        if (!onThem.enabled) return;
        HideHud();
        if (Hero == null) return;
        onThem.intensity = strength * town.Dark;
        onThem.transform.position = Hero.transform.position + Vector3.left * 0.5f;
    }

    IEnumerator Play()
    {
        while (GamePause.IsPaused) yield return null;

        // A moment of black, in which the crowd moves aside and the guards line up.
        Hero.Movement.Face(Her.transform.position - Hero.transform.position);
        crowd.Silence(1f);
        yield return Wait(0.3f);
        yield return ScreenFade.To(1f, 0.4f);
        foreach (var g in guards) g.who.position = new Vector3(g.at.x, g.at.y, g.who.position.z);
        foreach (var w in watchers) w.who.StandAt(w.stop, w.look);
        Waypoint.MovePlayer(heStands);
        Hero.Movement.Face(Vector2.left);
        yield return Wait(0.3f);
        yield return ScreenFade.To(0f, 0.5f);
        yield return Wait(0.8f);
        yield return Skippable(Say(gateTalk), GateSummary, black: false);
        yield return Wait(0.4f);

        // Only he can see it. It stays open until he says it is nothing.
        Hero.Movement.Face(Vector2.right);
        yield return levelScreen.Open(startled: false);
        yield return screenBox.Play(questTitle, questLines);
        yield return Say(aloneTalk);
        yield return levelScreen.Close();
    }

    // A moment of black, in which everybody goes back to what they do.
    IEnumerator Finish()
    {
        yield return ScreenFade.To(1f, 0.4f);
        levelScreen.Stop();
        screenBox.Hide();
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
        playing = false;
        if (Hero != null && Hero.Movement != null) Hero.Movement.Lead(Vector2.zero);
        ShowHud();
        Running = false;
    }
}
