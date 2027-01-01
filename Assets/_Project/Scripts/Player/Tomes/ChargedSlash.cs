using UnityEngine;

/// <summary>Hold to charge, let go to cut. A dash cancels it for free, a hit does not.</summary>
public class ChargedSlash : Tome
{
    const float ChargeSeconds = 1f, WeakCharge = 1.3f, FullCharge = 4f, ChargeSlow = 0.45f, ChargeArc = 150f, Lunge = 1.1f;

    float charge = -1f; // seconds, below 0 = not charging
    bool full;
    float pulseAt;

    public ChargedSlash()
    {
        item = "TomeChargedSlash"; label = "Charged Slash"; cooldown = 6f; color = new Color32(250, 196, 84, 255);
        damage = FullCharge; damageWords = "Damage, full charge";
    }

    public override string Words(float power) => $"Hold to charge, let go to cut.\nFully charged: {FullCharge * power:0.##}x a normal swing";

    public override bool Running => charge >= 0f;

    public override bool Press()
    {
        charge = 0f;
        full = false;
        hero.Movement.SkillSpeed = ChargeSlow;
        return true;
    }

    public override void Tick(float dt)
    {
        if (!hero.Movement.CanUseSkill) { Stop(); return; } // he dashed
        charge += dt;
        Vector2 middle = hero.Middle;
        if (Random.value < dt * 40f)
            hero.Fx.Sucked(middle + Random.insideUnitCircle.normalized * 1.3f, middle, 4f, BossFx.Embers);
        if (charge < ChargeSeconds) return;
        if (full) // it hums until he lets go
        {
            if (Time.time < pulseAt) return;
            pulseAt = Time.time + 0.4f;
            hero.Ring.Play(color, 0.9f);
            CameraFollow.Shake(0.02f, 0.2f);
            return;
        }
        full = true;
        pulseAt = Time.time + 0.4f;
        hero.Ring.Play(color, 1.6f);
        hero.Fx.Flash(middle, color, 4f, 2f, 0.3f);
        hero.Fx.Sparks(middle, 16, 5f, 0.35f, BossFx.Embers);
        if (hero.TryGetComponent(out HitFeedback body)) body.Flash(color, solid: true);
        Sfx.Play(Sound.Steel);
    }

    public override void Release()
    {
        float share = Mathf.Clamp01(charge / ChargeSeconds);
        Stop();
        float power = Power; // the cut lands later
        hero.Movement.SwingSkill(aim => Cut(aim, share, power), share * Lunge);
    }

    public override void Stop()
    {
        if (!Running) return;
        charge = -1f;
        hero.Movement.SkillSpeed = 1f;
    }

    void Cut(Vector2 aim, float share, float power)
    {
        hero.Used(this);
        bool strong = share >= 1f;
        float size = Mathf.Lerp(0.9f, 1.9f, share);
        Vector2 front = hero.Middle + aim * (size * 0.95f);
        SkillShow.Play("Slash", front, aim, size, 0.32f);
        hero.Fx.Sparks(front, strong ? 34 : 10, strong ? 9f : 5f, 0.45f, BossFx.Embers);
        hero.Fx.Flash(front, color, 2f + 3.5f * share, 1f + 1.6f * share, 0.25f);
        if (strong) { Sfx.Play(Sound.Slam); CameraFollow.Shake(0.1f, 0.18f); }
        int hits = hero.HitAround(size * 1.5f, Mathf.Lerp(WeakCharge, FullCharge, share) * power, aim, ChargeArc / 2f, strong ? 4f : 1.5f, 1f + share);
        if (hits == 0 || !strong) return;
        CameraFollow.Shake(0.22f, 0.3f);
        if (PlayerStats.Instance != null) PlayerStats.Instance.Freeze(0.13f);
    }
}
