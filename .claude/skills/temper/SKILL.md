---
name: temper
description: Full test of the features built with Forge in OpenWorld. Use when the user says "temper" or "temper <feature>", or asks to test everything that was forged - runs the checklist in one Unity session, fixes problems together, pushes.
---
# Temper: $ARGUMENTS

With no feature named, test everything open in `CHECKLIST.md` (next to this file). Otherwise test only that feature.

1. **Plan** - read the checklist and the code involved. Order the checks so one Play session covers as many as possible. Fix bugs you can already see in the code first.
2. **Test** - on the user's SECOND screen, in as few Play sessions as possible. Note problems and keep going; don't stop to fix each one. Include features interacting (such as dying while levelling up) and watch the Console.
3. **Fix together** - fix everything found in one batch, recompile once, recheck only what failed.
4. **Ask the user about feel** - speed, colour and timing are theirs to judge: give a short list of things to try.
5. **Update the checklist** - tick what passed, with the date. Never tick something that was not seen working.
6. **Ship** - one short plain commit message, no co-author line, push to main. Leave out files the user or Unity changed.
7. **Report** - passed, fixed, still open.
