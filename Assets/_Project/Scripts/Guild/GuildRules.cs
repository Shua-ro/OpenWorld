using UnityEngine;

/// <summary>
/// Every number and every place behind the Guild's gates (card 105), in one file. What they mean: Tools/Redesign/World_Map/SYSTEM.md.
/// The gates themselves: <see cref="GuildGates"/>.
/// </summary>
public static class GuildRules
{
    /// <summary>Open at a time, not counting one that is shown but locked.</summary>
    public const int Open = 3;
    /// <summary>Hours after a gate is cleared until a new one opens.</summary>
    public const float NewAfterFrom = 18f, NewAfterTo = 30f;
    /// <summary>In percent. Really one rank higher than posted.</summary>
    public const float WrongRank = 10f;
    /// <summary>In percent, each time a gate opens: one above his rank shows too. It is gone after so many days.</summary>
    public const float LockedOne = 25f;
    public const int LockedDays = 3;
    public const int PointsForC = 10;

    /// <summary>In percent: a gate of his own rank, of one below (most of them: a gate is meant for four), of two below.</summary>
    public static readonly (int below, float share)[] Ranks = { (1, 72f), (2, 15f), (0, 13f) };

    /// <summary>What a cleared gate counts towards C Rank, by its true rank.</summary>
    public static int Points(Grade rank) => rank switch { Grade.F => 0, Grade.E => 1, _ => 2 };

    /// <summary>In bronze, by its true rank.</summary>
    public static int Pay(Grade rank) => rank switch { Grade.F => 40, Grade.E => 100, Grade.D => 300, _ => 800 };

    /// <summary>How strong everything in a gate of this rank is, against an E gate.</summary>
    static float LifeOf(Grade rank) => rank switch { Grade.F => 0.7f, Grade.E => 1f, Grade.D => 1.8f, _ => 3f };
    static float DamageOf(Grade rank) => rank switch { Grade.F => 0.7f, Grade.E => 1f, Grade.D => 1.5f, _ => 2.2f };

    /// <summary>What life and damage are multiplied by. made = the rank it was made for.</summary>
    public static float Life(Grade gate, Grade made) => LifeOf(gate) / LifeOf(made);
    public static float Damage(Grade gate, Grade made) => DamageOf(gate) / DamageOf(made);

    /// <summary>Which stone, when an enemy drops one, by the gate's true rank. Always by chance: a higher gate only makes better ones likelier.
    /// An E gate is as everywhere (<see cref="LootRules.Stones"/>), a D gate as outside at night. How often a stone drops at all stays the same.</summary>
    public static (Grade grade, float share)[] Stones(Grade rank) => rank switch
    {
        Grade.F => new[] { (Grade.F, 96f), (Grade.E, 3.8f), (Grade.D, 0.2f) },
        Grade.E => LootRules.Stones,
        Grade.D => NightRules.Stones,
        Grade.C => new[] { (Grade.F, 68f), (Grade.E, 28f), (Grade.D, 4f) },
        _ => new[] { (Grade.F, 52f), (Grade.E, 40f), (Grade.D, 8f) },
    };

    /// <summary>The same in words, for the map.</summary>
    public static string StoneWords(Grade posted) => posted switch { Grade.F => "Poor odds", Grade.E => "Normal odds", Grade.D => "Better odds", Grade.C => "Great odds", _ => "Best odds" };

    /// <summary>A dungeon a gate can lead into: its scene, and what the Guild says was seen inside.</summary>
    public readonly struct Layout
    {
        public readonly string scene, seen;
        public Layout(string scene, string seen) => (this.scene, this.seen) = (scene, seen);
    }

    /// <summary>Only add at the end: saves keep the number.</summary>
    public static readonly Layout[] Layouts = { new("DGrade", "Slimes"), new("ERankGate", "Skeletons") };

    /// <summary>A place where a gate can open. at: on the map picture (1280x960, from the top left), the gate's foot.</summary>
    public readonly struct Spot
    {
        public readonly string name;
        public readonly Vector2 at;
        public readonly bool caldmere; // only once the fog is gone from the rest of the empire
        public Spot(string name, float x, float y, bool caldmere = false) => (this.name, at, this.caldmere) = (name, new Vector2(x, y), caldmere);
    }

    /// <summary>Only add at the end: saves keep the number.</summary>
    public static readonly Spot[] Spots =
    {
        new("Hill Mine Gate", 1022, 462), new("Birch Gate", 1014, 318), new("West Cliff Gate", 938, 334), new("Three Peaks Gate", 942, 284),
        new("East Coast Gate", 1146, 402), new("Old Wood Gate", 1076, 316), new("South Road Gate", 1082, 446), new("River Mouth Gate", 944, 392),
        new("North Shore Gate", 1124, 346), new("Meadow Gate", 1100, 410), new("Inlet Gate", 976, 344), new("Forest Edge Gate", 978, 430),
        new("Mill Gate", 1152, 462),
        new("Crown Road Gate", 950, 560, true), new("Harbour Gate", 866, 580, true), new("South Hills Gate", 868, 690, true),
        new("Border Gate", 812, 720, true), new("Vineyard Gate", 1066, 582, true), new("Lowland Gate", 944, 622, true),
    };

    // How the last party did. A gate that is really one rank higher always has one of the bad ones, a right one never.
    public static readonly string[] Fine = { "All 4 back", "3 of 4 back", "Nobody yet" }, Bad = { "1 of 4 back", "Nobody back" };
}
