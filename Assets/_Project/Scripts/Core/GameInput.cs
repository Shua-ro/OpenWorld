using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Every key and mouse binding in the game, in one place.
/// Scripts ask "was Interact pressed?" instead of checking a specific key,
/// so changing a binding only means editing this file.
/// </summary>
public static class GameInput
{
    // No keyboard for the game while the player types a name: B is a letter then, not the bag.
    static Keyboard Keys => typed == null ? Keyboard.current : null;
    static Mouse MouseDevice => Mouse.current;

    // --- Movement -----------------------------------------------------------
    public static bool Up => Keys != null && Keys.wKey.isPressed;
    public static bool Down => Keys != null && Keys.sKey.isPressed;
    public static bool Left => Keys != null && Keys.aKey.isPressed;
    public static bool Right => Keys != null && Keys.dKey.isPressed;

    // --- Combat -------------------------------------------------------------
    public static bool AttackPressed => MouseDevice != null && MouseDevice.leftButton.wasPressedThisFrame;
    /// <summary>Held on after a dash he sprints.</summary>
    public static bool DashHeld => Keys != null && Keys.spaceKey.isPressed;
    public static bool DashPressed => Keys != null && Keys.spaceKey.wasPressedThisFrame;

    // --- Interaction --------------------------------------------------------
    /// <summary>F, the frame it is pressed (portals).</summary>
    public static bool InteractPressed => Keys != null && Keys.fKey.wasPressedThisFrame;
    /// <summary>F, while held (talking to NPCs from a physics trigger).</summary>
    // Dialogue: advance with F, Space or Enter; pick choices with W/S or arrows; Esc closes.
    public static bool AdvancePressed => Keys != null && (Keys.fKey.wasPressedThisFrame || Keys.spaceKey.wasPressedThisFrame || Keys.enterKey.wasPressedThisFrame);
    public static bool ClickPressed => MouseDevice != null && MouseDevice.leftButton.wasPressedThisFrame;
    public static bool CancelPressed => Keys != null && Keys.escapeKey.wasPressedThisFrame;
    /// <summary>Esc, while held (skipping the prologue).</summary>
    public static bool CancelHeld => Keys != null && Keys.escapeKey.isPressed;
    /// <summary>T: opens a portal to town.</summary>
    public static bool TownPortalPressed => Keys != null && Keys.tKey.wasPressedThisFrame;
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

    /// <summary>Left Alt, while held: the hover box says more.</summary>
    public static bool DetailsHeld => Keys != null && Keys.leftAltKey.isPressed;

    /// <summary>Hotbar slot chosen with the number keys 1-5 this frame, or -1.</summary>
    static UnityEngine.InputSystem.Controls.KeyControl SlotKey(int slot) =>
        Keys != null && slot >= 0 && slot < 5 ? Keys[Key.Digit1 + slot] : null;
    /// <summary>For the skill tomes: the slot's number goes down, or is still down.</summary>
    public static bool HotbarSlotDown(int slot) => SlotKey(slot) is { wasPressedThisFrame: true };
    public static bool HotbarSlotHeld(int slot) => SlotKey(slot) is { isPressed: true };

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

    // --- What the keys are called (for tips) ---------------------------------
    // As they are printed on the player's own keyboard. Change these together with the bindings above.
    public static string[] MoveKeys => new[] { Name(k => k.wKey, "W"), Name(k => k.aKey, "A"), Name(k => k.sKey, "S"), Name(k => k.dKey, "D") };
    public static string DashKey => Name(k => k.spaceKey, "Space");
    public static string InteractKey => Name(k => k.fKey, "F");
    public static string BagKey => Name(k => k.bKey, "B");
    public static string StatsKey => Name(k => k.cKey, "C");
    public static string SkillsKey => Name(k => k.kKey, "K");
    public static string TownPortalKey => Name(k => k.tKey, "T");
    public static string AttackKey => "Left click";

    static string Name(Func<Keyboard, InputControl> key, string usual)
    {
        string name = Keyboard.current != null ? key(Keyboard.current).displayName : null;
        return string.IsNullOrWhiteSpace(name) ? usual : name;
    }

    // --- Typing a name ------------------------------------------------------
    static Action<char> typed;
    static Keyboard typedOn;

    /// <summary>Sends every character typed to <paramref name="letter"/> and switches all other keys off until StopTyping.</summary>
    public static void StartTyping(Action<char> letter)
    {
        StopTyping();
        typed = letter;
        typedOn = Keyboard.current;
        if (typedOn != null) typedOn.onTextInput += typed;
    }

    public static void StopTyping()
    {
        if (typedOn != null) typedOn.onTextInput -= typed;
        typed = null;
        typedOn = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        StopTyping();
        Application.focusChanged -= LetGo;
        Application.focusChanged += LetGo;
    }

    // Alt+Tab: Alt comes up in the other window, so here it would stay down for good.
    static void LetGo(bool focused)
    {
        if (Keyboard.current != null) InputSystem.ResetDevice(Keyboard.current);
    }

    // These four work while typing. Alt+Enter is the window size, not a yes.
    public static bool TypeConfirmPressed => Keyboard.current is { } k && !k.altKey.isPressed && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
    public static bool ErasePressed => Keyboard.current is { } k && k.backspaceKey.wasPressedThisFrame;
    public static bool EraseHeld => Keyboard.current is { } k && k.backspaceKey.isPressed;
    public static bool AdvanceHeld => Keyboard.current is { } k && (k.fKey.isPressed || k.spaceKey.isPressed || k.enterKey.isPressed);

    // --- Pointer ------------------------------------------------------------
    public static Vector2 PointerPosition => MouseDevice != null ? MouseDevice.position.ReadValue() : Vector2.zero;
}
