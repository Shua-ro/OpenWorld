# Guild scene: build brief (card 107)

**STATE 2027-01-02: BUILT, all four parts.** What changed in the registration scene, picked by the user on 2027-01-02. The words stay as locked in `Guild_Registration_Script.md`.

Pictures: `python Tools/Redesign/Guild_Scene/mockups.py` draws them again from `src/`.

Where it is: `SpeechBubble.cs` (the bubbles), `GuildHallScene.cs` (close-up, stamp), `GuildHallBuilder.cs`. Art: `art.py` here (stone, stamp, bubble) and `../Guild_Hall/export.py` (capes, mail, the other man); both write to `../Guild_Hall/final`, then run Build Guild Hall.

Chosen while building, not confirmed:
- "Who's that?" and "Lost, probably." are in bubbles too, as suggested below.
- The man at the second table is older: grey hair and beard, green jerkin. Made from Adventurer 1.
- The close-up is drawn on 320x180 and shown twice as large, like the talk faces. The light is in flat steps; only the hall behind it is blurred.
- Times: E comes up in 0.6 s and holds 1.5 s, breaking about 0.5 s, D about 2 s. A key shortens the two holds to half.

## 1. The adventurers talk in bubbles (picked: C)

Picture: `1_Who_Talks_C_Bubbles.png`.

- "D?", "Ask him to join." and "You ask him." stand in a bubble over the head of the one who talks. No box, no portraits, so the hero's face can't be taken for the speaker.
- Suggested, not confirmed: the same for "Who's that?" and "Lost, probably." at the door, so the two always talk in one way.
- The table is lit a little, the rest of the hall is darker. Both heads and the whole bubble are inside the picture.
- The box comes back with the clerk's "D. Best in the room."
- F, the mouse and Esc work as in the box.
- Look first: `DialogueSystem.cs` has a `bubble` over a speaker without a face, and the local card 104 built speech bubbles. Not checked here whether either can hold the words.

## 2. D Rank inside the stone (picked: A)

Picture: `2_Rank_A_Inside_The_Stone.png`. The letter over the crystal goes.

1. Cut to the crystal close up, the hall dark and blurred behind it. A pale E comes up inside the stone and holds.
2. The stone cracks with light and the E breaks apart.
3. A bright blue D, with rays. Then back to the hall, and "D?".

Times to start with, a guess to tune in Play: E 1.5 s, breaking 0.5 s, D 1.5 s. The close-up is a sketch: the final art follows the art rule page (card 99).

## 3. The stamp on the card (picked: B)

Picture: `3_Card_Stamp.png`, the third one: the box stamp "D RANK".

- First the card without a rank, then the stamp lands: red ink, slightly crooked, worn spots, with a thud.
- "Gates cleared" moves up under the name, so the stamp covers nothing.

## 4. Capes

Picture: `4_Capes.png`, a sketch. The red and the blue cape get a rounded hem with an outline, the two knights a closed lower edge. Adventurer 1 also sits at the second table: give that one another look.

## Done when

The scene plays from the door to the last line with these four, and Skip still leaves him registered with his card.
