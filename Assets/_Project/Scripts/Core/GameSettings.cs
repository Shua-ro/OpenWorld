using UnityEngine;

/// <summary>
/// What the player set in the Settings menu. Belongs to the computer, not to a hero: kept in PlayerPrefs,
/// so it stays after a restart and is the same for every save slot.
/// </summary>
public static class GameSettings
{
    public const int MaxVolume = 10;
    const int DefaultVolume = 8;
    const string VolumeKey = "SoundVolume";

    /// <summary>0 (off) to 10.</summary>
    public static int Volume
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, DefaultVolume), 0, MaxVolume);
        set
        {
            PlayerPrefs.SetInt(VolumeKey, Mathf.Clamp(value, 0, MaxVolume));
            PlayerPrefs.Save();
            Apply();
        }
    }

    const int DefaultMusic = 6;
    const string MusicKey = "MusicVolume";

    /// <summary>0 (off) to 10.</summary>
    public static int MusicVolume
    {
        get => music;
        set
        {
            music = Mathf.Clamp(value, 0, MaxVolume);
            PlayerPrefs.SetInt(MusicKey, music);
            PlayerPrefs.Save();
        }
    }
    static int music = DefaultMusic; // kept here: Music asks every frame

    /// <summary>The music's own 0 to 1, squared like the sounds: ears make the steps sound even then.</summary>
    public static float MusicLoudness => music * music / (float)(MaxVolume * MaxVolume);

    const string GraphicsKey = "HighGraphics";
    static bool high = true; // kept here: DayNightLook asks every frame

    /// <summary>High (the default) = glow and moving things on the map. Low = without them, the same colours.</summary>
    public static bool HighGraphics
    {
        get => high;
        set
        {
            high = value;
            PlayerPrefs.SetInt(GraphicsKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    const string PortraitKey = "NewPortraits";
    static bool newFaces = true;

    /// <summary>New (the default) = the hero's close-up pixel faces on a blue ground. Off = the classic portraits. Others have only one set.</summary>
    public static bool NewPortraits
    {
        get => newFaces;
        set
        {
            newFaces = value;
            PlayerPrefs.SetInt(PortraitKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    const string ControlsKey = "MouseMode";
    static bool mouse;

    /// <summary>The control mode: off = WASD (the default), on = walking with the mouse. Each has its own keys (<see cref="KeyBinds"/>).</summary>
    public static bool MouseMode
    {
        get => mouse;
        set
        {
            if (mouse == value) return;
            mouse = value;
            PlayerPrefs.SetInt(ControlsKey, value ? 1 : 0);
            PlayerPrefs.Save();
            KeyBinds.Touch();
        }
    }

    const string WarningOff = "SkipWarningOff";

    /// <summary>The skip question says what skipping costs. On until the player ticks "Don't show this again" there. Kept in the save, so a new game asks again.</summary>
    public static bool AffinityWarning
    {
        get => !StoryFlags.Has(WarningOff);
        set { if (value) StoryFlags.Clear(WarningOff); else StoryFlags.Set(WarningOff); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        high = PlayerPrefs.GetInt(GraphicsKey, 1) != 0;
        mouse = PlayerPrefs.GetInt(ControlsKey, 0) != 0;
        newFaces = PlayerPrefs.GetInt(PortraitKey, 1) != 0;
        music = Mathf.Clamp(PlayerPrefs.GetInt(MusicKey, DefaultMusic), 0, MaxVolume);
        float share = Volume / (float)MaxVolume;
        AudioListener.volume = share * share; // ears: this makes the steps sound even. The music ignores it and has its own
    }

    /// <summary>Asked, not remembered: Alt+Enter changes it too, and Unity itself keeps it for the next start.</summary>
    public static bool Fullscreen => Screen.fullScreen;

    public static void ToggleFullscreen()
    {
        DisplayInfo display = Screen.mainWindowDisplayInfo;
        if (!Screen.fullScreen)
        {
            Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            return;
        }
        // The biggest window that fits on the desktop with whole screen pixels per art pixel.
        const int Title = 40; // the window's own bar
        int times = Mathf.Max(1, Mathf.Min(display.workArea.width / 640, (display.workArea.height - Title) / 360));
        Screen.SetResolution(640 * times, 360 * times, FullScreenMode.Windowed);
    }
}
