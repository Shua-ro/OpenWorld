using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The flying cut of Crescent Wave. Goes through enemies, each is hit once; a wall or its reach shatters it.</summary>
public class SlashWave : MonoBehaviour
{
    const float Speed = 12f, Reach = 7.5f; // tiles
    const float Wide = 0.95f; // half of its width, in tiles
    const int Flying = 4;     // pictures; the rest is it shattering

    static readonly Color32[] Bits = { new(104, 214, 240, 255), new(220, 250, 255, 255), new(40, 110, 220, 255) };

    readonly HashSet<Health> hit = new HashSet<Health>();
    SpriteRenderer picture;
    Vector2 way, feet; // feet: from the middle of the hero to where he stands. Walls are met there, or it breaks on the wall above his head
    float gone, age;
    bool blocked; // he stands at a wall: it breaks there at once
    BossFx fx;
    Action<Health> onHit;

    public static void Launch(Vector2 from, Vector2 way, Vector2 feet, BossFx fx, Action<Health> onHit)
    {
        var wave = new GameObject("SlashWave").AddComponent<SlashWave>();
        wave.transform.position = from;
        wave.way = way.normalized;
        wave.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        wave.feet = feet;
        wave.fx = fx;
        wave.onHit = onHit;
        // It starts a little before him: never inside or behind a wall.
        Vector2 hero = Player.Instance != null ? (Vector2)Player.Instance.transform.position : from;
        float ahead = Vector2.Distance(hero, from), room = RoomAhead(hero + feet, wave.way, ahead);
        if (room < ahead)
        {
            wave.blocked = true;
            wave.transform.position = hero + wave.way * room;
        }
        wave.picture = wave.gameObject.AddComponent<SpriteRenderer>();
        wave.picture.sharedMaterial = SkillShow.Look;
        wave.picture.sortingLayerName = "Players";
        wave.picture.sortingOrder = 140;
        wave.picture.sprite = SkillShow.Frames("Wave")[0];
    }

    // How far it can fly from there before a wall, at most that far.
    static float RoomAhead(Vector2 from, Vector2 way, float far)
    {
        foreach (var found in Physics2D.CircleCastAll(from, 0.1f, way, far))
        {
            Collider2D c = found.collider;
            if (c.isTrigger || c.CompareTag("Enemy") || c.GetComponentInParent<Health>() != null) continue;
            far = Mathf.Min(far, found.distance);
        }
        return far;
    }

    void Update()
    {
        if (RespawnManager.IsDying) { Destroy(gameObject); return; } // or it flies on after he is back, into a new boss
        if (Time.deltaTime <= 0f) return;
        age += Time.deltaTime;
        picture.sprite = SkillShow.Frames("Wave")[(int)(age / 0.05f) % Flying];
        // It snaps out to its full size.
        float size = Mathf.Lerp(0.5f, 1f, age / 0.08f);
        transform.localScale = new Vector3(size, size, 1f);

        Vector2 at = transform.position;
        float wanted = blocked ? 0f : Mathf.Min(Speed * Time.deltaTime, Reach - gone);
        float step = blocked ? 0f : RoomAhead(at + feet, way, wanted);
        bool wall = blocked || step < wanted;
        foreach (var found in Physics2D.CircleCastAll(at, Wide, way, step))
        {
            Health enemy = PlayerSkills.EnemyBody(found.collider);
            if (enemy != null && hit.Add(enemy)) onHit(enemy);
        }

        gone += step;
        at += way * step;
        transform.position = at;
        if (fx != null && UnityEngine.Random.value < Time.deltaTime * 60f)
            fx.Sparks(at - way * 0.4f + Vector2.Perpendicular(way) * UnityEngine.Random.Range(-Wide, Wide), 1, 1.2f, 0.4f, Bits);

        if (!wall && gone < Reach - 0.01f) return;
        SkillShow.Play("Wave", at, way, 1f, 0.18f, Flying);
        if (fx != null) fx.Sparks(at, wall ? 18 : 8, 6f, 0.35f, Bits);
        if (wall) Sfx.Play(Sound.StoneCut, 0.6f);
        Destroy(gameObject);
    }
}
