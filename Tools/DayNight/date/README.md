# Time and date (card 65): decisions and open tests

Built 2026-12-30 on top of night and day. How it works: `ARCHITECTURE.md`, "Time and date". Mockup the user said yes to: `mockup.png` (`mockup.py`).

## Decided by the user, 2026-12-30
- What it is for: "on Jan 29 a major quest choice for the mage, mage picks and it affects every other hero story". The player picks for the hero they play, the game picks for the others; one calendar for everyone. That is built later, not in this card.
- Real months. The Swordsman's story begins on January 4.
- 30 real minutes a day. Time passes by playing and by sleeping, nothing else.
- Free sleep, no punishment for staying up. Only his bed at the inn, free.
- On the screen: weekday, date and hour. No calendar page.

## Not decided
- Whether several heroes share one saved world. Today every save slot is one hero with its own date.

## Checked when built
The box in the inn and in town, by day and at night; the first night and a later night at the inn; F right after waking does not sleep again; clock speed over 6 seconds; date and time in the save file; calendar and conditions by test (`Editor/Tests/DateTests.cs`).

## Open tests
- [ ] A whole New Game: Thu Jan 4, 9 PM in the clearing and on the first evening; Fri Jan 5, 6 AM at Elda's. Close the game in the middle of that morning and load: still Jan 5
- [ ] Out of Elda's shop after the boots, by day: the clock goes to 9 PM, picture and box fit together
- [ ] Midnight while walking: the date changes, nothing jumps
- [ ] A whole 30-minute day at normal speed
- [ ] Load a saved game: the same date and time
- [ ] The box in the dungeon, on the road and in every shop; hidden in talks and story scenes; the bag and other pages lie over it
- [ ] Other window sizes (1280x720, 2560x1440, 4:3): sharp, under the map, quest list below it
- [ ] Sleep by mouse click; at midday; after midnight; quit during the black
- [ ] A story part and a talk with `date >=` (none exists yet)
