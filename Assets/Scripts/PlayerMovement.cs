using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Vector2 movement;

    private Animator anim;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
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
        //Swinging Logic
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            anim.SetTrigger("Swing");
        }
        anim.SetBool("isMoving", movement != Vector2.zero);

    }

    void FixedUpdate()
    {
        rb.linearVelocity = movement.normalized * moveSpeed;

    }
}