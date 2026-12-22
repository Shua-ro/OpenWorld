using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// A teleport altar: stand on it and press F to travel to <see cref="destination"/>.
///   no destination = dormant (plain stone)
///   ready          = runes and basin glow, small motes rise
///   player on it   = brighter glow + "F  Travel to ..." label
///   F              = ring lights up, beam, black screen, arrive in the other altar's beam
/// The prefab is built by Tools > OpenWorld > World Kit > 9. Build Waypoints.
/// </summary>
public class Waypoint : MonoBehaviour
{
    [Tooltip("Usually another Waypoint. Empty = this one is dormant.")]
    public Transform destination;
    [Tooltip("Shown on the label: Travel to ...")]
    public string destinationName = "the village";
    [Tooltip("How close to the middle the player must stand (an oval).")]
    public Vector2 reach = new Vector2(1.4f, 1.15f);

    [Header("Set by the builder")]
    public SpriteRenderer glow;      // flat light on the stone, under the player
    public SpriteRenderer air;       // motes and beam, over the player
    public GameObject label;
    public TMP_Text labelText;
    public SpriteRenderer labelPlate;
    public Sprite[] floorFrames;     // 0 ready, 1 player on it, 2-5 charge, 6 full
    public Sprite[] airFrames;       // 0-7 motes, 8-11 beam: thin, full, medium, thin

    const int Ready = 0, Near = 1, Charge = 2, Full = 6;
    const int BeamThin = 8, BeamFull = 9, BeamMedium = 10, BeamEnd = 11;

    bool busy;
    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();

    void Start()
    {
        labelText.text = "F  Travel to " + destinationName;
        labelText.ForceMeshUpdate();
        labelPlate.size = new Vector2(Mathf.Ceil(labelText.preferredWidth * 32f + 14f) / 32f, labelPlate.size.y);
        label.SetActive(false);
    }

    void Update()
    {
        if (busy) return;
        if (RespawnManager.IsDying) { label.SetActive(false); return; }

        bool active = destination != null;
        bool near = active && PlayerIsOn();
        glow.enabled = air.enabled = active;
        label.SetActive(near && !GamePause.IsPaused);
        if (!active) return;

        glow.sprite = floorFrames[near ? Near : Ready];
        float pulse = near ? 1f : 0.875f + 0.125f * Mathf.Cos(Time.time * Mathf.PI * 2f / 1.6f);
        glow.color = new Color(1f, 1f, 1f, pulse);
        air.sprite = airFrames[(int)(Time.time * 8f) % 8];

        if (!near || GamePause.IsPaused || !GameInput.InteractPressed) return;
        var dialogue = DialogueSystem.Instance;
        if (dialogue != null && dialogue.ClosedFrame == Time.frameCount) return; // the F that closed it
        StartCoroutine(Travel());
    }

    bool PlayerIsOn()
    {
        if (Player.Instance == null) return false;
        Vector2 d = Player.Instance.transform.position - transform.position;
        d /= reach;
        return d.sqrMagnitude < 1f;
    }

    // The game is paused for the trip: no input, and enemies can't hit you. All timing is unscaled.
    IEnumerator Travel()
    {
        busy = true;
        GamePause.Request(this);
        label.SetActive(false);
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
        MovePlayer(destination.position);

        var arrival = destination.GetComponent<Waypoint>();
        if (arrival != null)
        {
            arrival.hidden.AddRange(hidden);
            hidden.Clear();
            GamePause.Request(arrival); // the arrival altar now holds the pause
            arrival.StartCoroutine(arrival.Arrive());
        }
        else
        {
            ShowPlayer();
            yield return ScreenFade.To(0f, 0.15f);
        }
        GamePause.Release(this);
        busy = false;
    }

    IEnumerator Arrive()
    {
        busy = true;
        label.SetActive(false);
        glow.enabled = air.enabled = true;
        glow.color = Color.white;
        glow.sprite = floorFrames[Full];
        air.sprite = airFrames[BeamFull];
        yield return null; // let the camera draw the new place before the black lifts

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
        foreach (var r in hidden) if (r != null) r.enabled = true;
        hidden.Clear();
    }

    /// <summary>Stop a trip that is under way (the player died).</summary>
    public void Cancel()
    {
        if (!busy) return;
        StopAllCoroutines();
        OnDisable();
    }

    // Safety: never leave the game paused, the screen black or the player invisible.
    void OnDisable()
    {
        if (!busy) return;
        busy = false;
        ShowPlayer();
        ScreenFade.Set(0f);
        GamePause.Release(this);
    }
}
