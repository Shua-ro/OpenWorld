using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The loud part of a boss fight: drops that fly and fall, sparks, flashes of light and ghosts behind a leap.
/// Lies under everything the fight makes, so it goes with it. The camera's shake is in CameraFollow.
/// </summary>
public class BossFx : MonoBehaviour
{
    public static readonly Color32[] Acid = { new(92, 188, 148, 255), new(150, 220, 70, 255), new(47, 140, 120, 255), new(210, 255, 110, 255) };
    public static readonly Color32[] Stone = { new(92, 104, 130, 255), new(60, 68, 92, 255), new(128, 140, 164, 255), new(40, 44, 64, 255) };
    public static readonly Color32[] Embers = { new(255, 90, 40, 255), new(255, 170, 70, 255), new(255, 230, 150, 255), new(200, 40, 30, 255) };

    const float Fall = 17f, Pixel = 1f / 32f;

    class Light { public Light2D lamp; public float age, time, strength; }
    class Ghost { public SpriteRenderer picture; public float age, time; public Color color; }

    class Show { public SpriteRenderer picture; public Sprite[] frames; public float age, time; }

    ParticleSystem drops, sparks;
    readonly List<Show> shows = new();
    readonly List<Light> lights = new();
    readonly List<Ghost> ghosts = new();

    public static BossFx Make(Transform parent, Material plain, Material glow)
    {
        var fx = new GameObject("Effects").AddComponent<BossFx>();
        fx.transform.SetParent(parent, false);
        fx.transform.position = Vector3.zero;
        fx.drops = fx.System("Drops", plain, 130, Fall);
        fx.sparks = fx.System("Sparks", glow, 131, 0f);
        return fx;
    }

    ParticleSystem System(string name, Material look, int order, float fall)
    {
        var go = new GameObject(name);
        go.SetActive(false); // or it starts with the usual cone
        go.transform.SetParent(transform, false);
        var system = go.AddComponent<ParticleSystem>();
        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1500;
        main.gravityModifier = 0f;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var force = system.forceOverLifetime;
        force.enabled = fall > 0f;
        force.space = ParticleSystemSimulationSpace.World;
        force.y = -fall;
        var picture = go.GetComponent<ParticleSystemRenderer>();
        picture.sharedMaterial = look;
        picture.sortingLayerName = "Players";
        picture.sortingOrder = order;
        go.SetActive(true);
        return system;
    }

    /// <summary>Drops jump off the floor and land again. spread = how far, up = how high, in tiles.</summary>
    public void Burst(Vector2 at, int count, Vector2 spread, float up, Color32[] colors, Vector2 area = default)
    {
        for (int i = 0; i < count; i++)
        {
            float rise = Mathf.Sqrt(2f * Fall * up * Random.Range(0.25f, 1f)), air = 2f * rise / Fall;
            Vector2 way = Random.insideUnitCircle;
            var p = new ParticleSystem.EmitParams
            {
                position = at + Vector2.Scale(Random.insideUnitCircle, area),
                velocity = new Vector3(way.x * spread.x / air, way.y * spread.y / air + rise),
                startLifetime = air,
                startSize = Random.Range(2, 6) * Pixel,
                startColor = colors[Random.Range(0, colors.Length)],
            };
            drops.Emit(p, 1);
        }
    }

    /// <summary>Glowing bits that fly outwards and go out.</summary>
    public void Sparks(Vector2 at, int count, float speed, float seconds, Color32[] colors)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            Spark(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * (speed * Random.Range(0.4f, 1f)), seconds * Random.Range(0.5f, 1f), colors);
        }
    }

    /// <summary>A bit of the room that is sucked in.</summary>
    public void Sucked(Vector2 from, Vector2 mouth, float speed, Color32[] colors) => Spark(from, (mouth - from).normalized * speed, (mouth - from).magnitude / speed, colors);

    void Spark(Vector2 at, Vector2 velocity, float seconds, Color32[] colors)
    {
        sparks.Emit(new ParticleSystem.EmitParams
        {
            position = at,
            velocity = velocity,
            startLifetime = seconds,
            startSize = Random.Range(2, 5) * Pixel,
            startColor = colors[Random.Range(0, colors.Length)],
        }, 1);
    }

    public void Flash(Vector2 at, Color color, float radius, float strength, float seconds)
    {
        var lamp = new GameObject("Flash").AddComponent<Light2D>();
        lamp.transform.SetParent(transform, false);
        lamp.transform.position = at;
        lamp.lightType = Light2D.LightType.Point;
        lamp.color = color;
        lamp.intensity = strength;
        lamp.pointLightInnerRadius = radius * 0.15f;
        lamp.pointLightOuterRadius = radius;
        lamp.falloffIntensity = 0.6f;
        lamp.targetSortingLayers = global::System.Array.ConvertAll(SortingLayer.layers, l => l.id);
        lights.Add(new Light { lamp = lamp, time = seconds, strength = strength });
    }

    /// <summary>Plays the pictures once, standing on that spot.</summary>
    public void Play(Sprite[] frames, Vector2 at, float seconds, int order)
    {
        var picture = new GameObject("Show").AddComponent<SpriteRenderer>();
        picture.transform.SetParent(transform, false);
        picture.transform.position = at;
        picture.sharedMaterial = drops.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        picture.sprite = frames[0];
        picture.flipX = Random.value < 0.5f;
        picture.sortingLayerName = "Players";
        picture.sortingOrder = order;
        shows.Add(new Show { picture = picture, frames = frames, time = seconds });
    }

    /// <summary>A copy of the picture stays behind and fades.</summary>
    public void Leave(SpriteRenderer of, Material look, Color color, float seconds)
    {
        var copy = new GameObject("Ghost").AddComponent<SpriteRenderer>();
        copy.transform.SetParent(transform, false);
        copy.transform.SetPositionAndRotation(of.transform.position, of.transform.rotation);
        copy.transform.localScale = of.transform.lossyScale;
        copy.sprite = of.sprite;
        copy.flipX = of.flipX;
        copy.sharedMaterial = look;
        copy.color = color;
        copy.sortingLayerName = "Players";
        copy.sortingOrder = -1;
        ghosts.Add(new Ghost { picture = copy, time = seconds, color = color });
    }

    void Update()
    {
        for (int i = shows.Count - 1; i >= 0; i--)
        {
            Show s = shows[i];
            s.age += Time.deltaTime;
            if (s.age < s.time) { s.picture.sprite = s.frames[(int)(s.age / s.time * s.frames.Length)]; continue; }
            Destroy(s.picture.gameObject);
            shows.RemoveAt(i);
        }
        for (int i = lights.Count - 1; i >= 0; i--)
        {
            Light l = lights[i];
            l.age += Time.deltaTime;
            float left = 1f - l.age / l.time;
            if (left > 0f) { l.lamp.intensity = l.strength * left * left; continue; }
            Destroy(l.lamp.gameObject);
            lights.RemoveAt(i);
        }
        for (int i = ghosts.Count - 1; i >= 0; i--)
        {
            Ghost g = ghosts[i];
            g.age += Time.deltaTime;
            float left = 1f - g.age / g.time;
            if (left > 0f) { g.picture.color = new Color(g.color.r, g.color.g, g.color.b, g.color.a * left); continue; }
            Destroy(g.picture.gameObject);
            ghosts.RemoveAt(i);
        }
    }
}
