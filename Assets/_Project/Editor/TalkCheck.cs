using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > OpenWorld > Check Talks: reads every talk like the game does and looks for what doesn't fit together: faces, people, flags, marks,
/// recordings, and who plays what. A changed text file is checked by itself as soon as Unity sees it, and the index is written again.
/// </summary>
public class TalkCheck : AssetPostprocessor
{
    public const string Root = "Assets/_Project/Dialogue/Resources/Talks/";
    const string Code = "Assets/_Project/Scripts", Voices = "Assets/_Project/Resources/Voice/", Recorded = "Tools/Voice/recorded.txt", Index = "Tools/Dialogue_System/INDEX.md";
    const int Long = 180; // letters: more than this gets a small font in the box

    static readonly Regex Literal = new("\"([^\"\\\\\n]*)\""), Plays = new(@"\b(Say|Skippable|Talks\.(Get|Pick|Words))\("), IdShape = new("^[A-Za-z][A-Za-z0-9]*(_[A-Za-z0-9]+)*_[A-Za-z0-9]+(-[A-Za-z0-9]+)?$");

    /// <summary>What the last check found.</summary>
    public static readonly List<string> Errors = new(), Warnings = new();

    static Dictionary<string, Person> people;
    static List<TalkParser.File> files;

    // ------------------------------------------------------------ by itself

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        var changed = imported.Concat(deleted).Concat(moved).Where(p => p.StartsWith(Root)).ToList();
        if (changed.Count == 0) return;
        Talks.Forget();
        Read();
        CheckFiles();
        foreach (string e in Errors.Where(e => changed.Any(c => e.Contains(Path.GetFileName(c))))) Debug.LogError("[Talks] " + e);
        WriteIndex();
    }

    // ------------------------------------------------------------ the whole check

    [MenuItem("Tools/OpenWorld/Check Talks")]
    public static void Check()
    {
        Read();
        CheckFiles();
        CheckUse();
        CheckVoices();
        WriteIndex();
        foreach (string w in Warnings) Debug.LogWarning("[Talks] " + w);
        foreach (string e in Errors) Debug.LogError("[Talks] " + e);
        Debug.Log($"[Talks] {files.Sum(f => f.talks.Count)} talks, {files.Sum(f => f.talks.Sum(t => t.lines.Count))} lines in {files.Count} files: {Errors.Count} errors, {Warnings.Count} warnings.");
    }

    static string At(string file, int line) => $"<a href=\"{PathOf(file)}\" line=\"{line}\">{file}.txt:{line}</a>: ";
    static string PathOf(string file) => file == "People" ? Root + "People.txt" : $"{Root}{file.Split('_')[0]}/{file}.txt";
    static IEnumerable<Talk> All => files.SelectMany(f => f.talks);

    static void Read()
    {
        Errors.Clear();
        Warnings.Clear();
        var problems = new List<TalkParser.Problem>();
        people = TalkParser.People(File.ReadAllText(Root + "People.txt"), problems);
        files = new List<TalkParser.File>();
        foreach (string path in Directory.GetFiles(Root, "*.txt", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(Order, System.StringComparer.Ordinal))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name == "People") continue;
            if (path != PathOf(name)) Errors.Add($"{path}: must be {PathOf(name)}, or no id finds it");
            var file = TalkParser.Read(name, File.ReadAllText(path), people);
            files.Add(file);
            problems.AddRange(file.problems);
        }
        Errors.AddRange(problems.Select(p => At(p.file, p.line) + p.text));
    }

    // Ashford_10 after Ashford_9.
    static string Order(string path) => Regex.Replace(path, "[0-9]+", m => m.Value.PadLeft(4, '0'));

    static void CheckFiles()
    {
        var faces = new Dictionary<string, HashSet<string>>();
        foreach (var one in people.Values.Where(p => !string.IsNullOrEmpty(p.faces)))
        {
            var file = AssetDatabase.LoadAssetAtPath<TalkFaces>($"{Root}Faces/{one.faces}.asset");
            if (file == null) Errors.Add(At("People", one.source) + $"no Faces/{one.faces}.asset. Run Refresh Talk Faces");
            else faces[one.faces] = file.faces.Where(f => f != null).Select(f => f.name).ToHashSet();
        }
        foreach (var talk in All)
        {
            foreach (var line in talk.lines)
            {
                if (line.listens != "" && !talk.lines.Exists(o => !o.person.IsHero && Talks.FaceOf(o.person, line.listens) != null))
                    Errors.Add(At(talk.file, line.source) + $"nobody in {talk.id} has the face \"{line.listens}\" (@listener)");
                foreach (var (who, name) in line.emotes)
                {
                    if (!Emote.Exists(name)) Errors.Add(At(talk.file, line.source) + $"there is no bubble \"{name}\" in Resources/Emotes (@emote)");
                    if (!people.TryGetValue(who, out var person) || person.silent) Errors.Add(At(talk.file, line.source) + $"\"{who}\" can't have a bubble (@emote)");
                }
                foreach (string face in new[] { line.face, line.before })
                    if (face != "" && !(line.person.faces != null && faces.TryGetValue(line.person.faces, out var known) && known.Contains(line.person.faces + "_" + face)))
                        Errors.Add(At(talk.file, line.source) + $"no face \"{face}\" for {line.person.id}");
                if (line.text.Length > Long && !talk.summary) Warnings.Add(At(talk.file, line.source) + $"{line.text.Length} letters: the font gets smaller");
            }
            foreach (var (when, at) in Conditions(talk).Where(c => c.when.person != null))
                if (Person(when.person) == null) Errors.Add(At(talk.file, at) + $"nobody called \"{when.person}\" has affinity");
            if (talk.file.StartsWith("Start_"))
            {
                if (talk.subtitle || talk.summary) Errors.Add(At(talk.file, talk.source) + "a talk that starts by itself needs the box");
                if (!EditorBuildSettings.scenes.Any(s => Path.GetFileNameWithoutExtension(s.path) == talk.file[6..])) Errors.Add(At(talk.file, talk.source) + $"there is no zone \"{talk.file[6..]}\"");
            }
        }
    }

    static IEnumerable<(Condition when, int at)> Conditions(Talk talk) =>
        talk.when.Select(w => (w, talk.source))
            .Concat(talk.steps.Where(s => s.when != null).Select(s => (s.when, s.source)))
            .Concat(talk.lines.SelectMany(l => l.choices).Where(c => c.when != null).Select(c => (c.when, c.source)));

    static IEnumerable<(string flag, int at)> Sets(Talk talk) =>
        talk.steps.Where(s => s.kind == TalkStep.Kind.Set).Select(s => (s.word, s.source))
            .Concat(talk.lines.SelectMany(l => l.choices).Where(c => c.setFlag != null).Select(c => (c.setFlag, c.source)));

    internal static AffinityData Person(string id) => AssetDatabase.FindAssets("t:AffinityData").Select(g => AssetDatabase.LoadAssetAtPath<AffinityData>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(a => a.id == id);

    // ------------------------------------------------------------ who plays what, flags and marks

    static void CheckUse()
    {
        var ids = All.Select(t => t.id).ToHashSet();
        var used = new HashSet<string>();
        var literals = new HashSet<string>(); // every text in the code: flags and marks
        void Use(string id, string where)
        {
            if (ids.Contains(id) || ids.Any(i => i.StartsWith(id + "-"))) used.Add(id);
            else Errors.Add($"{where}: there is no talk \"{id}\"");
        }

        foreach (string path in Directory.GetFiles(Code, "*.cs", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')))
        {
            int row = 0;
            foreach (string line in File.ReadLines(path))
            {
                row++;
                if (line.TrimStart().StartsWith("//")) continue;
                string here = $"<a href=\"{path}\" line=\"{row}\">{Path.GetFileName(path)}:{row}</a>";
                bool plays = Plays.IsMatch(line), prepares = line.Contains("Talks.Prepare(");
                foreach (Match m in Literal.Matches(line))
                {
                    literals.Add(m.Groups[1].Value);
                    if (prepares) { if (!files.Exists(f => f.name == m.Groups[1].Value)) Errors.Add($"{here}: there is no file \"{m.Groups[1].Value}\""); }
                    else if (plays && IdShape.IsMatch(m.Groups[1].Value)) Use(m.Groups[1].Value, here);
                }
            }
        }

        // Scenes, prefabs and data: ids stand in fields called talkId; flags anywhere.
        var asked = All.SelectMany(t => Conditions(t).Where(c => c.when.flag != null).Select(c => (c.when.flag, talk: t, c.at))).ToList();
        var set = All.SelectMany(t => Sets(t).Select(s => (s.flag, talk: t, s.at))).ToList();
        var wanted = asked.Select(a => a.flag).Concat(set.Select(s => s.flag)).ToHashSet();
        var inData = new HashSet<string>();
        foreach (string path in AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
        {
            if (!path.EndsWith(".unity") && !path.EndsWith(".prefab") && !path.EndsWith(".asset")) continue;
            string all = File.ReadAllText(path);
            if (!all.Contains("talkId: ") && !wanted.Any(all.Contains)) continue; // nearly every file: much faster than its lines
            foreach (string line in all.Split('\n'))
            {
                int colon = line.IndexOf(": ", System.StringComparison.Ordinal);
                if (colon > 0 && line[..colon].EndsWith("talkId") && line.Length > colon + 2) Use(line[(colon + 2)..].Trim(), Path.GetFileName(path));
                if (wanted.Count == 0) continue;
                string value = line[(colon > 0 ? colon + 2 : 0)..].Trim(' ', '-');
                if (wanted.Contains(value)) inData.Add(value);
            }
        }

        foreach (var talk in All)
        {
            bool isUsed = used.Contains(talk.id) || used.Contains(talk.id.Split('-')[0]) || talk.file.StartsWith("Start_") || talk.file.EndsWith("_Daily"); // a talk of the day: AffinityData.dailyFile
            if (!isUsed) Warnings.Add(At(talk.file, talk.source) + $"nobody plays {talk.id}");
            foreach (var step in talk.steps.Where(s => s.kind == TalkStep.Kind.Mark && !literals.Contains(s.word))) Warnings.Add(At(talk.file, step.source) + $"no scene knows @mark {step.word}");
        }
        foreach (var (flag, talk, at) in asked)
            if (!set.Exists(s => s.flag == flag) && !literals.Contains(flag) && !inData.Contains(flag) && !Computed(flag, ids)) Errors.Add(At(talk.file, at) + $"nothing sets the flag \"{flag}\"");
        foreach (var (flag, talk, at) in set)
            if (!asked.Exists(a => a.flag == flag) && !literals.Contains(flag) && !inData.Contains(flag)) Warnings.Add(At(talk.file, at) + $"nobody asks for the flag \"{flag}\"");
    }

    static bool Computed(string flag, HashSet<string> ids)
    {
        if (flag.StartsWith("Played_")) return ids.Contains(flag[7..]);
        var m = Regex.Match(flag, "^Affinity_([^_]+)_(.+)$");
        var person = m.Success ? Person(m.Groups[1].Value) : null;
        return person != null && (m.Groups[2].Value is "Skipped" or "Listened" || person.steps.Any(s => s.name == m.Groups[2].Value));
    }

    // ------------------------------------------------------------ recordings. Ashford_5_Tea_2.mp3 is the second spoken line of Ashford_5_Tea

    static string Flat(string words) => Regex.Replace(words, @"\s+", " ").Trim();

    static Dictionary<string, (Talk talk, TalkLine line)> SpokenLines() =>
        All.Where(t => !t.summary).SelectMany(t => t.lines.Select(l => (t, l))).GroupBy(x => $"{x.t.id}_{x.l.number + 1}").ToDictionary(g => g.Key, g => (g.First().t, g.First().l));

    static List<string> VoiceFiles() => Directory.GetFiles(Voices).Where(f => Path.GetExtension(f) is ".mp3" or ".wav" or ".ogg").Select(f => f.Replace('\\', '/')).OrderBy(f => f, System.StringComparer.Ordinal).ToList();

    static string Fingerprint(string path)
    {
        using var md5 = MD5.Create();
        return System.BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(path))).Replace("-", "")[..16];
    }

    // fingerprint of the sound -> the words it says
    static Dictionary<string, string> Known() => !File.Exists(Recorded) ? new() :
        File.ReadLines(Recorded).Where(l => l != "" && l[0] != '#').Select(l => l.Split(new[] { " | " }, 3, System.StringSplitOptions.None)).Where(p => p.Length == 3)
            .GroupBy(p => p[1]).ToDictionary(g => g.Key, g => g.First()[2]);

    // Which line has the words of this recording now, or null. The same words can stand in two talks: then the one it was in.
    static string PlaceOf(string says, string name, Dictionary<string, (Talk talk, TalkLine line)> lines)
    {
        var places = lines.Where(l => Flat(l.Value.line.text) == says).Select(l => l.Key).ToList();
        return places.Count == 1 ? places[0] : places.FirstOrDefault(p => p[..p.LastIndexOf('_')] == name[..name.LastIndexOf('_')]);
    }

    static void CheckVoices()
    {
        var lines = SpokenLines();
        var known = Known();
        var rows = new List<string>();
        var have = new HashSet<string>();
        foreach (string path in VoiceFiles())
        {
            string name = Path.GetFileNameWithoutExtension(path), print = Fingerprint(path);
            have.Add(name);
            bool there = lines.TryGetValue(name, out var at);
            string now = there ? Flat(at.line.text) : null;
            if (!known.TryGetValue(print, out string says)) says = now; // never seen: it says what stands there
            if (says != null) rows.Add($"{name} | {print} | {says}");
            if (there && says == now) continue;
            string other = says == null ? null : PlaceOf(says, name, lines);
            string place = there ? At(at.talk.file, at.line.source) : "";
            Errors.Add($"{place}the recording {name} {(there ? "says other words" : "belongs to no line")}{(other != null ? $"; its words are now {other}. Run Rename Moved Recordings" : says != null ? $": \"{says}\"" : "")}");
        }
        foreach (var talk in All.Where(t => t.voiced))
            foreach (var line in talk.lines.Where(l => !have.Contains($"{talk.id}_{l.number + 1}") && !l.text.Contains("{name}") && l.text != "..."))
                Errors.Add(At(talk.file, line.source) + $"no recording {talk.id}_{line.number + 1}");
        Write(Recorded, "# Written by Check Talks: recording | fingerprint of the sound | the words it says.\n# The words of a line changed, but the recording is still right? Delete its row here.\n" + string.Join("\n", rows) + "\n");
    }

    [MenuItem("Tools/OpenWorld/Rename Moved Recordings")]
    public static void RenameRecordings()
    {
        Read();
        var lines = SpokenLines();
        var known = Known();
        var moves = new List<(string from, string to)>();
        foreach (string path in VoiceFiles())
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (!known.TryGetValue(Fingerprint(path), out string says) || (lines.TryGetValue(name, out var at) && Flat(at.line.text) == says)) continue;
            string to = PlaceOf(says, name, lines);
            if (to != null) moves.Add((name, to));
        }
        var stays = VoiceFiles().Select(Path.GetFileNameWithoutExtension).Except(moves.Select(m => m.from)).ToHashSet();
        if (moves.Exists(m => stays.Contains(m.to)) || moves.Select(m => m.to).Distinct().Count() < moves.Count) { Debug.LogError("[Talks] Two recordings want the same name: nothing was renamed."); return; }
        string Full(string name) => VoiceFiles().First(f => Path.GetFileNameWithoutExtension(f) == name);
        foreach (var (from, _) in moves) AssetDatabase.RenameAsset(Full(from), "moving_" + from); // first out of each other's way
        foreach (var (from, to) in moves) AssetDatabase.RenameAsset(Full("moving_" + from), to);
        Debug.Log($"[Talks] {moves.Count} recordings renamed. {string.Join(", ", moves.Select(m => m.from + " -> " + m.to))}");
    }

    // ------------------------------------------------------------ the index

    static void WriteIndex()
    {
        var b = new StringBuilder("# All talks\n\nWritten by Unity, don't edit. The id without its last part is the file: `Assets/_Project/Dialogue/Resources/Talks/Ashford/Ashford_5.txt` has `Ashford_5_Tea`.\nRow: id | who | lines | how, conditions, flags it sets\n");
        foreach (var file in files)
        {
            b.Append($"\n## {file.name}: {file.place}. {file.time}\n");
            foreach (var talk in file.talks)
            {
                var notes = new List<string>();
                if (talk.summary) notes.Add("skip text");
                if (talk.subtitle) notes.Add("subtitle");
                if (talk.voiced) notes.Add("voiced");
                if (talk.dark) notes.Add("dark");
                if (talk.auto > 0f) notes.Add("goes on by itself");
                if (talk.once) notes.Add("once");
                if (talk.lines.Exists(l => l.askName)) notes.Add("asks the name");
                if (talk.lines.Exists(l => l.choices.Count > 0)) notes.Add("choices");
                notes.AddRange(talk.when.Select(w => "when " + w));
                notes.AddRange(Sets(talk).Select(s => "sets " + s.flag));
                b.Append($"{talk.id} | {string.Join(", ", talk.lines.Select(l => l.person.id).Distinct())} | {talk.lines.Count} | {string.Join(", ", notes)}".TrimEnd() + "\n");
            }
        }
        Write(Index, b.ToString());
    }

    static void Write(string path, string text)
    {
        if (File.Exists(path) && File.ReadAllText(path).Replace("\r", "") == text) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }
}
