using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Every sound effect. The name is the file: Resources/Sounds/Hit.wav, or Hit_1.wav, Hit_2.wav... for one
/// that sounds a little different each time.</summary>
public enum Sound
{
    Swing, HeavySwing, Hit, Crit, EnemyDeath,
    Hurt, HeroDeath, Dash, StepGrass, StepStone, LevelUp, Unbroken, Potion,
    Pickup, Refused, Chest, Travel, Arrive, Learn,
    MenuMove, Click, WindowOpen, WindowClose,
    VoiceElda, VoiceHero, VoiceOther,
    BossWake, BossHit, BossWarn, BossJump, BossLand, BossSpit, Splat, BossRush, BossSplit, BossDie, BossBurst,
    DropRare, DropUnique,
    Mist, StoneCut, Static,
    Door, Lock, Punch, Slam, Rummage, Steel, Pour, Sip, Cup, Page,
    BossDoor,
    BossRoar, BossInhale, BossChomp, BossGeyser,
    CaveAir, Drip, Achievement, QuestDone,
    ShopBell,
}

/// <summary>
/// The one place that plays sounds: Sfx.Play(Sound.Hit). Works from anywhere, also while the game is paused.
/// How loud each sound is, is baked into its file by Tools/Sounds/make_sounds.py; the player's volume is in GameSettings.
/// It makes itself when the game starts and stays through every scene.
/// </summary>
public class Sfx : MonoBehaviour
{
    const int Voices = 16;           // more at once and the oldest stops
    const float Gap = 0.05f;         // the same sound twice in this time is heard once: five slimes hit by one swing
    const float FadeTime = 0.08f;    // for Stop, so it doesn't click
    const float QuietShare = 0.25f, QuietTime = 0.4f; // how loud while Quiet, and the seconds to get there
    const float Vary = 0.04f;        // pitch, up or down

    // Heard often: never exactly the same twice.
    static readonly HashSet<Sound> Varied = new HashSet<Sound>
    {
        Sound.Swing, Sound.HeavySwing, Sound.Hit, Sound.Crit, Sound.EnemyDeath, Sound.Hurt, Sound.Dash,
        Sound.StepGrass, Sound.StepStone, Sound.BossHit, Sound.BossWarn, Sound.BossLand, Sound.Splat, Sound.BossGeyser,
        Sound.VoiceElda, Sound.VoiceHero, Sound.VoiceOther, Sound.Drip,
    };

    class Voice
    {
        public AudioSource source;
        public Sound sound;
        public float started, volume, fade; // fade: 0 = no, else seconds left
    }

    static Sfx instance;

    AudioClip[][] clips;
    int[] lastTake;
    float[] lastAt;
    readonly Voice[] voices = new Voice[Voices];
    float loud = 1f, loudGoal = 1f; // everything but the recorded lines, see Quiet
    float words; // seconds of the line itself
    AudioSource air; // the one sound that goes round and round, see Air
    float airShare, airGoal, airSeconds = 1f;
    readonly Voice spoken = new Voice(); // a recorded line has a place of its own: no hit or step may cut it off

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var go = new GameObject("Sfx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Sfx>();
    }

    void Awake()
    {
        var names = Enum.GetNames(typeof(Sound));
        clips = new AudioClip[names.Length][];
        lastTake = new int[names.Length];
        lastAt = new float[names.Length];

        var found = new Dictionary<string, List<AudioClip>>();
        foreach (var clip in Resources.LoadAll<AudioClip>("Sounds"))
        {
            string key = clip.name.Split('_')[0];
            if (!found.TryGetValue(key, out var takes)) found[key] = takes = new List<AudioClip>();
            takes.Add(clip);
        }
        for (int i = 0; i < names.Length; i++)
        {
            lastAt[i] = -1f;
            clips[i] = found.TryGetValue(names[i], out var takes) ? takes.ToArray() : new AudioClip[0];
            if (clips[i].Length == 0) Debug.LogWarning($"[Sfx] No sound file for {names[i]} in Resources/Sounds.");
        }

        for (int i = 0; i < Voices; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // the same everywhere on the screen
            voices[i] = new Voice { source = source };
        }
        spoken.source = gameObject.AddComponent<AudioSource>();
        spoken.source.playOnAwake = false;
        spoken.source.spatialBlend = 0f;
        air = gameObject.AddComponent<AudioSource>();
        air.playOnAwake = false;
        air.spatialBlend = 0f;
        air.loop = true;
    }

    /// <summary>Play a sound. <paramref name="volume"/> below 1 makes this one softer.</summary>
    public static void Play(Sound sound, float volume = 1f)
    {
        if (instance != null) instance.PlayNow(sound, volume);
    }

    /// <summary>Fade a sound out at once, if it is playing.</summary>
    public static void Stop(Sound sound)
    {
        if (instance == null) return;
        foreach (var v in instance.voices)
            if (v.sound == sound && v.source.isPlaying && v.fade <= 0f) v.fade = FadeTime;
    }

    /// <summary>A sound that goes round and round, coming in over so many seconds. Only one at a time: <see cref="AirOff"/> ends it.</summary>
    public static void Air(Sound sound, float seconds)
    {
        if (instance == null) return;
        var takes = instance.clips[(int)sound];
        if (takes.Length == 0) return;
        instance.air.clip = takes[0];
        instance.air.volume = 0f;
        instance.airShare = 0f;
        instance.airGoal = 1f;
        instance.airSeconds = Mathf.Max(seconds, 0.01f);
        instance.air.Play();
    }

    public static void AirOff(float seconds)
    {
        if (instance == null) return;
        instance.airGoal = 0f;
        instance.airSeconds = Mathf.Max(seconds, 0.01f);
    }

    /// <summary>All sounds but the recorded lines go down, or come back.</summary>
    public static void Quiet(bool on)
    {
        if (instance != null) instance.loudGoal = on ? QuietShare : 1f;
    }

    /// <summary>1, or less while <see cref="Quiet"/>: the music goes down with the sounds.</summary>
    public static float Loud => instance != null ? instance.loud : 1f;

    // ------------------------------------------------------------ recorded lines

    /// <summary>The recording of one line of a conversation (line from 0), or null: Resources/Voice/Ashford_5_Tea_1 is line 0 of Ashford_5_Tea.</summary>
    public static AudioClip Recording(string dialogue, int line) => Resources.Load<AudioClip>($"Voice/{dialogue}_{line + 1}");

    // A line that stands out beside the others: its file name and how loud, 1 = as recorded.
    static readonly Dictionary<string, float> Louder = new Dictionary<string, float>();

    /// <summary>Says a recorded line. The one before stops. thought = he only thinks it, see ThoughtSound.</summary>
    public static void Say(AudioClip clip, bool thought = false)
    {
        if (instance == null || clip == null) return;
        float loud = Louder.TryGetValue(clip.name, out float own) ? own : 1f;
        instance.words = clip.length;
        if (thought) clip = ThoughtSound.Of(clip);
        var v = instance.spoken;
        v.volume = loud;
        v.fade = 0f;
        v.source.clip = clip;
        v.source.volume = loud;
        v.source.Play();
    }

    /// <summary>Whoever is speaking stops.</summary>
    public static void Hush()
    {
        if (instance != null && instance.spoken.source.isPlaying && instance.spoken.fade <= 0f) instance.spoken.fade = FadeTime;
    }

    /// <summary>The recording stops in the middle of the word, and goes on from there.</summary>
    public static void HoldVoice(bool on)
    {
        if (instance == null) return;
        if (on) instance.spoken.source.Pause(); else instance.spoken.source.UnPause();
    }

    /// <summary>Somebody is speaking. The echo after a thought no longer counts.</summary>
    public static bool Speaking => instance != null && instance.spoken.source.isPlaying && instance.spoken.source.time < instance.words;

    void PlayNow(Sound sound, float volume)
    {
        int id = (int)sound;
        AudioClip[] takes = clips[id];
        float now = Time.unscaledTime;
        if (takes.Length == 0 || now - lastAt[id] < Gap) return;
        lastAt[id] = now;

        if (sound == Sound.WindowOpen) Stop(Sound.WindowClose); // from one window to the next

        int take = UnityEngine.Random.Range(0, takes.Length);
        if (takes.Length > 1 && take == lastTake[id]) take = (take + 1) % takes.Length;
        lastTake[id] = take;

        Voice v = FreeVoice();
        v.sound = sound;
        v.started = now;
        v.volume = volume;
        v.fade = 0f;
        v.source.clip = takes[take];
        v.source.volume = volume * loud;
        v.source.pitch = Varied.Contains(sound) ? UnityEngine.Random.Range(1f - Vary, 1f + Vary) : 1f;
        v.source.Play();
    }

    // A silent one, else the oldest. Nothing may cut off the level up.
    Voice FreeVoice()
    {
        Voice oldest = null;
        foreach (var v in voices)
        {
            if (!v.source.isPlaying) return v;
            if (v.sound != Sound.LevelUp && (oldest == null || v.started < oldest.started)) oldest = v;
        }
        return oldest ?? voices[0];
    }

    void Update()
    {
        bool changes = loud != loudGoal;
        loud = Mathf.MoveTowards(loud, loudGoal, Time.unscaledDeltaTime * (1f - QuietShare) / QuietTime);
        foreach (var v in voices)
        {
            if (changes && v.fade <= 0f) v.source.volume = v.volume * loud;
            Fade(v, loud);
        }
        Fade(spoken, 1f);
        if (!air.isPlaying) return;
        airShare = Mathf.MoveTowards(airShare, airGoal, Time.unscaledDeltaTime / airSeconds);
        air.volume = airShare * loud;
        if (airShare <= 0f && airGoal <= 0f) air.Stop();
    }

    static void Fade(Voice v, float loud)
    {
        if (v.fade <= 0f) return;
        v.fade -= Time.unscaledDeltaTime;
        if (v.fade <= 0f) v.source.Stop();
        else v.source.volume = v.volume * loud * v.fade / FadeTime;
    }
}
