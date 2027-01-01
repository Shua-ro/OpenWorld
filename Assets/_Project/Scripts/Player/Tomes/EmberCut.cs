using UnityEngine;

/// <summary>What a basic attack tome changes about the sword swing. <see cref="SwordAttack"/> does it.</summary>
public class BasicCut
{
    public Element element;
    public float reach, halfAngle, times, slower;
    public Color32 color;
}

/// <summary>A basic attack tome: the swing is a wider arc of fire. It is a real swing, not a skill: he is pushed by hits and Third Strike counts.</summary>
public class EmberCut : Tome
{
    const float Reach = 1.5f, HalfAngle = 80f;

    public EmberCut()
    {
        item = "TomeEmberCut"; label = "Ember Cut"; cooldown = 0f; color = new Color32(238, 110, 32, 255);
        damage = 1f; element = Element.Fire; basic = true;
    }

    public override string Words(float power) => $"Your attack is a wide cut of fire,\n{power:0.##}x a normal swing";

    public override bool Press() => hero.Movement.CutSwing(new BasicCut
    {
        element = Element.Fire, reach = Reach, halfAngle = HalfAngle, times = Power, slower = Wait, color = color,
    });
}
