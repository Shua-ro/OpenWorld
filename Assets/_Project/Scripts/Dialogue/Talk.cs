using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One conversation, read from a text file in Dialogue/Resources/Talks. The format: Tools/Dialogue_System/RULES.md.</summary>
public class Talk
{
    public string id, file;
    public int source;                  // its line in the file, for messages
    public bool dark;                   // spoken in the dark: hers is a dark shape, his is very dark
    public bool canLeave;               // Esc closes it
    public bool subtitle, alone;        // small words at the bottom; alone = without a name, he talks to himself
    public bool summary;                // the text of the skip question
    public bool voiced;                 // every line needs a recording
    public bool once;
    public float auto;                  // above 0: goes on by itself after this many seconds, the game doesn't stop
    public readonly List<Condition> when = new();
    public readonly List<TalkStep> steps = new();
    public readonly List<TalkLine> lines = new(); // only the spoken ones, in the order of the file
    public readonly Dictionary<string, int> labels = new(); // name -> step

    public string PlayedFlag => "Played_" + id;

    /// <summary>It may be played now.</summary>
    public bool Fits => when.TrueForAll(c => c.Holds) && !(once && StoryFlags.Has(PlayedFlag));
}

public class TalkStep
{
    public enum Kind { Line, Mark, Set, GoTo, End }

    public Kind kind;
    public TalkLine line;
    public string word;                 // the mark, the flag or the label
    public Condition when;              // GoTo only; null = always
    public int source;
}

public class TalkLine
{
    public int number;                  // from 0. The recording is called after it
    public Person person;
    public bool unknown;                // still "???", a dark shape
    public string face = "", text;      // as written: {name} is not filled in yet
    public string before = "";          // this face first, without words,
    public float beat;                  // for so many seconds
    public bool askName;                // the player types the hero's name after this line
    public bool lit;                    // in a dark talk: his face can be seen clearly for this line
    public string listens = "";         // while he says it, the one who listens wears this face, in one frame
    public float glare;                 // above 0: and is not dimmed, and the line stays at least this long
    public readonly List<(string who, string name)> emotes = new(); // bubbles that come with the line (Emote); who: a Person.id
    public readonly List<TalkChoice> choices = new();
    public int source;

    public bool IsThought => text.StartsWith("(");
}

public class TalkChoice
{
    public string text, goTo, setFlag;  // goTo: a label, or "end"
    public Condition when;              // null = always there
    public int source;
}

/// <summary>Somebody who can speak: a row in People.txt.</summary>
public class Person
{
    public const string Hero = "You";

    public string id, shows, faces;     // faces: whose pictures, a file in Talks/Faces
    public Sound sound = Sound.VoiceOther;
    public bool silent;
    public Color32 colour = new(245, 236, 226, 255); // of the name in a subtitle
    public int source;

    public bool IsHero => id == Hero;
}

/// <summary>"Flag", "not Flag", "Elda >= 20" (affinity points) or "date >= Jan 29" (also "<"; from year 2 on "Jan 29 2").</summary>
public class Condition
{
    public string flag, person;
    public bool not, below;
    public int points;
    public GameDate? date;

    public bool Holds => date is { } day ? DayClock.Today.Index >= day.Index != below : person != null ? Affinity.Of(person) >= points != below : StoryFlags.Has(flag) != not;

    /// <summary>Null if it can't be read.</summary>
    public static Condition Read(string text)
    {
        var words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (words[0] == "date" && words.Length > 1)
            return words[1] is ">=" or "<" && GameDate.TryRead(string.Join(" ", words, 2, words.Length - 2), out var day) ? new Condition { date = day, below = words[1] == "<" } : null;
        if (words.Length == 1) return new Condition { flag = words[0] };
        if (words.Length == 2 && words[0] == "not") return new Condition { flag = words[1], not = true };
        if (words.Length == 3 && words[1] is ">=" or "<" && int.TryParse(words[2], out int points))
            return new Condition { person = words[0], below = words[1] == "<", points = points };
        return null;
    }

    public override string ToString() => date != null ? $"date {(below ? "<" : ">=")} {date}" : person != null ? $"{person} {(below ? "<" : ">=")} {points}" : not ? "not " + flag : flag;
}
