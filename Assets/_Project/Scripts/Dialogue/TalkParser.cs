using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Turns the text files into talks. The game and Tools > OpenWorld > Check Talks use the same one, so what the check accepts can be played.
/// A line it can't read is left out and reported; the rest of the talk still works.
/// </summary>
public static class TalkParser
{
    public struct Problem
    {
        public string file, text;
        public int line;
        public override string ToString() => $"{file}.txt:{line}: {text}";
    }

    public class File
    {
        public string name, place = "", time = "";
        public readonly List<Talk> talks = new();
        public readonly List<Problem> problems = new();
    }

    public const string End = "end";
    static readonly Regex TalkName = new("^[A-Za-z0-9]+(-[A-Za-z0-9]+)?$"), Word = new("^[A-Za-z0-9_]+$");

    static string[] Rows(string text) => text.TrimStart('\uFEFF').Replace("\r", "").Split('\n');

    // ------------------------------------------------------------ People.txt

    public static Dictionary<string, Person> People(string text, List<Problem> problems)
    {
        var people = new Dictionary<string, Person>();
        var rows = Rows(text);
        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i].Trim() == "" || rows[i][0] == '#') continue;
            void Bad(string why) => problems.Add(new Problem { file = "People", line = i + 1, text = why });
            var parts = rows[i].Split('|').Select(p => p.Trim()).ToArray();
            var one = new Person { id = parts[0], shows = parts[0], source = i + 1 };
            foreach (var part in parts.Skip(1))
            {
                int gap = part.IndexOf(' ');
                string key = gap < 0 ? part : part[..gap], value = gap < 0 ? "" : part[(gap + 1)..].Trim();
                if (key == "shows") one.shows = value == "nothing" ? "" : value;
                else if (key == "faces") one.faces = value;
                else if (key == "silent") one.silent = true;
                else if (key == "sound" && Enum.TryParse("Voice" + value, out Sound sound)) one.sound = sound;
                else if (key == "colour" && ColorUtility.TryParseHtmlString("#" + value, out Color colour)) one.colour = colour;
                else Bad($"can't read \"{part}\"");
            }
            if (!people.TryAdd(one.id, one)) Bad($"{one.id} is there twice");
        }
        return people;
    }

    // ------------------------------------------------------------ a file with talks

    public static File Read(string name, string text, Dictionary<string, Person> people)
    {
        var file = new File { name = name };
        Talk talk = null;
        TalkLine last = null;     // choices, @askname, @emote and indented lines belong to it
        bool open = false;        // the row above can still get an indented one
        int row = 0;
        void Bad(string why, int at = 0) => file.problems.Add(new Problem { file = name, line = at > 0 ? at : row, text = why });

        foreach (string raw in Rows(text).Append("== "))
        {
            row++;
            string line = raw.TrimEnd();
            if (line == "") continue;

            if (char.IsWhiteSpace(line[0]))
            {
                if (open) last.text += "\n" + line.Trim();
                else Bad("an indented line needs a spoken line above it");
                continue;
            }
            if (line[0] == '#') continue;
            open = false;

            if (line.StartsWith("=="))
            {
                if (talk != null) Finish(talk, Bad);
                if (raw == "== " && row > Rows(text).Length) break; // the end of the file
                string title = line[2..].Trim();
                if (!TalkName.IsMatch(title)) Bad($"\"{title}\" is no name for a talk: letters and digits, and one - for a version");
                talk = new Talk { id = name + "_" + title, file = name, source = row, once = name.StartsWith("Start_") };
                if (file.talks.Exists(t => t.id == talk.id)) Bad($"{talk.id} is there twice");
                else file.talks.Add(talk);
                last = null;
            }
            else if (talk == null)
            {
                if (line.StartsWith("place:")) file.place = line[6..].Trim();
                else if (line.StartsWith("time:")) file.time = line[5..].Trim();
                else Bad("only place: and time: can stand before the first ==");
            }
            else if (line[0] == '@') Instruction(line[1..], talk, last, row, Bad);
            else if (line.StartsWith("- "))
            {
                if (last == null || talk.steps[^1].line != last) Bad("a choice must stand right under a spoken line");
                else if (Choice(line[2..], row, Bad) is { } choice) last.choices.Add(choice);
            }
            else if (Spoken(line, people, row, Bad) is { } spoken)
            {
                last = spoken;
                last.number = talk.lines.Count;
                talk.lines.Add(last);
                talk.steps.Add(new TalkStep { kind = TalkStep.Kind.Line, line = last, source = row });
                open = true;
            }
        }
        return file;
    }

    static TalkLine Spoken(string line, Dictionary<string, Person> people, int row, Action<string, int> bad)
    {
        int colon = line.IndexOf(':');
        if (colon < 0) { bad("can't read this. A spoken line is \"Name face: words\"", 0); return null; }
        string who = line[..colon].TrimEnd();
        // The longest name wins, what is left is the face.
        Person person = null;
        foreach (var one in people.Values)
            if (who.StartsWith(one.id) && (who.Length == one.id.Length || who[one.id.Length] is ' ' or '?') && (person == null || one.id.Length > person.id.Length)) person = one;
        if (person == null) { bad($"nobody called \"{who}\" in People.txt", 0); return null; }
        string rest = who[person.id.Length..];
        bool unknown = rest.StartsWith("?");
        return new TalkLine { person = person, unknown = unknown, face = (unknown ? rest[1..] : rest).Trim(), text = line[(colon + 1)..].Trim(), source = row };
    }

    static TalkChoice Choice(string text, int row, Action<string, int> bad)
    {
        int arrow = text.LastIndexOf(" -> ", StringComparison.Ordinal);
        if (arrow < 0) { bad("a choice needs \" -> Label\" or \" -> end\"", 0); return null; }
        var parts = text[(arrow + 4)..].Split(';').Select(p => p.Trim()).ToArray();
        var choice = new TalkChoice { text = text[..arrow].Trim(), goTo = parts[0], source = row };
        foreach (var part in parts.Skip(1))
        {
            if (part.StartsWith("set ") && Word.IsMatch(part[4..].Trim())) choice.setFlag = part[4..].Trim();
            else if (part.StartsWith("when ") && Condition.Read(part[5..]) is { } when) choice.when = when;
            else bad($"can't read \"{part}\"", 0);
        }
        return choice;
    }

    static void Instruction(string text, Talk talk, TalkLine last, int row, Action<string, int> bad)
    {
        int gap = text.IndexOf(' ');
        string key = gap < 0 ? text : text[..gap], value = gap < 0 ? "" : text[(gap + 1)..].Trim();
        bool top = talk.steps.Count == 0;
        void Step(TalkStep.Kind kind, string word = null, Condition when = null) => talk.steps.Add(new TalkStep { kind = kind, word = word, when = when, source = row });

        switch (key)
        {
            case "dark" when top && value == "": talk.dark = true; break;
            case "canleave" when top && value == "": talk.canLeave = true; break;
            case "summary" when top && value == "": talk.summary = true; break;
            case "voiced" when top && value == "": talk.voiced = true; break;
            case "once" when top && value == "": talk.once = true; break;
            case "subtitle" when top && value is "" or "alone": talk.subtitle = true; talk.alone = value != ""; break;
            case "auto" when top && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) && seconds > 0f: talk.auto = seconds; break;
            case "when" when top && Condition.Read(value) is { } when: talk.when.Add(when); break;
            case "mark" when Word.IsMatch(value): Step(TalkStep.Kind.Mark, value); break;
            case "set" when Word.IsMatch(value): Step(TalkStep.Kind.Set, value); break;
            case "end" when value == "": Step(TalkStep.Kind.End); break;
            case "before" when last != null && gap > 0 && value.Split(' ') is { Length: 2 } two && float.TryParse(two[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float beat) && beat > 0f:
                (last.before, last.beat) = (two[0], beat);
                break;
            case "listener" when last != null && gap > 0 && last.person.IsHero && value.Split(' ') is { Length: <= 2 } face:
                float shows = 0f;
                if (face.Length == 2 && !(float.TryParse(face[1], NumberStyles.Float, CultureInfo.InvariantCulture, out shows) && shows > 0f)) goto default;
                (last.listens, last.glare) = (face[0], shows);
                break;
            case "emote" when last != null && gap > 0 && value.Split(' ') is { Length: <= 2 } bubble:
                last.emotes.Add((bubble.Length == 2 ? bubble[0] : last.person.id, bubble[^1]));
                break;
            case "lit" when last != null && gap < 0 && last.person.IsHero && talk.dark: last.lit = true; break;
            case "askname" when last != null && value == "": last.askName = true; break;
            case "label" when Word.IsMatch(value) && value != End:
                if (!talk.labels.TryAdd(value, talk.steps.Count)) bad($"label {value} is there twice", 0);
                break;
            case "goto":
                int split = value.IndexOf(" when ", StringComparison.Ordinal);
                var only = split < 0 ? null : Condition.Read(value[(split + 6)..]);
                if (split >= 0 && only == null) bad($"can't read \"{value}\"", 0);
                else Step(TalkStep.Kind.GoTo, split < 0 ? value : value[..split].Trim(), only);
                break;
            default: bad($"can't use \"@{text}\" here. RULES.md has the list", 0); break;
        }
    }

    // What can only be seen once the whole talk is read. A jump to nowhere is taken out, so the game can't get lost.
    static void Finish(Talk talk, Action<string, int> bad)
    {
        if (talk.lines.Count == 0) bad($"{talk.id} has no spoken line", talk.source);
        bool Known(string label) => label == End || talk.labels.ContainsKey(label);
        foreach (var line in talk.lines)
        {
            if (line.text == "") bad("no words", line.source);
            if (line.IsThought && !line.text.EndsWith(")")) bad("a thought needs its closing bracket", line.source);
            if (line.choices.Count == 0) continue;
            if (line.askName) bad("choices and @askname can't stand under the same line", line.source);
            if (line.choices.Count > 4) bad("1 to 4 choices, not " + line.choices.Count, line.source);
            if (line.choices.TrueForAll(c => c.when != null)) bad("one choice must be there always, without \"when\"", line.source);
            foreach (var choice in line.choices.Where(c => !Known(c.goTo)))
            {
                bad($"no @label {choice.goTo} in this talk", choice.source);
                choice.goTo = End;
            }
        }
        for (int i = 0; i < talk.steps.Count; i++)
        {
            var step = talk.steps[i];
            if (step.kind == TalkStep.Kind.GoTo && !Known(step.word)) { bad($"no @label {step.word} in this talk", step.source); step.word = End; }
            if (step.kind != TalkStep.Kind.Mark) continue;
            var next = talk.steps.Skip(i + 1).FirstOrDefault(s => s.kind is not TalkStep.Kind.Mark and not TalkStep.Kind.Set);
            if (next == null || next.kind == TalkStep.Kind.End) bad($"no line comes after @mark {step.word}", step.source);
        }
        if ((talk.subtitle || talk.summary) && talk.steps.Exists(s => s.kind != TalkStep.Kind.Line || s.line.choices.Count > 0 || s.line.askName))
            bad("a subtitle or a summary can only have lines", talk.source);
    }
}
