using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Bonds page of the bag window: everyone he knows, how close they are, what raised it and what comes next (see <see cref="Affinity"/>).
/// Draws itself anew every time it is opened. The mockup is Tools/Redesign/Affinity.
/// </summary>
public class BondsScreen : MonoBehaviour
{
    const int Rows = 4, AtLeast = 3; // people that fit; places shown even when empty
    static readonly Color32 Ink = new(84, 68, 64, 255), Soft = new(122, 102, 94, 255), Cream = new(245, 236, 226, 255), Dark = new(38, 34, 46, 255),
        On = new(64, 60, 76, 255), Off = new(190, 168, 152, 255), Rim = new(150, 128, 114, 255), Behind = new(58, 62, 92, 255), DeepRose = new(150, 60, 92, 255);

    AffinityData chosen;
    RectTransform root;

    void OnEnable() => Draw();

    void Draw()
    {
        if (root != null) Destroy(root.gameObject);
        root = PixelUI.Box("Drawn", transform, 0f, 0f, 0f, 0f, Color.clear);

        PixelUI.Text(root, "PEOPLE", 14f, 65f, 176f, Ink, TextAlignmentOptions.Center);
        var known = Affinity.All.Where(a => StoryFlags.Has(a.metFlag)).Take(Rows).ToArray();
        if (!known.Contains(chosen)) chosen = known.FirstOrDefault();
        for (int i = 0; i < Mathf.Max(AtLeast, known.Length); i++) Row(84f + i * 44f, i < known.Length ? known[i] : null);

        if (chosen != null) Person(chosen);
        else PixelUI.Text(root, "You don't know anyone yet.", 206f, 100f, 220f, Soft, TextAlignmentOptions.Center);
    }

    void Row(float y, AffinityData person)
    {
        bool on = person != null && person == chosen;
        var row = PixelUI.Box("Row", root, 24f, y, 156f, 40f, on ? Dark : Rim);
        PixelUI.Box("Fill", row, 1f, 1f, 154f, 38f, on ? On : Off);
        var window = PixelUI.Box("Window", row, 4f, 4f, 32f, 32f, person != null ? Behind : new Color32(140, 120, 108, 255));
        if (person == null) PixelUI.Text(window, "?", 0f, 9f, 32f, Off, TextAlignmentOptions.Center);
        else PixelUI.Picture("Face", window, 0f, 0f, 32f, 32f, person.face);
        PixelUI.Text(row, person != null ? person.displayName : "???", 42f, 5f, 110f, on ? Cream : Ink);
        PixelUI.Text(row, person != null ? person.steps[Affinity.StepAt(person, Affinity.Of(person))].name : "Not met yet", 42f, 20f, 110f, on ? GainBox.Rose : Soft);
        if (person == null || on) return;
        row.GetComponent<Image>().raycastTarget = true;
        row.gameObject.AddComponent<Button>().onClick.AddListener(() => { chosen = person; Sfx.Play(Sound.Click); Draw(); });
    }

    void Person(AffinityData person)
    {
        const float Left = 206f, Wide = 220f, Beside = 300f;
        int points = Affinity.Of(person), step = Affinity.StepAt(person, points);
        var next = step + 1 < person.steps.Length ? person.steps[step + 1] : null;

        PixelUI.Box("Frame", root, Left, 60f, 86f, 86f, Dark);
        PixelUI.Box("Window", root, Left + 2f, 62f, 82f, 82f, Behind);
        PixelUI.Picture("Face", root, Left + 2f, 62f, 82f, 82f, person.face);
        PixelUI.Text(root, person.displayName.ToUpperInvariant(), Beside, 60f, 126f, Ink);
        PixelUI.Text(root, person.who, Beside, 75f, 126f, Soft);
        PixelUI.Text(root, person.steps[step].name, Beside, 95f, 126f, DeepRose);
        PixelUI.Box("Bar", root, Beside, 112f, 126f, 10f, Dark);
        PixelUI.Box("Empty", root, Beside + 1f, 113f, 124f, 8f, Rim);
        PixelUI.Box("Full", root, Beside + 1f, 113f, Mathf.Round(124f * (next == null ? 1f : Mathf.Clamp01(points / (float)next.points))), 8f, GainBox.Rose);
        PixelUI.Text(root, next == null ? points.ToString() : $"{points} / {next.points}", Beside, 124f, 126f, Ink, TextAlignmentOptions.Right);

        // What he did for it, the newest three.
        int days = Affinity.Days(person);
        var done = person.rewards.Where(r => StoryFlags.Has(r.flag)).Reverse().Select(r => (r.words, r.points)).ToList();
        if (days > 0) done.Insert(0, ($"{person.dailyWords}, {days} {(days == 1 ? "day" : "days")}", days * person.dailyPoints));
        done = done.Take(3).ToList();
        float y = 152f;
        foreach (var r in done)
        {
            Line(y, true, r.words, "+" + r.points);
            y += 14f;
        }
        if (done.Count == 0) PixelUI.Text(root, "Nothing has brought you closer yet.", Left, y, Wide, Soft);

        PixelUI.Box("Rule", root, Left, 197f, Wide, 1f, Rim);
        PixelUI.Text(root, "UNLOCKS", Left, 201f, Wide, Ink);
        y = 215f;
        // The next three; at the end the last three.
        var all = person.steps.Where(s => s.points > 0).Select(s => (s.points, s.name, s.opens)).Concat(person.perks.Select(p => (p.points, p.name, p.opens))).OrderBy(u => u.points).ToArray();
        foreach (var u in all.Skip(Mathf.Min(all.Count(u => points >= u.points), all.Length - 3)))
        {
            if (y > 243f) break;
            Line(y, points >= u.points, $"{u.points,-5}{u.name}", u.opens);
            y += 14f;
        }
    }

    void Line(float y, bool has, string left, string right)
    {
        PixelUI.Picture("Heart", root, 206f, y + 4f, 9f, 8f, PixelUI.Heart(has));
        PixelUI.Text(root, left, 220f, y, 206f, has ? Ink : Soft);
        PixelUI.Text(root, right, 206f, y, 220f, has ? DeepRose : Soft, TextAlignmentOptions.Right);
    }
}
