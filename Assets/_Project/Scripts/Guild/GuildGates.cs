using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

/// <summary>One gate on the Guild's map. In the save file.</summary>
[Serializable]
public class GuildGate
{
    public int id, spot, layout;       // spot and layout: numbers in GuildRules
    public Grade posted, real;
    public string lastParty = "";
    public bool cleared, paid;
    public float goneAt;               // one above his rank is only there until then. 0 = until it is cleared

    public string Name => GuildRules.Spots[spot].name;
    public Vector2 At => GuildRules.Spots[spot].at;
    public GuildRules.Layout Layout => GuildRules.Layouts[layout];
}

/// <summary>All the Guild remembers. In the save file.</summary>
[Serializable]
public class GuildBook
{
    public List<GuildGate> gates = new();
    public List<float> opensAt = new();   // when the next ones open, in game minutes since the calendar began
    public int nextId = 1, lastSpot = -1, points, chosen, inside; // chosen and inside: a gate's id, 0 = none
}

/// <summary>
/// The gates on the Guild's map (card 105): which are open, which one he has chosen and is in, what clearing one brings. New ones open by
/// themselves. Numbers and places: <see cref="GuildRules"/>; the map: <see cref="GuildMapScreen"/>; the rules in words: Tools/Redesign/World_Map/SYSTEM.md.
/// </summary>
public static class GuildGates
{
    /// <summary>He has his card (card 103 sets it): from then on the clerk opens the map.</summary>
    public const string Registered = "Guild_Registered";
    /// <summary>He is C Rank: the fog is gone from the rest of the Caldmere Empire.</summary>
    public const string RankC = "Guild_RankC";

    public static GuildBook Book { get; private set; } = new();
    static Random dice = new();
    static bool throughGate; // he walks into the chosen gate right now

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Load(null); dice = new Random(); }

    /// <summary>From a save, or null for none.</summary>
    public static void Load(GuildBook saved)
    {
        Book = saved ?? new GuildBook();
        throughGate = false;
        // Places or dungeons this version of the game doesn't have.
        Book.gates.RemoveAll(g => g.spot < 0 || g.spot >= GuildRules.Spots.Length || g.layout < 0 || g.layout >= GuildRules.Layouts.Length);
    }

    /// <summary>The Guild sends him now. Before that the gate place belongs to the story (<see cref="RankStory"/>).</summary>
    public static bool AtWork => StoryFlags.Has(Registered);

    public static Grade HisRank => StoryFlags.Has(RankC) ? Grade.C : Grade.D;
    public static float Now => DayClock.Today.Index * DayClock.WholeDay + DayClock.Minute;
    static GuildGate Find(int id) => id == 0 ? null : Book.gates.Find(g => g.id == id);

    /// <summary>The gate he rides to or stands before.</summary>
    public static GuildGate Chosen => Find(Book.chosen);
    /// <summary>The gate he is in; also while he is in town and his own portal leads back into it.</summary>
    public static GuildGate Inside => Find(Book.inside);

    public static bool IsLocked(GuildGate gate) => gate.posted > HisRank;
    public static bool CanEnter(GuildGate gate) => gate != null && !gate.cleared && !IsLocked(gate);

    // ------------------------------------------------------------ opening

    /// <summary>Opens what is due and takes away what is over. Before the map is shown.</summary>
    public static void Refresh() => Refresh(Now, dice);

    /// <summary>The same at a given time, for the tests.</summary>
    public static void Refresh(float now, Random random)
    {
        Book.gates.RemoveAll(g => g.goneAt > 0f && now >= g.goneAt);
        foreach (var g in Book.gates.Where(g => !IsLocked(g))) g.goneAt = 0f; // he has the rank for it now: it stays
        foreach (var over in Book.gates.Where(g => g.cleared && g.paid && g.id != Book.inside).ToList()) Close(over);

        int waiting = Book.opensAt.RemoveAll(t => t <= now);
        int missing = GuildRules.Open - Book.gates.Count(g => !g.cleared && g.goneAt <= 0f) - Book.opensAt.Count;
        for (int i = 0; i < missing; i++)
        {
            if (!OpenOne(Roll(random), random)) break;
            if (waiting > 0 && random.NextDouble() * 100 < GuildRules.LockedOne && HisRank < Grade.S && !Book.gates.Exists(IsLocked)
                && OpenOne(HisRank + 1, random)) Book.gates[^1].goneAt = now + GuildRules.LockedDays * DayClock.WholeDay;
        }
    }

    // At most one of his own rank and one far below, so there is always something he can do alone.
    static Grade Roll(Random random)
    {
        float all = GuildRules.Ranks.Sum(r => r.share), at = (float)random.NextDouble() * all;
        foreach (var (below, share) in GuildRules.Ranks)
        {
            if ((at -= share) >= 0f) continue;
            Grade rank = HisRank - below;
            return below != 1 && Book.gates.Exists(g => !g.cleared && g.posted == rank) ? HisRank - 1 : rank;
        }
        return HisRank - 1;
    }

    static bool OpenOne(Grade posted, Random random)
    {
        var free = Enumerable.Range(0, GuildRules.Spots.Length).Where(i => i != Book.lastSpot && (HisRank >= Grade.C || !GuildRules.Spots[i].caldmere)
            && !Book.gates.Exists(g => g.spot == i)).ToList();
        if (free.Count == 0) return false;
        bool wrong = posted < Grade.S && random.NextDouble() * 100 < GuildRules.WrongRank;
        var words = wrong ? GuildRules.Bad : GuildRules.Fine;
        Book.gates.Add(new GuildGate
        {
            id = Book.nextId++, spot = free[random.Next(free.Count)], layout = random.Next(GuildRules.Layouts.Length),
            posted = posted, real = wrong ? posted + 1 : posted, lastParty = words[random.Next(words.Length)],
        });
        return true;
    }

    static void Close(GuildGate gate)
    {
        Book.gates.Remove(gate);
        Book.lastSpot = gate.spot;
        if (Book.chosen == gate.id) Book.chosen = 0;
        string end = Tag(gate); // its chests and bottles
        foreach (string flag in StoryFlags.All().Where(f => f.EndsWith(end, StringComparison.Ordinal))) StoryFlags.Clear(flag);
    }

    // ------------------------------------------------------------ going there

    /// <summary>"Enter" on the map: the ride begins.</summary>
    public static bool RideTo(GuildGate gate)
    {
        if (!CanEnter(gate)) return false;
        if (Zones.Travelling || !Zones.CanTravelTo(RideZone)) return false;
        TownPortal.EndTrip(); // the ride counts as town, so the way back would stay open
        Book.chosen = gate.id;
        return Zones.Travel(RideZone);
    }

    public const string RideZone = "AshfordRide";

    /// <summary>Where a gate leads (<see cref="ClosedGate"/>), if it is one of the Guild's. Before the gate: into its dungeon. In there: back out.</summary>
    public static string LeadsTo(string zone) =>
        zone == RankStory.GateZone ? CanEnter(Chosen) ? Chosen.Layout.scene : null
        : Inside != null && Inside.Layout.scene == zone ? RankStory.GateZone : null;

    /// <summary>Right before he travels through that gate.</summary>
    public static void GoThrough(string from)
    {
        throughGate = from == RankStory.GateZone && CanEnter(Chosen);
        if (!throughGate && Inside != null) Book.chosen = Book.inside; // out again: he stands before the same one
    }

    /// <summary>A journey begins (<see cref="Zones.Travel"/>, after <see cref="TownPortal.Leaving"/>).</summary>
    public static void Leaving(string heading, bool portalIsOpen)
    {
        if (throughGate)
        {
            Book.inside = Book.chosen;
            // A boss of an earlier visit to the same dungeon: still lying there, this gate could never be cleared.
            foreach (string flag in StoryFlags.All().Where(f => f.EndsWith(BossRoom.StillBeaten, StringComparison.Ordinal))) StoryFlags.Clear(flag);
        }
        else if (!portalIsOpen) Book.inside = 0; // the visit is over
        throughGate = false;
        if (heading == TownPortal.Town) Book.chosen = 0;
    }

    /// <summary>For a save made on a death screen that sends him home: that visit is over.</summary>
    public static GuildBook AsIfHome()
    {
        var copy = JsonUtility.FromJson<GuildBook>(JsonUtility.ToJson(Book));
        copy.inside = copy.chosen = 0;
        return copy;
    }

    // ------------------------------------------------------------ in there

    /// <summary>Put behind the name of a chest or a placed item, so every gate has its own.</summary>
    public static string Mark(string zone) => Inside != null && Inside.Layout.scene == zone ? Tag(Inside) : "";
    static string Tag(GuildGate gate) => "_Gate" + gate.id;

    /// <summary>What an enemy's life is multiplied by here.</summary>
    public static float LifeTimes(EnemyData enemy) => Inside != null ? GuildRules.Life(Inside.real, enemy.isBoss ? enemy.rank : Grade.E) : 1f;
    /// <summary>What every hit on the hero is multiplied by here. boss = the rank of the boss he fights, or null.</summary>
    public static float DamageTimes(Grade? boss) => Inside != null ? GuildRules.Damage(Inside.real, boss ?? Grade.E) : 1f;

    /// <summary>Which mana stones drop here. null = as everywhere.</summary>
    public static (Grade grade, float share)[] Stones => Inside != null ? GuildRules.Stones(Inside.real) : null;

    /// <summary>The boss is dead: this gate is done. It closes once he is out and paid.</summary>
    public static void BossIsDead()
    {
        if (Inside == null || Inside.cleared) return;
        Inside.cleared = true;
        float hours = Mathf.Lerp(GuildRules.NewAfterFrom, GuildRules.NewAfterTo, (float)dice.NextDouble());
        Book.opensAt.Add(Now + hours * 60f);
    }

    // ------------------------------------------------------------ at the desk

    public struct Paid { public int gates, points; public long bronze; public bool rankUp; }

    /// <summary>What he has cleared since the last time: money and points, and C Rank once he has enough.</summary>
    public static Paid CollectPay()
    {
        var paid = new Paid();
        foreach (var gate in Book.gates.Where(g => g.cleared && !g.paid))
        {
            gate.paid = true;
            paid.gates++;
            paid.points += GuildRules.Points(gate.real);
            paid.bronze += GuildRules.Pay(gate.real);
        }
        Book.points += paid.points;
        if (paid.bronze > 0) Money.Add(paid.bronze);
        if (Book.points < GuildRules.PointsForC || StoryFlags.Has(RankC)) return paid;
        StoryFlags.Set(RankC);
        paid.rankUp = true;
        return paid;
    }
}
