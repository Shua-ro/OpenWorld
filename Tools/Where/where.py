"""Where is it? Says what each file of the project is and where to look.

  python Tools/Where/where.py gate knight        files about these words, best first
  python Tools/Where/where.py EldaShop.cs        one file: what it is; if it is gone, what to open instead
  python Tools/Where/where.py --outline <file>   its parts with line numbers
  python Tools/Where/where.py --map              writes the whole list to Tools/Where/FILE_MAP.md

It reads the project fresh every time, so it is never out of date. Hand-written help: guide.txt beside it.
"""
import difflib, os, re, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SKIP = {"Library", "Temp", "Logs", "obj", ".git", ".vs", "UserSettings", "worktrees", "Packages", "ProjectSettings", "__pycache__", "TextMesh Pro", "Welcome", "node_modules"}
TEXT = {".cs", ".md", ".txt", ".py"}
MEMBER = re.compile(r"^\s{0,8}(?:\[[^\]]*\]\s*)*(?:(?:public|private|protected|internal|static|override|virtual|abstract|async|sealed|partial|readonly)\s+)*"
                    r"(?:(?:class|struct|enum|interface)\s+(\w+)|[\w<>\[\],.?]+\s+(\w+)\s*\([^;]*$|[\w<>\[\],.?]+\s+(\w+)\s*\([^;]*\)\s*(?:=>|\{))")
NOT_NAMES = {"if", "for", "foreach", "while", "switch", "using", "lock", "return", "new", "catch", "else"}


def text_of(p):
    try:
        return p.read_text(encoding="utf-8", errors="replace")
    except OSError:
        return ""


def split(s):
    """GiantSlime_2 -> giant slime 2"""
    return [w.lower() for w in re.findall(r"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+", s)]


def short(s, n=170):
    s = re.sub(r"\s+", " ", s).strip()
    return s if len(s) <= n else s[:n].rsplit(" ", 1)[0] + " ..."


def guide():
    topics, notes, part = [], {}, None
    for line in text_of(Path(__file__).with_name("guide.txt")).splitlines():
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        if line.startswith("["):
            part = line
        elif " > " in line:
            left, right = line.split(" > ", 1)
            if part == "[topics]":
                topics.append(([w.strip().lower() for w in left.split(",")], [w.strip() for w in right.split(";")]))
            else:
                notes[left.strip()] = right.strip()
    return topics, notes


def outline(p, text=None):
    text = text_of(p) if text is None else text
    out = []
    for i, line in enumerate(text.splitlines(), 1):
        if p.suffix == ".cs":
            m = MEMBER.match(line)
            name = m and next(g for g in m.groups() if g)
            if name and name not in NOT_NAMES and line.split()[0] not in NOT_NAMES:
                out.append((i, name))
        elif p.suffix == ".md" and re.match(r"#{1,4} ", line):
            out.append((i, line.strip()))
        elif p.suffix == ".txt" and line.startswith("== "):
            out.append((i, line.strip()))
        elif p.suffix == ".py" and re.match(r"\s*(def|class) \w", line):
            out.append((i, line.strip().split("(")[0].rstrip(":")))
    return out


def about(p, text):
    if p.suffix == ".cs":
        m = re.search(r"<summary>(.*?)</summary>", text, re.S)
        if m:
            s = re.sub(r'<see cref="([^"]+)"\s*/>', r"\1", m.group(1))
            return short(re.sub(r"\s*///\s*", " ", s))
        return ""
    if p.suffix == ".py":
        m = re.search(r'^\s*(?:"""|\'\'\')(.*?)(?:\n|"""|\'\'\')', text, re.S)
        return short(m.group(1)) if m else ""
    m = re.match(r"---\n.*?^description: (.*?)$", text, re.S | re.M)
    if m:
        return short(m.group(1))
    for line in text.splitlines():
        line = re.sub(r"^(#+|==|place:)\s*", "", line.strip()).strip("*` ")
        if len(line) > 3 and line != "---":
            return short(line)
    return ""


def note_for(rel, notes):
    """Its own note, or the nearest folder's."""
    if rel in notes:
        return notes[rel]
    best = max((k for k in notes if k.endswith("/") and rel.startswith(k)), key=len, default=None)
    return notes[best] if best else ""


def memory():
    return sorted((Path.home() / ".claude" / "projects").glob("*-OpenWorld/memory/*.md"))


def files():
    for base, dirs, names in os.walk(ROOT):
        dirs[:] = [d for d in dirs if d not in SKIP]
        for n in names:
            if not n.endswith((".meta", ".csproj", ".pyc")) and n != "FILE_MAP.md":
                yield Path(base) / n


def name_of(p):
    try:
        return p.relative_to(ROOT).as_posix()
    except ValueError:
        return p.as_posix()


def show(p, text=None, extra=""):
    rel, text = name_of(p), text_of(p) if text is None and p.suffix in TEXT else text or ""
    _, notes = guide()
    size = f" ({text.count(chr(10)) + 1} lines)" if text else ""
    what = notes.get(rel) or about(p, text) or note_for(rel, notes)
    return f"{rel}{size}\n    {what}{extra}"


def search(words, limit=8):
    topics, notes = guide()
    asked = " ".join(words).lower()
    want = list(dict.fromkeys(w for x in words for w in split(x))) or [asked]
    boost, said = {}, []
    for keys, places in topics:
        if any(re.search(rf"\b{re.escape(k)}s?\b", asked) for k in keys):
            said.append(places)
            for i, pl in enumerate(places):
                boost[pl] = max(boost.get(pl, 0), 12 - i)
    found = []
    for p in [*files(), *memory()]:
        rel, code = name_of(p), p.suffix in TEXT
        name, text = split(p.stem), text_of(p) if code else ""
        desc = split(about(p, text) + " " + notes.get(rel, ""))
        parts = outline(p, text) if code else []
        score, hits = 0, set()
        for w in want:
            root = w[:-1] if len(w) > 3 and w.endswith("s") else w
            fits = lambda xs: any(x == root or x == root + "s" for x in xs)
            s = 8 * fits(name) + 4 * fits(desc)
            inside = [(i, n) for i, n in parts if fits(split(n))]
            s += 3 * bool(inside)
            if code and not s and re.search(re.escape(w), text, re.I):
                s = 1
            hits.update(inside[:3])
            score += s
            if s:
                score += 3
        if not code:
            score *= 0.6
        if rel in boost or p.name in boost:
            score += boost.get(rel, boost.get(p.name, 0))
        if "OLD" in notes.get(rel, "") or "never read" in note_for(rel, notes):
            score *= 0.3
        if score:
            found.append((score, rel, p, text, sorted(hits)[:5]))
    found.sort(key=lambda x: (-x[0], x[1]))
    lines, best = [], found[0][0] if found else 0
    folders = [pl for pls in said for pl in pls if pl.endswith("/")]
    for score, rel, p, text, hits in found[:limit]:
        if score < best * 0.25:
            break
        at = "\n    look at: " + ", ".join(f"{i} {short(n, 50)}" for i, n in hits) if hits else ""
        lines.append(show(p, text, at))
    for f in dict.fromkeys(folders):
        lines.append(f"{f}\n    folder: {note_for(f, notes) or 'see also here'}")
    if lines and best < 6 * len(want):
        lines.insert(0, "Nothing is named exactly like that. Nearest:")
    return lines


def missing(asked, limit=5):
    """What to open instead of a file that does not exist."""
    name = Path(asked.replace("\\", "/")).name
    every = [*files(), *memory()]
    same = [p for p in every if p.name.lower() == name.lower()]
    if same:
        return [f"{name} is not in that folder. It is here:"] + [show(p) for p in same[:limit]]
    lines = [f"There is no file {name} in the project now."]
    try:
        log = subprocess.run(["git", "log", "-1", "-M", "--diff-filter=DR", "--name-status", "--format=%h %ad %s", "--date=short", "--", f":(glob,icase)**/{name}"],
                             cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=8).stdout.split("\n")
        if log[0]:
            lines.append(f"Git had it; it was removed or renamed in: {short(log[0], 110)}")
    except (OSError, subprocess.SubprocessError):
        pass
    stem, ext = Path(name).stem, Path(name).suffix
    near = difflib.get_close_matches(stem.lower(), {p.stem.lower() for p in every if not ext or p.suffix == ext}, 3, 0.75)
    close = [show(p) for p in every if p.stem.lower() in near and (not ext or p.suffix == ext)][:limit]
    if close:
        lines += ["Nearly the same name:"] + close
    seen = {c.split(' (')[0] for c in close}
    more = [x for x in search([stem], limit) if x.split(' (')[0].split('\n')[0] not in seen]
    if more:
        lines += ["About the same thing:"] + more
    elif not close:
        lines.append("Nothing close to it. Search by what it does: python Tools/Where/where.py <words>")
    return lines


def write_map():
    _, notes = guide()
    rows, art = {}, {}
    for p in files():
        rel = name_of(p)
        folder = rel.rsplit("/", 1)[0] + "/" if "/" in rel else "(project folder)"
        if p.suffix in TEXT and "never read" not in note_for(rel, notes):
            t = text_of(p)
            rows.setdefault(folder, []).append(f"- `{p.name}` ({t.count(chr(10)) + 1}): {notes.get(rel) or about(p, t) or '?'}")
        else:
            art.setdefault(folder, []).append(p.name)
    out = ["# File map", "", "Written by `python Tools/Where/where.py --map`, don't edit. For chats: search with where.py, never read this whole.", ""]
    for f in sorted({*rows, *art}):
        out += [f"## {f}", *([notes[f]] if f in notes else []), *sorted(rows.get(f, []))]
        if f in art:
            a = sorted(art[f])
            out.append(f"- {len(a)} other files: " + ", ".join(a[:6]) + (" ..." if len(a) > 6 else ""))
        out.append("")
    target = Path(__file__).with_name("FILE_MAP.md")
    target.write_text("\n".join(out), encoding="utf-8")
    return target


def main(args):
    if not args or args[0] in ("-h", "--help"):
        print(__doc__)
    elif args[0] == "--map":
        print("Written:", name_of(write_map()))
    elif args[0] == "--outline" and len(args) > 1:
        p = Path(args[1]) if Path(args[1]).exists() else ROOT / args[1]
        print("\n".join(f"{i} {short(n, 90)}" for i, n in outline(p)) if p.exists() else "\n".join(missing(args[1])))
    elif len(args) == 1 and re.search(r"\.\w{1,8}$", args[0]):
        p = ROOT / args[0]
        print(show(p) if p.is_file() else "\n".join(missing(args[0])))
    else:
        print("\n".join(search(args)) or "Nothing found. Try another word, or see the folders in Tools/Where/guide.txt")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main(sys.argv[1:])
