using UnityEngine;

/// <summary>He spins while he walks and hits all around. Being hit does not end it.</summary>
public class Whirlwind : Tome
{
    const int Hits = 4;
    const float Damage = 0.8f, Turn = 0.22f;
    const float Reach = 1.8f, Size = 2f; // tiles, and how many times its picture

    static readonly Color32[] Leaves = { new(230, 255, 230, 255), new(140, 220, 150, 255), new(40, 140, 90, 255) };

    bool running;
    int left;
    float next, since;
    SpriteRenderer picture;

    public Whirlwind()
    {
        item = "TomeWhirlwind"; label = "Whirlwind"; cooldown = 8f; color = new Color32(140, 220, 130, 255);
        damage = Damage; damageWords = "Damage, each hit";
    }

    public override string Words(float power) => $"Spin while walking. Hits all around\n{Hits} times, {Damage * power:0.##}x a normal swing each";

    public override bool Running => running;
    public override bool Spins => running;

    public override bool Press()
    {
        hero.Used(this);
        left = Hits;
        next = since = Time.time;
        return running = true;
    }

    public override void Tick(float dt)
    {
        if (picture == null)
        {
            picture = new GameObject("Whirlwind").AddComponent<SpriteRenderer>();
            picture.sharedMaterial = SkillShow.Look;
            picture.sortingLayerName = "Players";
            picture.sortingOrder = 140;
        }
        float age = Time.time - since;
        picture.sprite = SkillShow.Frames("Whirl")[(int)(age / 0.045f) % 4];
        picture.transform.position = hero.Middle;
        picture.transform.rotation = Quaternion.Euler(0f, 0f, age * -720f);
        float size = Size * Mathf.Clamp01(0.6f + age / 0.1f * 0.4f);
        picture.transform.localScale = new Vector3(size, size, 1f);
        if (Random.value < dt * 45f)
        {
            Vector2 edge = Random.insideUnitCircle.normalized * Reach;
            hero.Fx.Sparks(hero.Middle + edge, 1, 2.5f, 0.35f, Leaves);
        }

        if (Time.time < next) return;
        if (left == 0) { Stop(); return; }
        next = Time.time + Turn;
        left--;
        Sfx.Play(Sound.HeavySwing);
        hero.Skills.StartSkillHit();
        bool last = left == 0; // throws them out
        if (hero.HitAround(Reach, Damage * Power, Vector2.right, 180f, last ? 3.5f : 0.4f, 0.8f) > 0) CameraFollow.Shake(last ? 0.14f : 0.06f, 0.15f);
    }

    public override void Stop()
    {
        running = false;
        left = 0;
        if (picture != null) Object.Destroy(picture.gameObject);
        picture = null;
    }
}
