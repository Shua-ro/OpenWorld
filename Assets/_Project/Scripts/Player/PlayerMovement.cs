using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything about how the player moves (his sword swing is in <see cref="SwordAttack"/>, called from here):
///   - 8-way walking with quick acceleration/deceleration, sprint while the dash key is held on
///   - dash on Space with i-frames and a cooldown; in Mouse mode toward the mouse, where also <see cref="MouseWalk"/> says where he walks
///   - when a swing may start; it slows you down and locks your facing, and a dash cancels it at any time
///   - knockback when hit, but not while a skill runs
///   - input buffering: pressing attack/dash slightly early still works
/// Every number is tunable in the Inspector. Tools > OpenWorld > Feel tries whole sets of them while playing.
/// The numbers and why: Tools/GameFeel/PROPOSAL.md.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement Instance { get; private set; }

    public enum Facing { Down, Up, Left, Right }

    [Header("Walking")]
    public float walkSpeed = 3.8f;
    [Tooltip("While the dash key is held on after the dash")] public float sprintSpeed = 5f;
    [Tooltip("Seconds to reach full speed")] public float accelerationTime = 0.1f;
    [Tooltip("Seconds to stop")] public float decelerationTime = 0.06f;

    [Tooltip("Units walked between two footstep sounds")] public float stepLength = 1.1f;
    [Tooltip("Seconds for two steps of the legs at walking speed")] public float legLoop = 0.467f;
    [Tooltip("The legs follow his real speed: slower on a stroll")] public bool legsFollowSpeed = true;

    [Header("Dash")]
    public float dashDistance = 2f;
    public float dashDuration = 0.22f;
    public float dashCooldown = 0.8f;
    [Tooltip("He stands after exactly this distance. Off = he slides on for more than half a tile, as before 2026-12-24")] public bool dashStopsExactly = true;
    [Tooltip("Invincible for this long from the start of the dash")] public float dashInvulnerableTime = 0.15f;
    [Tooltip("The skill Cutting Dash, times the weapon's damage. Its text is in SkillTree")] public float cuttingDashDamage = 2f;

    [Header("Sword swing")]
    public SwordAttack sword = new SwordAttack();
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
    Health health;
    Camera cam;

    Vector2 moveInput;
    Vector2 ledWay;          // by a story scene, not by the keys
    float ledSpeed;
    Facing facing = Facing.Down;
    public Facing Looks => facing;

    float knockbackTimer;
    float dashTimer, dashCooldownTimer;
    Vector2 dashVelocity;
    float dashLeft;          // tiles still to go
    bool sprinting;          // from pressing the dash key until he lets go, swings, uses a skill or is hit; then only a new press starts it
    bool facesDash;          // he looks where he dashes, not where the keys say
    float normalAnimSpeed = 1f;
    string currentState;
    AfterimageTrail dashTrail;
    MouseWalk mouseWalk;     // the Mouse control mode
    bool strikesOn;          // Mouse mode: the attack button is held on, so he goes on striking
    float attackBufferTimer, dashBufferTimer;
    Vector2 lastSpot;
    float walked;            // since the last footstep
    UnityEngine.Tilemaps.Tilemap paths; // the meadow's paths, for the colour of the dust
    int dashesUsed;          // since the dash last recharged (Twin Dash allows two)
    bool cutting;            // Cutting Dash is running
    Vector2 cutFrom;
    readonly HashSet<Health> cutEnemies = new HashSet<Health>();
    bool IsSwinging => sword.IsSwinging;
    bool IsDashing => dashTimer > 0f;
    Vector2 flashFrom, flashTo; // Bolt Step: he is carried there
    float flashTime, flashAge;
    System.Action flashArrived;
    bool IsFlashing => flashArrived != null;
    bool IsKnockedBack => knockbackTimer > 0f;
    /// <summary>In the middle of a swing, a dash or being pushed.</summary>
    public bool IsBusy => IsSwinging || IsDashing || IsKnockedBack || IsFlashing;

    // ------------------------------------------------------------------ setup

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        normalAnimSpeed = anim.speed;
        health = GetComponent<Health>();
        sword.Setup(this, rb, anim, normalAnimSpeed);

        // Smooths the sprite between physics steps so the camera doesn't jitter.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        if (!TryGetComponent(out mouseWalk)) mouseWalk = gameObject.AddComponent<MouseWalk>();
    }

    void Start()
    {
        cam = Camera.main;
        sword.Ready();
        dashTrail = GetComponent<AfterimageTrail>();
        if (dashTrail == null) dashTrail = gameObject.AddComponent<AfterimageTrail>();

        if (!TryGetComponent(out HeroDressed _)) gameObject.AddComponent<HeroDressed>(); // his clothes

        // Red flash when hurt. Flash only: knockback is handled here already.
        if (health != null && GetComponent<HitFeedback>() == null)
        {
            var hit = gameObject.AddComponent<HitFeedback>();
            hit.pushDistance = 0f;
            hit.hopHeight = 0f;
        }
        sword.Aim(lastDirection);
    }

    // ------------------------------------------------------------- per frame

    void Update()
    {
        if (RespawnManager.IsDying) return;

        ReadInput();
        TickTimers(Time.deltaTime);
        UpdateWeaponController();
        if (!GameInput.DashHeld || IsSwinging || IsKnockedBack || SkillSpeed != 1f || Spinning || StoryScene.HandsOff) sprinting = false;

        if (dashBufferTimer > 0f && CanDash()) StartDash();
        if (attackBufferTimer > 0f) BasicStrike();

        UpdateFacingFromMovement();
        UpdateAnimator();
        sword.TickSlash(Time.deltaTime);
    }

    float Pace => sprinting ? sprintSpeed : walkSpeed;

    /// <summary>Something drags him, in tiles a second (a boss breathing in). A dash ignores it. Whoever sets it takes it back.</summary>
    public Vector2 Pull { get; set; }

    float slowTimes = 1f, slowUntil;
    /// <summary>He walks this many times as fast for so long (a Sticky's slime). It does not add up.</summary>
    public void Slow(float times, float seconds) => (slowTimes, slowUntil) = (times, Time.time + seconds);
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

        sword.PhysicsStep();
        if (IsFlashing)
        {
            flashAge += dt;
            rb.linearVelocity = Vector2.zero;
            rb.position = Vector2.Lerp(flashFrom, flashTo, flashAge / flashTime); // walls were asked before, enemies are passed
            if (flashAge < flashTime) return;
            var arrived = flashArrived;
            flashArrived = null;
            arrived();
            return;
        }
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

        float speed = Pace;
        if (IsSwinging) speed *= sword.swingMoveMultiplier;
        speed *= SkillSpeed;
        if (Time.time < slowUntil) speed *= slowTimes;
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
        if (sword.StepsForward(dt, out Vector2 forward)) rb.linearVelocity = target + pulled + forward;
    }

    // By the distance really covered, so walking against a wall is silent and a stroll is slower.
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
        PixelFx.Dust((Vector2)transform.position + Vector2.down * PlantSway.HeroFeetDown, moveInput, Ground());
    }

    // What his feet throw up: stone where the step sounds like stone, earth on the meadow's paths, else grass.
    Color32[] Ground()
    {
        if (Zones.StepSound == Sound.StepStone) return PixelFx.Stone;
        if (paths == null) paths = GameObject.Find("GroundDetail")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        if (paths == null) return PixelFx.Grass;
        var tile = paths.GetTile(paths.WorldToCell((Vector2)transform.position + Vector2.down * PlantSway.HeroFeetDown));
        return tile != null && tile is not EdgeTile ? PixelFx.Earth : PixelFx.Grass;
    }

    // ----------------------------------------------------------------- input

    void ReadInput()
    {
        // Opposite keys cancel out; diagonals aren't faster. In Mouse mode these keys are off, in WASD mode the mouse gives nothing.
        float x = (GameInput.Right ? 1f : 0f) - (GameInput.Left ? 1f : 0f);
        float y = (GameInput.Up ? 1f : 0f) - (GameInput.Down ? 1f : 0f);
        moveInput = new Vector2(x, y).normalized + mouseWalk.Way(running: sprinting && !IsDashing);
        if (GamePause.IsPaused || StoryScene.Running) // clicks in the bag/dialogue aren't attacks
        {
            moveInput = GamePause.IsPaused ? Vector2.zero : ledWay;
            strikesOn = false;
            return;
        }
        if (WaveLesson.Coming) moveInput = Vector2.zero;

        if (StoryScene.HandsOff) { strikesOn = false; return; }

        bool strikes = GameInput.AttackPressed && !(GameInput.AttackIsClick && (Waypoint.TakesClick || LootNames.TakesClick));
        if (strikes) strikesOn = GameSettings.MouseMode;
        else if (!GameInput.IsHeld(GameKey.Attack)) strikesOn = false;
        if (strikes || strikesOn) attackBufferTimer = inputBufferTime;
        if (GameInput.DashPressed)
        {
            dashBufferTimer = inputBufferTime;
            sprinting = true; // also when the dash is not ready yet
        }
    }

    void TickTimers(float dt)
    {
        attackBufferTimer -= dt;
        dashBufferTimer -= dt;
        dashCooldownTimer -= dt;

        if (IsDashing)
        {
            dashTimer -= dt;
            // Physics has steps of its own: wait until they have covered the whole distance, then don't slide on.
            if (dashStopsExactly && dashTimer <= 0f)
            {
                if (dashLeft > 0f) dashTimer = 0.0001f;
                else rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, moveInput == Vector2.zero ? 0f : Pace);
            }
        }

        sword.Tick(dt);
    }

    /// <summary>The player walks him now, by keys or mouse.</summary>
    public bool WantsToWalk => moveInput != Vector2.zero;

    /// <summary>He stops where the mouse sent him to. Nothing in WASD mode.</summary>
    public void StopWalk() => mouseWalk.Stop();

    /// <summary>A story scene (<see cref="StoryScene"/>) walks him this way. Zero = he stands.</summary>
    public void Lead(Vector2 way, float speed = 0f)
    {
        ledWay = Vector2.ClampMagnitude(way, 1f);
        ledSpeed = speed;
    }

    // ------------------------------------------------------------------ dash

    int DashCharges => PlayerSkills.Instance != null && PlayerSkills.Instance.Has(Power.TwinDash) ? 2 : 1;

    bool CanDash() => !IsDashing && !IsKnockedBack && !IsFlashing && (dashCooldownTimer <= 0f || dashesUsed < DashCharges);

    /// <summary>A dash that is always ready, this way whatever keys are down, and nothing can hurt him until it is over (<see cref="WaveLesson"/>).</summary>
    public void DashThrough(Vector2 way)
    {
        knockbackTimer = dashCooldownTimer = 0f;
        Face(way);
        StartDash(way);
        health.MakeInvulnerable(dashDuration + 0.1f);
    }

    void StartDash(Vector2? way = null)
    {
        dashBufferTimer = 0f;
        if (IsSwinging) sword.End(); // dashing cancels a swing
        if (cutting) Cut();         // finish the last dash's path first
        cutting = false;

        if (!way.HasValue && GameSettings.MouseMode && DirectionToMouse() is var toMouse && toMouse != Vector2.zero)
        {
            way = toMouse;
            Face(toMouse);
            mouseWalk.Dashed(toMouse);
        }
        facesDash = way.HasValue;
        Vector2 direction = way.HasValue ? way.Value : moveInput != Vector2.zero ? moveInput : lastDirection;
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

    /// <summary>For the tomes: walking speed while a skill charges (1 = normal), and turning round and round.</summary>
    public float SkillSpeed { get; set; } = 1f;
    public bool Spinning { get; set; }
    /// <summary>From pressing a tome until its move is over. A hit hurts him then, but doesn't push him or stop the skill.</summary>
    public bool InSkill => sword.IsSkill || SkillCaster.Instance != null && !SkillCaster.Instance.IsFree;
    public bool CanUseSkill => HasWeapon && !IsSwinging && !IsDashing && !IsKnockedBack && !IsFlashing;

    /// <summary>Carried to that spot. Costs no dash and nothing of the dash happens; nothing hurts him on the way.</summary>
    public void Flash(Vector2 to, float seconds, System.Action arrived)
    {
        attackBufferTimer = 0f;
        mouseWalk.Struck();
        flashFrom = rb.position;
        flashTo = to;
        flashTime = seconds;
        flashAge = 0f;
        flashArrived = arrived;
        if (health != null) health.MakeInvulnerable(seconds + 0.1f);
    }

    public void StopFlash() => flashArrived = null;

    /// <summary>A sword swing changed by a basic attack tome. False if he can't swing now.</summary>
    public bool CutSwing(BasicCut cut)
    {
        if (!CanSwing()) return false;
        StartSwing(cut: cut);
        return true;
    }
    /// <summary>A swing toward the mouse whose cut is <paramref name="strike"/>. A dash before the cut cancels it. Lunge: tiles he jumps forward with it.</summary>
    public bool SwingSkill(System.Action<Vector2> strike, float lunge = 0f)
    {
        if (!CanUseSkill) return false;
        StartSwing(strike, lunge);
        return true;
    }

    public bool HasWeapon => PlayerCombatStats.Instance != null && PlayerCombatStats.Instance.HasWeapon;

    // The attack button. What it does is asked in one place: BasicAttack.
    void BasicStrike()
    {
        var tome = BasicAttack.ReadyTome;
        if (tome == null) { if (CanSwing()) StartSwing(); return; }
        if (tome.Holds || !CanUseSkill || !sword.Rested || !SkillCaster.Instance.IsFree) return; // the buffer waits
        attackBufferTimer = 0f;
        SkillCaster.Instance.Press(BasicAttack.Item, GameKey.Attack);
    }

    bool CanSwing() => HasWeapon && !IsSwinging && !IsDashing && !IsKnockedBack && !IsFlashing && sword.Rested && SkillSpeed == 1f && !Spinning;

    void StartSwing(System.Action<Vector2> skill = null, float lunge = 0f, BasicCut cut = null)
    {
        attackBufferTimer = 0f;
        mouseWalk.Struck();
        Vector2 aim = sword.aimWithMouse ? DirectionToMouse() : lastDirection;
        sword.Begin(aim == Vector2.zero ? lastDirection : aim, skill, lunge, cut);
    }

    Vector2 DirectionToMouse()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return Vector2.zero;

        Vector2 mouseWorld = cam.ScreenToWorldPoint(GameInput.PointerPosition);
        return mouseWorld - (Vector2)transform.position;
    }

    // ---------------------------------------------------------------- facing

    const float Turn = 1.25f; // so much longer must the other way be

    void UpdateFacingFromMovement()
    {
        if (Spinning && !IsSwinging) { SetFacing(Round[(int)(Time.time / 0.055f) % 4]); return; }
        if (IsSwinging || moveInput == Vector2.zero || (IsDashing && facesDash)) return;

        // The longer way counts, not any bit of up or down: with the mouse or in a story scene there is nearly always a little of it.
        // He keeps facing as he does until the other way is clearly longer, or he would flicker on a slope near 45 degrees.
        // So on an exact diagonal (two keys) he goes on facing the way he already does.
        float across = Mathf.Abs(moveInput.x), along = Mathf.Abs(moveInput.y);
        bool sideways = facing == Facing.Left || facing == Facing.Right ? across * Turn >= along : across > along * Turn;
        SetFacing(sideways ? (moveInput.x > 0f ? Facing.Right : Facing.Left) : (moveInput.y > 0f ? Facing.Up : Facing.Down));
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
        if (!IsSwinging) sword.Aim(lastDirection);
    }

    /// <summary>Turn him (the nearest of the 4 directions). The picture follows with the next pose.</summary>
    public void Face(Vector2 way) => SetFacing(ToFacing(way));

    // ------------------------------------------------------------- animation

    // The code picks the animation state directly so poses switch instantly.
    // The Animator parameters are still set to match, so the controller's own
    // transitions agree with the code instead of switching back to idle.
    void UpdateAnimator()
    {
        if (IsSwinging) { sword.Show(); return; }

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

    /// <summary>Forget the pose: the next frame picks it anew.</summary>
    public void NewPose() => currentState = null;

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
    /// Nothing happens while he dashes or uses a skill. A push ends a plain sword swing.
    /// </summary>
    public void ApplyKnockback(Vector2 knockbackVelocity)
    {
        if (IsDashing || IsFlashing || InSkill || (health != null && health.IsDead)) return;
        if (IsSwinging) sword.End();

        rb.linearVelocity = knockbackVelocity;
        knockbackTimer = knockbackDuration;
    }

    // ----------------------------------------------------------------- death

    /// <summary>Drop any swing, dash, knockback and buffered input, and stand idle (facing down on respawn).</summary>
    public void Halt(bool faceDown)
    {
        if (IsSwinging) sword.End();
        anim.speed = normalAnimSpeed;
        knockbackTimer = dashTimer = dashCooldownTimer = 0f;
        sword.Rest();
        StopFlash();
        attackBufferTimer = dashBufferTimer = 0f;
        dashesUsed = 0;
        sprinting = cutting = strikesOn = false;
        mouseWalk.Stop();
        if (PlayerSkills.Instance != null) PlayerSkills.Instance.StopEffects();
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        if (dashTrail != null) dashTrail.Clear();
        if (faceDown) SetFacing(Facing.Down);

        currentState = null;
        UpdateAnimator();
        anim.Update(0f); // show the pose now, although the game is paused
    }

    // The Sword_Swing_* animations still call these. The times in SwordAttack decide now, so they do nothing, but must exist.
    void enableHitbox() { }
    void disableHitbox() { }
}
