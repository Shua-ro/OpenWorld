using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A teleport altar: stand on it and press F (or click it) to open the world map and choose where to
/// go. Standing on it also finds the zone it leads to (<see cref="destinationScene"/>), so there is
/// always a way on. An altar that leads somewhere in its own zone (<see cref="destination"/>) skips the map.
///   no destination = dormant (plain stone)
///   ready          = runes and basin glow, small motes rise
///   player on it   = brighter glow + "[F] World map" at the top of the screen (<see cref="TipBox"/>): nothing lies on the stone
///   place chosen   = ring lights up, beam, black screen, arrive in the other altar's beam
/// The prefab is built by Tools > OpenWorld > World Kit > 9. Build Waypoints.
/// </summary>
public class Waypoint : MonoBehaviour, IClickable
{
    [Tooltip("Somewhere in this scene, usually another Waypoint. Without this or a scene below, the altar is dormant.")]
    public Transform destination;
    [Tooltip("Or another zone: its scene name (must be in the build's scene list).")]
    public string destinationScene;
    [Tooltip("The name of the waypoint to arrive on in that scene. Empty = its SpawnPoint.")]
    public string arriveAt;
    [Tooltip("Shown in the prompt of an altar that skips the map: Travel to ...")]
    public string destinationName = "the village";
    [Tooltip("How close to the middle the player must stand (an oval).")]
    public Vector2 reach = new Vector2(1.4f, 1.15f);

    [Tooltip("Where it is used, from the spot the hero arrives on: the warp stone beside it. Zero for an altar.")]
    public Vector2 spot;

    [Tooltip("Something else stands here and shows that it works (the warp stone): no light on the floor.")]
    public bool plain;

    [Tooltip("No altar here (any more): nothing to see or use, only a spot to arrive on.")]
    public bool arrivalOnly;

    [Header("Set by the builder")]
    public SpriteRenderer glow;      // flat light on the stone, under the player
    public SpriteRenderer air;       // motes and beam, over the player
    public Sprite[] floorFrames;     // 0 ready, 1 player on it, 2-5 charge, 6 full
    public Sprite[] airFrames;       // 0-7 motes, 8-11 beam: thin, full, medium, thin

    const int Ready = 0, Near = 1, Charge = 2, Full = 6;
    const int BeamThin = 8, BeamFull = 9, BeamMedium = 10, BeamEnd = 11;

    /// <summary>It works, but the warp stone's own scene comes first.</summary>
    [System.NonSerialized] public bool heldBack;

    /// <summary>False = dormant.</summary>
    public bool Leads => !arrivalOnly && (destination != null || !string.IsNullOrEmpty(destinationScene));

    bool busy;
    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();

    static Waypoint under; // the one the hero stands on
    /// <summary>F belongs to an altar now.</summary>
    public static bool HeroIsOnOne => under != null;
    /// <summary>Whether an altar of this zone is at this spot.</summary>
    public static bool Covers(Vector2 at) => System.Array.Exists(FindObjectsByType<Waypoint>(), w => !w.arrivalOnly && w.IsInside(at));
    /// <summary>A click now belongs to the altar, not the sword. In a fight it's always the sword.</summary>
    public static bool TakesClick => under != null && !under.busy && PlayerSkills.Instance != null && PlayerSkills.Instance.CanReset
        && under.PointerIsOn();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => under = null;

    bool prompting;
    float refusedUntil;
    string refusal;

    // Until Old Gulper is beaten Ashford is not left by warping: its stone does not answer, and the dungeon's altar leads back there.
    static bool Locked => !StoryFlags.Has(BossRoom.FirstBoss);
    bool Sealed => destination == null && Locked && Zones.Current == TownPortal.Town;
    bool Homeward => destination == null && Locked && Zones.Current == "DGrade";
    bool CapLeft => destination == null && GuardCap.Keeps(Zones.Current);

    // In LateUpdate, so a scene that puts its own tips away in Update can't hide it.
    void LateUpdate()
    {
        bool show = !busy && under == this && !GamePause.IsPaused && !RespawnManager.IsDying && !Zones.Travelling;
        if (show && Time.unscaledTime < refusedUntil) TipBox.Show(null, refusal);
        else if (show) TipBox.Show(new[] { GameInput.InteractKey }, Homeward ? "Travel to " + Zones.NameOf(TownPortal.Town)
            : destination == null ? "World map" : "Travel to " + destinationName);
        else if (prompting) TipBox.Hide();
        prompting = show;
    }

    void Update()
    {
        if (busy) return;
        if (RespawnManager.IsDying) return;

        bool active = Leads && !heldBack && !StoryScene.HandsOff;
        bool near = active && PlayerIsOn();
        if (near) under = this;
        else if (under == this) under = null;
        glow.enabled = active && !plain;
        air.enabled = active;
        if (!active) return;

        glow.sprite = floorFrames[near ? Near : Ready];
        float pulse = near ? 1f : 0.875f + 0.125f * Mathf.Cos(Time.time * Mathf.PI * 2f / 1.6f);
        glow.color = new Color(1f, 1f, 1f, pulse);
        air.sprite = airFrames[(int)(Time.time * 8f) % 8];

        if (!near || GamePause.IsPaused) return;
        if (destination == null && !Locked && WorldPlaces.MarkFound(destinationScene))
            FloatingText.Show(Player.Instance.transform.position + new Vector3(0f, 1.1f), WorldPlaces.NameOf(destinationScene) + " found", new Color32(214, 250, 255, 255));
        if (!GameInput.InteractPressed && !(!GameSettings.MouseMode && GameInput.ClickPressed && TakesClick)) return;
        var dialogue = DialogueSystem.Instance;
        if (dialogue != null && dialogue.ClosedFrame == Time.frameCount) return; // the F that closed it
        Use();
    }

    void OnEnable() => Clickables.Add(this);

    bool IClickable.CanClick => Leads && !heldBack && !busy;
    bool IClickable.IsUnder(Vector2 point) => IsInside(point) || plain && Clickables.Standing(point, transform.position, 0.95f, 2.8f); // the warp stone on it
    Vector2 IClickable.Spot => (Vector2)transform.position + spot + Vector2.down * 0.2f;
    bool IClickable.InReach => under == this;
    void IClickable.Use() => Use();

    void Use()
    {
        if (busy) return;
        if (Sealed || CapLeft)
        {
            refusal = Sealed ? "The stone does not answer yet" : GuardCap.SearchFirst;
            refusedUntil = Time.unscaledTime + 2f;
            Sfx.Play(Sound.Refused);
            return;
        }
        if (Homeward) { StartCoroutine(Travel(TownPortal.Town, "Waypoint_ToRoad")); return; } // beside Ashford's warp stone
        if (destination == null && !Zones.CanTravelTo(destinationScene))
        {
            Debug.LogError($"[Waypoint] '{destinationScene}' isn't in the build's scene list.", this);
            return;
        }
        var map = WorldMapScreen.Instance;
        if (destination == null && map != null && map.Show(this)) return;
        StartCoroutine(Travel(destinationScene, arriveAt)); // or straight on, if the map can't show where it leads
    }

    /// <summary>Chosen on the map.</summary>
    public void TravelTo(PlaceData place)
    {
        if (busy || !isActiveAndEnabled) return;
        StartCoroutine(Travel(place.Scene, place.Scene == destinationScene ? arriveAt : place.altar));
    }

    bool PointerIsOn()
    {
        if (Camera.main == null) return false;
        return IsInside(Camera.main.ScreenToWorldPoint(GameInput.PointerPosition));
    }

    bool PlayerIsOn()
    {
        if (Player.Instance == null) return false;
        return IsInside(Player.Instance.transform.position);
    }

    bool IsInside(Vector2 at)
    {
        Vector2 d = (at - (Vector2)transform.position - spot) / reach;
        return d.sqrMagnitude < 1f;
    }

    // The game is paused for the trip: no input, and enemies can't hit you. All timing is unscaled.
    IEnumerator Travel(string scene, string altar)
    {
        busy = true;
        GamePause.Request(this);
        Sfx.Play(Sound.Travel);
        air.enabled = false;
        glow.color = Color.white;

        for (int i = 0; i < 4; i++) { glow.sprite = floorFrames[Charge + i]; yield return Wait(0.08f); }

        glow.sprite = floorFrames[Full];
        air.enabled = true;
        air.sprite = airFrames[BeamThin]; yield return Wait(0.06f);
        air.sprite = airFrames[BeamFull]; HidePlayer(); yield return Wait(0.12f);
        air.sprite = airFrames[BeamEnd]; yield return Wait(0.06f);
        air.enabled = false;

        yield return ScreenFade.To(1f, 0.15f);

        if (destination == null)
        {
            // This altar goes away with its zone: Zones carries on with the trip.
            var carried = new List<SpriteRenderer>(hidden);
            if (Zones.Travel(scene, altar, carried)) hidden.Clear();
            else { ShowPlayer(); yield return ScreenFade.To(0f, 0.15f); }
            GamePause.Release(this);
            busy = false;
            yield break;
        }

        MovePlayer(destination.position);

        var arrival = destination.GetComponent<Waypoint>();
        if (arrival != null)
        {
            arrival.ArriveHere(hidden);
            hidden.Clear();
        }
        else
        {
            ShowPlayer();
            yield return ScreenFade.To(0f, 0.15f);
        }
        GamePause.Release(this);
        busy = false;
    }

    /// <summary>The hero (already standing here, screen black) steps out of the beam. Holds its own pause.</summary>
    public void ArriveHere(List<SpriteRenderer> hiddenHero)
    {
        if (hiddenHero != null) hidden.AddRange(hiddenHero);
        GamePause.Request(this);
        StartCoroutine(Arrive());
    }

    IEnumerator Arrive()
    {
        busy = true;
        glow.enabled = !plain;
        air.enabled = true;
        glow.color = Color.white;
        glow.sprite = floorFrames[Full];
        air.sprite = airFrames[BeamFull];
        yield return null; // let the camera draw the new place before the black lifts
        Sfx.Play(Sound.Arrive);

        StartCoroutine(ScreenFade.To(0f, 0.15f));
        yield return Wait(0.12f);
        ShowPlayer();
        air.sprite = airFrames[BeamMedium]; yield return Wait(0.08f);
        GamePause.Release(this); // free to walk while the light dies down
        glow.sprite = floorFrames[Near]; yield return Wait(0.05f);
        air.sprite = airFrames[BeamEnd]; yield return Wait(0.1f);
        busy = false;
    }

    static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

    public static void MovePlayer(Vector3 position)
    {
        var player = Player.Instance.transform;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = position; rb.linearVelocity = Vector2.zero; }
        player.position = position;
        Physics2D.SyncTransforms();
        CameraFollow.SnapAll();
    }

    void HidePlayer()
    {
        foreach (var r in Player.Instance.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
    }

    void ShowPlayer()
    {
        Show(hidden);
        hidden.Clear();
    }

    public static void Show(List<SpriteRenderer> parts)
    {
        if (parts == null) return;
        foreach (var r in parts) if (r != null) r.enabled = true;
    }

    /// <summary>Stop a trip that is under way (the player died).</summary>
    public void Cancel()
    {
        if (!busy) return;
        StopAllCoroutines();
        OnDisable();
        Clickables.Add(this); // it is still here
    }

    // Safety: never leave the game paused, the screen black or the player invisible.
    void OnDisable()
    {
        Clickables.Remove(this);
        if (under == this) under = null;
        if (prompting) TipBox.Hide();
        prompting = false;
        if (!busy) return;
        busy = false;
        ShowPlayer();
        ScreenFade.Set(0f);
        GamePause.Release(this);
    }
}
