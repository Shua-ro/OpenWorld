using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Every talk by its id. The id says where it is: Ashford_5_Tea is "Tea" in Talks/Ashford/Ashford_5.txt. A file is read when somebody first
/// asks for it and then kept.
/// </summary>
public static class Talks
{
    static readonly Dictionary<string, TalkParser.File> files = new();
    static readonly Dictionary<string, Dictionary<string, Sprite>> faces = new();
    static readonly Dictionary<string, Dictionary<string, Sprite>> classics = new(), wides = new(), widesBefore = new();
    static readonly Dictionary<string, string> wideSince = new();
    static Dictionary<string, Person> people;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Forget();

    /// <summary>Reads everything again when it is asked for: a text file was changed.</summary>
    public static void Forget()
    {
        files.Clear();
        faces.Clear();
        classics.Clear();
        wides.Clear();
        widesBefore.Clear();
        wideSince.Clear();
        people = null;
    }

    static Dictionary<string, Person> Everybody
    {
        get
        {
            if (people != null) return people;
            var problems = new List<TalkParser.Problem>();
            people = TalkParser.People(Resources.Load<TextAsset>("Talks/People").text, problems);
            foreach (var p in problems) Debug.LogError("[Talks] " + p);
            return people;
        }
    }

    /// <summary>A row of People.txt, or null.</summary>
    public static Person Somebody(string id) => Everybody.TryGetValue(id, out var one) ? one : null;

    /// <summary>All talks of one file, or null if there is no such file.</summary>
    public static TalkParser.File FileOf(string name)
    {
        if (files.TryGetValue(name, out var file)) return file;
        var text = Resources.Load<TextAsset>($"Talks/{name.Split('_')[0]}/{name}");
        if (text != null)
        {
            file = TalkParser.Read(name, text.text, Everybody);
            foreach (var p in file.problems) Debug.LogError("[Talks] " + p);
            Resources.UnloadAsset(text);
        }
        return files[name] = file;
    }

    /// <summary>Exactly this one. Null, and an error in the Console, if it doesn't exist.</summary>
    public static Talk Get(string id)
    {
        var talk = Of(id)?.Find(t => t.id == id);
        if (talk == null) Debug.LogError($"[Talks] There is no talk \"{id}\".");
        return talk;
    }

    /// <summary>The version to play now: the last one of Baker, Baker-Gate, Baker-Night... whose conditions hold. Null = nothing to say.</summary>
    public static Talk Pick(string id)
    {
        var versions = Of(id)?.FindAll(t => t.id == id || t.id.StartsWith(id + "-"));
        if (versions == null || versions.Count == 0) { Debug.LogError($"[Talks] There is no talk \"{id}\"."); return null; }
        return versions.FindLast(t => t.Fits);
    }

    static List<Talk> Of(string id)
    {
        int cut = string.IsNullOrEmpty(id) ? -1 : id.LastIndexOf('_');
        return cut < 0 ? null : FileOf(id[..cut])?.talks;
    }

    /// <summary>The words of a summary.</summary>
    public static string Words(string id) => Get(id)?.lines[0].text ?? "";

    /// <summary>While the screen is still dark: reads these files and loads the pictures of everybody in them.</summary>
    public static void Prepare(params string[] names)
    {
        foreach (var name in names)
            foreach (var line in FileOf(name)?.talks.SelectMany(t => t.lines) ?? Enumerable.Empty<TalkLine>())
                { FaceOf(line); FaceOf(line, line.before); }
    }

    /// <summary>The picture of a line, or null.</summary>
    public static Sprite FaceOf(TalkLine line) => FaceOf(line, line.face);

    /// <summary>Another face of the one who says it, or null.</summary>
    public static Sprite FaceOf(TalkLine line, string name) => FaceOf(line.person, name);

    static Dictionary<string, Sprite> ByName(Sprite[] pictures) =>
        (pictures ?? System.Array.Empty<Sprite>()).Where(f => f != null).ToDictionary(f => f.name);

    static readonly Dictionary<string, string> Nearest = new()
    {
        { "Swordsman_soft_smile", "half_smile" }, { "Swordsman_smile", "half_smile" }, { "Swordsman_awkward_laugh", "awkward" }, { "Swordsman_focus", "resolute" },
        { "Swordsman_disgust", "uneasy" }, { "Swordsman_suspicious", "uneasy" }, { "Swordsman_afraid", "scared" },
        { "Elda_embarrassed", "anxious" }, { "Elda_stunned", "anxious" }, { "Elda_shocked", "anxious" }, { "Elda_scared", "anxious" }, { "Elda_worried", "anxious" },
        { "Elda_teasing", "polite_smile" }, { "Elda_shop_smile", "polite_smile" }, { "Elda_reluctant_smile", "polite_smile" }, { "Elda_upset", "sad" },
        { "Elda_furious", "commanding" }, { "Elda_hidden_turned", "hidden_back" },
    };

    /// <summary>A face of this person, or null.</summary>
    public static Sprite FaceOf(Person person, string name)
    {
        string whose = person.faces;
        if (name == "" || string.IsNullOrEmpty(whose)) return null;
        if (!faces.TryGetValue(whose, out var all))
        {
            var file = Resources.Load<TalkFaces>("Talks/Faces/" + whose);
            faces[whose] = all = ByName(file == null ? null : file.faces);
            classics[whose] = ByName(file == null ? null : file.classic);
            wides[whose] = ByName(file == null ? null : file.wide);
            widesBefore[whose] = ByName(file == null ? null : file.wideBefore);
            wideSince[whose] = file == null ? null : file.wideSince;
        }
        // A name must be in the new set; the classic set only takes its place.
        if (!all.TryGetValue(whose + "_" + name, out var face)) return null;
        var set = string.IsNullOrEmpty(wideSince[whose]) || StoryFlags.Shown(wideSince[whose]) ? wides[whose] : widesBefore[whose];
        if (GameSettings.NewPortraits && set.Count > 0)
        {
            if (set.TryGetValue(face.name, out var wide)) return wide;
            // Not drawn wide: the nearest one, never the close-up (it would jump in size, and in the cape he would be back in his hoodie).
            return set.TryGetValue(whose + "_" + (Nearest.TryGetValue(whose + "_" + name, out string near) ? near : whose == "Elda" ? "unimpressed" : whose == "Swordsman" ? "serious" : "calm"), out wide) ? wide : face;
        }
        return !GameSettings.NewPortraits && classics[whose].TryGetValue(face.name, out var old) ? old : face;
    }
}
