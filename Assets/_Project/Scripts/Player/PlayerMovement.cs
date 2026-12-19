using UnityEngine;

/// <summary>
/// Walking, sprinting, facing direction, sword swing animation and knockback.
/// Keys come from GameInput; damage comes from PlayerCombatStats.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement Instance { get; private set; }

    public float moveSpeed = 5f;
    public float walkSpeed = 5f;
    public float sprintSpeed = 7f;
    public Transform swordHitbox;
    public RuntimeAnimatorController swordController;
    public RuntimeAnimatorController noSwordController;
    public float knockbackDuration = 0.2f;

    /// <summary>The last direction the player moved in (used for the sword and for dropping items).</summary>
    public Vector2 lastDirection;

    Rigidbody2D rb;
    Animator anim;
    Collider2D swordCollider;
    Vector2 movement;
    float knockbackTimer;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        if (swordHitbox != null)
            swordCollider = swordHitbox.GetComponent<Collider2D>();
    }

    void Update()
    {
        ReadMovementInput();
        UpdateWalkAnimation();
        UpdateSwordHitboxPosition();
        UpdateWeaponAnimation();
    }

    void FixedUpdate()
    {
        if (knockbackTimer > 0)
        {
            // Let the knockback velocity play out instead of walking input.
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        rb.linearVelocity = movement.normalized * moveSpeed;
    }

    /// <summary>
    /// Push the player. Replaces their velocity (rather than adding to it)
    /// so walking into an enemy doesn't cancel the push out.
    /// </summary>
    public void ApplyKnockback(Vector2 knockbackVelocity)
    {
        rb.linearVelocity = knockbackVelocity;
        knockbackTimer = knockbackDuration;
    }

    void ReadMovementInput()
    {
        movement = Vector2.zero;
        if (GameInput.Up) movement.y = 1f;
        if (GameInput.Down) movement.y = -1f;
        if (GameInput.Left) movement.x = -1f;
        if (GameInput.Right) movement.x = 1f;

        moveSpeed = GameInput.Sprint ? sprintSpeed : walkSpeed;

        if (movement != Vector2.zero)
            lastDirection = movement;
    }

    void UpdateWalkAnimation()
    {
        // When moving diagonally, play the up/down animation.
        bool diagonal = movement.x != 0 && movement.y != 0;
        anim.SetFloat("MoveX", diagonal ? 0 : movement.x);
        anim.SetFloat("MoveY", movement.y);
        anim.SetBool("isMoving", movement != Vector2.zero);
    }

    void UpdateSwordHitboxPosition()
    {
        if (swordHitbox == null) return;

        if (lastDirection.y <= -0.1f) swordHitbox.localPosition = new Vector2(0, -0.5f);
        if (lastDirection.y >= 0.1f) swordHitbox.localPosition = new Vector2(0, 0.5f);
        if (lastDirection.x <= -0.1f) swordHitbox.localPosition = new Vector2(-0.5f, 0);
        if (lastDirection.x >= 0.1f) swordHitbox.localPosition = new Vector2(0.5f, 0);
    }

    void UpdateWeaponAnimation()
    {
        var stats = PlayerCombatStats.Instance;
        bool hasWeapon = stats != null && stats.HasWeapon;

        RuntimeAnimatorController wanted = hasWeapon ? swordController : noSwordController;
        if (wanted != null && anim.runtimeAnimatorController != wanted)
            anim.runtimeAnimatorController = wanted;

        if (hasWeapon && GameInput.AttackPressed)
            anim.SetTrigger("Swing");
    }

    // Called by animation events on the swing animation.
    void enableHitbox()
    {
        if (swordCollider != null) swordCollider.enabled = true;
    }

    void disableHitbox()
    {
        if (swordCollider != null) swordCollider.enabled = false;
    }
}
