using UnityEngine;

/// <summary>The Splitter: big and slow, and when it dies two small slimes burst out of it.</summary>
public class SlimeSplit : SlimeMoves
{
    public GameObject small;
    [Tooltip("Tiles left and right of it where the small ones come out.")]
    public float apart = 0.5f;

    const float Safe = 0.35f; // or the swing that killed it kills them too

    protected override void Awake()
    {
        base.Awake();
        health.Died += Split;
    }

    protected override void OnDestroy()
    {
        health.Died -= Split;
        base.OnDestroy();
    }

    void Split(Health _)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            Vector2 off = Vector2.right * (side * apart);
            if (!SkeletonFight.Free(Feet, Feet + off)) off = Vector2.zero;
            var one = Instantiate(small, transform.position + (Vector3)off, Quaternion.identity, transform.parent);
            one.name = "small slime"; // the death screen shows it
            one.GetComponent<Health>().MakeInvulnerable(Safe);
            one.GetComponent<SlimeMoves>().Rest(Safe);
        }
        Sfx.Play(Sound.BossSplit, 0.5f);
        SlimeSplash.Show(Feet, new Vector2(2f, 1.2f), 20, Splash);
    }
}
