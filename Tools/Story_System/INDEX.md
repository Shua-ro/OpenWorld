# The story in order

Written by Unity, don't edit. Files: `Assets/_Project/Story/Resources/Story/`, the name before the first `_`.
id | what happens | place, time | what plays | needs besides the part before | over with the flag | next

## Clearing
Clearing_Wake | He wakes in the magic circle, the mist comes, words are cut into the ground | WorldMap, night | ClearingScene | - | Clearing_Awake | Clearing_Fight
Clearing_Fight | The sword in the rock and three slimes | WorldMap, night | the player | - | Clearing_Slimes | Clearing_Level
Clearing_Level | Level 2, the blue screen | WorldMap, night | ClearingScene | - | Clearing_Screen | Clearing_Points
Clearing_Points | He spends his first points | WorldMap, night | the player | - | Tip_Skill | Clearing_Stone
Clearing_Stone | The warp stone asks his name and takes him to Ashford | WorldMap, night | ClearingScene | - | Clearing_Done | Ashford_Square

## Ashford
Ashford_Square | Well, bakery, crooked lamp. A memory of the day. Elda speaks to him and pretends she did not hear her name | Village, night until Ashford_Day | AshfordScene | not Ashford_Day | Ashford_MetElda | Ashford_Tea
Ashford_Tea | He follows her into her shop. Tea and her ledger, then the lamp goes out | EldaShop, night until Ashford_Day | EldaShopScene | - | Ashford_LampOut | Ashford_Notice
Ashford_Notice | The door is locked. He finds the notice on the wall | EldaShop, night until Ashford_Day | EldaShopScene | - | Ashford_ReadNotice | Ashford_Talk
Ashford_Talk | The gate and the missing eight, she takes the notice down | EldaShop, night until Ashford_Day | EldaShopScene | - | Ashford_ShopTalk | Ashford_Night
Ashford_Night | In the dark she asks about her name. He sleeps on her floor | EldaShop, night until Ashford_Day | EldaShopScene | - | Ashford_Slept | Ashford_Morning
Ashford_Morning | It is day. She takes the sword and goes to the gate | EldaShop, night until Ashford_Day | EldaShopScene | - | Ashford_Dragged | Ashford_Gate
Ashford_Gate | She waits at the gate. The guards, the quest on the blue screen | Village, by the clock | GateScene | - | Ashford_AtTheGate | Ashford_Inside
Ashford_Inside | Inside the gate they talk while he walks | DGrade, by the clock | DungeonStory | - | Ashford_InsideTalk | Ashford_BossDoor
Ashford_BossDoor | She waits at the boss door. The video, he is inside alone | DGrade, by the clock | DungeonStory | - | Ashford_BossVideo | Ashford_Boss
Ashford_Boss | The fight with Old Gulper | DGrade, by the clock | the player | - | Boss_OldGulper | Ashford_After
Ashford_After | Elda at the open door. The quest is over, and he wonders | DGrade, by the clock | AfterBossScene | - | Ashford_AfterFight | NineDays_Cap

## NineDays
NineDays_Cap | A purple cap lies where Old Gulper fell. He picks it up | DGrade, by the clock | GuardCap | - | NineDays_HasCap | NineDays_Guard
NineDays_Guard | Outside the gate a guard takes the cap | Village, by the clock | CapGuardScene | - | NineDays_GaveCap | NineDays_Shop
NineDays_Shop | Elda's boots stand on the counter. He puts them on, and she and Bertram trade from then on | EldaShop, by the clock | BootsScene | - | NineDays_Done | PlaceToStay_Out

## PlaceToStay
PlaceToStay_Out | He steps out of Elda's shop into the evening, and looks for a place to stay | EldaShop, by the clock | the player | - | PlaceToStay_Out | PlaceToStay_Room
PlaceToStay_Room | At the inn he asks for a room and pays 5 bronze | Inn, night | InnCounterScene | - | PlaceToStay_Paid | PlaceToStay_Bed
PlaceToStay_Bed | He sleeps in his room. The next morning | InnUpstairs, night | InnBedScene | - | PlaceToStay_Slept | RankUnconfirmed_Notice

## RankUnconfirmed
RankUnconfirmed_Notice | A new notice hangs in Elda's shop. He reads it and accepts | EldaShop, by the clock | RankNoticeScene | - | RankUnconfirmed_Accepted | RankUnconfirmed_Meet
RankUnconfirmed_Meet | Elda, Bram and Tilly wait before the Castle Gate; then they ride off | Village, by the clock | RankMeetScene | - | RankUnconfirmed_Met | RankUnconfirmed_Ride
RankUnconfirmed_Ride | The four ride to the gate. Elda promises him a set of armour. Words: Ride_To_The_Gate_Script.md | AshfordRide, by the clock | RankRideScene | - | RankUnconfirmed_Rode | RankUnconfirmed_Arrive
RankUnconfirmed_Arrive | They get down before the magic gate, Elda gives everybody a role, Bram and Tilly go in | AshfordGate, by the clock | RankGatePlace | - | RankUnconfirmed_Arrived | RankUnconfirmed_Boss
RankUnconfirmed_Boss | He clears the E Rank gate alone. The fight with the Necromancer | ERankGate, by the clock | the player | - | Boss_Necromancer | RankUnconfirmed_After
RankUnconfirmed_After | Elda, Bram and Tilly come into the boss room. Words: After_The_Gate_Script.md | ERankGate, by the clock | RankAfterScene | - | RankUnconfirmed_Found | RankUnconfirmed_Leave
RankUnconfirmed_Leave | Out of the gate. Bram and Tilly ride off, then Elda: "Come to the shop and find out" | AshfordGate, by the clock | RankGatePlace | - | RankUnconfirmed_Done | AsInEarned_Armour

## AsInEarned
AsInEarned_Armour | Elda gives him a vest, trousers and a cape. "Why are you being this nice to me?" | EldaShop, by the clock | ArmourPromiseScene | - | AsInEarned_Met | Guild_Register

## Guild
Guild_Register | The crystal shows E, then D. He gets his card: D Rank. "How do I get to C?" "Clear ten gates." | GuildHall, by the clock | GuildHallScene | - | Guild_Registered | (end)
