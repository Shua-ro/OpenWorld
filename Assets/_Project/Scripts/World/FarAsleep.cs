using UnityEngine;

/// <summary>
/// Switches the monsters of a big dungeon off while they are far from the hero, well outside the screen: hundreds of them cost too much.
/// They keep their place and life. Placed by DungeonBuilder.
/// </summary>
public class FarAsleep : MonoBehaviour
{
    public Enemy[] monsters = new Enemy[0];

    // From the hero, in tiles. The screen reaches 10 and 5.6. The wider pair: so nobody flickers at the border.
    static readonly Vector2 Wake = new Vector2(17f, 13f), Sleep = new Vector2(20f, 16f);
    const float Every = 0.2f;

    float next;

    void Update()
    {
        if (Player.Instance == null || Zones.Travelling || Time.time < next) return;
        next = Time.time + Every;
        Vector2 hero = Player.Instance.transform.position;
        foreach (var m in monsters)
        {
            if (m == null) continue; // dead
            bool on = m.gameObject.activeSelf;
            Vector2 far = (Vector2)m.transform.position - hero, reach = on ? Sleep : Wake;
            bool near = Mathf.Abs(far.x) < reach.x && Mathf.Abs(far.y) < reach.y;
            if (near != on) m.gameObject.SetActive(near);
        }
    }
}
