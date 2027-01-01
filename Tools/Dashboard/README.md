# Dashboard: how a chat puts a choice on the page

Make the page: double-click `Dashboard.cmd` here, or run `python Tools/Dashboard/dashboard.py --open`. It reads only local files. `Dashboard.cmd` keeps refreshing about every 20 seconds while its window is open (the page does not reload while a pick is ticked or a take is playing).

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
- The user picks, presses "Copy my picks" and pastes into the chat. "Done" (or "Mark picked as done") hides it in that browser; "Show done" brings it back. Then that chat deletes its file.

The 5-hour ring is an estimate from this PC's logs. If its reset time differs from the app's (use elsewhere starts a window unseen here), a chat sets the real one: `python ~/.claude/usage-watch/watch.py --real 17:00`.

"Waiting for you" lists open chats: one blocked on a question stays until answered, other notes leave once the chat is opened.

Two PCs: press **Export summary** on the Overview page of one, and drop that file onto `Import.cmd` on the other.
