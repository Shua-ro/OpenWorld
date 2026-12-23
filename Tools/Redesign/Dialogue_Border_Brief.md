# Dialogue: portraits back in a bordered box

> The hero's faces in `Swordsman_Game/Portraits.png` were redone and approved by the user on 2026-12-23. Ready to use.
>
> The sprite names stay the same so the code keeps working, but the faces are calmer than the names say:
> serious = default, shocked = caught off guard, confused = questioning, awkward_laugh = dry smirk,
> frozen_smile = unimpressed, resolute = cold focus, soft_smile = rare real smile, afraid = under pressure or in pain.

Asked for by the user on 2026-12-23. Look: the TOP picture in `Dialogue_Border_Mockup.png` ("With a border"). The bottom picture is how it is now.

All sizes in UI units (canvas 640x360), x and y from the top left:
- Dialogue box: unchanged, 608x96 at (16, 248), "Panel".
- Portrait frame: "Panel", 108x108 at (20, 234), so it stands 14 above the box. Drawn on top of the box.
- Portrait inside it: 96x96 at (26, 240), on a blue-gray background (126, 136, 160; the mockup shows a darker one, but his navy hair disappears on it) with a 1 px dark line around it. Head and shoulders, not waist up.
- Name tab: 104x24 at (134, 236).
- Text panel: "Panel_2", 478x76 at (134, 258). Text starts 12 in from the left; continue arrow in the bottom right corner as now.
- Choices panel: keep it above the box on the right.

Notes:
- Code: `Assets/_Project/Editor/DialogueUIBuilder.cs`. Commit `4ff12f6` changed the border to big characters, so its diff shows what to turn back. Do not restore the old file: later commits (background, hero name) must stay, and the old frame was only 64x64.
- One frame only, on the left, for whoever is speaking: the hero's face goes in the same frame when he speaks. Today there are two pictures (`npcSprite`, `playerSprite`).
- The text is about 100 units narrower than now. Check that every existing line still fits in the box.
- The hero has new faces: `Swordsman_Game/Portraits.png`, 384x192, 8 cells of 96x96, 1 pixel = 1 UI unit, Point filter, no compression. Top row: serious, shocked, confused, awkward_laugh. Bottom row: frozen_smile, resolute, soft_smile, afraid. The first six names match the ones `EldaArtBuilder.cs` already uses; soft_smile and afraid are new. The old `determined` and `happy` are not used by any line: use resolute and soft_smile. Look: `Swordsman_Game/Portraits_Preview.png`.
- Elda still has her old waist-up pictures, so hers need a crop to the head until her new ones are made.
- Check in Play: Elda speaking, the hero speaking, choices open, a long line.
