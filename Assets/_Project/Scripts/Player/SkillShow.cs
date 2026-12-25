using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Plays the pictures of a skill once and is gone. The sheets are in Resources/SkillFx (from Google Flow, cut by Tools/Redesign/Tomes/cut.py),
/// all drawn pointing to the right.
/// </summary>
public class SkillShow : MonoBehaviour
{
    static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();
    static Material look;

    public static Sprite[] Frames(string sheet)
    {
        if (!sheets.TryGetValue(sheet, out var frames) || frames.Length == 0 || frames[0] == null)
            sheets[sheet] = frames = Resources.LoadAll<Sprite>("SkillFx/" + sheet).OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
        return frames;
    }

    // Not darkened by night or the dungeon.
    public static Material Look => look != null ? look : look = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));

    SpriteRenderer picture;
    Sprite[] frames;
    float age, seconds;
    int first, last;

    /// <param name="first">The first and last picture of the sheet to show.</param>
    public static SkillShow Play(string sheet, Vector2 at, Vector2 way, float size, float seconds, int first = 0, int last = 99, int order = 140)
    {
        var show = new GameObject("Skill " + sheet).AddComponent<SkillShow>();
        show.frames = Frames(sheet);
        show.first = first;
        show.last = Mathf.Min(last, show.frames.Length - 1);
        show.seconds = seconds;
        show.transform.position = at;
        show.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        show.transform.localScale = new Vector3(size, size, 1f);
        show.picture = show.gameObject.AddComponent<SpriteRenderer>();
        show.picture.sharedMaterial = Look;
        show.picture.sortingLayerName = "Players";
        show.picture.sortingOrder = order;
        show.picture.sprite = show.frames[first];
        return show;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= seconds) { Destroy(gameObject); return; }
        picture.sprite = frames[first + (int)(age / seconds * (last - first + 1))];
    }
}
