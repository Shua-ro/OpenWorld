using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Somebody in Ashford: breathes and blinks, and with a way also walks from stop to stop and back again.
/// There is no pathfinding: the ways are straight lines that are free of everything (table "Routes" in TownBuilder, checked by
/// Tools/Redesign/Ashford_Town/routes_check.py). Only the hero can be in the way: then they wait, and turn back if he stays.
/// Sits on the picture, because only that is told when it leaves the screen: off screen it is switched off.
/// </summary>
public class Townsperson : MonoBehaviour
{
    [Serializable]
    public struct Stop
    {
        public Vector2 at;
        public int look;      // row in the sheet: 0 down, 1 left, 2 right, 3 up
        public float wait;    // about so many seconds; 0 = only a corner
    }

    const int Columns = 9, Steps = 6; // stand, breath, blink, then the steps
    const float Stand = 1f, Breath = 0.6f, Blink = 0.13f, Round = Stand + Breath + Stand + Blink;
    const float Gap = 0.25f, Room = 0.4f, Touch = 0.03f; // they stop so far from him, go on when he is so far away, and never come closer than the last

    public SpriteRenderer body;
    [Tooltip("The whole sheet: 4 rows of 9.")]
    public Sprite[] cells;
    public Stop[] way = Array.Empty<Stop>();
    [Tooltip("Tiles of ground in one round of steps. The picture follows the ground covered, so the feet never slide.")]
    public float stride = 0.5f;
    public float speed = 0.83f;
    [Tooltip("What is solid of them, from the foot.")]
    public Rect feet;

    Transform root;
    Collider2D hero;
    int next = 1, side = 1, row, shown = -1;
    float start, waiting, blocked, patience, walked;

    /// <summary>For tests.</summary>
    public bool Walking { get; private set; }
    public bool Blocked => blocked > 0f;

    void Awake()
    {
        root = transform.parent;
        start = Random.value * Round;
        patience = Random.Range(4f, 6f);
        if (way.Length > 1) { row = way[0].look; waiting = way[0].wait * Random.Range(0.3f, 1.3f); }
    }

    /// <summary>A story scene puts them at one of their stops, looking this way (0 down, 1 left, 2 right, 3 up). They go on from there, after so many seconds; below 0: after a while.</summary>
    public void StandAt(int stop, int look, float wait = -1f)
    {
        root.position = new Vector3(way[stop].at.x, way[stop].at.y, root.position.z);
        side = stop == way.Length - 1 ? -1 : 1;
        next = stop + side;
        row = look;
        waiting = wait < 0f ? Random.Range(0.5f, 4f) : wait;
        walked = blocked = 0f;
    }

    void OnBecameInvisible() => enabled = false;
    void OnBecameVisible() => enabled = true;

    void Update()
    {
        Walking = way.Length > 1 && (!StoryScene.Running || StoryScene.PeopleWalk) && Walk(Time.deltaTime);
        if (!Walking)
        {
            float t = (Time.time + start) % Round;
            Show(t < Stand ? 0 : t < Stand + Breath ? 1 : t < Round - Blink ? 0 : 2);
        }
    }

    // True while the feet move.
    bool Walk(float time)
    {
        if (waiting > 0f) { waiting -= time; return false; }

        Vector2 from = root.position, toGo = way[next].at - from;
        float left = toGo.magnitude;
        if (left > 0.001f) row = Mathf.Abs(toGo.x) >= Mathf.Abs(toGo.y) ? (toGo.x < 0f ? 1 : 2) : toGo.y < 0f ? 0 : 3;
        Vector2 to = Vector2.MoveTowards(from, way[next].at, speed * time);

        if (HeroInTheWay(from, to))
        {
            walked = 0f;
            blocked += time;
            if (blocked > patience)
            {
                blocked = 0f;
                TurnBack();
            }
            return false;
        }
        blocked = 0f;
        root.position = new Vector3(to.x, to.y, root.position.z);
        walked += (to - from).magnitude;
        Show(3 + (int)(walked / stride * Steps) % Steps);
        if (to == way[next].at) Arrive();
        return true;
    }

    void Arrive()
    {
        var stop = way[next];
        if (next == way.Length - 1) side = -1;
        else if (next == 0) side = 1;
        next += side;
        if (stop.wait <= 0f) return;
        waiting = stop.wait * Random.Range(0.7f, 1.4f);
        row = stop.look;
        walked = 0f;
    }

    // Back to where they came from. The line behind them is as free as the one in front.
    void TurnBack()
    {
        side = -side;
        next = Mathf.Clamp(next + side, 0, way.Length - 1);
        patience = Random.Range(4f, 6f);
    }

    // Close and still coming closer. Away from him or along his side is allowed, so nobody gets stuck on him.
    // Going on needs more room than stopping: otherwise they would creep up to him frame by frame.
    bool HeroInTheWay(Vector2 from, Vector2 to)
    {
        if (hero == null && (Player.Instance == null || !Player.Instance.TryGetComponent(out hero))) return false;
        Bounds his = hero.bounds;
        float then = Distance(to, his);
        float closer = Distance(from, his) - then;
        return closer > 0f && then < (blocked > 0f ? Room : Gap) && (then < Touch || closer > 0.3f * (to - from).magnitude);
    }

    float Distance(Vector2 at, Bounds his) => Mathf.Max(
        Mathf.Max(his.min.x - (at.x + feet.xMax), at.x + feet.xMin - his.max.x),
        Mathf.Max(his.min.y - (at.y + feet.yMax), at.y + feet.yMin - his.max.y));

    void Show(int column)
    {
        int cell = row * Columns + column;
        if (cell == shown) return;
        shown = cell;
        body.sprite = cells[cell];
    }
}
