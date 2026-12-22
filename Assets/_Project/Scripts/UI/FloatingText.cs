using TMPro;
using UnityEngine;

/// <summary>
/// A few words that rise from a spot in the world and fade, e.g. "+20" over the hero.
/// The prefab is Resources/FloatingText.
/// </summary>
public class FloatingText : MonoBehaviour
{
    public TextMeshPro text;

    const float Life = 0.9f, Rise = 0.75f;

    Vector3 from;
    float age;

    public static void Show(Vector3 at, string words, Color color)
    {
        var prefab = Resources.Load<FloatingText>("FloatingText");
        if (prefab == null) return;

        var shown = Instantiate(prefab, at, Quaternion.identity);
        shown.from = at;
        shown.text.text = words;
        shown.text.color = color;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / Life);
        transform.position = from + Vector3.up * (Rise * (1f - (1f - t) * (1f - t)));
        text.alpha = Mathf.Clamp01((1f - t) * 3f); // fades in the last third
        if (t >= 1f) Destroy(gameObject);
    }
}
