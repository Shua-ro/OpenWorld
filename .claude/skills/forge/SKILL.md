---
name: forge
description: The OpenWorld design method. Use when the user says "forge <feature>" or asks to design, remake or improve any visual, UI, effect or gameplay feature - research, mockup, smart-model review, build, test in Unity, push.
---
# Forge: $ARGUMENTS

Orchestrate: plan, judge and verify yourself; delegate the rest. Give every subagent the file paths and what done looks like. Do small fixes directly.

1. **Audit and research** - a Haiku agent reads the current feature's code, scene objects and art, and researches how good games handle it. Look at the feature in the game yourself.
2. **Mockup** - draw a board with the project's own art, palette and font, showing each state at real size, beside the current version. Check what a sprite already means in the game (loot, enemy, UI) before reusing it.
3. **Review** - an Opus agent critiques the board before any implementation: verdict, ranked problems, exact fixes, what to cut. Judge its advice, revise, re-render.
4. **Build** - a Sonnet agent writes well-specified code; review its diff. Use editor builders and prefabs, and don't overwrite scene work the user did by hand.
5. **Test** - in Unity Play mode on the user's SECOND screen: every state, plus a clean Console. The user has said screen takeover is always fine; the app may still show its own prompt. Stop a running Play session before recompiling.
6. **Ship** - commit with one short plain message, no co-author line, and push to main. Leave out files the user or Unity changed.
7. **Report** - what changed, how to see it, what is still open, and who did what.
