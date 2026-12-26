using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>Turns the text files into parts. The game and Tools > OpenWorld > Story > Check Story use the same one. A row it can't read is left out and reported.</summary>
public static class StoryParser
{
    static readonly Regex Word = new("^[A-Za-z0-9_]+$");

    public static string Link(string file, int line) => $"<a href=\"Assets/_Project/Story/Resources/Story/{file}.txt\" line=\"{line}\">{file}.txt:{line}</a>: ";

    public static List<StoryPart> Read(IEnumerable<(string name, string text)> files, List<string> problems)
    {
        var all = new List<StoryPart>();
        foreach (var (name, text) in files)
        {
            StoryPart part = null, above = null;
            var rows = text.TrimStart('\uFEFF').Replace("\r", "").Split('\n');
            for (int i = 0; i < rows.Length; i++)
            {
                string row = rows[i].Trim();
                if (row == "" || row[0] == '#') continue;
                void Bad(string why) => problems.Add(Link(name, i + 1) + why);
                if (row.StartsWith("=="))
                {
                    above = part;
                    var (id, words) = Cut(row[2..]);
                    part = new StoryPart { id = id, words = words, file = name, source = i + 1, done = id };
                    if (!Word.IsMatch(id) || !id.StartsWith(name + "_")) Bad($"\"{id}\" must begin with {name}_, then letters and digits");
                    if (all.Exists(p => p.id == id)) Bad($"{id} is there twice");
                    if (above != null) part.after.Add(above.id);
                    all.Add(part);
                }
                else if (part == null) Bad("only notes (#) can stand before the first ==");
                else if (!Fill(part, row)) Bad($"can't read \"{row}\". RULES.md has the list");
            }
        }
        foreach (var part in all)
        {
            if (part.after.Count == 0) problems.Add(Link(part.file, part.source) + $"{part.id} is the first of its file and needs \"after:\"");
            if (!part.timed) problems.Add(Link(part.file, part.source) + $"{part.id} has no \"time:\""); // forgotten, it would make day of a night
            foreach (string id in part.after.Where(a => a != StoryPart.Start))
                if (all.Find(p => p.id == id) is { } there) part.before.Add(there);
                else problems.Add(Link(part.file, part.source) + $"after: there is no part \"{id}\"");
        }
        return all;
    }

    static (string, string) Cut(string row)
    {
        int colon = row.IndexOf(':');
        return colon < 0 ? (row.Trim(), "") : (row[..colon].Trim(), row[(colon + 1)..].Trim());
    }

    static bool Fill(StoryPart part, string row)
    {
        var (key, value) = Cut(row);
        var words = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        bool one = Word.IsMatch(value);
        switch (key)
        {
            case "after": part.after.Clear(); return List(value, part.after);
            case "flags": return List(value, part.flags);
            case "when" when Condition.Read(value) is { } when: part.when.Add(when); return true;
            case "plays" when one: part.plays = value; return true;
            case "near" when one: part.near = value; return true;
            case "done" when one: part.done = value; return true;
            case "time" when value is "night" or "clock": part.timed = true; part.night = value == "night"; return true;
            case "time" when words.Length == 3 && words[0] == "night" && words[1] == "until": part.timed = part.night = true; part.nightUntil = words[2]; return true;
            case "place" when Spot(words, out part.at): part.zone = words[0]; return true;
            case "from" when Spot(words, out part.from): part.fromZone = words[0]; return true;
            default: return false;
        }
    }

    static bool Spot(string[] words, out Vector2 at)
    {
        at = default;
        return words.Length == 3 && Number(words[1], out at.x) && Number(words[2], out at.y);
    }

    static bool Number(string word, out float number) => float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    static bool List(string value, List<string> into)
    {
        var words = value.Split(',').Select(w => w.Trim()).ToArray();
        into.AddRange(words);
        return words.All(Word.IsMatch);
    }
}
