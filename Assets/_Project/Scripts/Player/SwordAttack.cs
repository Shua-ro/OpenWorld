using System;
using UnityEngine;

/// <summary>
/// The sword swing, in three parts: wind-up (nothing can be hit yet), hit (with a step forward), follow-through. Also carries the
/// skills that are a swing. PlayerMovement decides when he may swing and calls this; what a hit does is in PlayerSkills.
/// The numbers show on the Player under "Sword". Why they are so: Tools/GameFeel/PROPOSAL.md.
/// </summary>
[Serializable]
public class SwordAttack
{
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

    PlayerMovement hero;
    Rigidbody2D rb;
    Animator anim;
    Collider2D swordCollider;
    SwordSlashVfx slashVfx, cutVfx, shownVfx; // the sword's, a basic attack tome's, and the one showing
    BasicCut cut; // this swing is a basic attack tome's
    float normalAnimSpeed = 1f;

    float swingRecoveryTimer;
    float swingAge = -1f;    // seconds into the swing, below 0 = none
    float swingSpeed = 1f;   // attack speed of the current swing
    Vector2 swingAim;
    int swingState, swingPicture;
    bool struck, hitboxOn;   // the cut has begun / the hitbox is on
    int hitSteps;            // physics steps the hitbox was on
    float stepLeft, stepWanted; // of the step forward
    Action<Vector2> skillStrike; // this swing is a skill: called instead of the sword's own hit
    float skillLunge;
    readonly RaycastHit2D[] ahead = new RaycastHit2D[8];
    static readonly ContactFilter2D solids = new ContactFilter2D { useTriggers = false };

    public bool IsSwinging => swingAge >= 0f;
    /// <summary>This swing is a skill's, also after its cut.</summary>
    public bool IsSkill => IsSwinging && skillStrike != null;
    /// <summary>The pause after the last swing is over.</summary>
    public bool Rested => swingRecoveryTimer <= 0f;

    // ------------------------------------------------------------ called by PlayerMovement, at fixed places of its frame

    public void Setup(PlayerMovement of, Rigidbody2D body, Animator animator, float animSpeed)
    {
        hero = of;
        rb = body;
        anim = animator;
        normalAnimSpeed = animSpeed;
        if (swordHitbox != null)
            swordCollider = swordHitbox.GetComponent<Collider2D>();
    }

    public void Ready()
    {
        slashVfx = new SwordSlashVfx(hero.transform, hero.GetComponent<SpriteRenderer>());
        cutVfx = new SwordSlashVfx(hero.transform, hero.GetComponent<SpriteRenderer>(), 96) { outerRadius = 44f, thickness = 15f, arcDegrees = 160f };
        SetHitboxEnabled(false);
    }

    /// <summary>Faces the aim (the body uses the nearest of 4 directions) and keeps facing there for the whole swing.
    /// skill: called at the cut instead of the sword's own hit. lunge: tiles he jumps forward with it.</summary>
    public void Begin(Vector2 aim, Action<Vector2> skill, float lunge, BasicCut basic = null)
    {
        cut = basic;
        skillStrike = skill;
        skillLunge = lunge;
        hero.Face(aim);

        // Pictures and hitbox go by our own three times, sped up by attack speed, not by the clip's.
        swingState = Animator.StringToHash("Sword_Swing_" + hero.Looks);
        swingSpeed = PlayerStats.Instance != null ? PlayerStats.Instance.AttackSpeed : 1f;
        if (cut != null) swingSpeed /= cut.slower;
        swingAim = aim.normalized;
        swingAge = 0f;
        swingPicture = -1;
        struck = false;
        hero.NewPose();
        Aim(aim);
        if (swingWindUp <= 0f) Strike();
        Show();
    }

    public void Tick(float dt)
    {
        swingRecoveryTimer -= dt;
        if (IsSwinging)
        {
            swingAge += dt * swingSpeed;
            if (!struck && swingAge >= swingWindUp) Strike();
            // On a slow computer the cut may be over within a frame: physics must have seen the hitbox once.
            bool seen = hitSteps > 0;
            if (hitboxOn && seen && swingAge >= swingWindUp + swingHit) SetHitboxEnabled(false);
            if (struck && seen && swingAge >= SwingSeconds) End();
        }
    }

    public void PhysicsStep() { if (hitboxOn) hitSteps++; }

    /// <summary>The speed of the step forward, spread over the cut. False when there is none.</summary>
    public bool StepsForward(float dt, out Vector2 speed)
    {
        speed = Vector2.zero;
        if (stepLeft <= 0f || !struck) return false;
        float step = Mathf.Min(stepLeft, Mathf.Max(swingStep, stepWanted) / Mathf.Max(swingHit / swingSpeed, dt) * dt);
        stepLeft -= step;
        speed = swingAim * (step / dt);
        return true;
    }

    public void TickSlash(float dt) { slashVfx?.Tick(dt); cutVfx?.Tick(dt); }

    /// <summary>The next swing may start at once.</summary>
    public void Rest() => swingRecoveryTimer = 0f;

    // ------------------------------------------------------------ the swing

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
        if (cut != null) { Cut(); return; }
        SetHitboxEnabled(true);

        // The slash effect and hitbox point at the exact aim angle.
        bool heavy = PlayerSkills.Instance != null && PlayerSkills.Instance.StartSwing();
        Sfx.Play(heavy ? Sound.HeavySwing : Sound.Swing);
        float shown = swingWindUp > 0f ? swingHit + SlashStays : SwingSeconds;
        shownVfx = slashVfx;
        slashVfx?.Play(swingAim, CurrentSlashColor(), shown / swingSpeed, heavy);
    }

    static readonly Color32[] CutSparks = { new(255, 210, 120, 255), new(238, 110, 32, 255), new(190, 60, 20, 255) };

    // A basic attack tome: everything in the arc is hit once, the sword's own hitbox stays off.
    void Cut()
    {
        hitSteps = 1; // nothing to wait for
        var skills = PlayerSkills.Instance;
        bool heavy = skills != null && skills.StartSwing();
        Sfx.Play(heavy ? Sound.HeavySwing : Sound.Swing);
        shownVfx = cutVfx;
        cutVfx.Play(swingAim, cut.color, (swingHit + SlashStays) / swingSpeed, heavy);

        var caster = SkillCaster.Instance;
        if (caster == null) return;
        caster.HitAround(cut.reach, cut.times * (skills != null ? skills.SwingBonus : 1f), swingAim, cut.halfAngle, 1f, 0.8f, cut.element);
        float middle = Mathf.Atan2(swingAim.y, swingAim.x);
        for (int i = 0; i < 6; i++)
        {
            float a = middle + UnityEngine.Random.Range(-cut.halfAngle, cut.halfAngle) * Mathf.Deg2Rad;
            caster.Fx.Sparks(caster.Middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.3f, 1, 2f, 0.3f, CutSparks);
        }
        caster.Fx.Flash(caster.Middle + swingAim * 0.6f, new Color(1f, 0.6f, 0.25f), 3f, 0.7f, 0.12f);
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

    /// <summary>The picture of this moment.</summary>
    public void Show()
    {
        int picture;
        if (swingWindUp <= 0f) picture = Mathf.Min(7, (int)(swingAge / SwingSeconds * 8f)); // no parts: the whole swing evenly
        else
        {
            int part = !struck ? 0 : swingAge < swingWindUp + swingHit ? 1 : 2;
            float start = part == 0 ? 0f : part == 1 ? swingWindUp : swingWindUp + swingHit;
            float length = part == 0 ? swingWindUp : part == 1 ? swingHit : swingFollowThrough;
            var (first, last) = (hero.Looks == PlayerMovement.Facing.Down ? DownPictures : hero.Looks == PlayerMovement.Facing.Up ? UpPictures : SidePictures)[part];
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

    /// <summary>The hitbox goes to this side of him.</summary>
    public void Aim(Vector2 aim)
    {
        if (swordHitbox == null) return;

        aim.Normalize();
        swordHitbox.localPosition = aim * swordReach;
        swordHitbox.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
    }

    /// <summary>Over, or cancelled.</summary>
    public void End()
    {
        swingAge = -1f;
        skillStrike = null;
        cut = null;
        struck = false;
        stepLeft = 0f;
        swingRecoveryTimer = swingRecovery / swingSpeed;
        anim.speed = normalAnimSpeed; // never leave walking sped up
        SetHitboxEnabled(false); // safety: never leave the hitbox on
        slashVfx?.Stop();
        cutVfx?.Stop();
        hero.NewPose();          // UpdateAnimator picks the right walk/idle pose this frame
    }

    /// <summary>Length of a sword swing before attack speed, without the pause after it.</summary>
    public float SwingSeconds => swingWindUp + swingHit + swingFollowThrough;

    /// <summary>Recolours the slash being shown (gold on a crit).</summary>
    public void TintSlash(Color color) => shownVfx?.Recolor(color);

    void SetHitboxEnabled(bool on)
    {
        hitboxOn = on;
        if (swordCollider != null) swordCollider.enabled = on;
    }
}
