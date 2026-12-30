"""Keeps jobs on the right model. Called by reading.py, so Claude Code starts only one program per step.

A new chat needs a model by name (table: memory note model-routing.md).
The Orchestrator chat runs no Unity commands and changes nothing in Assets: that belongs in a job chat.
"""
import re

TABLE = ("Sonnet (claude-sonnet-5-6): text, cards, docs, small fixes with a known cause, Unity checks and tests, building from an approved design or a clear brief. "
         "Opus (claude-opus-5-6): new systems, bugs with an unknown cause, story staging, boss fights, art direction, new story. In doubt Sonnet.")


def new_chat(t):
    if not t.get("prompt") or t.get("model") or t.get("context") == "fork" or t.get("preset") or t.get("target") == "cloud":
        return None
    return ("Name the model for this chat: add `model`. " + TABLE +
            " From a Sonnet chat, an Opus job needs the four steps in the memory note model-routing.md.")


def title(path):
    """The chat's title: written again and again in its log, so the end and the start are enough."""
    try:
        with open(path, "rb") as f:
            start = f.read(60_000)
            f.seek(0, 2)
            f.seek(max(0, f.tell() - 400_000))
            text = (start + b"\n" + f.read()).decode("utf-8", "replace")
    except OSError:
        return ""
    for kind in ("customTitle", "aiTitle"):
        got = re.findall(r'"%s":"([^"]*)"' % kind, text)
        if got:
            return got[-1]
    return ""


def orchestrator(tool, t, path):
    if tool in ("Edit", "Write"):
        no = re.search(r"/OpenWorld/Assets/", t.get("file_path", "").replace("\\", "/"), re.I)
    else:
        no = re.search(r"\bunity(\.exe)?[\"']?\s+(command|status)\b|/Unity/bin/unity", t.get("command", "").replace("\\", "/"), re.I)
    if no and title(path).lower().startswith("orchestrat"):
        return ("You are the Orchestrator: no Unity and no changes in Assets here, not even a small one (user's rule, memory note orchestrator-workflow.md). "
                "Put it in a card or a brief and start a job chat for it; its model is in model-routing.md.")
    return None


def check(tool, t, path):
    """The reason to stop this step, or None."""
    return new_chat(t) if tool.endswith("start_session") else orchestrator(tool, t, path or "")
