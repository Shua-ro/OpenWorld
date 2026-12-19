using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    private Rigidbody2D rb;
    public static PlayerMovement Instance;
    private Vector2 movement;
    public Transform swordHitbox;
    private Animator anim;
    public RuntimeAnimatorController swordController;
    public RuntimeAnimatorController noSwordController;
    public Vector2 lastDirection;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

    }

    void Awake()
    {
        Instance = this;

    }

    void Update()
    {
        movement = Vector2.zero;

        if (Keyboard.current.wKey.isPressed)
            movement.y = 1f;
        if (Keyboard.current.sKey.isPressed)
            movement.y = -1f;
        if (Keyboard.current.aKey.isPressed)
            movement.x = -1f;
        if (Keyboard.current.dKey.isPressed)
            movement.x = 1f;

        /* If conditions for double key press. Prioritizing Y value animation */
        if (Keyboard.current.wKey.isPressed && Keyboard.current.dKey.isPressed || Keyboard.current.wKey.isPressed && Keyboard.current.aKey.isPressed)
        {
            anim.SetFloat("MoveY", movement.y);
            anim.SetFloat("MoveX", 0);

        }
        else if (Keyboard.current.sKey.isPressed && Keyboard.current.dKey.isPressed || Keyboard.current.sKey.isPressed && Keyboard.current.aKey.isPressed)
        {
            anim.SetFloat("MoveY", movement.y);
            anim.SetFloat("MoveX", 0);

        }
        else
        {
            anim.SetFloat("MoveX", movement.x);
            anim.SetFloat("MoveY", movement.y);

        }

        if (Keyboard.current.shiftKey.isPressed)
        {
            moveSpeed = 7f;
        }
        else
        {
            moveSpeed = 5f;
        }

        if (movement != Vector2.zero)
            lastDirection = movement;

        if (lastDirection.y <= -0.1)
            swordHitbox.localPosition = new Vector2(0, -0.5f);
        if (lastDirection.y >= 0.1)
            swordHitbox.localPosition = new Vector2(0, 0.5f);
        if (lastDirection.x <= -0.1)
            swordHitbox.localPosition = new Vector2(-0.5f, 0);
        if (lastDirection.x >= 0.1)
            swordHitbox.localPosition = new Vector2(0.5f, 0);


        if (GlobalDamageCalculator.Instance != null)
        {
            RuntimeAnimatorController wanted = GlobalDamageCalculator.Instance.totalDamge > 0 ? swordController : noSwordController;
            if (anim.runtimeAnimatorController != wanted)
                anim.runtimeAnimatorController = wanted;
        }
        //Swinging Logic
        if (GlobalDamageCalculator.Instance.totalDamge > 0 &&
    Mouse.current.leftButton.wasPressedThisFrame)
        {


            anim.SetTrigger("Swing");
        }

        anim.SetBool("isMoving", movement != Vector2.zero);

    }
    private float knockbackTimer = 0f;
    public float knockbackDuration = 0.2f;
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
    // Replaces the player's velocity (rather than adding to it) so walking
    // into an enemy doesn't cancel the push out.
    public void ApplyKnockback(Vector2 knockbackVelocity)
    {
        rb.linearVelocity = knockbackVelocity;
        knockbackTimer = knockbackDuration;
    }
    void enableHitbox()
    {
        Collider2D hitboxCollider = swordHitbox.gameObject.GetComponent<Collider2D>();
        hitboxCollider.enabled = true;
    }
    void disableHitbox()
    {
        Collider2D hitboxCollider = swordHitbox.gameObject.GetComponent<Collider2D>();
        hitboxCollider.enabled = false;
    }
}