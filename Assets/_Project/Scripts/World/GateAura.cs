using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// A portal that stands open, and what it does to the place around it: it dims the paving, breathes cold light that runs
/// through the joints into the gate, mist, motes that are pulled in and stones that float. One breath is two turns of the portal.
/// The numbers come from Tools/Redesign/Portals/aura/BRIEF.md. Lengths are tiles from the foot, which is this object's place.
/// On Low graphics only the portal and the dimmed paving stay. It rests while it is off the screen.
/// </summary>
public class GateAura : MonoBehaviour
{
    [Serializable] public struct Stone { public Vector2 at; public float height, phase; public SpriteRenderer body, shadow; }
    [Serializable] public struct Watcher { public SpriteRenderer body, rim; }

    [Tooltip("Empty = in a dungeon, where it is always dark.")]
    public Town town;
    public SpriteRenderer portal, dim, lightRings, mist;
    public SpriteRenderer[] joints;  // near, middle, far
    public Sprite[] idle, lightCells, mistCells;
    public SpriteRenderer[] motes;
    public Stone[] stones;
    public Watcher[] watchers;       // the guards beside it
    public Light2D coldLight;        // on people only
    public Light2D lamp;             // the nearest lamp goes down while the gate breathes out
    public SpriteRenderer lampGlass;
    public GameObject moving;        // everything that is off on Low graphics
    [Header("Strengths")]
    [Range(0f, 1f)] public float dimBy = 0.6f, lightBy = 0.5f, mistBy = 0.62f, lampLeft = 0.35f;
    public Color cold = new Color32(176, 214, 232, 255), jointColor = new Color32(150, 205, 228, 255);
    public Color dayMist = new Color32(196, 210, 220, 255), nightMist = new Color32(118, 136, 158, 255);

    const int Breath = 96; const float Frame = 0.07f, Pixel = 1f / 24f, Swallowed = 1.24f, Reach = 6f;
    const string Under = "FrontObjects", Standing = "Players";
    const int MoteOrder = 9;

    struct Mote { public float angle, far, phase; }
    Mote[] flights;
    float lampFull;

    /// <summary>0 = breathed in, 1 = out: a quick swell, a short hold, then slowly down.</summary>
    static float Breathe(float frame)
    {
        float t = Mathf.Repeat(frame, Breath) / Breath;
        return t < 0.38f ? 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t / 0.38f) : t < 0.48f ? 1f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (t - 0.48f) / 0.52f);
    }

    void Awake()
    {
        var random = new System.Random(9);
        flights = new Mote[motes.Length];
        for (int i = 0; i < flights.Length; i++)
            flights[i] = new Mote { angle = (float)random.NextDouble() * Mathf.PI * 2f, far = Mathf.Lerp(1.7f, 3.3f, (float)random.NextDouble()), phase = i * 0.618f % 1f };
        if (lamp != null) lampFull = town.FullOf(lamp);
    }

    void LateUpdate()
    {
        var lens = Camera.main;
        if (lens == null) return;
        Vector2 away = lens.transform.position - transform.position;
        bool seen = Mathf.Abs(away.x) < lens.orthographicSize * lens.aspect + Reach && Mathf.Abs(away.y) < lens.orthographicSize + Reach;
        bool high = GameSettings.HighGraphics;
        float dark = town != null ? town.Dark : 1f;
        if (moving.activeSelf != (seen && high)) moving.SetActive(seen && high);
        if (!seen) return;

        float f = Time.time / Frame, b = high ? Breathe(f) : 0.5f;
        portal.sprite = idle[(int)f % idle.Length];
        dim.color = new Color(1f, 1f, 1f, dimBy * Mathf.Lerp(1f, 0.72f, dark));
        Lamp(b);

        // The guards: darker near the gate, with a cold edge on the side that faces it.
        foreach (var w in watchers)
        {
            Vector2 d = w.body.transform.position - transform.position;
            d.y = (d.y - 0.4375f) / 0.8f; // from foot to foot
            float near = Mathf.Max(0f, 1f - d.magnitude / 4f);
            float shade = 1f - dimBy * Mathf.Lerp(0.42f, 0.3f, dark) * Mathf.Min(1f, near * 2f);
            w.body.color = new Color(shade, shade, shade);
            w.rim.enabled = high;
            w.rim.color = Faded(cold, 0.62f * Mathf.Min(1f, lightBy * (0.5f + 0.5f * b) * near * 3.2f));
        }
        if (!high) return;

        lightRings.sprite = lightCells[Mathf.RoundToInt(4f * b)];
        lightRings.color = Faded(cold, lightBy * (0.55f + 0.45f * b) * Mathf.Lerp(0.9f, 1f, dark));
        for (int i = 0; i < joints.Length; i++) joints[i].color = Faded(jointColor, 0.25f + 0.75f * Breathe(f + i * 7));
        mist.sprite = mistCells[(int)(f / 2f) % mistCells.Length];
        mist.color = Faded(Color.Lerp(dayMist, nightMist, dark), mistBy);
        coldLight.intensity = lightBy * (0.5f + 0.5f * b);
        Motes(f);
        Stones(f, dark);
    }

    static Color Faded(Color c, float a) { c.a = a; return c; }

    void Lamp(float b)
    {
        if (lamp == null) return;
        float left = Mathf.Round((1f - (1f - lampLeft) * (1f - 0.55f * b)) * 8f) / 8f;
        lamp.intensity = lampFull * left * town.Lit;
        lampGlass.color = Faded(Color.white, left * town.Lit);
    }

    // They hang almost still, then the gate pulls them in fast. On the last part of the way they fly in front of it.
    void Motes(float f)
    {
        Vector3 foot = transform.position;
        for (int i = 0; i < motes.Length; i++)
        {
            var m = flights[i];
            float t = Mathf.Repeat(f / Breath + m.phase, 1f), e = Mathf.Pow(t, 2.4f), turn = m.angle + 0.9f * e, far = m.far * (1f - e);
            var at = new Vector2(Mathf.Cos(turn) * far, Mathf.Sin(turn) * far * 0.66f + Swallowed * e + 10f * Pixel * Mathf.Sin(Mathf.PI * t));
            bool late = t > 0.72f;
            Put(motes[i].transform, foot + Whole(at), late ? foot.y - 0.005f : (float?)null);
            motes[i].sortingLayerName = late ? Standing : Under;
            motes[i].sortingOrder = late ? 0 : MoteOrder;
            var c = motes[i].color;
            c.a = Mathf.Min(1f, t * 5f, (1f - t) * 9f);
            motes[i].color = c;
        }
    }

    void Stones(float f, float dark)
    {
        Vector3 foot = transform.position;
        float b = Breathe(f - 6f);
        foreach (var s in stones)
        {
            float up = s.height * (0.72f + 0.42f * b) + 1.4f * Pixel * Mathf.Sin(2f * Mathf.PI * (f / Breath + s.phase));
            Put(s.body.transform, foot + Whole(s.at + Vector2.up * up), foot.y + (s.at.y < 0f ? s.at.y : 0.01f));
            s.body.color = Color.Lerp(new Color(0.9f, 0.95f, 1f), new Color(0.62f, 0.68f, 0.9f), dark);
        }
    }

    static Vector3 Whole(Vector2 v) => new Vector3(Mathf.Round(v.x / Pixel) * Pixel, Mathf.Round(v.y / Pixel) * Pixel);

    // Drawn from top to bottom by y + z: standsAt = where on the ground it belongs.
    static void Put(Transform t, Vector3 at, float? standsAt)
    {
        at.z = standsAt.HasValue ? standsAt.Value - at.y : 0f;
        t.position = at;
    }
}
