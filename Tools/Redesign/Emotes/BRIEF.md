# Card 104: speech bubble emotes (approved by the user and built 2027-01-02)

`build.py` draws everything: `final/<name>.png` (cells of 24x24: 2 coming in, then the loop), `1_Bubble_Set.gif`, `2_Glare_In_Game.gif`. `4_In_Game.png` is the real game. The game uses the copies in `Assets/_Project/Resources/Emotes`; the speeds are in `Scripts/Dialogue/Emote.cs`.
One art pixel = one game pixel (32 per tile), line (24,20,26), cream of the talk box. The glare is the only dark one.

| Place | Talk | Line | Over | Bubble |
|---|---|---|---|---|
| Clearing, waking up | Clearing_Wake | (...Where am I?) | You | question |
| Ashford, first meeting | Ashford_2_Forgive | No. Nothing. | You | sweat |
| Elda's shop, the lamp | Ashford_4_Cool | ...Delightful. | Elda | annoyed |
| Elda's shop, where he sleeps | Ashford_5_Stay | ... | You | dots |
| Elda's shop, "Shop menu." | NineDays_3_Buy | Nothing happens. A long silence. | Elda | dots |
| The inn, a real bed | PlaceToStay_1_Pay | (A bed.) | You | happy |
| Castle Gate, he nearly says her name | RankUnconfirmed_2_Meet | ... | Elda | glare |
| the same, right after | RankUnconfirmed_2_Meet | ...Everyone ready? | You | sweat |
| Magic gate, the roles | RankUnconfirmed_4_Roles | Stops at me. Right. | Tilly | sweat |
| After the necromancer | RankUnconfirmed_5_Alone | You did that? By yourself? | Tilly | surprise |

On purpose none: the dark room, the eight missing, after Old Gulper (part 11), the guard's cap. `sleep` is drawn but has no place yet.

How: `@emote glare` under a line (over the speaker), `@emote Elda glare` (over somebody else); from a scene script `Emote.Show(figure, "glare")`. Words stay as they are.

**For card 102 (not built yet), the user 2027-01-02: "heart when player receives the armour".** `heart` is drawn for it. Suggested line: "...Thanks." in `Armour_Promise_Script.md`, over You. Card 102 puts it in.
