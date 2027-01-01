# Card 81: how guild bounties and the ranks above C work

State 2027-01-02: being settled, one question at a time. Questions 1 to 6 are answered. Points marked (s) were suggested along with an answer and not asked apart. No pictures and no build until the user calls the system final.

Builds on card 105 (`Tools/Redesign/World_Map/SYSTEM.md`), which settles gates, the clerk's map and the way from D to C Rank. This card does not change any of that.

## The system

- A bounty is a named monster to hunt: one strong monster with its own name and a price on it, outside gates.
- He finds bounties on a board of wanted posters in the Guild hall. He takes a poster and goes looking himself; the poster says roughly where the monster was last seen. The clerk's map does not show bounties.
- New ones keep coming, made by the game from normal monsters with a name and special powers. Now and then one is handmade, with its own look and fight, and is hunted only once. About three posters hang at a time (s).
- A bounty gives money and mana stones, by the rank on its poster; a handmade monster gives more of both (s). Paid at the desk (s). No drop is made just for a bounty. What the monster itself drops is the usual loot (s).
- Bounties count toward his rank only above C. From D to C it stays ten points from gates (card 105); from C up he needs gates and bounties.
- From C to B, and from B to A: ten gate points and three bounties, each counted from his last new card. A gate of his own rank is 2 points, one rank lower is 1, lower still 0 (s). Once both are full the clerk stamps the new card; there is no test.
- S Rank waits for the main quest (s).

## Questions, in order

1. What a bounty is. **Answered: a named monster.**
2. Where he takes one. **Answered: a poster board.**
3. Whether they run out. **Answered: both, endless made ones and now and then a handmade one.**
4. What a bounty gives. **Answered: money and mana stones.** A drop of its own for each handmade monster is out: it would need a new item every time.
5. Whether bounties count toward his rank. **Answered: only above C.**
6. How he gets from C to B and from B to A. **Answered: gates and bounties, no test.**
7. What a higher rank gives him: harder gates and posters with better pay, that and people noticing (suggested), or that and a pay bonus. **Asked, open.**

Later answers may drop or add questions.

## The user's words

- 2027-01-01, card 81: "Adventurer hideout: guild bounties and ranks" (the card's title)
- 2027-01-02, asked in card 105 about bounties: "Yes, card 81"
- 2027-01-02, question 1: "Named monster"
- 2027-01-02, question 2: "Poster board"
- 2027-01-02, question 3: "Both"
- 2027-01-02, question 4, on special drops: "if we doo handmade drop then we'll get a hard time turning it a repeatable mechanics cause we need to create unique drop each time", then "Money and mana stones"
- 2027-01-02, question 5: "Only above C"
- 2027-01-02, question 6: "No test"

## Already true in the game and the scripts

- Ranks: F, E, D, C, B, A, S. He registers as D (card 103, locked script).
- Money: 100 bronze = 1 silver, 100 silver = 1 gold. The Old Gulper quest paid 1 silver and 200 EXP. A skill tome costs 4 silver, the Iron Sword 6.
- Quests can already count kills and pay EXP, money and mana stones (`QuestData`).
- Elites exist (`Enemies/Elite.cs`): a stronger version of a normal enemy. A named monster could build on them.
- Outdoor enemies are harder at night and drop better things (`NightRules`).
- Mana stones above D do not drop yet.
