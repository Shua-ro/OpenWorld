using UnityEngine;

/// <summary>A skeleton archer's arrow: flies straight, hurts the hero once, ends at a wall. A dash goes through it.</summary>
public class SkeletonArrow : MonoBehaviour
{
    const float Speed = 8f, Range = 10f, Hits = 0.34f, FloorDown = 0.65625f;

    EnemyData data; // not the archer himself: he may be dead before it lands
    string archer;
    Vector2 way;
    float flown;

    public static void Shoot(Enemy archer, Sprite look, SpriteRenderer like, Vector2 from, Vector2 way)
    {
        var arrow = new GameObject("Skeleton Arrow").AddComponent<SkeletonArrow>();
        arrow.transform.SetParent(archer.transform.parent, false);
        arrow.transform.SetPositionAndRotation(new Vector3(from.x, from.y, -FloorDown), Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg));
        SkeletonFx.Picture(arrow.gameObject, like).sprite = look;
        (arrow.data, arrow.archer, arrow.way) = (archer.data, archer.name, way);
    }

    void Update()
    {
        if (Player.Instance == null) { Destroy(gameObject); return; }
        float step = Speed * Time.deltaTime;
        Vector2 at = transform.position, next = at + way * step, floor = Vector2.down * FloorDown;
        flown += step;
        if (flown > Range || !SkeletonFight.Free(at + floor, next + floor)) { Destroy(gameObject); return; }
        transform.position = new Vector3(next.x, next.y, -FloorDown);

        // The nearest the arrow came to him in this step, so it can't jump over him at a low frame rate.
        Vector2 hero = Player.Instance.transform.position;
        Vector2 near = at + way * Mathf.Clamp(Vector2.Dot(hero - at, way), 0f, step);
        if ((hero - near).magnitude <= Hits && SkeletonFight.Hurt(data, archer, at, way)) Destroy(gameObject);
    }
}
