using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything about how the player moves and swings:
///   - 8-way walking with quick acceleration/deceleration, sprint on Shift
///   - dash on Space with i-frames and a cooldown
///   - sword swing in three parts: wind-up (nothing can be hit yet), hit (with a step forward), follow-through.
///     It slows you down, locks your facing and can aim at the mouse; a dash cancels it at any time
///   - knockback when hit
///   - input buffering: pressing attack/dash slightly early still works
/// Every number is tunable in the Inspector. Tools > OpenWorld > Feel tries whole sets of them while playing.
/// The numbers and why: Tools/GameFeel/PROPOSAL.md.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement Instance { get; private set; }

    enum Facing { Down, Up, Left, Right }

    [Header("Walking")]
    public float walkSpeed = 3.6f;
    public float sprintSpeed = 5f;
    [Tooltip("Seconds to reach full speed")] public float accelerationTime = 0.1f;
    [Tooltip("Seconds to stop")] public float decelerationTime = 0.06f;

    [Tooltip("Units walked between two footstep sounds")] public float stepLength = 1.1f;
    [Tooltip("Seconds for two steps of the legs at walking speed")] public float legLoop = 0.467f;
    [Tooltip("The legs go faster in a sprint and slower on a stroll")] public bool legsFollowSpeed = true;

    [Header("Dash (Space)")]
    public float dashDistance = 2.4f;
    public float dashDuration = 0.22f;
    public float dashCooldown = 0.8f;
    [Tooltip("He stands after exactly this distance. Off = he slides on for more than half a tile, as before 2026-12-24")] public bool dashStopsExactly = true;
    [Tooltip("Invincible for this long from the start of the dash")] public float dashInvulnerableTime = 0.15f;
    [Tooltip("The skill Cutting Dash, times the weapon's damage. Its text is in SkillTree")] public float cuttingDashDamage = 2f;

    [Header("Sword swing (left click)")]
    [Tooltip("Swing toward the mouse cursor instead of the way you're facing")] public bool aimWithMouse = true;
    [Tooltip("The sword goes back and nothing can be hit yet. Attack speed shortens all of these")] public float swingWindUp = 0.08f;
    [Tooltip("The cut itself")] public float swingHit = 0.1f;
    [Tooltip("The sword comes to rest")] public float swingFollowThrough = 0.17f;
    [Tooltip("Short pause after a swing before the next one can start")] public float swingRecovery = 0.05f;
    [Tooltip("Movement speed while swinging, as a fraction of walk speed. 0 = stand still while swinging")] [Range(0f, 1f)] public float swingMoveMultiplier = 0.2f;
    [Tooltip("Tiles he steps forward during the cut. Less if an enemy or a wall is in the way")] public float swingStep = 0.2f;
    [Tooltip("Every swing deals this many times the damage. It belongs to how slow the swing is")] public float swingPower = 2.4f;
    [Tooltip("The game freezes this long when a swing lands")] public float hitFreeze = 0.05f;
    [Tooltip("The same for a crit")] public float critFreeze = 0.08f;
    public float swordReach = 0.5f;
    [Tooltip("Slash colour when the equipped weapon doesn't set its own")]
    public Color slashColor = new Color32(224, 224, 224, 255);
    public Transform swordHitbox;
    public RuntimeAnimatorController swordController;
    public RuntimeAnimatorController noSwordController;

    [Header("Getting hit")]
    public float knockbackDuration = 0.2f;

    [Header("Input")]
    [Tooltip("An attack/dash pressed this many seconds early still happens")] public float inputBufferTime = 0.18f;

    /// <summary>The direction the player faces (one of the 4 directions). Used for dropping items and fallback knockback.</summary>
    public Vector2 lastDirection = Vector2.down;

    Rigidbody2D rb;
    Animator anim;
    Collider2D swordCollider;
    Health health;
    Camera cam;

    Vector2 moveInput;
    Vector2 ledWay;          // by a story scene, not by the keys
    float ledSpeed;
    Facing facing = Facing.Down;

    float knockbackTimer;
    float dashTimer, dashCooldownTimer;
    Vector2 dashVelocity;
    float dashLeft;          // tiles still to go
    float swingRecoveryTimer;
    float swingAge = -1f;    // seconds into the swing, below 0 = none
    float swingSpeed = 1f;   // attack speed of the current swing
    Vector2 swingAim;
    int swingState, swingPicture;
    bool struck, hitboxOn;   // the cut has begun / the hitbox is on
    int hitSteps;            // physics steps the hitbox was on
    float stepLeft, stepWanted; // of the step forward
    float normalAnimSpeed = 1f;
    string currentState;
    SwordSlashVfx slashVfx;
    AfterimageTrail dashTrail;
    float attackBufferTimer, dashBufferTimer;
    Vector2 lastSpot;
    float walked;            // since the last footstep
    int dashesUsed;          // since the dash last recharged (Twin Dash allows two)
    bool cutting;            // Cutting Dash is running
    Vector2 cutFrom;
    readonly HashSet<Health> cutEnemies = new HashSet<Health>();
    readonly RaycastHit2D[] ahead = new RaycastHit2D[8];
    static readonly ContactFilter2D solids = new ContactFilter2D { useTriggers = false };

    bool IsSwinging => swingAge >= 0f;
    bool IsDashing => dashTimer > 0f;
    bool IsKnockedBack => knockbackTimer > 0f;
    /// <summary>In the middle of a swing, a dash or being pushed.</summary>
    public bool IsBusy => IsSwinging || IsDashing || IsKnockedBack;

    // ------------------------------------------------------------------ setup

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        normalAnimSpeed = anim.speed;
        health = GetComponent<Health>();
        if (swordHitbox != null)
            swordCollider = swordHitbox.GetComponent<Collider2D>();

        // Smooths the sprite between physics steps so the camera doesn't jitter.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Start()
    {
        cam = Camera.main;
        slashVfx = new SwordSlashVfx(transform, GetComponent<SpriteRenderer>());
        dashTrail = GetComponent<AfterimageTrail>();
        if (dashTrail == null) dashTrail = gameObject.AddComponent<AfterimageTrail>();

        // Red flash when hurt. Flash only: knockback is handled here already.
        if (health != null && GetComponent<HitFeedback>() == null)
        {
            var hit = gameObject.AddComponent<HitFeedback>();
            hit.pushDistance = 0f;
            hit.hopHeight = 0f;
        }
        SetHitboxEnabled(false);
        PlaceHitbox();
    }

    // ------------------------------------------------------------- per frame

    void Update()
    {
        if (RespawnManager.IsDying) return;

        ReadInput();
        TickTimers(Time.deltaTime);
        UpdateWeaponController();

        if (dashBufferTimer > 0f && CanDash()) StartDash();
        if (attackBufferTimer > 0f && CanSwing()) StartSwing();

        UpdateFacingFromMovement();
        UpdateAnimator();
        slashVfx?.Tick(Time.deltaTime);
    }

    /// <summary>Something drags him, in tiles a second (a boss breathing in). A dash ignores it. Whoever sets it takes it back.</summary>
    public Vector2 Pull { get; set; }
    Vector2 pulled; // the part of his speed that comes from it

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (IsKnockedBack || IsDashing) pulled = Vector2.zero;
        Footsteps();

        if (cutting)
        {
            Cut(); // covers the last physics step, also the one after the dash ended
            if (!IsDashing) cutting = false;
        }

        if (hitboxOn) hitSteps++;
        if (IsKnockedBack)
        {
            knockbackTimer -= dt;
            return; // knockback velocity plays out on its own
        }

        if (IsDashing)
        {
            rb.linearVelocity = dashVelocity;
            if (!dashStopsExactly) return;
            float dashSpeed = dashVelocity.magnitude;
            rb.linearVelocity = dashVelocity * Mathf.Clamp01(dashLeft / (dashSpeed * dt));
            dashLeft -= dashSpeed * dt;
            return;
        }

        float speed = GameInput.Sprint && !IsSwinging ? sprintSpeed : walkSpeed;
        if (IsSwinging) speed *= swingMoveMultiplier;
        speed *= SkillSpeed;
        if (PlayerStats.Instance != null) speed *= PlayerStats.Instance.MoveSpeed;
        if (StoryScene.Running) speed = ledSpeed;
        else if (StoryScene.Stroll > 0f) speed = StoryScene.Stroll;

        Vector2 target = moveInput * speed;
        Vector2 current = rb.linearVelocity - pulled;
        pulled = Pull;

        // Speed up quickly, stop even quicker (also brakes out of a dash or sprint).
        bool stopping = target.sqrMagnitude < current.sqrMagnitude;
        float time = Mathf.Max(stopping ? decelerationTime : accelerationTime, 0.0001f);
        float rate = Mathf.Max(walkSpeed, current.magnitude, target.magnitude) / time;

        rb.linearVelocity = Vector2.MoveTowards(current, target, rate * dt) + pulled;

        // The step forward, spread over the cut. It ends exactly there: no sliding on.
        if (stepLeft <= 0f || !struck) return;
        float step = Mathf.Min(stepLeft, Mathf.Max(swingStep, stepWanted) / Mathf.Max(swingHit / swingSpeed, dt) * dt);
        stepLeft -= step;
        rb.linearVelocity = target + pulled + swingAim * (step / dt);
    }

    // By the distance really covered, so walking against a wall is silent and sprinting is quicker.
    void Footsteps()
    {
        float moved = Vector2.Distance(rb.position, lastSpot);
        lastSpot = rb.position;
        if (moveInput == Vector2.zero || IsDashing || IsKnockedBack) { walked = stepLength * 0.6f; return; }
        if (moved > 1f) return; // moved by an altar, not by walking
        walked += moved;
        if (walked < stepLength) return;
        walked -= stepLength;
        Sfx.Play(Zones.StepSound);
    }

    // ----------------------------------------------------------------- input

    void ReadInput()
    {
        // Opposite keys cancel out; diagonals aren't faster.
        float x = (GameInput.Right ? 1f : 0f) - (GameInput.Left ? 1f : 0f);
        float y = (GameInput.Up ? 1f : 0f) - (GameInput.Down ? 1f : 0f);
        moveInput = new Vector2(x, y).normalized;
        if (GamePause.IsPaused || StoryScene.Running) // clicks in the bag/dialogue aren't attacks
        {
            moveInput = GamePause.IsPaused ? Vector2.zero : ledWay;
            return;
        }

        if (StoryScene.HandsOff) return;

        if (GameInput.AttackPressed && !Waypoint.TakesClick) attackBufferTimer = inputBufferTime;
        if (GameInput.DashPressed) dashBufferTimer = inputBufferTime;
    }

    void TickTimers(float dt)
    {
        attackBufferTimer -= dt;
        dashBufferTimer -= dt;
        dashCooldownTimer -= dt;
        swingRecoveryTimer -= dt;

        if (IsDashing)
        {
            dashTimer -= dt;
            // Physics has steps of its own: wait until they have covered the whole distance, then don't slide on.
            if (dashStopsExactly && dashTimer <= 0f)
            {
                if (dashLeft > 0f) dashTimer = 0.0001f;
                else rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, moveInput == Vector2.zero ? 0f : walkSpeed);
            }
        }

        if (IsSwinging)
        {
            swingAge += dt * swingSpeed;
            if (!struck && swingAge >= swingWindUp) Strike();
            // On a slow computer the cut may be over within a frame: physics must have seen the hitbox once.
            bool seen = hitSteps > 0;
            if (hitboxOn && seen && swingAge >= swingWindUp + swingHit) SetHitboxEnabled(false);
            if (struck && seen && swingAge >= SwingSeconds) EndSwing();
        }
    }

    /// <summary>A story scene (<see cref="StoryScene"/>) walks him this way. Zero = he stands.</summary>
    public void Lead(Vector2 way, float speed = 0f)
    {
        ledWay = Vector2.ClampMagnitude(way, 1f);
        ledSpeed = speed;
    }

    // ------------------------------------------------------------------ dash

    int DashCharges => PlayerSkills.Instance != null && PlayerSkills.Instance.Has(Power.TwinDash) ? 2 : 1;

    bool CanDash() => !IsDashing && !IsKnockedBack && (dashCooldownTimer <= 0f || dashesUsed < DashCharges);

    void StartDash()
    {
        dashBufferTimer = 0f;
        if (IsSwinging) EndSwing(); // dashing cancels a swing
        if (cutting) Cut();         // finish the last dash's path first
        cutting = false;

        Vector2 direction = moveInput != Vector2.zero ? moveInput : lastDirection;
        dashVelocity = direction.normalized * (dashDistance / Mathf.Max(dashDuration, 0.01f));
        dashTimer = dashDuration;
        dashLeft = dashDistance;
        // Charges come back together, one cooldown after the latest dash started.
        if (dashCooldownTimer <= 0f) dashesUsed = 0;
        dashesUsed++;
        dashCooldownTimer = PlayerStats.Instance != null ? PlayerStats.Instance.DashCooldown : dashCooldown;

        if (health != null)
            health.MakeInvulnerable(dashInvulnerableTime);

        dashTrail.Play(dashDuration);
        Sfx.Play(Sound.Dash);

        var skills = PlayerSkills.Instance;
        if (skills == null) return;
        skills.StartDash();
        if (!skills.Has(Power.CuttingDash)) return;
        cutting = true;
        cutFrom = rb.position;
        cutEnemies.Clear();
    }

    // Cutting Dash: from where the last sweep ended to where we are now.
    void Cut()
    {
        Vector2 to = rb.position;
        bool teleported = Vector2.Distance(cutFrom, to) > dashDistance + 1f;
        if (!teleported && PlayerSkills.Instance != null && (health == null || !health.IsDead))
            PlayerSkills.Instance.CutAlong(cutFrom, to, cutEnemies);
        cutFrom = to;
    }

    // ----------------------------------------------------------------- swing

    /// <summary>For SkillCaster: walking speed while a skill charges (1 = normal), and turning round and round.</summary>
    public float SkillSpeed { get; set; } = 1f;
    public bool Spinning { get; set; }
    public bool IsPushed => IsKnockedBack;
    public bool CanUseSkill => HasWeapon && !IsSwinging && !IsDashing && !IsKnockedBack;
    float skillLunge;
    System.Action<Vector2> skillStrike; // this swing is a skill: called instead of the sword's own hit

    /// <summary>A swing toward the mouse whose cut is <paramref name="strike"/>. A dash before the cut cancels it. Lunge: tiles he jumps forward with it.</summary>
    public bool SwingSkill(System.Action<Vector2> strike, float lunge = 0f)
    {
        if (!CanUseSkill) return false;
        skillStrike = strike;
        skillLunge = lunge;
        StartSwing();
        return true;
    }

    public bool HasWeapon => PlayerCombatStats.Instance != null && PlayerCombatStats.Instance.HasWeapon;

    bool CanSwing() => HasWeapon && !IsSwinging && !IsDashing && !IsKnockedBack && swingRecoveryTimer <= 0f && SkillSpeed == 1f && !Spinning;

    void StartSwing()
    {
        attackBufferTimer = 0f;

        // Face where we're attacking (body uses the nearest of 4 directions),
        // then lock facing for the whole swing.
        Vector2 aim = aimWithMouse ? DirectionToMouse() : lastDirection;
        if (aim == Vector2.zero) aim = lastDirection;
        SetFacing(ToFacing(aim));

        // Pictures and hitbox go by our own three times, sped up by attack speed, not by the clip's.
        swingState = Animator.StringToHash("Sword_Swing_" + facing);
        swingSpeed = PlayerStats.Instance != null ? PlayerStats.Instance.AttackSpeed : 1f;
        swingAim = aim.normalized;
        swingAge = 0f;
        swingPicture = -1;
        struck = false;
        currentState = null;
        AimHitbox(aim);
        if (swingWindUp <= 0f) Strike();
        ShowSwing();
    }

    // The cut begins.
    void Strike()
    {
        struck = true;
        hitSteps = 0;
        stepLeft = stepWanted = RoomAhead(skillStrike != null ? Mathf.Max(swingStep, skillLunge) : swingStep);
        if (skillStrike != null)
        {
            hitSteps = 1; // nothing to wait for
            Sfx.Play(Sound.HeavySwing);
            skillStrike(swingAim);
            return;
        }
        SetHitboxEnabled(true);

        // The slash effect and hitbox point at the exact aim angle.
        bool heavy = PlayerSkills.Instance != null && PlayerSkills.Instance.StartSwing();
        Sfx.Play(heavy ? Sound.HeavySwing : Sound.Swing);
        float shown = swingWindUp > 0f ? swingHit + SlashStays : SwingSeconds;
        slashVfx?.Play(swingAim, CurrentSlashColor(), shown / swingSpeed, heavy);
    }

    const float SlashStays = 0.06f;  // the slash fades out after the cut
    const float KeepAway = 0.3f;     // the step forward ends this far from an enemy: touching a slime hurts

    float RoomAhead(float wanted)
    {
        if (wanted <= 0f) return 0f;
        int found = rb.Cast(swingAim, solids, ahead, wanted + KeepAway);
        for (int i = 0; i < found; i++)
            if (ahead[i].collider.CompareTag("Enemy")) wanted = Mathf.Min(wanted, ahead[i].distance - KeepAway);
        return Mathf.Max(0f, wanted);
    }

    // Which of the 8 pictures of each swing belong to the wind-up, the cut and the follow-through (first, last).
    static readonly (int, int)[] SidePictures = { (0, 0), (1, 3), (4, 7) }, DownPictures = { (1, 2), (3, 5), (6, 7) }, UpPictures = { (1, 2), (3, 5), (6, 6) };

    void ShowSwing()
    {
        int picture;
        if (swingWindUp <= 0f) picture = Mathf.Min(7, (int)(swingAge / SwingSeconds * 8f)); // no parts: the whole swing evenly
        else
        {
            int part = !struck ? 0 : swingAge < swingWindUp + swingHit ? 1 : 2;
            float start = part == 0 ? 0f : part == 1 ? swingWindUp : swingWindUp + swingHit;
            float length = part == 0 ? swingWindUp : part == 1 ? swingHit : swingFollowThrough;
            var (first, last) = (facing == Facing.Down ? DownPictures : facing == Facing.Up ? UpPictures : SidePictures)[part];
            picture = Mathf.Clamp(first + (int)((swingAge - start) / Mathf.Max(length, 0.001f) * (last - first + 1)), first, last);
        }
        if (picture == swingPicture) return;
        swingPicture = picture;
        anim.speed = 0f; // the clip stands still on this picture
        anim.Play(swingState, 0, (picture + 0.5f) / 8f);
    }

    Color CurrentSlashColor()
    {
        var weapon = PlayerCombatStats.Instance != null ? PlayerCombatStats.Instance.CurrentWeapon : null;
        return weapon != null && weapon.slashColor.a > 0f ? weapon.slashColor : slashColor;
    }

    void AimHitbox(Vector2 aim)
    {
        if (swordHitbox == null) return;

        aim.Normalize();
        swordHitbox.localPosition = aim * swordReach;
        swordHitbox.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
    }

    void EndSwing()
    {
        swingAge = -1f;
        skillStrike = null;
        struck = false;
        stepLeft = 0f;
        swingRecoveryTimer = swingRecovery / swingSpeed;
        anim.speed = normalAnimSpeed; // never leave walking sped up
        SetHitboxEnabled(false); // safety: never leave the hitbox on
        slashVfx?.Stop();
        currentState = null;     // UpdateAnimator picks the right walk/idle pose this frame
    }

    /// <summary>Length of a sword swing before attack speed, without the pause after it.</summary>
    public float SwingSeconds => swingWindUp + swingHit + swingFollowThrough;

    /// <summary>Recolours the slash being shown (gold on a crit).</summary>
    public void TintSlash(Color color) => slashVfx?.Recolor(color);

    Vector2 DirectionToMouse()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return Vector2.zero;

        Vector2 mouseWorld = cam.ScreenToWorldPoint(GameInput.PointerPosition);
        return mouseWorld - (Vector2)transform.position;
    }

    // ---------------------------------------------------------------- facing

    const float LedTurn = 1.25f; // so much longer must the other way be

    void UpdateFacingFromMovement()
    {
        if (Spinning && !IsSwinging) { SetFacing(Round[(int)(Time.time / 0.055f) % 4]); return; }
        if (IsSwinging || moveInput == Vector2.zero) return;

        // Led by a story scene he goes straight to a point, so there is nearly always a little up or down in it: the longer way counts.
        // He keeps facing as he does until the other way is clearly longer, or he would flicker on a slope near 45 degrees.
        if (StoryScene.Running)
        {
            float across = Mathf.Abs(moveInput.x), along = Mathf.Abs(moveInput.y);
            bool sideways = facing == Facing.Left || facing == Facing.Right ? across * LedTurn >= along : across > along * LedTurn;
            SetFacing(sideways ? (moveInput.x > 0f ? Facing.Right : Facing.Left) : (moveInput.y > 0f ? Facing.Up : Facing.Down));
            return;
        }

        // Diagonals face up/down, matching the walk animation.
        SetFacing(moveInput.y != 0f
            ? (moveInput.y > 0f ? Facing.Up : Facing.Down)
            : (moveInput.x > 0f ? Facing.Right : Facing.Left));
    }

    static readonly Facing[] Round = { Facing.Down, Facing.Left, Facing.Up, Facing.Right };

    static Facing ToFacing(Vector2 v)
    {
        if (Mathf.Abs(v.x) > Mathf.Abs(v.y))
            return v.x > 0f ? Facing.Right : Facing.Left;
        return v.y > 0f ? Facing.Up : Facing.Down;
    }

    static Vector2 ToVector(Facing f) => f switch
    {
        Facing.Up => Vector2.up,
        Facing.Left => Vector2.left,
        Facing.Right => Vector2.right,
        _ => Vector2.down,
    };

    void SetFacing(Facing f)
    {
        facing = f;
        lastDirection = ToVector(f);
        if (!IsSwinging) PlaceHitbox();
    }

    /// <summary>Turn him (the nearest of the 4 directions). The picture follows with the next pose.</summary>
    public void Face(Vector2 way) => SetFacing(ToFacing(way));

    void PlaceHitbox()
    {
        if (swordHitbox != null)
            AimHitbox(lastDirection);
    }

    // ------------------------------------------------------------- animation

    // The code picks the animation state directly so poses switch instantly.
    // The Animator parameters are still set to match, so the controller's own
    // transitions agree with the code instead of switching back to idle.
    void UpdateAnimator()
    {
        if (IsSwinging) { ShowSwing(); return; }

        bool moving = moveInput != Vector2.zero || IsDashing;
        Vector2 animDir = moving ? lastDirection : Vector2.zero;
        anim.SetFloat("MoveX", animDir.x);
        anim.SetFloat("MoveY", animDir.y);
        anim.SetBool("isMoving", moving);

        PlayState((moving ? "Player_Walk_" : "Idle_") + facing);
        anim.speed = normalAnimSpeed * (moving && !IsDashing ? LegSpeed : 1f);
    }

    const float WalkClip = 0.42f; // seconds of the walking clips

    // By how fast he really goes, so his feet slide less.
    float LegSpeed => WalkClip / legLoop * (legsFollowSpeed ? Mathf.Clamp(rb.linearVelocity.magnitude / walkSpeed, 0.6f, 1.8f) : 1f);

    void PlayState(string state, bool restart = false)
    {
        if (!restart && state == currentState) return;

        int hash = Animator.StringToHash(state);
        if (!anim.HasState(0, hash)) return;

        anim.Play(hash, 0, 0f);
        currentState = state;
    }

    void UpdateWeaponController()
    {
        RuntimeAnimatorController wanted = HasWeapon ? swordController : noSwordController;
        if (wanted != null && anim.runtimeAnimatorController != wanted)
        {
            anim.runtimeAnimatorController = wanted;
            currentState = null; // replay the current pose on the new controller
        }
    }

    // ------------------------------------------------------------- knockback

    /// <summary>
    /// Push the player. Replaces their velocity (rather than adding to it)
    /// so walking into an enemy doesn't cancel the push out.
    /// </summary>
    public void ApplyKnockback(Vector2 knockbackVelocity)
    {
        if (IsDashing || (health != null && health.IsDead)) return;
        if (IsSwinging) EndSwing();

        rb.linearVelocity = knockbackVelocity;
        knockbackTimer = knockbackDuration;
    }

    // ----------------------------------------------------------------- death

    /// <summary>Drop any swing, dash, knockback and buffered input, and stand idle (facing down on respawn).</summary>
    public void Halt(bool faceDown)
    {
        if (IsSwinging) EndSwing();
        anim.speed = normalAnimSpeed;
        knockbackTimer = dashTimer = dashCooldownTimer = swingRecoveryTimer = 0f;
        attackBufferTimer = dashBufferTimer = 0f;
        dashesUsed = 0;
        cutting = false;
        if (PlayerSkills.Instance != null) PlayerSkills.Instance.StopEffects();
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        if (dashTrail != null) dashTrail.Clear();
        if (faceDown) SetFacing(Facing.Down);

        currentState = null;
        UpdateAnimator();
        anim.Update(0f); // show the pose now, although the game is paused
    }

    // ------------------------------------------------------------- hitbox

    void SetHitboxEnabled(bool on)
    {
        hitboxOn = on;
        if (swordCollider != null) swordCollider.enabled = on;
    }

    // The Sword_Swing_* animations still call these. The times above decide now, so they do nothing, but must exist.
    void enableHitbox() { }
    void disableHitbox() { }
}
