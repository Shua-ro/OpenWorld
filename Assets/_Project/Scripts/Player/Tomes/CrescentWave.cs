using UnityEngine;

/// <summary>A swing that sends out a flying cut (SlashWave).</summary>
public class CrescentWave : Tome
{
    const float Damage = 1.8f;

    public CrescentWave()
    {
        item = "TomeCrescentWave"; label = "Crescent Wave"; cooldown = 5f; color = new Color32(104, 214, 240, 255);
        words = "A flying cut that goes through\nenemies: 1.8x a normal swing";
    }

    public override bool Press() => hero.Movement.SwingSkill(Wave);

    void Wave(Vector2 aim)
    {
        hero.Used(this);
        hero.Fx.Flash(hero.Middle + aim, color, 4f, 1.8f, 0.2f);
        CameraFollow.Shake(0.06f, 0.12f);
        Sfx.Play(Sound.Steel);
        SlashWave.Launch(hero.Middle + aim * 0.6f, aim, hero.Feet, hero.Fx, enemy => hero.Strike(enemy, Damage, 2f, 1f));
    }
}
