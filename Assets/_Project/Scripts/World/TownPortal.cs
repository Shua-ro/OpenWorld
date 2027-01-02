using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The hero's own portal to Ashford: T, stand still for <see cref="CastTime"/>, F. In the square an open one waits (<see cref="InTown"/>) that
/// leads back to exactly where he stood, and closes behind him. One at a time, free, from the end of part 8 of the story.
///
/// A trip through it is the SAME VISIT to the place he left, or it would refill enemies and the boss beside him: the killed enemies and taken
/// items stay gone (<see cref="Key"/>), the fog stays open and flags that end with a visit wait (<see cref="EndOfVisit"/>). Any other way
/// out of town (warp stone, gate) ends that visit: <see cref="Leaving"/>. A room (the shop) belongs to the town.
/// It sits beside Zones in Bootstrap by itself. The pictures are made by Tools/Town_Portal/portal.py.
/// </summary>
public class TownPortal : MonoBehaviour, IClickable
{
    public const string Town = "Village";
    const string Unlock = "Ashford_Gate", Known = "Tip_TownPortal";
    /// <summary>He has left the dungeon with the purple cap: the big tip is over for good.</summary>
    const string WentHome = "Tip_PortalHome";

    public const float CastTime = 1.5f;
    static readonly Vector2 InTown = new(12.6f, 19.8f); // behind the warp stone, on the round paving at the top of its garden
    static readonly Vector2 Reach = new(1.7f, 1.2f);   // his feet from the portal's foot
    const float Beside = 1.4f;                        // tiles: from his feet to a new portal
    static readonly Vector2 BesideInTown = new(1.2f, -1.3f); // from the one in town to where his feet appear, clear of the stone's own F
    const float SafeTime = 1.5f, LetGo = 0.15f;        // letGo: time to take the finger off a walking key
    const float MessageTime = 2f, TipTime = 10f;
    const float OverHead = 1.6f; // tiles above his root: where the big tip stands

    /// <summary>Where he appears in town: beside the warp stone.</summary>
    public static Vector2 BesideStone => InTown + BesideInTown + new Vector2(0f, FeetUnder);

    /// <summary>The open way back, while he is in town. Null = none.</summary>
    public static PortalTrip Trip { get; private set; }
    /// <summary>He came to this zone back through his portal.</summary>
    public static bool CameBack { get; private set; }

    static bool goingBack;                 // through the portal in town, just now
    static Vector2 closingDoor;            // where it closes behind him
    static readonly Dictionary<string, Component> here = new(); // everybody and everything that stood in this zone when it loaded
    static readonly List<string> goneBefore = new();            // from the visit so far

    TownPortalView view;                   // the open portal in this zone, or the one being opened
    float cast = -1f, tipLeft;             // cast: seconds, -1 = no
    Vector2 castFrom;
    string message;
    float messageUntil;
    bool showing, arrived;
    Health life;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Load(null); CameBack = false; here.Clear(); goneBefore.Clear(); }

    /// <summary>From a save, or null for none.</summary>
    public static void Load(PortalTrip saved)
    {
        Trip = saved != null && !string.IsNullOrEmpty(saved.zone) ? saved : null;
        goingBack = false;
    }

    /// <summary>The square of Ashford or one of its rooms.</summary>
    public static bool IsTown(string zone) => zone == Town || WorldPlaces.Find(zone)?.isRoom == true;
    static float FeetUnder => 0.4375f * Player.Instance.transform.localScale.y; // as in ClosedGate
    static Vector2 Feet => Player.Instance.transform.position + Vector3.down * FeetUnder;

    // ------------------------------------------------------------ the visit (Zones)

    /// <summary>A journey begins. Any way out of town but the portal gives the way back up.</summary>
    public static void Leaving(string zone)
    {
        if (!goingBack && !IsTown(zone)) EndTrip();
    }

    /// <summary>The way back closes: that visit is over.</summary>
    public static void EndTrip()
    {
        if (Trip == null) return;
        foreach (string flag in Trip.flags) StoryFlags.Clear(flag);
        Trip = null;
    }

    /// <summary>For a flag that lasts one visit: cleared now, or kept while his portal back is open.</summary>
    public static void EndOfVisit(string flag)
    {
        if (Trip == null) StoryFlags.Clear(flag);
        else if (StoryFlags.Has(flag) && !Trip.flags.Contains(flag)) Trip.flags.Add(flag);
    }

    /// <summary>The zone is there, nothing in it has moved yet and he can't see it.</summary>
    public static void Loaded(Scene scene)
    {
        here.Clear();
        goneBefore.Clear();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var enemy in root.GetComponentsInChildren<Enemy>(true)) // the farm packs are switched off now
                if (enemy.GetComponentInParent<BossRoom>(true) == null) Note(enemy); // a boss has flags of his own
            if (root.name.EndsWith("(Clone)")) continue; // drops: Zones keeps them
            foreach (var item in root.GetComponentsInChildren<ItemPickup>(true)) Note(item);
        }

        CameBack = goingBack && Trip != null && Trip.zone == scene.name;
        goingBack = false;
        Elites.Seed = CameBack ? Trip.elites : Random.Range(1, int.MaxValue); // before the trip is forgotten
        if (CameBack)
        {
            goneBefore.AddRange(Trip.gone);
            foreach (string key in Trip.gone)
            {
                if (!here.TryGetValue(key, out var one)) continue;
                here.Remove(key);
                one.gameObject.SetActive(false);
                Destroy(one.gameObject);
            }
            if (DungeonMap.Current != null) DungeonMap.Current.SeeAgain(Trip.seen);
            closingDoor = Trip.door;
            Trip = null;
        }
        foreach (var pair in here)
            if (pair.Value is Enemy enemy && Elites.CanBe(enemy)) enemy.MakeElite(Elites.Of(Elites.Seed, pair.Key));
        if (Instance != null) Instance.arrived = true;
    }

    public static TownPortal Instance => Zones.Instance != null ? Zones.Instance.GetComponent<TownPortal>() : null;

    static void Note(Component one)
    {
        if (!here.TryAdd(Key(one), one)) Debug.LogWarning($"[TownPortal] Two of '{Key(one)}': one would stay away with the other. Give them different names.", one);
    }

    /// <summary>Name and starting place: scenes have no other name for somebody.</summary>
    static string Key(Component one)
    {
        Vector2 at = one.transform.position;
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1:0.00} {2:0.00}", one.name, at.x, at.y);
    }

    static bool IsGone(Component one) => one == null || one is ItemPickup { IsTaken: true } || one.TryGetComponent(out Health health) && health.IsDead;

    // ------------------------------------------------------------ playing

    void Update()
    {
        if (Player.Instance == null || Zones.Current == null || Zones.Travelling) { cast = -1f; return; }
        if (arrived) Arrive();
        if (life == null && Player.Instance.Health != null) (life = Player.Instance.Health).Damaged += OnHit;

        if (RespawnManager.IsDying) // he wakes somewhere else
        {
            if (Trip == null) Close(true);
            cast = -1f;
            return;
        }
        if (cast >= 0f) Cast();
        if (!Free) return;
        if (GameInput.TownPortalPressed) Open();
        else if (GameInput.InteractPressed && CanEnter) Enter();
    }

    void OnEnable() => Clickables.Add(this);
    void OnDisable() => Clickables.Remove(this);

    bool IClickable.CanClick => view != null && cast < 0f && Player.Instance != null;
    bool IClickable.IsUnder(Vector2 point) => Clickables.Standing(point, view.transform.position, 0.9f, 2.5f);
    Vector2 IClickable.Spot => Clickables.OverFeet(view.transform.position);
    bool IClickable.InReach => CanEnter;
    void IClickable.Use() => Enter();

    /// <summary>He can open one at all: from the end of part 8 of the story. The button on the HUD shows from then on.</summary>
    public static bool Unlocked => Story.IsDone(Unlock);
    /// <summary>It would open here and now. If not, <see cref="Open"/> says why.</summary>
    public static bool Works => Refusal() == null;

    /// <summary>
    /// After Old Gulper the walk back is long, so from the purple cap on he is told loudly: a big tip over his head, the button on the HUD
    /// glows and the quest line names the key. Until he has opened a portal once or left the dungeon. Only flags, so it outlives a save.
    /// </summary>
    public static bool HomeTip => HomeTipIn(Zones.Current);

    public static bool HomeTipIn(string zone) =>
        zone == Zones.Dungeon && StoryFlags.Has(GuardCap.Taken) && !StoryFlags.Has(Known) && !StoryFlags.Has(WentHome);

    /// <summary>He is in this zone now.</summary>
    public static void NoteWhereHeIs(string zone)
    {
        if (zone != Zones.Dungeon && StoryFlags.Has(GuardCap.Taken)) StoryFlags.Set(WentHome);
    }

    /// <summary>The key, or the button on the HUD.</summary>
    public void Open()
    {
        if (Player.Instance == null || Zones.Current == null || !Free || cast >= 0f || !Story.IsDone(Unlock)) return;
        Player.Instance.Movement.StopWalk();
        Begin();
    }

    void OnDestroy() { if (life != null) life.Damaged -= OnHit; }

    static bool Free => !GamePause.IsPaused && !StoryScene.HandsOff && !GameMenu.IsOpen && !WorldMapScreen.IsOpen && !GuildMapScreen.IsOpen && !RespawnManager.IsDying && !Zones.Travelling
        && (DialogueSystem.Instance == null || !DialogueSystem.Instance.IsOpen && DialogueSystem.Instance.ClosedFrame != Time.frameCount);

    void Arrive()
    {
        arrived = false;
        cast = -1f;
        message = null;
        tipLeft = TipTime;
        NoteWhereHeIs(Zones.Current);
        if (CameBack)
        {
            Player.Instance.Health.MakeInvulnerable(SafeTime);
            Sfx.Play(Sound.Arrive);
            TownPortalView.At(closingDoor, open: true).Close();
        }
        if (Trip != null && Zones.Current == Town) view = TownPortalView.At(InTown, open: true);
    }

    /// <summary>Why not, or null.</summary>
    static string Refusal()
    {
        if (BossRoom.Fight != null) return "Not during a boss fight";
        if (GuardCap.Keeps(Zones.Current)) return GuardCap.SearchFirst;
        if (IsTown(Zones.Current)) return "You are already in " + Zones.NameOf(Town);
        if (Zones.Current == "DGrade" && (Story.IsDue("Ashford_Inside") || Story.IsDue("Ashford_BossDoor"))) return "Not while Elda is waiting";
        return null;
    }

    void Begin()
    {
        string no = Refusal();
        Vector2 at = default;
        if (no == null && !FindRoom(out at)) no = "No room for a portal here";
        if (no != null) { Say(no); return; }
        Close(true);
        view = TownPortalView.At(at, open: false);
        cast = 0f;
        castFrom = Player.Instance.transform.position;
    }

    void Cast()
    {
        if (view == null || StoryScene.HandsOff || BossRoom.Fight != null) { Stop(null); return; }
        if (GamePause.IsPaused) return;
        cast += Time.deltaTime;
        var hero = Player.Instance.Movement;
        if (cast < LetGo) castFrom = Player.Instance.transform.position; // he brakes
        else if (hero.WantsToWalk || Vector2.Distance(castFrom, Player.Instance.transform.position) > 0.25f) { Stop("Interrupted"); return; }
        if (hero.IsBusy || hero.Spinning || hero.SkillSpeed != 1f) { Stop("Interrupted"); return; }

        view.Opening(cast / CastTime);
        if (cast < CastTime) return;
        cast = -1f;
        view.Open();
        Sfx.Play(Sound.Arrive);
        StoryFlags.Set(Known);
    }

    void OnHit(float amount, Vector2? from) { if (cast >= 0f) Stop("Interrupted"); }

    void Stop(string why)
    {
        cast = -1f;
        Close(false);
        if (why != null) Say(why);
    }

    void Close(bool atOnce)
    {
        if (view == null) return;
        if (atOnce) Destroy(view.gameObject); else view.Close();
        view = null;
    }

    void Say(string words)
    {
        message = words;
        messageUntil = Time.unscaledTime + MessageTime;
        Sfx.Play(Sound.Refused);
    }

    bool CanEnter => cast < 0f && view != null && Free && BossRoom.Fight == null && PlayerInteractor.KeyTarget == null && !Waypoint.HeroIsOnOne && !Chest.HeroIsAtOne
        && ((Feet - (Vector2)view.transform.position) / Reach).sqrMagnitude < 1f;

    void Enter()
    {
        if (Trip != null)
        {
            // Until Old Gulper is beaten the only way back is into the dungeon.
            if (!Zones.CanTravelTo(Trip.zone) || Trip.zone != "DGrade" && !StoryFlags.Has(BossRoom.FirstBoss)) { Trip = null; Close(false); return; }
            goingBack = true;
            if (Zones.Travel(Trip.zone, at: Trip.at)) Sfx.Play(Sound.Travel);
            else goingBack = false;
            return;
        }
        if (GuardCap.Keeps(Zones.Current)) { Say(GuardCap.SearchFirst); return; } // a portal he opened before the fight
        var trip = new PortalTrip { zone = Zones.Current, at = castFrom, door = view.transform.position, elites = Elites.Seed };
        trip.gone.AddRange(goneBefore);
        trip.gone.AddRange(here.Where(h => IsGone(h.Value)).Select(h => h.Key));
        if (DungeonMap.Current != null) trip.seen = DungeonMap.Current.Seen();
        Trip = trip;
        if (Zones.Travel(Town, at: BesideStone)) Sfx.Play(Sound.Travel);
        else Trip = null;
    }

    // ------------------------------------------------------------ room for it

    // To the side he faces, the other side, behind him, and only then in front, where it covers the view.
    static bool FindRoom(out Vector2 at)
    {
        float side = Player.Instance.Movement.lastDirection.x < -0.1f ? -1f : 1f;
        foreach (var way in new[] { new Vector2(side, 0f), new Vector2(-side, 0f), new Vector2(side * 0.7f, 0.5f), new Vector2(-side * 0.7f, 0.5f), Vector2.up * 0.7f, Vector2.down * 0.7f })
        {
            at = Feet + way * Beside;
            if (IsRoom(at)) return true;
        }
        at = default;
        return false;
    }

    static bool IsRoom(Vector2 at)
    {
        Vector2 half = Vector2.right * 0.45f;
        if (!Zones.IsFree(at) || !Zones.IsFree(at + half) || !Zones.IsFree(at - half) || Waypoint.Covers(at)) return false;
        foreach (var hit in Physics2D.LinecastAll(Feet + Vector2.up * 0.1f, at + Vector2.up * 0.1f)) // no wall or bars in between
            if (Zones.IsSolid(hit.collider)) return false;
        return true;
    }

    // ------------------------------------------------------------ words on the screen

    // In LateUpdate like the altars, which come first.
    void LateUpdate()
    {
        if (Player.Instance != null && HomeTip && Free && cast < 0f && BossRoom.Fight == null)
            TipBox.ShowNear(new[] { GameInput.TownPortalKey }, "Portal to " + Zones.NameOf(Town), Player.Instance.transform.position + Vector3.up * OverHead);
        else TipBox.HideNear();

        string[] key = null;
        string words = null;
        if (Player.Instance != null && Zones.Current != null && Free)
        {
            if (message != null && Time.unscaledTime < messageUntil) words = message;
            else if (CanEnter) (key, words) = (new[] { GameInput.InteractKey }, Trip != null ? "Back to " + Zones.NameOf(Trip.zone) : "Go to " + Zones.NameOf(Town));
            else if (cast < 0f && tipLeft > 0f && !StoryFlags.Has(Known) && !HomeTip && !Waypoint.HeroIsOnOne && !GuardCap.HeroIsAtIt && Story.IsDone(Unlock) && Refusal() == null)
            {
                tipLeft -= Time.deltaTime;
                (key, words) = (new[] { GameInput.TownPortalKey }, "Open a town portal");
            }
        }
        if (words != null) TipBox.Show(key, words);
        else if (showing && !Waypoint.HeroIsOnOne) TipBox.Hide();
        showing = words != null;
    }
}
