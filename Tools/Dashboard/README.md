# Dashboard: how a chat puts a choice on the page

Make the page: double-click `Dashboard.cmd` here, or run `python Tools/Dashboard/dashboard.py --open`. It reads only local files. `Dashboard.cmd` keeps refreshing every minute while its window is open.

To ask the user to pick, write one file per question: `Tools/Dashboard/choices/<short-name>.json`

```json
{
  "question": "Which shop layout?",
  "chat": "Armour shop",
  "options": [
    {"label": "A", "file": "Tools/Redesign/Armour_Shop/A.png"},
    {"label": "B", "file": "Tools/Redesign/Armour_Shop/B.png"}
  ]
}
```

- `question`: one line.
- `file`: path from the repo root (or a full path). Images (png, jpg, gif, webp) show under "Layouts"; sound (mp3, wav, ogg) gets a play button under "Voices". `file` may be left out for a text-only option.
- One question per file. Several spoken lines = several files.
- The user picks, presses "Copy my picks" and pastes into the chat. Then that chat deletes its file.

Two PCs: press **Export summary** on the Overview page of one, and drop that file onto `Import.cmd` on the other.
