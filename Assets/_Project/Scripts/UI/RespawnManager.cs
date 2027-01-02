using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The player's death: freeze, fall, "NOT YET", then F (or a click on the plate) returns
/// them to the RespawnPoint, or into the boss room if a boss did it (<see cref="BossRoom"/>). In the dungeon, once Old Gulper was
/// beaten, any death brings them to the warp stone in Ashford instead, and so does a boss with deathSendsHome (<see cref="SendsHome"/>). The world is paused throughout, so all timing is unscaled.
/// The screen is built by Tools > OpenWorld > Build Death Screen.
/// </summary>
public class RespawnManager : MonoBehaviour
{
    /// <summary>True from the killing hit until the player has control again.</summary>
    public static bool IsDying { get; private set; }

    /// <summary>A death here ends the visit: the boss room's retry is for the story only.</summary>
    public static bool SendsHome => BossRoom.Fight != null && BossRoom.Fight.deathSendsHome
        || Zones.Current == Zones.Dungeon && StoryFlags.Has(BossRoom.FirstBoss) && !GuardCap.Keeps(Zones.Current);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => IsDying = false;

    [Header("Set by the builder")]
    public GameObject respawnScreen;   // everything on the death screen
    public CanvasScaler scaler;
    public GameObject title, subtitle, prompt, firstDeathNote;
    public TMP_Text subtitleText;
    public Button promptButton;
    public CanvasGroup[] hud = new CanvasGroup[0];
    public Sprite pool;
    public float poolEdgeAlpha = 1f;
    public Sprite[] beamFrames;        // thin, full, medium, end
    public Material unlit, silhouette;

    const string DiedFlag = "DiedOnce";
    const float TitleAt = 0.6f, PromptAt = 0.9f, SafeTime = 1.5f, AggroRange = 12f;

    Health playerHealth;
    DeathStage stage;
    Vector2? lastHit;
    TMP_Text promptText, note;
    string usualPrompt, usualNote;
    bool accepted;
    readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();

    void Start()
    {
        // (Guard: an un-rebuilt scene points at our own parent, which would switch us off.)
        if (respawnScreen != null && !transform.IsChildOf(respawnScreen.transform))
            respawnScreen.SetActive(false);
        if (promptButton != null) promptButton.onClick.AddListener(Accept);
        promptText = prompt.GetComponentInChildren<TMP_Text>(true);
        note = firstDeathNote.GetComponent<TMP_Text>();
        (usualPrompt, usualNote) = (promptText.text.TrimStart('F'), note.text);
    }

    // The player lives in another scene, which may load after this one.
    void Update()
    {
        if (playerHealth != null || Player.Instance == null || Player.Instance.Health == null) return;
        playerHealth = Player.Instance.Health;
        playerHealth.Damaged += OnPlayerDamaged;
        playerHealth.Died += OnPlayerDied;
    }

    void OnDestroy()
    {
        if (playerHealth == null) return;
        playerHealth.Damaged -= OnPlayerDamaged;
        playerHealth.Died -= OnPlayerDied;
    }

    // Safety: never leave the game paused, the screen black or the player invisible.
    void OnDisable()
    {
        if (!IsDying) return;
        StopAllCoroutines();
        ShowPlayer();
        ShowHud(true);
        stage?.Destroy();
        stage = null;
        if (respawnScreen != null) respawnScreen.SetActive(false);
        ScreenFade.Set(0f);
        IsDying = false;
        GamePause.Release(this);
    }

    void OnPlayerDamaged(float amount, Vector2? from) => lastHit = from;

    void OnPlayerDied(Health health)
    {
        if (IsDying || !isActiveAndEnabled) return;
        IsDying = true;
        accepted = false;
        Sfx.Play(Sound.HeroDeath);
        GamePause.Request(this);
        CancelEverything();
        if (BossRoom.Fight != null) BossRoom.Fight.GiveBackPotions();
        StartCoroutine(Die(health));
    }

    // Close whatever is open or running, so each releases its own pause.
    void CancelEverything()
    {
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen) InventoryManager.Instance.CloseInventory();
        if (TradeWindow.Instance != null) TradeWindow.Instance.Close();
        if (SkillTreeScreen.Instance != null) SkillTreeScreen.Instance.Close();
        if (WorldMapScreen.Instance != null) WorldMapScreen.Instance.Close();
        if (GuildMapScreen.Instance != null) GuildMapScreen.Instance.Close();
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.CloseNow();
        Subtitle.Clear();
        foreach (var w in FindObjectsByType<Waypoint>(FindObjectsSortMode.None)) w.Cancel();
        foreach (var p in FindObjectsByType<DungeonPortal>(FindObjectsSortMode.None)) p.CloseDungeonCanvas();
        foreach (var fx in FindObjectsByType<LevelUpEffect>(FindObjectsSortMode.None)) fx.Cancel();

        var player = Player.Instance;
        if (player.TryGetComponent(out HitFeedback hit)) hit.Cancel();
        if (player.Movement != null) player.Movement.Halt(false);
    }

    IEnumerator Die(Health health)
    {
        var player = Player.Instance;
        var hero = player.GetComponent<SpriteRenderer>();
        Vector2 away = lastHit.HasValue ? (Vector2)player.transform.position - lastHit.Value
                     : player.Movement != null ? -player.Movement.lastDirection : Vector2.down;

        bool first = !StoryFlags.Has(DiedFlag);
        StoryFlags.Set(DiedFlag);
        bool sendsHome = SendsHome;
        BossRoom room = sendsHome ? null : BossRoom.Fight;
        promptText.text = GameInput.ConfirmKey + (room != null ? "  Try again" : usualPrompt);
        note.text = room != null ? room.NextLore() : usualNote;

        stage = new DeathStage(hero, away.normalized, pool, poolEdgeAlpha, beamFrames, unlit, silhouette);
        HidePlayer();
        ShowHud(false);

        subtitleText.text = Cause(health.KillerName);
        respawnScreen.SetActive(true);
        title.SetActive(false);
        subtitle.SetActive(false);
        prompt.SetActive(false);
        firstDeathNote.SetActive(false);

        // Fall, then wait for a new F press or a click on the plate.
        float t = 0f;
        while (!accepted)
        {
            // Whole screen pixels per art pixel, like the pixel-perfect camera.
            scaler.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / 640, Screen.height / 360));
            stage.Animate(t);
            if (t >= TitleAt) { title.SetActive(true); subtitle.SetActive(true); }
            if (prompt.activeSelf && GameInput.ConfirmPressed) break;
            if (t >= PromptAt) { prompt.SetActive(true); firstDeathNote.SetActive(first || room != null); }
            yield return null;
            t += Time.unscaledDeltaTime;
        }
        accepted = true;
        Sfx.Play(Sound.Click);

        // Leave in the beam.
        title.SetActive(false);
        subtitle.SetActive(false);
        prompt.SetActive(false);
        firstDeathNote.SetActive(false);
        stage.HideExtras();
        stage.Beam(0); yield return Wait(0.06f);
        stage.Beam(1); stage.HideBody(); yield return Wait(0.13f);
        stage.Beam(3); yield return Wait(0.06f);
        yield return ScreenFade.To(1f, 0.15f);

        // Behind the black: move, heal, tidy up.
        stage.Destroy();
        respawnScreen.SetActive(false);
        ShowHud(true);
        if (sendsHome && player.Movement != null) player.Movement.Halt(true);
        var carried = new List<SpriteRenderer>(hidden); // the altar there shows him again
        if (sendsHome && Zones.Travel(TownPortal.Town, "Waypoint_ToRoad", carried))
        {
            hidden.Clear();
            stage = null;
            health.ResetToFull();
            IsDying = false;
            health.MakeInvulnerable(SafeTime);
            GamePause.Release(this);
            yield break;
        }
        GameObject point = GameObject.FindWithTag("RespawnPoint");
        Vector3 home = point != null ? point.transform.position : player.transform.position;
        if (room != null)
        {
            room.TryAgain();
            home = room.Entry;
            if (player.Movement != null) player.Movement.Face(Vector2.up);
        }
        if (player.Movement != null) player.Movement.Halt(faceDown: room == null);
        Waypoint.MovePlayer(home);
        health.ResetToFull();
        CalmEnemies(home);
        stage = new DeathStage(hero, beamFrames, unlit);
        stage.Beam(1);
        yield return Wait(0.10f);
        Sfx.Play(Sound.Arrive);

        // Arrive.
        yield return ScreenFade.To(0f, 0.15f);
        ShowPlayer();
        stage.Beam(2); yield return Wait(0.15f);
        stage.Beam(3); yield return Wait(0.10f);
        stage.Destroy();
        stage = null;

        IsDying = false;
        health.MakeInvulnerable(SafeTime); // game time, which starts again now
        GamePause.Release(this);

        // Moving the player can re-trigger aggro zones on the next physics step.
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        CalmEnemies(home);
    }

    void Accept()
    {
        if (IsDying && prompt.activeInHierarchy) accepted = true;
    }

    static void CalmEnemies(Vector3 around)
    {
        foreach (var aggro in FindObjectsByType<Aggro>(FindObjectsSortMode.None))
            if (Vector2.Distance(aggro.transform.position, around) < AggroRange) aggro.inAggroZone = false;
        foreach (var attack in FindObjectsByType<EnemyTouch>(FindObjectsSortMode.None))
            if (Vector2.Distance(attack.transform.position, around) < AggroRange) attack.inArea = false;
    }

    /// <summary>"Slain by a slime", from an object name like "slime (6)" or "Slime(Clone)".</summary>
    static string Cause(string attacker)
    {
        if (BossRoom.Fight != null && attacker == BossRoom.Fight.bossName) return "Slain by " + attacker; // a boss has a name
        string name = attacker == null ? "" : Regex.Replace(attacker, @"\((Clone|\d+)\)", "").Replace('_', ' ').Trim().ToLowerInvariant();
        if (name.Length == 0) return "You fell in battle";
        return "Slain by " + ("aeiou".IndexOf(name[0]) >= 0 ? "an " : "a ") + name;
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

    void ShowHud(bool show)
    {
        foreach (var g in hud)
            if (g != null) { g.alpha = show ? 1f : 0f; g.blocksRaycasts = show; }
    }

    static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);
}
