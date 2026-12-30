using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The Quests page of the bag window: the open and the finished quests in a dark list, the chosen one on a sheet of paper (the sheet itself
/// is built into the page). Draws itself anew every time it is opened or something is clicked. The design is Tools/Redesign/Quest_Log.
/// </summary>
public class QuestLogScreen : MonoBehaviour
{
    const int Rows = 6;
    static readonly Color32 Cream = new(245, 236, 226, 255), List = new(53, 53, 64, 255), TabOff = new(112, 94, 84, 255), RowOn = new(88, 84, 104, 255),
        Hover = new(66, 65, 80, 255), Gold = new(255, 206, 92, 255), Dim = new(178, 170, 166, 255), BarBack = new(38, 34, 46, 255), Bar = new(200, 184, 168, 255),
        Deep = new(62, 46, 38, 255), Ink = new(84, 68, 64, 255), Soft = new(94, 74, 64, 255), MainOnPaper = new(124, 74, 8, 255), Green = new(50, 96, 36, 255),
        ListTick = new(158, 222, 116, 255), Rim = new(150, 128, 114, 255), DeepRose = new(150, 60, 92, 255), Behind = new(58, 62, 92, 255),
        ButtonGold = new(228, 174, 81, 255), ButtonGoldUnder = new(184, 128, 52, 255), Quiet = new(222, 204, 188, 255), QuietUnder = new(180, 160, 144, 255);

    [Tooltip("The frame of the reward.")] public Sprite slot;

    RectTransform root;
    QuestData chosen;
    bool finished; // which of the two lists
    int top;       // the first row shown
    QuestData[] open = Array.Empty<QuestData>(), over = Array.Empty<QuestData>();
    static Sprite mainDiamond, subDiamond, stepDiamond, listTick, paperTick;

    QuestData[] Shown => finished ? over : open;

    void OnEnable()
    {
        Read();
        chosen = Quests.Followed?.quest ?? open.FirstOrDefault();
        finished = open.Length == 0 && over.Length > 0;
        if (finished) chosen = over[0];
        top = Mathf.Clamp(Array.IndexOf(Shown, chosen) - Rows + 1, 0, Mathf.Max(0, Shown.Length - Rows));
        Draw();
    }

    void Read()
    {
        open = Quests.Active.Select(p => p.quest).ToArray();
        over = Quests.Over.ToArray();
    }

    void Scroll(int by)
    {
        int to = Mathf.Clamp(top + by, 0, Mathf.Max(0, Shown.Length - Rows));
        if (to == top) return;
        top = to;
        Draw();
    }

    void Draw()
    {
        if (root != null) Destroy(root.gameObject);
        root = PixelUI.Box("Drawn", transform, 0f, 0f, 0f, 0f, Color.clear);
        if (mainDiamond == null)
        {
            mainDiamond = QuestMarks.Diamond(QuestMarks.Rim, Gold);
            subDiamond = QuestMarks.Diamond(QuestMarks.Rim, Dim);
            stepDiamond = QuestMarks.Diamond(Deep, Gold);
            listTick = QuestMarks.Tick(ListTick);
            paperTick = QuestMarks.Tick(Green);
        }
        DrawList();
        if (chosen != null) Sheet(chosen);
        else PixelUI.Text(root, "You have no quest right now.", 192f, 150f, 242f, Soft, TextAlignmentOptions.Center);
    }

    // ------------------------------------------------------------ the list

    void DrawList()
    {
        for (int i = 0; i < 2; i++)
        {
            bool done = i == 1, on = finished == done;
            int count = done ? over.Length : open.Length;
            var tab = PixelUI.Box("SmallTab", root, 14f + i * 79f, 58f, 77f, 18f, Cream);
            PixelUI.Box("Fill", tab, 2f, 2f, 73f, 16f, on ? List : TabOff);
            PixelUI.Text(tab, (done ? "Finished" : "Open") + (count > 0 ? " " + count : ""), 0f, 2f, 77f, Cream, TextAlignmentOptions.Center);
            if (!on) Click(tab, () =>
            {
                finished = done;
                chosen = Shown.FirstOrDefault();
                top = 0;
            });
        }

        var box = PixelUI.Box("List", root, 14f, 74f, 172f, 190f, Cream);
        var inside = PixelUI.Box("Inside", box, 2f, 2f, 168f, 186f, List);
        inside.GetComponent<Image>().raycastTarget = true;
        inside.gameObject.AddComponent<Wheel>().turned = Scroll;
        PixelUI.Box("Mouth", root, finished ? 95f : 16f, 74f, 73f, 2f, List); // open to the small tab above it

        var quests = Shown;
        if (quests.Length == 0) PixelUI.Text(root, "No quests yet", 16f, 150f, 168f, Dim, TextAlignmentOptions.Center);
        bool more = quests.Length > Rows;
        float wide = more ? 158f : 164f;
        int letters = (int)(wide - 17f) / 6;
        var followed = Quests.Followed?.quest;
        for (int i = top; i < Mathf.Min(quests.Length, top + Rows); i++)
        {
            var quest = quests[i];
            bool on = quest == chosen, main = quest.kind == QuestData.Kind.Main;
            float y = 3f + 30f * (i - top); // inside the list, which starts at 16, 76
            var row = PixelUI.Box("Row", inside, 2f, y, wide, 29f, on ? Cream : Color.white);
            if (on) PixelUI.Box("Fill", row, 1f, 1f, wide - 2f, 27f, RowOn);
            else
            {
                var button = Click(row, () => chosen = quest);
                var colours = button.colors;
                colours.normalColor = colours.selectedColor = List;
                colours.highlightedColor = colours.pressedColor = Hover;
                colours.fadeDuration = 0f;
                button.colors = colours;
            }
            if (quest == followed) PixelUI.Picture("Mark", row, 4f, 5f, 7f, 7f, QuestMarks.Arrow);
            else if (finished) PixelUI.Picture("Mark", row, 4f, 6f, 8f, 6f, listTick);
            else PixelUI.Picture("Mark", row, 4f, 5f, 7f, 7f, main ? mainDiamond : subDiamond);
            PixelUI.Text(row, Cut(quest.title, letters), 15f, 1f, wide - 15f, main ? Gold : Cream);
            var now = Quests.Find(quest);
            string under = finished || now == null ? KindOf(quest) : now.Step.text;
            PixelUI.Text(row, Cut(under, letters), 15f, 13f, wide - 15f, on ? Cream : Dim);
        }

        if (!more) return;
        PixelUI.Box("BarBack", root, 179f, 79f, 4f, 180f, BarBack);
        PixelUI.Box("Bar", root, 179f, 79f + Mathf.Round(180f * top / quests.Length), 4f, Mathf.Round(180f * Rows / quests.Length), Bar);
    }

    // ------------------------------------------------------------ the sheet

    void Sheet(QuestData quest)
    {
        const float Left = 206f;
        float y = 68f;
        foreach (var line in Wrap(quest.title, 35).Take(2))
        {
            PixelUI.Text(root, line, 192f, y, 242f, Deep, TextAlignmentOptions.Center);
            y += 14f;
        }
        PixelUI.Text(root, KindOf(quest), 192f, y, 242f, quest.kind == QuestData.Kind.Main ? MainOnPaper : Soft, TextAlignmentOptions.Center);
        y += 17f;
        if (!string.IsNullOrWhiteSpace(quest.about))
        {
            foreach (var line in Wrap(quest.about, 35).Take(3))
            {
                PixelUI.Text(root, line, Left, y, 214f, Ink);
                y += 13f;
            }
            y += 4f;
        }
        PixelUI.Box("Rule", root, Left, y, 214f, 1f, Rim);
        y += 2f;
        var now = Quests.Find(quest);
        Steps(quest, now, y);

        PixelUI.Box("Rule", root, Left, 206f, 214f, 1f, Rim);
        Reward(quest, now != null);

        if (now == null)
        {
            PixelUI.Text(root, "Finished", 206f, 225f, 212f, Green, TextAlignmentOptions.Right);
            return;
        }
        bool follows = Quests.Followed?.quest == quest;
        var edge = PixelUI.Box("Follow", root, 330f, 220f, 90f, 24f, Deep);
        PixelUI.Box("Fill", edge, 2f, 2f, 86f, 20f, follows ? Quiet : ButtonGold);
        PixelUI.Box("Strip", edge, 2f, 20f, 86f, 2f, follows ? QuietUnder : ButtonGoldUnder);
        string words = follows ? "Followed" : "Follow";
        float x = Mathf.Floor((90f - (words.Length * 6f + (follows ? 11f : 0f))) / 2f);
        if (follows)
        {
            PixelUI.Picture("Arrow", edge, x, 8f, 7f, 7f, QuestMarks.Arrow);
            x += 11f;
        }
        PixelUI.Text(edge, words, x, 3f, 60f, Deep);
        Click(edge, () => Quests.Follow(follows ? null : quest));
    }

    // Only what was done and what is to do now: a later step would spoil.
    void Steps(QuestData quest, Quests.Progress now, float y)
    {
        var lines = new List<(int step, bool first, string words, string count)>();
        int last = now != null ? now.step : Quests.StepsDone(quest) - 1;
        for (int i = 0; i <= last; i++)
        {
            var step = quest.steps[i];
            var wrapped = Wrap(step.text, 33);
            string count = now != null && i == now.step && step.goals.Length > 1 ? $"{now.done}/{step.goals.Length}" : null;
            if (count != null && wrapped[^1].Length > 28) wrapped.Add(""); // a line of its own for the counter
            for (int j = 0; j < wrapped.Count; j++) lines.Add((i, j == 0, wrapped[j], j == wrapped.Count - 1 ? count : null));
        }

        int most = (int)(204f - y) / 14;
        if (lines.Count > most)
        {
            int first = lines[lines.Count - most + 1].step;
            while (lines.Count(l => l.step >= first) > most - 1 && first < last) first++;
            PixelUI.Text(root, $"{first} done before", 219f, y, 200f, Soft);
            y += 14f;
            lines.RemoveAll(l => l.step < first);
        }

        foreach (var line in lines)
        {
            bool done = now == null || line.step < now.step;
            if (line.first)
            {
                if (done) PixelUI.Picture("Tick", root, 206f, y + 5f, 8f, 6f, paperTick);
                else PixelUI.Picture("Diamond", root, 206f, y + 4f, 7f, 7f, stepDiamond);
            }
            PixelUI.Text(root, line.words, 219f, y, 200f, done ? Soft : Deep);
            if (line.count != null) PixelUI.Text(root, line.count, 219f, y, 198f, MainOnPaper, TextAlignmentOptions.Right);
            y += 14f;
        }
    }

    // Only what the game really pays: affinity, so far. Everything else is not known.
    void Reward(QuestData quest, bool isOpen)
    {
        var flags = !string.IsNullOrEmpty(quest.affinityFlag) ? new[] { quest.affinityFlag } : quest.steps[^1].goals.Select(g => g.flag).ToArray();
        AffinityData person = null;
        int points = 0;
        foreach (var one in Affinity.All)
        {
            points = one.rewards.Where(r => flags.Contains(r.flag)).Sum(r => r.points);
            if (points > 0) { person = one; break; }
        }
        if (person == null && !isOpen) return;

        var frame = PixelUI.Picture("RewardSlot", root, 206f, 214f, 36f, 36f, slot);
        frame.type = Image.Type.Sliced;
        if (person == null)
        {
            PixelUI.Text(root, "?", 206f, 224f, 36f, Cream, TextAlignmentOptions.Center);
            PixelUI.Text(root, "???", 248f, 224f, 60f, Soft);
            return;
        }
        var window = PixelUI.Box("Window", root, 210f, 218f, 28f, 28f, Behind);
        PixelUI.Picture("Face", window, 0f, 0f, 28f, 28f, person.face);
        PixelUI.Text(root, person.displayName, 248f, 217f, 80f, Ink);
        PixelUI.Picture("Heart", root, 248f, 236f, 9f, 8f, PixelUI.Heart(true));
        PixelUI.Text(root, "+" + points, 260f, 232f, 60f, DeepRose);
    }

    // ------------------------------------------------------------ small things

    Button Click(RectTransform part, Action does)
    {
        part.GetComponent<Image>().raycastTarget = true;
        var button = part.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() =>
        {
            does();
            Sfx.Play(Sound.Click);
            Draw();
        });
        return button;
    }

    static string KindOf(QuestData quest) => quest.kind == QuestData.Kind.Main ? "Main quest" : "Sub quest";

    static string Cut(string words, int most) => words.Length <= most ? words : words.Substring(0, most - 3).TrimEnd() + "...";

    static List<string> Wrap(string words, int most)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in words.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length == 0) line = word;
            else if (line.Length + 1 + word.Length <= most) line += " " + word;
            else { lines.Add(line); line = word; }
        }
        lines.Add(line);
        return lines;
    }

    /// <summary>The mouse wheel over the list: one row for each notch.</summary>
    class Wheel : MonoBehaviour, IScrollHandler
    {
        public Action<int> turned;

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y != 0f) turned(e.scrollDelta.y > 0f ? -1 : 1);
        }
    }
}
