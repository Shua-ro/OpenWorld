using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The blue screen that pops up in front of the hero, and his jump back from it. Only the picture: the words are in
/// <see cref="ScreenBox"/>, the order of things in ClearingScene. Works while the game is paused.
/// Sizes and times come from Tools/Redesign/Level_Screen/BRIEF.md.
/// </summary>
[DefaultExecutionOrder(-20)] // after the hero's Animator, before HeldSword picks the sword for the body's cell
public class LevelScreen : MonoBehaviour
{
    [Header("Set by Build Clearing. Rows: Down, Left, Right, Up")]
    public Sprite[] screen;      // 6 in a row: spark, line, half open, flash, open, open
    public Sprite[] shockBody;   // 9 in a row: idle, bend, up, highest, falling, lands, stares, stares, calms down
    public Sprite[] shockSword;  // the Rusty Sword for those; any other weapon is out of sight meanwhile
    public Sprite[] rustyInHand; // its normal pictures, to know it by
    public Material unlit;

    const int ScreenColumns = 6, BodyColumns = 9;
    static readonly float[] OpenTimes = { 0.05f, 0.05f, 0.05f, 0.06f }, JumpTimes = { 0.12f, 0.06f, 0.05f, 0.09f, 0.06f, 0.12f };
    const float ScanTime = 0.3f, StareTime = 0.45f, FoldTime = 0.05f, CalmTime = 0.14f;
    const float LeavesGround = 0.18f, BackInAir = 0.5f / 48f; // when column 2 starts; closer than this to a wall counts as touching
    const float DrawnForSize = 1.5f;                          // the hero's scale in the clearing
    const float JumpBack = 0.375f, Feet = 0.44f;              // Feet: as in SortAtFeet

    enum Part { Off, Open, Folding, Calming }

    Part part;
    float time;
    int row;
    bool startled;
    Vector2 from, way; // where he stood, and the way back with its length
    SpriteRenderer picture, body;
    HeldSword sword;

    static float AirTime => JumpTimes[2] + JumpTimes[3] + JumpTimes[4];

    /// <summary>Opens where he looks while he jumps back. Done once he has landed; it stays open until Close.
    /// Not startled: he knows it by now and stands still.</summary>
    public IEnumerator Open(bool startled = true)
    {
        this.startled = startled;
        var hero = Player.Instance;
        Vector2 looks = hero.Movement.lastDirection;
        if (looks.y < -0.5f) looks = Vector2.right; // from the front it would cover him and show its back
        hero.Movement.Face(looks);
        hero.Movement.Halt(false);
        row = looks.y > 0.5f ? 3 : looks.x < 0f ? 1 : 2;

        body = hero.GetComponent<SpriteRenderer>();
        sword = hero.GetComponentInChildren<HeldSword>();
        var weapon = PlayerCombatStats.Instance != null ? PlayerCombatStats.Instance.CurrentWeapon : null;
        bool rusty = startled && weapon != null && weapon.handSprites != null && weapon.handSprites.Length > 0 && weapon.handSprites[0] == rustyInHand[0];
        if (startled && sword != null) sword.Instead = rusty ? shockSword : new Sprite[0];

        from = hero.transform.position;
        way = -looks * FreeWay(hero, -looks);

        var root = new GameObject("BlueScreen");
        root.transform.SetParent(transform, false);
        // Just behind him, or standing where its light falls on the ground.
        root.transform.position = new Vector3(from.x, from.y, -Feet + (row == 3 ? 0.3f : 0.01f));
        root.transform.localScale = Vector3.one * (hero.transform.lossyScale.y / DrawnForSize);
        root.AddComponent<SortingGroup>().sortingLayerName = "Players";
        picture = new GameObject("Picture").AddComponent<SpriteRenderer>();
        picture.transform.SetParent(root.transform, false);
        picture.sharedMaterial = unlit;
        picture.sortingLayerName = "Players";

        Sfx.Play(Sound.WindowOpen);
        Begin(Part.Open);
        float landed = 0f;
        foreach (float t in startled ? JumpTimes : OpenTimes) landed += t;
        while (part == Part.Open && time < landed + 0.25f) yield return null;
    }

    /// <summary>It folds up, he lowers the sword and stands as always.</summary>
    public IEnumerator Close()
    {
        Sfx.Play(Sound.WindowClose);
        Begin(Part.Folding);
        while (part == Part.Folding && time < 3 * FoldTime) yield return null;
        Begin(Part.Calming);
        while (part == Part.Calming && time < CalmTime) yield return null;
        Stop();
    }

    /// <summary>Everything as before, at any moment. Nothing happens if it isn't there.</summary>
    public void Stop()
    {
        if (part == Part.Off && picture == null) return;
        part = Part.Off;
        if (picture != null) Destroy(picture.transform.parent.gameObject);
        picture = null;
        if (sword != null) sword.Instead = null;
        var hero = Player.Instance;
        if (hero != null && hero.Movement != null) hero.Movement.Halt(false); // his own idle picture, right now
    }

    void OnDestroy() => Stop();

    void Begin(Part next)
    {
        part = next;
        time = 0f;
        Draw();
    }

    void LateUpdate()
    {
        if (part == Part.Off) return;
        time += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a hitch doesn't skip the jump
        Draw();
    }

    void Draw()
    {
        if (body == null || picture == null) return;
        picture.enabled = part != Part.Calming;
        if (part == Part.Open)
        {
            picture.sprite = screen[row * ScreenColumns + Column(OpenTimes, ScanTime)];
            if (!startled) return;
            body.sprite = shockBody[row * BodyColumns + Column(JumpTimes, StareTime)];
            Vector3 at = from + way * Mathf.Clamp01((time - LeavesGround) / AirTime);
            at.z = body.transform.position.z; // SortAtFeet
            body.transform.position = at;
            if (body.TryGetComponent(out Rigidbody2D rb)) rb.position = at;
            return;
        }
        if (part == Part.Folding) picture.sprite = screen[row * ScreenColumns + Mathf.Clamp(2 - (int)(time / FoldTime), 0, 2)];
        if (startled) body.sprite = shockBody[row * BodyColumns + (part == Part.Calming ? 8 : 6)];
    }

    // The columns one after the other, then the two that follow by turns.
    int Column(float[] times, float turn)
    {
        float t = time;
        for (int i = 0; i < times.Length; i++)
        {
            if (t < times[i]) return i;
            t -= times[i];
        }
        return times.Length + (int)(t / turn) % 2;
    }

    // How far he can go back before something solid. The game is paused, so physics doesn't stop him by itself.
    static float FreeWay(Player hero, Vector2 back)
    {
        Physics2D.SyncTransforms();
        float free = JumpBack;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(hero.gameObject.layer));
        var hits = new RaycastHit2D[16];
        foreach (var solid in hero.GetComponents<Collider2D>())
        {
            if (solid.isTrigger || !solid.enabled) continue;
            int count = solid.Cast(back, filter, hits, JumpBack);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance <= BackInAir)
                {
                    // Touching already: only in the way if it is behind him.
                    var gap = solid.Distance(hits[i].collider);
                    if (!gap.isOverlapped && Vector2.Dot(gap.pointB - gap.pointA, back) <= 0.0001f) continue;
                }
                free = Mathf.Min(free, Mathf.Max(0f, hits[i].distance - BackInAir));
            }
        }
        return free;
    }
}
