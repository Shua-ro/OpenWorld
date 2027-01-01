# Card 81: how guild bounties and the ranks above C work

State 2027-01-02: being settled, one question at a time. Question 1 is answered. No pictures and no build until the user calls the system final.

Builds on card 105 (`Tools/Redesign/World_Map/SYSTEM.md`), which settles gates, the clerk's map and the way from D to C Rank. This card does not change any of that.

## The system

- A bounty is a named monster to hunt: one strong monster with its own name and a price on it, outside gates.

## Questions, in order

1. What a bounty is. **Answered: a named monster.**
2. Where he takes one: a board of wanted posters in the Guild (suggested), the clerk's map, or both. **Asked, open.**
3. How many are open, and whether they run out.
4. What a bounty pays.
5. Whether bounties count toward his rank.
6. How he gets from C to B, A and S.
7. What a higher rank gives him.

Later answers may drop or add questions.

## The user's words

- 2027-01-01, card 81: "Adventurer hideout: guild bounties and ranks" (the card's title)
- 2027-01-02, asked in card 105 about bounties: "Yes, card 81"
- 2027-01-02, question 1: "Named monster"

## Already true in the game and the scripts

- Ranks: F, E, D, C, B, A, S. He registers as D (card 103, locked script).
- Money: 100 bronze = 1 silver, 100 silver = 1 gold. The Old Gulper quest paid 1 silver and 200 EXP. A skill tome costs 4 silver, the Iron Sword 6.
- Quests can already count kills and pay EXP, money and mana stones (`QuestData`).
- Elites exist (`Enemies/Elite.cs`): a stronger version of a normal enemy. A named monster could build on them.
- Outdoor enemies are harder at night and drop better things (`NightRules`).
- Mana stones above D do not drop yet.
