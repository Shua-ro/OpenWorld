# Card 105: how the Guild map and its gates work

User, 2027-01-02: "finalize the system first". The map art waits until the system is called final. Only "Decided" counts.

## Decided

From the card: the clerk opens the map near Ashford, fog covers locked regions, gates are icons, a click shows the details, then enter or not.

1. **Both: new gates keep appearing, and now and then there is a handmade story gate** (user's pick, 2027-01-02). About three are open near Ashford at a time. A cleared one closes for good; a new one opens somewhere else a day or so later. Built from a few dungeon layouts with changing enemies, boss and rank. A story gate has its own place, name and boss.
2. **A gate above his rank is shown but locked** (user, 2027-01-02: "Shown but locked"). As a D Rank he can enter F, E and D gates. Now and then a C gate shows with a lock, until he is C Rank.
3. **E and D gates count towards the ten for C Rank, a D gate counts double** (user, 2027-01-02: "E and D, D double"; replaces "Only D gates", because of rule 7). Counted from the day he registers, so the two gates from before do not count. F gates count for nothing but still give loot and money.
4. **The posted rank is sometimes wrong** (user, 2027-01-02: "Yes, sometimes"). About one gate in ten is one rank higher than posted. The details hold a hint, such as "Last party: 1 of 4 back" on an E gate. He learns the true rank inside. The posted rank decides whether he may enter; the true rank decides what it counts as, so an E gate that is really D counts double. A D gate that is really C counts double too (suggested, not asked apart).
   Details shown: name, posted rank, state, enemies seen, last party, mana stones, what the Guild pays (suggested, no objection).
5. **Entering is a short ride, then the gate** (user, 2027-01-02: "Short ride, then gate"). The map closes, he rides past for about three seconds (a key skips it), then he stands before the gate in the open, can use his bag, and walks in himself. Reuse the ride (`AshfordRide`) and the gate place (`AshfordGate`) of Rank Unconfirmed. "Not now" closes only the details: he is back on the map and the gate stays open.
6. **A gate left before the boss is dead stays open and refills** (user, 2027-01-02: "Stays open, refills"). Enemies and boss are back on a new visit, opened chests stay open; a trip through his town portal is still the same visit.
   Suggested with it, no objection: with the boss dead the gate is cleared, he can still loot, and it closes for good once he walks out; the Guild pays at the clerk's desk. Dying works as now (up at the start, or in the boss room if the boss did it) and the gate stays open.
7. **He mostly gets E gates** (user, 2027-01-02: "since D rank dungeons are supposed to be cleared with 4 D ranks, he will mostly be assigned with E, Drank is a bit hard for him as he is alone"). A D gate is meant for four D Ranks, so it is rare on his map and hard for him alone.
8. **Rank and story lift the fog** (user, 2027-01-02: "Rank and story"). At first only the land around Ashford is clear. At C Rank the clerk lifts it from the rest of the Caldmere Empire as she stamps his new card. The story opens the other lands; which part opens which land waits for the main quest. Under fog the land is faintly seen with its name, but no gates show. After C Rank he would mostly get D gates, as he mostly gets E now (suggested, not asked apart).
9. **The map opens only at a clerk; every city has its own Adventurers Guild with one clerk** (user, 2027-01-02: "at clerks, each city should have their adventurers guild and have one clerk"). It starts after the registration scene (card 103): talking to the clerk again opens it. The altars' map stays as it is.
   Suggested, not asked apart: each clerk's map opens on the land around her own city, the card and the count are the same everywhere, and any clerk pays. For now only Ashford's Guild is needed.

## Already true in the game and the scripts

- Random gates appear around Ashford (`World_Map_Lore.md`, Decided).
- He registers as D Rank. C takes ten cleared gates (`Guild_Registration_Script.md`, locked).
- Two gates can be entered today: Ashford's gate with Old Gulper (posted as E, really D) and the E Rank Gate with the Necromancer.
- A new visit to a dungeon is fresh: enemies and boss are back, opened chests stay open.
- A boss takes four adventurers of its own rank.
- Gate colours: F brown, E silver, D green, C blue, B amber, A red, S black and gold.

## Questions, in this order

Ask them in the chat only, not on the dashboard (user, 2027-01-02: "just write it here").

1. Answered
2. Answered
3. Answered
4. Answered
5. Answered
6. Answered
7. Answered (rule 8)
8. Answered (rule 9)
9. What belongs to card 81 (bounties, ranks) and not here
