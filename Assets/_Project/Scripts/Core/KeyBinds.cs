using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>Everything the player has a key for. The names are in the saved settings: never rename one, add new ones anywhere.</summary>
public enum GameKey
{
    None, Up, Down, Left, Right, Walk, Attack, Dash, Use, Slot1, Slot2, Slot3, Slot4, Slot5, Potion, Potion1, Potion2,
    TownPortal, Bag, Stats, Skills, Drop, MoveStack, Details, Quests,
}

/// <summary>
/// Which key does what. Each control mode has a set of its own, which the player changes in Settings > Keys; kept in PlayerPrefs like the
/// other settings. An action that isn't in a mode's list has no key there. Scripts ask <see cref="GameInput"/>, not this.
/// A key is a number: Unity's <see cref="Key"/>, or 1000 and more for a mouse button.
/// </summary>
public static class KeyBinds
{
    public const int LeftMouse = 1000;
    static readonly string[] MouseNames = { "Left click", "Right click", "Middle click", "Mouse 4", "Mouse 5" };
    static readonly string[] MouseShort = { "LMB", "RMB", "MMB", "M4", "M5" };

    public readonly struct Row
    {
        public readonly GameKey key;
        public readonly int usual;
        public readonly string words;
        public Row(GameKey key, Key usual, string words) : this(key, (int)usual, words) { }
        public Row(GameKey key, int usual, string words) { this.key = key; this.usual = usual; this.words = words; }
    }

    // In the order of the Keys page.
    static readonly Row[] Wasd =
    {
        new(GameKey.Up, Key.W, "Walk up"), new(GameKey.Left, Key.A, "Walk left"), new(GameKey.Down, Key.S, "Walk down"), new(GameKey.Right, Key.D, "Walk right"),
        new(GameKey.Attack, LeftMouse, "Basic attack"), new(GameKey.Dash, Key.Space, "Dash and sprint"), new(GameKey.Use, Key.F, "Use, talk, pick up"),
        new(GameKey.Potion, Key.Q, "Drink a potion"), new(GameKey.TownPortal, Key.T, "Town portal"), new(GameKey.Drop, Key.G, "Drop an item"),
        new(GameKey.Slot1, Key.Digit1, "Bar 1"), new(GameKey.Slot2, Key.Digit2, "Bar 2"), new(GameKey.Slot3, Key.Digit3, "Bar 3"),
        new(GameKey.Slot4, Key.Digit4, "Bar 4"), new(GameKey.Slot5, Key.Digit5, "Bar 5"),
        new(GameKey.Bag, Key.B, "Bag"), new(GameKey.Stats, Key.C, "Stats"), new(GameKey.Skills, Key.K, "Skill tree"),
        new(GameKey.Quests, Key.J, "Quests"),
        new(GameKey.MoveStack, Key.LeftCtrl, "Move a whole stack"), new(GameKey.Details, Key.LeftAlt, "Item details"),
    };
    static readonly Row[] Mouse =
    {
        new(GameKey.Walk, LeftMouse, "Walk and use"), new(GameKey.Attack, LeftMouse + 1, "Basic attack"), new(GameKey.Dash, Key.Space, "Dash and sprint"),
        new(GameKey.Slot1, Key.Q, "Bar 1"), new(GameKey.Slot2, Key.W, "Bar 2"), new(GameKey.Slot3, Key.E, "Bar 3"),
        new(GameKey.Slot4, Key.R, "Bar 4"), new(GameKey.Slot5, Key.T, "Bar 5"),
        new(GameKey.Potion1, Key.Digit1, "Potion 1"), new(GameKey.Potion2, Key.Digit2, "Potion 2"),
        new(GameKey.TownPortal, Key.V, "Town portal"), new(GameKey.Use, Key.F, "Use what is near"), new(GameKey.Drop, Key.G, "Drop an item"),
        new(GameKey.Bag, Key.B, "Bag"), new(GameKey.Stats, Key.C, "Stats"), new(GameKey.Skills, Key.K, "Skill tree"),
        new(GameKey.Quests, Key.J, "Quests"),
        new(GameKey.MoveStack, Key.LeftCtrl, "Move a whole stack"), new(GameKey.Details, Key.LeftAlt, "Item details"),
    };

    static readonly Dictionary<GameKey, int>[] sets = new Dictionary<GameKey, int>[2]; // WASD, Mouse

    /// <summary>Goes up whenever a key or the mode changed: labels compare it.</summary>
    public static int Version { get; private set; } = 1;
    public static void Touch() => Version++;

    static int Mode => GameSettings.MouseMode ? 1 : 0;
    static string Saved(int mode) => mode == 1 ? "Keys_Mouse" : "Keys_Wasd";

    /// <summary>The actions of the mode that is on, for the Keys page.</summary>
    public static Row[] Rows => Mode == 1 ? Mouse : Wasd;

    static Dictionary<GameKey, int> Set => sets[Mode] ??= Load(Mode);

    /// <summary>The key of an action in this mode, 0 = it has none.</summary>
    public static int Of(GameKey key) => Set.TryGetValue(key, out int code) ? code : 0;

    static Dictionary<GameKey, int> Usual(int mode)
    {
        var set = new Dictionary<GameKey, int>();
        foreach (var row in mode == 1 ? Mouse : Wasd) set[row.key] = row.usual;
        return set;
    }

    // Written as "Dash=Space;Attack=1000". Anything odd (unknown, twice the same key) gives the usual keys back.
    static Dictionary<GameKey, int> Load(int mode)
    {
        var set = Usual(mode);
        bool ownQuests = false;
        foreach (string part in PlayerPrefs.GetString(Saved(mode), "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] two = part.Split('=');
            if (two.Length != 2 || !Enum.TryParse(two[0], out GameKey key) || !set.ContainsKey(key)) continue;
            ownQuests |= key == GameKey.Quests;
            if (int.TryParse(two[1], out int code)) { if (code >= LeftMouse && code < LeftMouse + MouseNames.Length) set[key] = code; }
            else if (Enum.TryParse(two[1], out Key k) && k != Key.None && k != Key.Escape) set[key] = (int)k;
        }
        // A key that came later must not cost him his own keys: if he already uses J, Quests takes a free one.
        if (!ownQuests)
            foreach (var free in new[] { Key.J, Key.L, Key.N, Key.H, Key.U, Key.O, Key.I, Key.P, Key.M, Key.Y, Key.X, Key.Z })
            {
                int code = (int)free;
                if (set.Any(one => one.Key != GameKey.Quests && one.Value == code)) continue;
                set[GameKey.Quests] = code;
                break;
            }
        return new HashSet<int>(set.Values).Count == set.Count ? set : Usual(mode);
    }

    static void Save()
    {
        var parts = new List<string>();
        foreach (var one in Set) parts.Add(one.Key + "=" + (one.Value >= LeftMouse ? one.Value.ToString() : ((Key)one.Value).ToString()));
        PlayerPrefs.SetString(Saved(Mode), string.Join(";", parts));
        PlayerPrefs.Save();
        Touch();
    }

    /// <summary>The action that has this key in this mode, or None.</summary>
    public static GameKey UserOf(int code)
    {
        foreach (var one in Set) if (one.Value == code) return one.Key;
        return GameKey.None;
    }

    /// <summary>Gives the action this key. Whoever had it gets the old one, so no action is ever without.</summary>
    public static void Change(GameKey key, int code)
    {
        if (code == 0 || code == (int)Key.Escape || !Set.TryGetValue(key, out int old) || old == code) return;
        GameKey other = UserOf(code);
        if (other != GameKey.None) Set[other] = old;
        Set[key] = code;
        Save();
    }

    /// <summary>The usual keys of this mode.</summary>
    public static void Reset()
    {
        sets[Mode] = Usual(Mode);
        Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => sets[0] = sets[1] = null;

    // ------------------------------------------------------------ the devices

    /// <summary>The button itself, null if there is none.</summary>
    public static ButtonControl Button(int code)
    {
        if (code >= LeftMouse)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return null;
            return (code - LeftMouse) switch { 0 => mouse.leftButton, 1 => mouse.rightButton, 2 => mouse.middleButton, 3 => mouse.backButton, 4 => mouse.forwardButton, _ => null };
        }
        return code > 0 && Keyboard.current != null ? Keyboard.current[(Key)code] : null;
    }

    /// <summary>What went down this frame, 0 = nothing. Never Esc.</summary>
    public static int JustPressed()
    {
        for (int i = 0; i < MouseNames.Length; i++) if (Button(LeftMouse + i) is { wasPressedThisFrame: true }) return LeftMouse + i;
        if (Keyboard.current == null) return 0;
        foreach (var key in Keyboard.current.allKeys)
            if (key != null && key.wasPressedThisFrame && key.keyCode != Key.Escape && key.keyCode != Key.IMESelected) return (int)key.keyCode;
        return 0;
    }

    // ------------------------------------------------------------ names

    /// <summary>As it is printed on the player's own keyboard.</summary>
    public static string NameOf(int code)
    {
        if (code >= LeftMouse) return MouseNames[code - LeftMouse];
        string name = Button(code)?.displayName;
        return string.IsNullOrWhiteSpace(name) ? ((Key)code).ToString().Replace("Digit", "") : name;
    }

    /// <summary>For the corner of a slot: three letters at most.</summary>
    public static string ShortOf(int code)
    {
        if (code == 0) return "";
        if (code >= LeftMouse) return MouseShort[code - LeftMouse];
        string name = NameOf(code);
        if (name.Length <= 3) return name;
        return (Key)code switch
        {
            Key.Space => "Spc", Key.LeftShift or Key.RightShift => "Shf", Key.LeftCtrl or Key.RightCtrl => "Ctl", Key.LeftAlt or Key.RightAlt => "Alt",
            Key.Backspace => "Bsp", Key.CapsLock => "Cap", Key.Enter => "Ent", Key.PageUp => "PgU", Key.PageDown => "PgD",
            >= Key.Numpad0 and <= Key.Numpad9 => "N" + ((Key)code - Key.Numpad0),
            _ => name.Substring(0, 3),
        };
    }
}
