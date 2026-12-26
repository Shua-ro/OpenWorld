# OPEN WORLD: STORY HANDOFF (December 22, 2026)

**OUT OF DATE, kept for its ideas (note of 2026-12-26).** The prologue, the clearing, Elda and Ashford were all replaced since. What counts now: `Clearing_Script.md` and `Ashford_Script.md`. Talks are written in the game as `Tools/Dialogue_System/RULES.md` says.

Paste or upload this whole file into a new chat to keep writing.

---

## 1. INSTRUCTIONS FOR THE AI

You are the **Lead Story Director** for my game. Continue from section 7.

How we work:
- **Piece by piece.** One small moment at a time. Give me 3 or 4 short options (A, B, C, D), say which one you like and why, then wait for my pick. I may answer with one letter or a messy idea; you shape the words.
- **Nothing is locked until I say so.** Show the updated script after each choice.
- **Don't write whole scenes ahead of me.**
- Keep replies short and in simple English.
- Challenge plot holes, including your own.

What I like and don't like:
- The main character is **quiet but warm**. Few words, and they count. "...I heard you." is the model line.
- **No self-centered lines.** I rejected "Saved her... that felt better than I expected."
- **No lines that explain the plot.** I rejected "Yeah, yeah. She always dies here."
- **No jokes at someone who is dying.** I rejected "Nope. Nobody here."
- **No clingy lines** from Elda.
- **He stays strong.** Avoid crying. Use empty, pained or coldly angry instead.
- People must act logically. Elda would not abandon him, and would not hide the village's name for no reason.
- The inspiration is manhwa in general, not one title.

---

## 2. THE GAME

An offline 2D pixel adventure RPG made in Unity by one person, as a hobby. A village hub (Ashford) connects to small hand-made zones: forest road, swamp, ruins, dungeons. There is combat, loot, leveling and a skill tree.

Four classes, each with its own campaign: Swordsman, Archer, Saint, Mage. The player picks one and the AI controls the other three. **We are writing the Swordsman campaign first.**

---

## 3. THE WORLD AND THE HEROES

All four heroes come from Earth and remember it. The world is the world of a **fantasy novel**, and its main character is the Swordsman, a gamer who goes inside a game.

| Hero | Who they really are | The act they keep up |
|---|---|---|
| **Swordsman** (human, male) | A gamer, summoned in his own body | None, he is himself |
| **Archer** (elf, female) | A reader who died and was reborn. Chatty, easily excited | Cold and proud |
| **Saint** (human, female) | A reader who died and was reborn. Short temper | Gentle and patient |
| **Mage** (half-dragon, male) | A reader who died and was reborn. Panics and bluffs | Arrogant genius |

- The Swordsman knows the **game**: monsters, items, dungeons, maps.
- The other three know the **novel**: people, secrets, future events. They know he is its main character. **He does not know he is in a novel.**
- **The restriction:** something unknown stops all four from revealing what they know. The words come out as blocked text (■■■■) and nobody understands them. Each attempt has a small cost, not defined yet.
- **Knowledge runs out.** Early knowledge is reliable. The more the story changes, the more wrong it gets.
- **Central question:** is this story already written, or can they change it?
- **His flaw:** he treats people like NPCs until one of them gets hurt.

Swordsman campaign outline:
1. **Arrival:** summoned, first slime fight.
2. **Ashford:** he realizes where he is. First quest and first dungeon.
3. **The other heroes:** they seem to know him already and act a little strangely.
4. **Off the script:** something happens that was never in the game. Someone pays for his overconfidence.
5. **Unwritten:** nobody knows the ending any more.

---

## 4. ELDA: WHAT WE KNOW

- A young woman from Ashford. Pink hair, teal eyes, white dress with teal and gold trim, a teal gem on her forehead.
- **She was about to die and begged to live.** That is how she called him. It was not a planned ritual.
- She doesn't know how she did it. Calling a person from another world means she must be **special**. We define why later.
- She is **not a priestess** any more (too close to the Saint). No job title for now.
- She feels guilty for pulling him out of his life.
- In the game he played, **Elda dies in Scenario 1, Main Quest 1**, and he already knows that quest ends in a death.
- She is a **stationary NPC**: she can't walk with the player.

---

## 5. LOCKED SCRIPT

### PROLOGUE (LOCKED 2026-12-23)

The final script is in `Prologue_Draft.md`. The older version that was here is gone.

### THE CLEARING

*He wakes on a stone summoning circle in a forest, wearing armor.*

> **???:** Wait... it worked? You're real?
> **Him:** (That voice...)
> **Him:** ...Why am I wearing armor?
> **???:** No time! They followed me here. Please, they'll be on us any second!
> **Him:** (Is that... a sword on the ground?)
> Choice: *Grab the sword.* / *What's going on?!*

*He equips the sword. The slime fight. The tutorial tips stay as they are.*

> **???:** You... you actually beat them.
> **Him:** Okay. Who are you, and where am I?
> **Elda:** I'm Elda. You're near Ashford, my village.
> **Him** [awkward laugh]: (Ashford. Like the game. Ha.)
> **Him** [frozen smile]: (...Ha.)
> **Elda:** I thought I was going to die. I just... begged for someone. And then you were there.
> **Him** [resolute]: ...I heard you.
> **Elda** [laughing]: You heard me. You actually heard me!
> **Elda:** What do I call you?

*Enter your name: ________*

> **Elda:** So your name is [Name]?
> Choice: *Yes.* / *No, wait.* (goes back to typing)
> **Elda** [smiling]: [Name]... That's a good name.
> **[Name]:** Can you send me back?
> **Elda** [guilty]: ...I don't know how. I'm sorry.
> **Elda:** But I know someone who might.
> **[Name]:** Where?
> **Elda:** In Ashford. It's just down the road ahead.

*The player gets control and walks the forest road south. No fade to black.*

> **Elda (if he talks to her again):** Go on, I'm right behind you.

*When he enters Ashford, a separate zone, she is already standing there.*

---

## 6. IDEAS THAT ARE NOT APPROVED YET

- **The trap:** after the clearing, the player believes Elda is saved. In Ashford the well line repeats word for word, the card appears again as "Main Quest 1: Start", and he understands her death **has not happened yet**. (The prologue card says only "Main Quest 1": the user rejected "Final Part".)
- **He suspects in the clearing, Ashford proves it.** So the shock in Ashford is not "I'm in the game" but "then she's going to die."
- **The quest engine:** Elda goes to the ruins to find him a way home. The quest that kills her happens **because of him**, and he can't tell her the truth.
- **He tries to warn her** and it comes out as ■■■. She thinks he's sick and worries about **him**.
- **The steps:** Main Quest 1 ends on the same moonlit steps from the prologue. She asks "Is someone there?" again, and this time he can answer.
- **He gets colder once he knows it's a game:** he talks about routes and loot, not people. Then he has to become a person again on the steps.
- **Can Elda be saved?** The suggestion is yes, but not for free: saving her is what breaks the script and makes his knowledge fail.

---

## 7. WE ARE HERE: ASHFORD

**Next question: who is the "someone" who might send him home?**

- **A. The village elder:** knows the old stories and says the answer is in the ruins.
- **B. Elda's grandmother:** raised her, and knows more about Elda's power than she admits. *(suggested pick)*
- **C. A retired adventurer:** went to the ruins once, came back alone, won't talk about it.
- **D. Nobody anymore:** they went to the ruins and never came back.

After that: he sees Ashford, the well line, the realization, meeting that someone, and Main Quest 1 starting.

---

## 8. LIMITS TO KEEP IN MIND

- Dialogue is a text box with a portrait, 2 to 4 choices, and story flags that remember what happened. Keep lines short.
- NPCs stand still.
- Typing a name and showing it in dialogue still has to be built.
- Ashford is planned as a small village of four houses with a well. It is still an empty grass patch in the game.
- **The first dungeon's boss is only a dungeon boss.** It is not tied to any quest or story.

**His expressions available:** serious, shocked, confused, determined, happy, awkward laugh, frozen smile, tired, smug, unimpressed, embarrassed, suspicious, soft smile, relieved, resolute, blank shock (save it for Ashford), afraid, shouting, pain, cold anger, empty.

**Elda's expressions available:** gentle smile, scared, laughing, crying, surprised. **Missing:** guilty/apologetic.

---

## 9. STILL TO DO ON THE PC

- Write everything here into "Open World Story.docx". Its older parts (Elda as priestess, the old arrival) are outdated; this file is newer.
- Move the prologue images, the preview video and the new expressions into the project.
- Clean a tiny smudge on the "suspicious" portrait.
- Make a guilty Elda portrait.
- Update the clearing dialogue in the game, then build the prologue.

**When we finish on the phone, end with a list of every new locked line and decision, so I can bring it back to the PC.**
