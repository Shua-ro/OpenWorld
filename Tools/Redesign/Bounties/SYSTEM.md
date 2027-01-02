# Card 81: how guild bounties and the ranks above C work

State 2027-01-02: FINAL (user: "Final"). Pictures picked, build brief written: `BUILD_BRIEF.md`. Not built. Points marked (s) were suggested and not asked apart.

Builds on card 105 (`Tools/Redesign/World_Map/SYSTEM.md`, final), which settles gates, the clerk's map and the way from D to C Rank. This card does not change any of that.

## The system

**What a bounty is**
- A named monster to hunt: one strong monster with its own name and a price on it, outside gates.
- New ones keep coming, made by the game from normal monsters with a name and special powers. Now and then one is handmade, with its own look and fight, and is hunted only once.

**The board**
- Bounties hang on a board of wanted posters in the Guild hall. The clerk's map does not show them.
- It opens once he has registered (card 103), like the clerk's map (s).
- About three posters hang at a time (s). Each shows the monster, its name, its rank, where it was last seen and what it pays (s).
- Posters are of his own rank or one lower. Now and then one is a rank above his: shown, but locked, like the gates (s).

**The hunt**
- He takes one poster at a time. It goes into his quest list (s).
- He goes looking himself. The monster is somewhere in the place the poster names, and only after he has taken the poster (s).
- There is no time limit, and he can hang a poster back (s).
- He dies: the monster stays, with full life again (s).
- Monster dead: the clerk pays at the desk. A new poster hangs a day or so later (s).

**What it gives**
- Money and mana stones, by the rank on the poster. A handmade monster gives more of both (s).
- No drop is made just for a bounty. What the monster itself drops is the usual loot (s).

**Ranks**
- D to C: ten points from gates, as in card 105. Bounties do not count there.
- C to B and B to A: ten gate points and three bounties, each counted from his last new card. There is no test.
- A gate of his own rank is 2 points, one rank lower is 1, lower still 0 (s). A bounty counts if its poster is of his own rank or one lower (s).
- Every new rank opens harder gates and posters, which pay better (s).
- S Rank waits for the main quest (s).

**Close to B: the awakening**
- When he is close to B Rank a story quest is issued. In its dungeon, the last one before B, he falls and dies, and powers up.
- The count stops at nine points until that quest is done. Its dungeon gives the tenth, and with three bounties done he is B Rank (s).
- The story, the lines and which power it is come later, in a card of their own. Until that exists, B Rank cannot be reached.

## Left for later

- **Story card:** the awakening: story, lines, dungeon and power.
- **Not asked:** whether people say something new at each new rank. Belongs with the story.
- **For the build brief:** the pay per rank, the names and special powers, which places have bounties, how strong each rank is, and what the game saves.

## The user's words

- 2027-01-01, card 81: "Adventurer hideout: guild bounties and ranks" (the card's title)
- 2027-01-02, asked in card 105 about bounties: "Yes, card 81"

On 2027-01-02, in this design:
1. What a bounty is: "Named monster"
2. Where: "Poster board"
3. Whether they run out: "Both"
4. What it gives, on special drops: "if we doo handmade drop then we'll get a hard time turning it a repeatable mechanics cause we need to create unique drop each time", then "Money and mana stones"
5. Whether they count toward rank: "Only above C"
6. From C to B and A: "No test"
7. What a higher rank gives: "he a story quets will be issued when he is close to climbing B, there  he will awaken"
8. What awakening is: "he will fall and die on hist last dungeon, and he will power up, but that lore comeslater so focus on the system"

Pictures, 2027-01-02:
- The board: "A large posters" (`1_Board_A_Large_Posters.png`)
- The monsters on them: "B colour" (`2_Poster_B_Colour.png`)
- Added without asking: the stamps and the empty place (`3_States.png`)

## Already true in the game and the scripts

- Ranks: F, E, D, C, B, A, S. He registers as D (card 103, locked script).
- Money: 100 bronze = 1 silver, 100 silver = 1 gold. The Old Gulper quest paid 1 silver and 200 EXP. A skill tome costs 4 silver, the Iron Sword 6.
- Quests can already count kills and pay EXP, money and mana stones (`QuestData`).
- Elites exist (`Enemies/Elites.cs`): 1 enemy in 60, fast, exploding or shielded, with 2.5 times the life, one E stone and a D stone 5% of the time. The made bounties could build on them.
- Outdoor enemies are harder at night and drop better things (`NightRules`).
- Card 105 is being built in `Assets/_Project/Scripts/Guild` (gates, points, C Rank). The bounties come after it and use the same save and points.
- Mana stones above D do not drop yet.
- "Awaken" is already the name of a crafting action (an F stone turns a Common item Magic). One of the two needs another word on screen.
