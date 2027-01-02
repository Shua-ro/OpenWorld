# Card 105: how the Guild map and its gates work

FINAL, user 2027-01-02: "start build". Points marked (s) were suggested along with an answer and not asked apart.

## The system

**Where**
- The map opens only at a clerk. Every city has its own Adventurers Guild with one clerk. For now only Ashford's (s).
- It starts after he has registered (card 103): talking to the clerk again opens it.
- Each clerk's map opens on the land around her city; his card and count are the same everywhere, and any clerk pays (s).
- The altars' map, for travel between found places, stays as it is.

**Gates**
- New gates keep appearing, about three open at a time. Now and then one is a handmade story gate with its own place, name and boss.
- The others are built from a few dungeon layouts with changing enemies, boss and rank.
- Place: a random pick from about 12 to 15 spots chosen by hand around Ashford. A gate keeps its spot until it is cleared, also after loading; a new one never opens on a taken spot or where one was just cleared (s). Story gates have fixed places (s).
- As a D Rank he mostly gets E gates, because a gate is meant for four adventurers of its rank and he is alone. F now and then, D rarely. He may go into a D gate alone; its details say it is meant for four.
- Now and then a C gate shows, locked until he is C Rank. After that he mostly gets D gates (s).

**Details of a gate** (s)
- Name, posted rank, state, enemies seen, last party, odds for mana stones (always random; a higher gate only makes better ones likelier), what the Guild pays.
- About one gate in ten is really one rank higher than posted. The details hold a hint, such as "Last party: 1 of 4 back" on an E gate. He learns the true rank inside.
- The posted rank decides whether he may enter. The true rank decides what it counts as.

**Entering**
- Enter: the map closes, a ride of about three seconds (a key skips it), then he stands before the gate, can use his bag and walks in himself. Reuse `AshfordRide` and `AshfordGate`.
- Not now: back on the map, the gate stays open.

**Afterwards**
- Boss dead: cleared. He can still loot; once he walks out it closes for good, and a new gate opens somewhere else a day or so later. The Guild pays at the desk (s).
- Left early: it stays open and refills on the next visit; opened chests stay open. His town portal is still the same visit.
- He dies: as now, and the gate stays open (s).

**From D to C Rank**
- Ten points: an E gate is 1, a D gate is 2, F gates are 0. A D gate that is really C is 2 as well (s).
- Counted from the day he registers, so the two gates from before do not count.

**Fog**
- At first only the land around Ashford is clear. Under fog the land is faintly seen with its name, but no gates show.
- C Rank lifts it from the rest of the Caldmere Empire: the clerk does it as she stamps his new card.
- The story lifts it from the other lands. Which part opens which land waits for the main quest.

**Not in this card:** bounties and the ranks above C are card 81. Bounties can become a second kind of icon here.

## The user's words, 2027-01-02

1. Where gates come from: "C Both: new ones keep appearing, and now and then a handmade story gate"
2. Above his rank: "Shown but locked"
3. What counts: first "Only D gates", then, after 7, "E and D, D double"
4. Wrong posted rank: "Yes, sometimes"
5. Entering: "Short ride, then gate"
6. Left early: "Stays open, refills"
7. "since D rank dungeons are supposed to be cleared with 4 D ranks, he will mostly be assigned with E, Drank is a bit hard for him as he is alone"
8. Fog: "Rank and story"
9. Where: "at clerks, each city should have their adventurers guild and have one clerk"
10. Bounties: "Yes, card 81"
11. Places: "no chosen spots but random at the same time is fine start build", read as: chosen spots, picked at random

Questions on this card go in the chat, not on the dashboard ("just write it here").

## Already true in the game and the scripts

- The clerk's line is "Clear ten gates" (`Guild_Registration_Script.md`, locked). The map explains the points; the line stays.
- Two gates can be entered today: Ashford's with Old Gulper (posted E, really D) and the E Rank Gate with the Necromancer.
- Gate colours: F brown, E silver, D green, C blue, B amber, A red, S black and gold.

## Left for the build brief

How many layouts to start with, the pay per rank, the exact chances per rank, names for gates, and what the game saves.
