using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Every key and mouse binding in the game, in one place.
/// Scripts ask "was Interact pressed?" instead of checking a specific key,
/// and the player's own choice of keys and the control mode (WASD or Mouse) are settled here, with <see cref="KeyBinds"/>.
/// </summary>
public static class GameInput
{
    // No keyboard for the game while the player types a name: B is a letter then, not the bag.
    static Keyboard Keys => typed == null ? Keyboard.current : null;
    static Mouse MouseDevice => Mouse.current;

    // --- The player's own keys (KeyBinds): changed in Settings, one set for each control mode ---
    static bool Is(GameKey key) => typed == null && KeyBinds.Button(KeyBinds.Of(key)) is { isPressed: true };
    static bool Went(GameKey key) => typed == null && KeyBinds.Button(KeyBinds.Of(key)) is { wasPressedThisFrame: true };
    // In the world: a mouse button that goes down on the HUD or a window belongs to that, and so does the press that closed one.
    static bool WentInWorld(GameKey key) => Went(key) && !GamePause.JustEnded && !(KeyBinds.Of(key) >= KeyBinds.LeftMouse && PointerOnUI);

    // --- Movement -----------------------------------------------------------
    public static bool Up => Is(GameKey.Up);
    public static bool Down => Is(GameKey.Down);
    public static bool Left => Is(GameKey.Left);
    public static bool Right => Is(GameKey.Right);
    /// <summary>Mouse mode: walk there (<see cref="MouseWalk"/>). Never on in WASD mode.</summary>
    public static bool WalkPressed => WentInWorld(GameKey.Walk);
    public static bool WalkHeld => Is(GameKey.Walk);

    // --- Combat -------------------------------------------------------------
    public static bool AttackPressed => WentInWorld(GameKey.Attack);
    /// <summary>The attack is on the button that clicks things too.</summary>
    public static bool AttackIsClick => KeyBinds.Of(GameKey.Attack) == KeyBinds.LeftMouse;
    /// <summary>Held on after a dash he sprints.</summary>
    public static bool DashHeld => Is(GameKey.Dash);
    public static bool DashPressed => WentInWorld(GameKey.Dash);

    // --- Interaction --------------------------------------------------------
    /// <summary>F, the frame it is pressed (people, chests, altars, portals).</summary>
    public static bool InteractPressed => WentInWorld(GameKey.Use);
    /// <summary>T: opens a portal to town.</summary>
    public static bool TownPortalPressed => WentInWorld(GameKey.TownPortal);

    // --- Menus and talks: fixed, so no choice of keys can lock the player out ---
    // The player's own Use key does it too, unless it moves the choice or closes things there.
    static bool UseConfirms => KeyBinds.Of(GameKey.Use) is var code && code != 0 && code != KeyBinds.LeftMouse && Array.IndexOf(MenuKeys, code) < 0;
    static readonly int[] MenuKeys = Array.ConvertAll(new[] { Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Delete }, k => (int)k);

    /// <summary>F, Space, Enter or the player's own Use key.</summary>
    public static bool AdvancePressed => Keys != null && (Keys.spaceKey.wasPressedThisFrame || Keys.enterKey.wasPressedThisFrame) || ConfirmPressed;
    /// <summary>Without Space, which is often still down from a fight (the death screen).</summary>
    public static bool ConfirmPressed => Keys != null && Keys.fKey.wasPressedThisFrame || UseConfirms && Went(GameKey.Use);
    public static bool ClickPressed => MouseDevice != null && MouseDevice.leftButton.wasPressedThisFrame;
    public static bool ClickHeld => MouseDevice != null && MouseDevice.leftButton.isPressed;
    public static bool CancelPressed => Keys != null && Keys.escapeKey.wasPressedThisFrame;
    /// <summary>Esc, while held (skipping the prologue).</summary>
    public static bool CancelHeld => Keys != null && Keys.escapeKey.isPressed;
    public static bool DeletePressed => Keys != null && Keys.deleteKey.wasPressedThisFrame;
    public static bool MenuUpPressed => Keys != null && (Keys.wKey.wasPressedThisFrame || Keys.upArrowKey.wasPressedThisFrame);
    public static bool MenuDownPressed => Keys != null && (Keys.sKey.wasPressedThisFrame || Keys.downArrowKey.wasPressedThisFrame);
    public static bool MenuLeftPressed => Keys != null && (Keys.aKey.wasPressedThisFrame || Keys.leftArrowKey.wasPressedThisFrame);
    public static bool MenuRightPressed => Keys != null && (Keys.dKey.wasPressedThisFrame || Keys.rightArrowKey.wasPressedThisFrame);

    // --- Inventory ----------------------------------------------------------
    public static bool ToggleInventoryPressed => WentInWorld(GameKey.Bag);
    public static bool ToggleStatsPressed => WentInWorld(GameKey.Stats);
    public static bool ToggleSkillsPressed => WentInWorld(GameKey.Skills);
    public static bool ToggleQuestsPressed => WentInWorld(GameKey.Quests);
    public static bool DropItemPressed => WentInWorld(GameKey.Drop);
    /// <summary>WASD mode: drink the first potion there is.</summary>
    public static bool DrinkPotionPressed => WentInWorld(GameKey.Potion);
    /// <summary>Mouse mode: drink from this potion slot.</summary>
    public static bool PotionSlotPressed(int slot) => WentInWorld(PotionSlot(slot));
    /// <summary>Hold it while clicking a slot to move the whole stack.</summary>
    public static bool MoveStackModifier => Is(GameKey.MoveStack);
    /// <summary>While held the hover box says more.</summary>
    public static bool DetailsHeld => Is(GameKey.Details);

    static GameKey PotionSlot(int slot) => slot switch { 0 => GameKey.Potion1, 1 => GameKey.Potion2, _ => GameKey.None };
    /// <summary>The key of a hotbar slot.</summary>
    public static GameKey HotbarKey(int slot) => slot >= 0 && slot < 5 ? GameKey.Slot1 + slot : GameKey.None;
    /// <summary>For the skill tomes: the slot's key goes down.</summary>
    public static bool HotbarSlotDown(int slot) => WentInWorld(HotbarKey(slot));
    public static bool IsHeld(GameKey key) => Is(key);

    /// <summary>The hotbar slot whose key is down, or -1.</summary>
    public static int HotbarSlotPressed
    {
        get
        {
            for (int i = 0; i < 5; i++) if (Is(HotbarKey(i))) return i;
            return -1;
        }
    }

    // --- What the keys are called (for tips) ---------------------------------
    // The player's own, as they are printed on his keyboard.
    static string Name(GameKey key) => KeyBinds.NameOf(KeyBinds.Of(key));
    static bool ByMouse => GameSettings.MouseMode;
    public static string[] MoveKeys => ByMouse ? new[] { Name(GameKey.Walk) } : new[] { Name(GameKey.Up), Name(GameKey.Left), Name(GameKey.Down), Name(GameKey.Right) };
    public static string MoveWords => ByMouse ? "Walk there, hold to keep walking" : "Move";
    public static string DashKey => Name(GameKey.Dash);
    public static string DashWords => ByMouse ? "Dash to the mouse, hold to run" : "Dash, hold to run";
    /// <summary>For using what is near, in both modes. In Mouse mode a click does it too.</summary>
    public static string InteractKey => Name(GameKey.Use);
    /// <summary>The same for a tip that teaches him or leads him through the story: in Mouse mode it names the click as well.</summary>
    public static string[] LessonKeys => ByMouse ? new[] { InteractKey, TipBox.Or, Name(GameKey.Walk) } : new[] { InteractKey };
    /// <summary>For the next line of a box.</summary>
    public static string ConfirmKey => UseConfirms ? Name(GameKey.Use) : "F";
    public static string BagKey => Name(GameKey.Bag);
    public static string StatsKey => Name(GameKey.Stats);
    public static string SkillsKey => Name(GameKey.Skills);
    public static string TownPortalKey => Name(GameKey.TownPortal);
    public static string AttackKey => Name(GameKey.Attack);
    public static string DetailsKey => Name(GameKey.Details);
    public static string MoveStackKey => Name(GameKey.MoveStack);
    public static string PotionWords => ByMouse ? $"In a potion slot: {Name(GameKey.Potion1)} or {Name(GameKey.Potion2)} drinks" : $"Press {Name(GameKey.Potion)} to drink";
    /// <summary>For the corner of a slot.</summary>
    public static string ShortName(GameKey key) => KeyBinds.ShortOf(KeyBinds.Of(key));
    public static string ShortPotionName(int slot) => ShortName(PotionSlot(slot));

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

    static readonly List<RaycastResult> under = new();
    static PointerEventData pointer;
    static EventSystem pointerOf;
    static int askedFrame = -1;
    static bool onUI;

    /// <summary>The pointer is on a button, slot or window, not on the world.</summary>
    public static bool PointerOnUI
    {
        get
        {
            if (askedFrame == Time.frameCount) return onUI;
            askedFrame = Time.frameCount;
            var events = EventSystem.current;
            if (events == null) return onUI = false;
            if (pointerOf != events) (pointer, pointerOf) = (new PointerEventData(events), events);
            pointer.position = PointerPosition;
            under.Clear();
            events.RaycastAll(pointer, under);
            return onUI = under.Count > 0;
        }
    }
}
