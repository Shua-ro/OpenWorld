using UnityEngine;

/// <summary>
/// Makes a recorded line sound like a thought: a little softer in the high notes, with the short, quiet echo of a small room.
/// The file stays as it is. The effect is worked into a copy of the sound, not done with audio filters: a filter would change every
/// sound beside it, and its echo would be cut off when the recording ends. All numbers to tune are here.
/// </summary>
public static class ThoughtSound
{
    const float Soft = 4500f; // Hz: above this it gets quieter. Lower = duller
    // The echoes: seconds after the words, and how loud beside them.
    static readonly (float after, float loud)[] Echo = { (0.055f, 0.20f), (0.105f, 0.14f), (0.165f, 0.09f), (0.24f, 0.05f) };
    const float Tail = 0.35f; // seconds for the echo to ring out
    const float Highest = 0.98f;

    static AudioClip source, made; // only the last one is kept

    /// <summary>The same line as a thought, as loud as the recording. The recording itself if it can't be read.</summary>
    public static AudioClip Of(AudioClip clip)
    {
        if (clip == source && made != null) return made;
        clip.LoadAudioData();
        int channels = clip.channels, rate = clip.frequency, length = clip.samples * channels;
        var dry = new float[length];
        if (clip.loadState != AudioDataLoadState.Loaded || !clip.GetData(dry, 0))
        {
            Debug.LogWarning($"[Sfx] {clip.name} can't be read, so it is said without the sound of a thought.");
            return clip;
        }

        var wet = new float[length + (int)(Tail * rate) * channels];
        float part = 1f - Mathf.Exp(-2f * Mathf.PI * Soft / rate);
        for (int c = 0; c < channels; c++)
        {
            float once = 0f, twice = 0f;
            for (int i = c; i < length; i += channels)
            {
                once += part * (dry[i] - once);
                twice += part * (once - twice);
                wet[i] = twice;
            }
        }
        var soft = new float[length];
        System.Array.Copy(wet, soft, length);
        foreach (var (after, loud) in Echo)
        {
            int late = (int)(after * rate) * channels;
            for (int i = 0; i < length && i + late < wet.Length; i++) wet[i + late] += soft[i] * loud;
        }

        double before = 0, now = 0;
        float top = 0.0001f;
        for (int i = 0; i < length; i++) { before += dry[i] * dry[i]; now += wet[i] * wet[i]; }
        foreach (float s in wet) top = Mathf.Max(top, Mathf.Abs(s));
        float gain = now > 0 ? Mathf.Min((float)System.Math.Sqrt(before / now), Highest / top) : 1f;
        for (int i = 0; i < wet.Length; i++) wet[i] *= gain;

        if (made != null) Object.Destroy(made);
        made = AudioClip.Create(clip.name + "_thought", wet.Length / channels, channels, rate, false);
        made.SetData(wet, 0);
        source = clip;
        return made;
    }
}
