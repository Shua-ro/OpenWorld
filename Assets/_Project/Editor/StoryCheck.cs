using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Story > Check Story: reads the list of the story like the game does and looks for parts that can never start and for flags, places,
/// talks and scripts that don't fit. Writes Tools/Story_System/INDEX.md. A changed text file is read again as soon as Unity sees it.
/// </summary>
public class StoryCheck : AssetPostprocessor
{
    const string Root = "Assets/_Project/Story/Resources/Story/", Code = "Assets/_Project/Scripts", Index = "Tools/Story_System/INDEX.md";
    static readonly Regex Literal = new("\"([A-Za-z0-9_]+)\""), Asks = new(@"\bStory\.(IsDue|IsDone|Find)\(([^)]*)\)");

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (!imported.Concat(deleted).Concat(moved).Any(p => p.StartsWith(Root))) return;
        Story.Forget();
        var problems = new List<string>();
        WriteIndex(Read(problems));
        foreach (string p in problems) Debug.LogError("[Story] " + p);
    }

    [MenuItem("Tools/OpenWorld/Story/Check Story", priority = 0)]
    static void Check()
    {
        var problems = Find();
        foreach (string p in problems) Debug.LogError("[Story] " + p);
        Debug.Log($"[Story] {Read(new List<string>()).Count} parts: {problems.Count} problem(s).");
    }

    static List<StoryPart> Read(List<string> problems) => InOrder(StoryParser.Read(Directory.GetFiles(Root, "*.txt").OrderBy(p => p, StringComparer.Ordinal).Select(p => (Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))), problems));

    /// <summary>What is wrong, with the file and line. Also writes the index.</summary>
    public static List<string> Find()
    {
        Story.Forget();
        var problems = new List<string>();
        var parts = Read(problems);
        WriteIndex(parts);
        Look(parts, problems);
        return problems;
    }

    // ------------------------------------------------------------ order

    /// <summary>As they are played: nothing before what it comes after. Parts in a circle are last.</summary>
    public static List<StoryPart> InOrder(IReadOnlyList<StoryPart> parts)
    {
        var order = new List<StoryPart>();
        bool Ready(StoryPart p) => !order.Contains(p) && (p.after.Contains(StoryPart.Start) || p.before.Count > 0 && p.before.All(order.Contains));
        while (true)
        {
            // Goes on in the same file as long as it can.
            var next = parts.FirstOrDefault(p => Ready(p) && order.Count > 0 && p.file == order[^1].file) ?? parts.FirstOrDefault(Ready);
            if (next == null) break;
            order.Add(next);
        }
        order.AddRange(parts.Where(p => !order.Contains(p)));
        return order;
    }

    /// <summary>One way from a new game to this part, without the part itself: always the first of "after:".</summary>
    public static List<StoryPart> WayTo(StoryPart part)
    {
        var way = new List<StoryPart>();
        for (var p = part.before.FirstOrDefault(); p != null && !way.Contains(p); p = p.after.Contains(StoryPart.Start) ? null : p.before.FirstOrDefault()) way.Insert(0, p);
        return way;
    }

    // Everything that is over whichever way he came: the parts all ways to this one go through.
    static HashSet<StoryPart> Surely(StoryPart part, Dictionary<StoryPart, HashSet<StoryPart>> known)
    {
        if (known.TryGetValue(part, out var set)) return set;
        known[part] = set = new HashSet<StoryPart>(); // a circle ends here
        if (part.after.Contains(StoryPart.Start) || part.before.Count == 0) return set;
        var ways = part.before.Select(b => new HashSet<StoryPart>(Surely(b, known)) { b }).ToList();
        set.UnionWith(ways.Skip(1).Aggregate(ways[0], (a, b) => { a.IntersectWith(b); return a; }));
        return set;
    }

    // ------------------------------------------------------------ the check

    static void Look(List<StoryPart> parts, List<string> problems)
    {
        var said = new HashSet<string>(); // every word in quotes in the code
        var asked = new Dictionary<string, HashSet<string>>(); // script -> the parts it asks for
        foreach (string path in Directory.GetFiles(Code, "*.cs", SearchOption.AllDirectories))
        {
            string text = Regex.Replace(File.ReadAllText(path), @"^\s*//.*$", "", RegexOptions.Multiline), name = Path.GetFileNameWithoutExtension(path);
            foreach (Match m in Literal.Matches(text)) said.Add(m.Groups[1].Value);
            foreach (Match ask in Asks.Matches(text))
                foreach (Match m in Literal.Matches(ask.Groups[2].Value))
                {
                    if (!asked.TryGetValue(name, out var ids)) asked[name] = ids = new HashSet<string>();
                    ids.Add(m.Groups[1].Value);
                    if (!parts.Exists(p => p.id == m.Groups[1].Value)) problems.Add($"{name}.cs asks for the part \"{m.Groups[1].Value}\", which doesn't exist");
                }
        }
        var talks = AssetDatabase.FindAssets("t:TextAsset", new[] { TalkCheck.Root.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Select(Path.GetFileNameWithoutExtension)
            .Where(f => f != "People").Select(Talks.FileOf).Where(f => f != null).SelectMany(f => f.talks).ToDictionary(t => t.id);
        var set = new HashSet<string>(talks.Values.SelectMany(t => t.steps.Where(s => s.kind == TalkStep.Kind.Set).Select(s => s.word).Concat(t.lines.SelectMany(l => l.choices).Select(c => c.setFlag)).Append(t.PlayedFlag)));
        set.UnionWith(parts.Where(p => p.PlaysTalk).Select(p => p.done));
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToDictionary(s => Path.GetFileNameWithoutExtension(s.path), s => File.ReadAllText(s.path));
        string data = string.Join("\n", scenes.Values);

        // Set by a talk, named in the code, standing in a scene, or put together from a name by the code that sets it.
        bool Known(string flag) => set.Contains(flag) || said.Contains(flag) || Regex.IsMatch(data, $": {flag}\r?$", RegexOptions.Multiline)
            || flag.StartsWith("Place_") && WorldPlaces.Find(flag[6..]) != null
            || Regex.Match(flag, "^(Taken|Chest)_(.+)$") is { Success: true } once && (said.Contains(once.Groups[2].Value) || data.Contains($"onceId: {once.Groups[2].Value}"))
            || Regex.Match(flag, "^Picked_(.+)$") is { Success: true } picked && Enum.TryParse(picked.Groups[1].Value, out EquipSlot _)
            || flag.StartsWith("Affinity_") || Regex.IsMatch(flag, "_(Lost|FirstTry|StillBeaten)$") && data.Contains("beatenFlag: " + flag[..flag.LastIndexOf('_')]);

        var surely = new Dictionary<StoryPart, HashSet<StoryPart>>();
        foreach (var part in parts)
        {
            string here = StoryParser.Link(part.file, part.source) + part.id + ": ";
            void Bad(string why) => problems.Add(here + why);

            foreach (string flag in part.flags.Append(part.done).Append(part.nightUntil).Concat(part.when.Select(w => w.flag)).Where(f => !string.IsNullOrEmpty(f)).Distinct())
                if (!Known(flag)) Bad($"nothing sets the flag \"{flag}\"");
            foreach (var twin in parts.Where(p => p != part && p.done == part.done && string.CompareOrdinal(part.id, p.id) < 0)) Bad($"has the same \"done\" as {twin.id}: both are over at once");

            // Can it start at all?
            if (InCircle(part)) Bad("can never start: it comes after itself");
            else if (!Starts(part, new HashSet<StoryPart>())) Bad("can never start: no way leads here from a new game");
            var over = Surely(part, surely);
            foreach (var w in part.when.Where(w => w.flag != null))
            {
                var by = over.FirstOrDefault(p => p.done == w.flag || p.flags.Contains(w.flag));
                if (w.not && by != null) Bad($"can never start: it needs \"{w}\", but {by.id} is over by then");
                if (part.when.Exists(o => o.flag == w.flag && o.not != w.not)) Bad($"can never start: \"{w}\" and the opposite");
                if (w.not || by != null) continue;
                var owners = parts.Where(p => p.done == w.flag || p.flags.Contains(w.flag)).ToList();
                if (owners.Count > 0 && owners.TrueForAll(o => o == part || Surely(o, surely).Contains(part))) Bad($"can never start: \"{w.flag}\" only comes with {owners[0].id}, later in the story");
            }
            foreach (var w in part.when.Where(w => w.person != null))
                if (TalkCheck.Person(w.person) == null) Bad($"nobody called \"{w.person}\" has affinity");

            // Where and what
            if (part.fromZone != null && !scenes.ContainsKey(part.fromZone)) Bad($"there is no zone \"{part.fromZone}\"");
            if (part.zone == null) Bad("no \"place:\"");
            else if (!scenes.TryGetValue(part.zone, out string scene)) Bad($"there is no zone \"{part.zone}\"");
            else
            {
                if (part.near != null && !scene.Contains($"id: {part.near}")) Bad($"no QuestTarget \"{part.near}\" in {part.zone}");
                if (part.near != null && !part.PlaysTalk) Bad("\"near:\" is only for a talk");
                if (part.PlaysTalk)
                {
                    var versions = talks.Values.Where(t => t.id == part.plays || t.id.StartsWith(part.plays + "-")).ToList();
                    if (versions.Count == 0) Bad($"there is no talk \"{part.plays}\"");
                    else if (versions.Exists(t => t.subtitle || t.summary)) Bad($"{part.plays} is a subtitle or a skip text: it needs a scene script");
                    else if (versions.TrueForAll(t => t.when.Count > 0 || t.once)) Bad($"every version of {part.plays} has a @when or @once: it may never play");
                }
                else if (part.plays != null)
                {
                    string script = AssetDatabase.FindAssets(part.plays + " t:MonoScript", new[] { Code }).FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == part.plays);
                    if (script == null) Bad($"there is no script {part.plays}");
                    else if (!scene.Contains(script)) Bad($"{part.plays} is not in the scene {part.zone}");
                    else if (!asked.TryGetValue(part.plays, out var ids) || !ids.Contains(part.id)) Bad($"{part.plays}.cs never asks for it");
                }
            }
        }
    }

    static bool InCircle(StoryPart part)
    {
        var seen = new HashSet<StoryPart>();
        var open = new Stack<StoryPart>(part.before);
        while (open.Count > 0)
        {
            var p = open.Pop();
            if (p == part) return true;
            if (seen.Add(p)) foreach (var b in p.before) open.Push(b);
        }
        return false;
    }

    static bool Starts(StoryPart part, HashSet<StoryPart> seen) => part.after.Contains(StoryPart.Start) || seen.Add(part) && part.before.Exists(b => Starts(b, seen));

    // ------------------------------------------------------------ the index

    static void WriteIndex(List<StoryPart> parts)
    {
        var b = new StringBuilder("# The story in order\n\nWritten by Unity, don't edit. Files: `Assets/_Project/Story/Resources/Story/`, the name before the first `_`.\nid | what happens | place, time | what plays | needs besides the part before | over with the flag | next\n");
        string file = null;
        foreach (var part in parts)
        {
            if (part.file != file) b.Append($"\n## {file = part.file}\n");
            var next = parts.Where(p => p.before.Contains(part)).Select(p => p.id).ToList();
            string time = !part.night ? "by the clock" : part.nightUntil == null ? "night" : "night until " + part.nightUntil;
            b.Append(string.Join(" | ", part.id, part.words, $"{part.zone}, {time}", part.plays ?? "the player",
                part.when.Count == 0 ? "-" : string.Join(" and ", part.when), part.done, next.Count == 0 ? "(end)" : string.Join(" or ", next)) + "\n");
        }
        string text = b.ToString();
        if (File.Exists(Index) && File.ReadAllText(Index).Replace("\r", "") == text) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Index));
        File.WriteAllText(Index, text, new UTF8Encoding(false));
    }
}
