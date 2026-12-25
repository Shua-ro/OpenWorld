using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Uses the skill tomes in the hotbar: press the slot's number. All damage goes through PlayerSkills, so gear, crits
/// and the skill tree count. The cooldown starts when the skill really happens; a dash or a push before that cancels it for free.
/// Player adds this itself.
/// </summary>
public class SkillCaster : MonoBehaviour
{
    public static SkillCaster Instance { get; private set; }

    const float ChargeSeconds = 1f, WeakCharge = 1.3f, FullCharge = 4f, ChargeSlow = 0.45f, ChargeArc = 150f, Lunge = 1.1f;
    const float WaveDamage = 1.8f;
    const int WhirlHits = 4;
    const float WhirlDamage = 0.8f, WhirlTurn = 0.22f;
    const float WhirlReach = 1.8f, WhirlSize = 2f; // tiles, and how many times its picture

    static readonly Color32[] Leaves = { new(230, 255, 230, 255), new(140, 220, 150, 255), new(40, 140, 90, 255) };
    static readonly Color32 Refused = new Color32(220, 220, 225, 255);

    readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
    PlayerMovement movement;
    PlayerSkills skills;
    SkillRingVfx ring;
    BossFx fx;

    int heldSlot = -1;       // the key that charges
    float charge = -1f;      // seconds, below 0 = not charging
    bool full;
    int whirlLeft;
    float whirlNext, whirlSince, pulseAt;
    bool whirling;
    SpriteRenderer whirl;

    public bool Charging => charge >= 0f;
    public bool Whirling => whirling;

    void Awake()
    {
        Instance = this;
        movement = GetComponent<PlayerMovement>();
        skills = GetComponent<PlayerSkills>();
    }

    void OnDestroy() { EndWhirl(); if (Instance == this) Instance = null; }

    /// <summary>1 = just used, 0 = ready.</summary>
    public float CooldownShare(SkillTomes.Skill skill) => Mathf.Clamp01(SecondsLeft(skill) / skill.cooldown);
    public float SecondsLeft(SkillTomes.Skill skill) => readyAt.TryGetValue(skill.item, out float at) ? Mathf.Max(0f, at - Time.time) : 0f;

    void Update()
    {
        ring?.Tick(Time.deltaTime);
        if (RespawnManager.IsDying || StoryScene.Running || Zones.Travelling) { Stop(); return; }
        if (GamePause.IsPaused) return;

        if (HotbarManager.Instance != null && !StoryScene.HandsOff)
        {
            var slots = HotbarManager.Instance.Slots;
            for (int i = 0; i < slots.Count; i++)
                if (GameInput.HotbarSlotDown(i) && SkillTomes.Of(slots.GetItem(i)) is { } skill && Press(skill)) heldSlot = i;
        }
        if (Charging) Charge(Time.deltaTime);
        if (Charging && heldSlot >= 0 && !GameInput.HotbarSlotHeld(heldSlot)) Release();
        if (whirling) Whirl();
        movement.Spinning = Whirling;
    }

    /// <summary>The skill's key goes down. False if it can't be used now.</summary>
    public bool Press(SkillTomes.Skill skill)
    {
        if (Charging || Whirling) return false;
        if (!movement.HasWeapon) { Refuse("You need a sword"); return false; }
        if (SecondsLeft(skill) > 0f) { Refuse("Not ready"); return false; }
        if (!movement.CanUseSkill) return false;

        heldSlot = -1;
        if (skill == SkillTomes.ChargedSlash)
        {
            charge = 0f;
            full = false;
            movement.SkillSpeed = ChargeSlow;
            return true;
        }
        if (skill == SkillTomes.CrescentWave) return movement.SwingSkill(Wave);
        if (skill == SkillTomes.Whirlwind)
        {
            Used(skill);
            whirlLeft = WhirlHits;
            whirlNext = whirlSince = Time.time;
            whirling = true;
            return true;
        }
        return false;
    }

    void Used(SkillTomes.Skill skill)
    {
        readyAt[skill.item] = Time.time + skill.cooldown;
        skills.StartSkillHit();
    }

    // ------------------------------------------------------------ Charged Slash

    void Charge(float dt)
    {
        if (!movement.CanUseSkill) { StopCharge(); return; } // he dashed or was pushed
        charge += dt;
        Vector2 middle = Middle;
        if (Random.value < dt * 40f)
            Fx.Sucked(middle + Random.insideUnitCircle.normalized * 1.3f, middle, 4f, BossFx.Embers);
        if (charge < ChargeSeconds) return;
        if (full) // it hums until he lets go
        {
            if (Time.time < pulseAt) return;
            pulseAt = Time.time + 0.4f;
            Ring.Play(SkillTomes.ChargedSlash.color, 0.9f);
            CameraFollow.Shake(0.02f, 0.2f);
            return;
        }
        full = true;
        pulseAt = Time.time + 0.4f;
        Ring.Play(SkillTomes.ChargedSlash.color, 1.6f);
        Fx.Flash(middle, SkillTomes.ChargedSlash.color, 4f, 2f, 0.3f);
        Fx.Sparks(middle, 16, 5f, 0.35f, BossFx.Embers);
        if (TryGetComponent(out HitFeedback hero)) hero.Flash(SkillTomes.ChargedSlash.color, solid: true);
        Sfx.Play(Sound.Steel);
    }

    /// <summary>The key of a charged skill is let go.</summary>
    public void Release()
    {
        if (!Charging) return;
        float share = Mathf.Clamp01(charge / ChargeSeconds);
        StopCharge();
        movement.SwingSkill(aim => ChargedCut(aim, share), share * Lunge);
    }

    void StopCharge()
    {
        charge = -1f;
        movement.SkillSpeed = 1f;
    }

    void ChargedCut(Vector2 aim, float share)
    {
        var skill = SkillTomes.ChargedSlash;
        Used(skill);
        bool strong = share >= 1f;
        float size = Mathf.Lerp(0.9f, 1.9f, share);
        Vector2 front = Middle + aim * (size * 0.95f);
        SkillShow.Play("Slash", front, aim, size, 0.32f);
        Fx.Sparks(front, strong ? 34 : 10, strong ? 9f : 5f, 0.45f, BossFx.Embers);
        Fx.Flash(front, skill.color, 2f + 3.5f * share, 1f + 1.6f * share, 0.25f);
        if (strong) { Sfx.Play(Sound.Slam); CameraFollow.Shake(0.1f, 0.18f); }
        int hits = HitAround(size * 1.5f, Mathf.Lerp(WeakCharge, FullCharge, share), aim, ChargeArc / 2f, strong ? 4f : 1.5f, 1f + share);
        if (hits == 0 || !strong) return;
        CameraFollow.Shake(0.22f, 0.3f);
        if (PlayerStats.Instance != null) PlayerStats.Instance.Freeze(0.13f);
    }

    // ------------------------------------------------------------ Crescent Wave

    void Wave(Vector2 aim)
    {
        Used(SkillTomes.CrescentWave);
        Fx.Flash(Middle + aim, SkillTomes.CrescentWave.color, 4f, 1.8f, 0.2f);
        CameraFollow.Shake(0.06f, 0.12f);
        Sfx.Play(Sound.Steel);
        SlashWave.Launch(Middle + aim * 0.6f, aim, Feet, Fx, enemy => Strike(enemy, WaveDamage, 2f, 1f));
    }

    // ------------------------------------------------------------ Whirlwind

    void Whirl()
    {
        if (movement.IsPushed) { EndWhirl(); return; }
        if (whirl == null)
        {
            whirl = new GameObject("Whirlwind").AddComponent<SpriteRenderer>();
            whirl.sharedMaterial = SkillShow.Look;
            whirl.sortingLayerName = "Players";
            whirl.sortingOrder = 140;
        }
        float age = Time.time - whirlSince;
        whirl.sprite = SkillShow.Frames("Whirl")[(int)(age / 0.045f) % 4];
        whirl.transform.position = Middle;
        whirl.transform.rotation = Quaternion.Euler(0f, 0f, age * -720f);
        float size = WhirlSize * Mathf.Clamp01(0.6f + age / 0.1f * 0.4f);
        whirl.transform.localScale = new Vector3(size, size, 1f);
        if (Random.value < Time.deltaTime * 45f)
        {
            Vector2 edge = Random.insideUnitCircle.normalized * WhirlReach;
            Fx.Sparks(Middle + edge, 1, 2.5f, 0.35f, Leaves);
        }

        if (Time.time < whirlNext) return;
        if (whirlLeft == 0) { EndWhirl(); return; }
        whirlNext = Time.time + WhirlTurn;
        whirlLeft--;
        Sfx.Play(Sound.HeavySwing);
        skills.StartSkillHit();
        bool lastTurn = whirlLeft == 0; // throws them out
        if (HitAround(WhirlReach, WhirlDamage, Vector2.right, 180f, lastTurn ? 3.5f : 0.4f, 0.8f) > 0) CameraFollow.Shake(lastTurn ? 0.14f : 0.06f, 0.15f);
    }

    void EndWhirl()
    {
        whirling = false;
        whirlLeft = 0;
        if (whirl != null) Destroy(whirl.gameObject);
        whirl = null;
    }

    // ------------------------------------------------------------ shared

    Vector2 Middle => (Vector2)transform.position;
    Vector2 Feet => TryGetComponent(out Collider2D body) ? (Vector2)body.bounds.center - Middle : Vector2.zero;

    int HitAround(float reach, float times, Vector2 aim, float halfAngle, float push, float burst)
    {
        var hit = new HashSet<Health>();
        foreach (var c in Physics2D.OverlapCircleAll(Middle, reach))
        {
            Health enemy = PlayerSkills.EnemyBody(c);
            if (enemy == null) continue;
            // To the nearest point of the body, so a big enemy is hit by its edge.
            Vector2 to = c.ClosestPoint(Middle) - Middle;
            if (to.sqrMagnitude > 0.04f && Vector2.Angle(aim, to) > halfAngle) continue;
            if (hit.Add(enemy)) Strike(enemy, times, push, burst);
        }
        return hit.Count;
    }

    // burst: how big the star on the enemy is.
    void Strike(Health enemy, float times, float push, float burst)
    {
        Vector2 at = enemy.TryGetComponent(out Collider2D body) ? (Vector2)body.bounds.center : (Vector2)enemy.transform.position;
        if (enemy.TryGetComponent(out HitFeedback feel)) feel.PushNext(push);
        skills.SkillHit(enemy, times);
        SkillShow.Play("Spark", at, Random.insideUnitCircle, burst, 0.2f, order: 141);
    }

    /// <summary>Death, a story scene or another zone: drop whatever runs (not the cooldowns).</summary>
    public void Stop()
    {
        if (Charging) StopCharge();
        EndWhirl();
        movement.Spinning = false;
        ring?.Stop();
    }

    void Refuse(string why)
    {
        FloatingText.Show(transform.position + new Vector3(0f, 1.1f), why, Refused);
        Sfx.Play(Sound.Refused);
    }

    // Made on first use.
    SkillRingVfx Ring => ring ??= new SkillRingVfx(transform, GetComponent<SpriteRenderer>());

    // Lies in the zone, so it goes with it.
    BossFx Fx
    {
        get
        {
            if (fx != null) return fx;
            return fx = BossFx.Make(null, SkillShow.Look, SkillShow.Look);
        }
    }
}
