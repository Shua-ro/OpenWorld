using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The music: which track belongs where, the fades between them and when it keeps quiet. The files are Resources/Music/[slot].ogg,
/// all equally loud; the player's volume is <see cref="GameSettings.MusicVolume"/>. Nothing has to call it: it looks each frame
/// where the hero is. Only story scenes tell it to be silent (<see cref="Silence"/>).
/// It makes itself when the game starts and stays through every scene.
/// </summary>
public class Music : MonoBehaviour
{
    public enum Slot { None, Road, AshfordDay, AshfordNight, Inside, Dungeon, Boss }

    const float Base = 0.5f;                                  // under the sounds
    const float PlaceFade = 2f, NightFade = 4f, BossIn = 0.5f, BossOut = 3f;
    const float AfterBoss = 6f;                               // BossDie is heard alone
    const float DeadFade = 0.5f, TalkShare = 0.5f, TalkTime = 0.5f;
    const float ResumeFor = 180f;                             // back within this: the track goes on where it was
    const float RestLeast = 20f, RestMost = 40f;              // silence before it starts again
    const float Overlap = 3f;                                 // the boss track has no silence: its end lies over its start

    class Deck
    {
        public AudioSource source;
        public Slot slot;
        public float gain, speed, restUntil; // restUntil: 0 = not resting
        public int plays;
        public bool heard;
    }

    struct Left { public float time, rest, at; public int plays; }

    static Music instance;

    readonly Dictionary<Slot, AudioClip> clips = new();
    readonly Dictionary<Slot, Left> left = new();
    Deck now, old;
    float hush = 1f, backSeconds = PlaceFade, talk = 1f, holdUntil;
    Object silencedBy; // a story scene; gone with its zone, so a scene broken off can't leave the game mute
    float silenceSeconds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        var go = new GameObject("Music");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Music>();
    }

    /// <summary>The track wanted at the moment. For tests.</summary>
    public static Slot Playing => instance != null ? instance.now.slot : Slot.None;

    /// <summary>The music fades away and stays away until <see cref="Return"/>, or until <paramref name="scene"/> is destroyed.</summary>
    public static void Silence(Object scene, float seconds)
    {
        if (instance == null) return;
        instance.silencedBy = scene;
        instance.silenceSeconds = Mathf.Max(seconds, 0.01f);
        instance.backSeconds = PlaceFade; // for a scene that never says Return
    }

    public static void Return(float seconds)
    {
        if (instance == null) return;
        instance.silencedBy = null;
        instance.backSeconds = Mathf.Max(seconds, 0.01f);
    }

    void Awake()
    {
        for (var slot = Slot.Road; slot <= Slot.Boss; slot++)
        {
            var clip = Resources.Load<AudioClip>("Music/" + slot);
            if (clip == null) Debug.LogWarning($"[Music] No file for {slot} in Resources/Music.");
            else clips[slot] = clip;
        }
        now = NewDeck();
        old = NewDeck();
    }

    Deck NewDeck()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.priority = 0; // sixteen sounds at once must not push it out
        source.ignoreListenerVolume = true; // the listener's volume is the Sound setting
        source.volume = 0f;
        return new Deck { source = source };
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f), time = Time.unscaledTime;

        // Silent: a video with its own sound, the death screen, a story scene.
        bool dying = RespawnManager.IsDying, cut = dying || Prologue.Playing, silent = cut || silencedBy != null;
        if (cut) backSeconds = PlaceFade;
        float seconds = cut ? DeadFade : silent ? silenceSeconds : now.slot == Slot.Boss ? BossIn : backSeconds;
        hush = Mathf.MoveTowards(hush, silent ? 0f : 1f, dt / seconds);

        // The boss track starts at its beginning again after a death.
        if (dying && hush <= 0f && (now.slot == Slot.Boss || old.slot == Slot.Boss)) { Stop(now); Stop(old); }

        Slot want = Wanted();
        if (!clips.ContainsKey(want)) want = Slot.None;
        if (want != now.slot) Change(want, time);

        var playing = now;
        if (playing.slot != Slot.None) KeepGoing(playing, time);

        bool talking = DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen;
        talk = Mathf.MoveTowards(talk, talking ? TalkShare : 1f, dt * (1f - TalkShare) / TalkTime);

        float volume = Base * GameSettings.MusicLoudness * Sfx.Loud * talk * hush;
        Set(now, 1f, volume, dt);
        Set(old, 0f, volume, dt);
    }

    Slot Wanted()
    {
        if (RespawnManager.IsDying) return now.slot; // chosen again when he is back
        if (BossRoom.Fight != null) return Slot.Boss;
        if (GameMenu.AtTitle) { holdUntil = 0f; return Slot.Road; }
        if (Time.unscaledTime < holdUntil) return Slot.None;
        switch (Zones.Current)
        {
            case "WorldMap": return Slot.Road;
            case "Village":
            case "AshfordGate":
            case "AshfordRide": return DayClock.Dark < 0.5f ? Slot.AshfordDay : Slot.AshfordNight;
            case "EldaShop":
            case "ArmourShop":
            case "Inn":
            case "InnUpstairs":
            case "GuildHall": return Slot.Inside;
            case "DGrade":
            case "ERankGate": return Slot.Dungeon;
            case null: return now.slot; // between two zones
            default: return Slot.None;
        }
    }

    void Change(Slot want, float time)
    {
        Slot from = now.slot;
        float seconds = PlaceFade;
        if (want == Slot.Boss) seconds = BossIn;
        else if (from == Slot.Boss && !GameMenu.AtTitle)
        {
            seconds = BossOut;
            holdUntil = time + AfterBoss;
            want = Slot.None;
        }
        else if (from == Slot.AshfordDay && want == Slot.AshfordNight || from == Slot.AshfordNight && want == Slot.AshfordDay) seconds = NightFade;

        Remember(now, time);
        (now, old) = (old, now);
        old.speed = 1f / seconds;
        now.speed = 1f / seconds;
        if (now.slot == want) return; // turned round in the middle of a fade
        Stop(now);
        PlayOn(now, want, time);
    }

    void Remember(Deck deck, float time)
    {
        if (deck.slot == Slot.None || deck.slot == Slot.Boss) return;
        left[deck.slot] = new Left
        {
            time = deck.source.time, plays = deck.plays, at = time,
            rest = deck.restUntil > 0f ? Mathf.Max(deck.restUntil - time, 0.01f) : 0f,
        };
    }

    void PlayOn(Deck deck, Slot slot, float time)
    {
        if (!clips.TryGetValue(slot, out var clip)) return;
        deck.slot = slot;
        deck.source.clip = clip;
        bool back = left.TryGetValue(slot, out var was) && time - was.at < ResumeFor;
        deck.plays = back ? was.plays : 0;
        if (back && was.rest > 0f) { deck.restUntil = time + was.rest; return; }
        deck.source.Play();
        if (back && was.time < clip.length - 1f) deck.source.time = was.time;
    }

    static void Stop(Deck deck)
    {
        deck.source.Stop();
        deck.slot = Slot.None;
        deck.gain = deck.restUntil = 0f;
        deck.plays = 0;
        deck.heard = false;
    }

    // The end of a track: these pieces stop, so a pause and from the top.
    void KeepGoing(Deck deck, float time)
    {
        var source = deck.source;
        if (deck.restUntil > 0f)
        {
            if (time < deck.restUntil) return;
            deck.restUntil = 0f;
            deck.plays = 0;
            deck.heard = false;
            source.time = 0f;
            source.Play();
            return;
        }
        if (source.isPlaying)
        {
            deck.heard |= source.time > 0.5f;
            if (deck.slot == Slot.Boss && source.time >= source.clip.length - Overlap)
            {
                (now, old) = (old, now);
                old.speed = now.speed = 1f / Overlap;
                Stop(now);
                PlayOn(now, Slot.Boss, time);
            }
            return;
        }
        if (!deck.heard) return; // still loading
        deck.heard = false;
        deck.plays++;
        // The one indoors is short and made to go round: twice before its pause.
        if (deck.slot == Slot.Boss || deck.slot == Slot.Inside && deck.plays < 2) source.Play();
        else deck.restUntil = time + Random.Range(RestLeast, RestMost);
    }

    static void Set(Deck deck, float goal, float volume, float dt)
    {
        if (deck.slot == Slot.None) return;
        deck.gain = Mathf.MoveTowards(deck.gain, goal, deck.speed * dt);
        deck.source.volume = deck.gain * volume;
        if (goal <= 0f && deck.gain <= 0f) Stop(deck);
    }
}
