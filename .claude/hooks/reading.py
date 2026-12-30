"""Keeps what a chat reads small. Claude Code runs this by itself (.claude/settings.json).

Before a read:   a whole file over 300 lines is stopped, and the answer lists its parts with line numbers.
                 A file that does not exist is answered with where to look instead (Tools/Where/where.py).
After a command: output over 16,000 characters is cut to its start and end; all of it is kept in a temp file.
Ways past it:    Read with allow_large: true, or "# full" at the end of a command.
If anything goes wrong in here, it stays silent and the work goes on.
"""
import glob, json, os, re, shlex, sys, tempfile, time
from pathlib import Path

LINES = 300         # a whole file up to this is fine
PART = 400          # one part of a big file
OUTPUT, KEEP = 16000, 6000
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Tools" / "Where"))
sys.dont_write_bytecode = True
TEXT = {".cs", ".md", ".txt", ".py", ".json", ".unity", ".prefab", ".asset", ".log", ".csv", ".xml", ".shader", ".html", ".anim", ".controller"}


def ours(p):
    s = p.as_posix().lower()
    return (s.startswith(ROOT.as_posix().lower() + "/") or "-openworld/memory/" in s) and "/.claude/skills/" not in s


def count(p):
    with open(p, "rb") as f:
        return sum(1 for _ in f)


def parts(p):
    from where import outline
    got = outline(p)
    if not got:
        return "Search it with Grep first."
    step = max(1, -(-len(got) // 60))
    return "Its parts (line, name): " + ", ".join(f"{i} {n[:45]}" for i, n in got[::step])


def deny(why):
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": why}}))


def before_read(t):
    p = Path(t.get("file_path", ""))
    if not p.is_absolute() or not ours(p) or t.get("allow_large"):
        return
    if not p.exists():
        from where import missing
        return deny("\n".join(missing(str(p))))
    if p.suffix.lower() not in TEXT or not p.is_file():
        return
    n = count(p)
    left = n - max(0, int(t.get("offset") or 1) - 1)
    asks = min(left, int(t.get("limit") or left))
    if asks > (PART if t.get("limit") or t.get("offset") else LINES):
        deny(f"{p.name} has {n} lines. Read only what you need: offset and limit, up to {PART} lines at a time. "
             f"If the job really needs all of it: allow_large: true.\n{parts(p)}")


def before_command(cmd, cwd):
    """Finds cat / Get-Content of whole big files that goes straight into the chat."""
    if re.search(r"#\s*full\b", cmd):
        return
    cmd = cmd.split("<<")[0].replace("\\", "/")
    try:
        lex = shlex.shlex(cmd.replace("\n", " ; "), posix=True, punctuation_chars=True)
        lex.whitespace_split = True
        lex.commenters = ""
        words = list(lex)
    except ValueError:
        return
    here, part, runs = Path(cwd), [], []
    for w in words + [";"]:
        if w and set(w) <= set(";&|<>()"):
            runs.append((part, w))
            part = []
        else:
            part.append(w)
    for i, (part, end) in enumerate(runs):
        if not part:
            continue
        first = part[0].lower()
        if first in ("cd", "set-location") and len(part) > 1:
            here = here / unix(part[1])
        fed = i and runs[i - 1][1] in ("|", "<", ">", ">>")
        if first not in ("cat", "gc", "get-content", "type", "less", "more") or fed or end in ("|", ">", ">>", ">&", "&>"):
            continue
        if any(re.match(r"-(total|tail|head|first|last|raw$)", a, re.I) and not a.lower() == "-raw" for a in part[1:]):
            continue
        big, total = [], 0
        for a in part[1:]:
            if a.startswith("-") or "$" in a:
                continue
            for f in glob.glob(str(here / unix(a))) or []:
                f = Path(f)
                if f.is_file() and ours(f.resolve()):
                    n = count(f)
                    total += n
                    big.append((n, f))
        if total > LINES:
            n, f = max(big)
            return deny(f"That prints {total} lines into the chat. Search first (grep -n), then read only the needed lines "
                        f"(sed -n '40,120p' file). If the job really needs all of it, end the command with # full.\n{f.name} ({n} lines). {parts(f)}")


def unix(a):
    m = re.match(r"^/([a-zA-Z])(/.*)?$", a)
    return f"{m[1]}:{m[2] or '/'}" if m else os.path.expanduser(a)


def after_command(d):
    r, cmd = d.get("tool_response"), d.get("tool_input", {}).get("command", "")
    if not isinstance(r, dict) or not isinstance(r.get("stdout"), str) or r.get("isImage") or r.get("persistedOutputPath"):
        return
    s = r["stdout"]
    # lines asked for by number, and "# full", come through whole
    if len(s) <= OUTPUT or re.search(r"#\s*full\b|sed -n", cmd):
        return
    box = Path(tempfile.gettempdir()) / "openworld-output"
    box.mkdir(exist_ok=True)
    for old in box.glob("out_*.txt"):
        if time.time() - old.stat().st_mtime > 2 * 86400:
            old.unlink(missing_ok=True)
    keep = box / f"out_{time.time_ns()}.txt"
    keep.write_text(s, encoding="utf-8")
    a, b = s[:KEEP].rsplit("\n", 1)[0], s[-KEEP:].split("\n", 1)[-1]
    cut = s[len(a):len(s) - len(b)]
    bad = [l.strip()[:200] for l in cut.splitlines() if re.search(r"\b(error|fail(ed)?|exception)\b", l, re.I)]
    note = f"\n\n[... {cut.count(chr(10))} lines cut by the reading hook. All of it: {keep.as_posix()} (grep it, don't cat it) ...]\n"
    if bad:
        note += f"[{len(bad)} cut lines speak of errors, the first ones:]\n" + "\n".join(bad[:15]) + "\n"
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "PostToolUse", "updatedToolOutput": {**r, "stdout": a + note + "\n" + b}}}))


def after_search(d):
    r = d.get("tool_response")
    if isinstance(r, dict) and r.get("numFiles") == 0 and not r.get("numLines"):
        print(json.dumps({"hookSpecificOutput": {"hookEventName": "PostToolUse", "additionalContext":
              "No match. To find the right place by meaning: python Tools/Where/where.py <words>"}}))


def main():
    d = json.loads(sys.stdin.buffer.read().decode("utf-8"))
    tool, t = d.get("tool_name"), d.get("tool_input") or {}
    if d.get("hook_event_name") == "PreToolUse":
        sys.path.insert(0, str(Path(__file__).parent))
        from routing import check
        why = None if tool == "Read" else check(tool, t, d.get("transcript_path"))
        if why:
            deny(why)
        elif tool == "Read":
            before_read(t)
        elif tool in ("Bash", "PowerShell"):
            before_command(t.get("command", ""), d.get("cwd") or str(ROOT))
    elif tool in ("Grep", "Glob"):
        after_search(d)
    else:
        after_command(d)


if __name__ == "__main__":
    try:
        main()
    except Exception as e:
        if os.environ.get("READING_HOOK_DEBUG"):
            raise
