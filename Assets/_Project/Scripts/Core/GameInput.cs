using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Every key and mouse binding in the game, in one place.
/// Scripts ask "was Interact pressed?" instead of checking a specific key,
/// so changing a binding only means editing this file.
/// </summary>
public static class GameInput
{
    static Keyboard Keys => Keyboard.current;
    static Mouse MouseDevice => Mouse.current;

    // --- Movement -----------------------------------------------------------
    public static bool Up => Keys != null && Keys.wKey.isPressed;
    public static bool Down => Keys != null && Keys.sKey.isPressed;
    public static bool Left => Keys != null && Keys.aKey.isPressed;
    public static bool Right => Keys != null && Keys.dKey.isPressed;
    public static bool Sprint => Keys != null && Keys.shiftKey.isPressed;

    // --- Combat -------------------------------------------------------------
    public static bool AttackPressed => MouseDevice != null && MouseDevice.leftButton.wasPressedThisFrame;
    public static bool DashPressed => Keys != null && Keys.spaceKey.wasPressedThisFrame;

    // --- Interaction --------------------------------------------------------
    /// <summary>F, the frame it is pressed (portals).</summary>
    public static bool InteractPressed => Keys != null && Keys.fKey.wasPressedThisFrame;
    /// <summary>F, while held (talking to NPCs from a physics trigger).</summary>
    // Dialogue: advance with F, Space or Enter; pick choices with W/S or arrows; Esc closes.
    public static bool AdvancePressed => Keys != null && (Keys.fKey.wasPressedThisFrame || Keys.spaceKey.wasPressedThisFrame || Keys.enterKey.wasPressedThisFrame);
    public static bool ClickPressed => MouseDevice != null && MouseDevice.leftButton.wasPressedThisFrame;
    public static bool CancelPressed => Keys != null && Keys.escapeKey.wasPressedThisFrame;
    public static bool DeletePressed => Keys != null && Keys.deleteKey.wasPressedThisFrame;
    public static bool MenuUpPressed => Keys != null && (Keys.wKey.wasPressedThisFrame || Keys.upArrowKey.wasPressedThisFrame);
    public static bool MenuDownPressed => Keys != null && (Keys.sKey.wasPressedThisFrame || Keys.downArrowKey.wasPressedThisFrame);

    public static bool MenuLeftPressed => Keys != null && (Keys.aKey.wasPressedThisFrame || Keys.leftArrowKey.wasPressedThisFrame);
    public static bool MenuRightPressed => Keys != null && (Keys.dKey.wasPressedThisFrame || Keys.rightArrowKey.wasPressedThisFrame);

    public static bool InteractHeld => Keys != null && Keys.fKey.isPressed;

    // --- Inventory ----------------------------------------------------------
    public static bool ToggleInventoryPressed => Keys != null && Keys.bKey.wasPressedThisFrame;
    public static bool ToggleStatsPressed => Keys != null && Keys.cKey.wasPressedThisFrame;
    public static bool ToggleSkillsPressed => Keys != null && Keys.kKey.wasPressedThisFrame;
    public static bool DropItemPressed => Keys != null && Keys.gKey.wasPressedThisFrame;
    public static bool DrinkPotionPressed => Keys != null && Keys.qKey.wasPressedThisFrame;
    /// <summary>Hold Ctrl while clicking a slot to move the whole stack.</summary>
    public static bool MoveStackModifier => Keys != null && Keys.ctrlKey.isPressed;

    /// <summary>Hotbar slot chosen with the number keys 1-5 this frame, or -1.</summary>
    public static int HotbarSlotPressed
    {
        get
        {
            if (Keys == null) return -1;
            if (Keys.digit1Key.isPressed) return 0;
            if (Keys.digit2Key.isPressed) return 1;
            if (Keys.digit3Key.isPressed) return 2;
            if (Keys.digit4Key.isPressed) return 3;
            if (Keys.digit5Key.isPressed) return 4;
            return -1;
        }
    }

    // --- Pointer ------------------------------------------------------------
    public static Vector2 PointerPosition => MouseDevice != null ? MouseDevice.position.ReadValue() : Vector2.zero;
}
