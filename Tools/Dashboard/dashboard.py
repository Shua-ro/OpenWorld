"""Local dashboard: one HTML page from files on disk (chats, choices waiting). No network, no AI.
python Tools/Dashboard/dashboard.py          writes dashboard.html beside this file
python Tools/Dashboard/dashboard.py --open   writes it and opens it"""
import glob, html, json, os, sys
from datetime import datetime, timedelta, timezone

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'dashboard.html')
LOGS = os.path.expanduser('~/.claude/projects')
RESET = datetime(2027, 1, 1, 6, tzinfo=timezone.utc)  # Friday 14:00 Manila, as in usage-watch/week.py
WEIGHT = {'opus': 1.0, 'sonnet': .5, 'haiku': .2, 'fable': 2.0}
e = html.escape

def chats():
    now = datetime.now(timezone.utc)
    end = RESET + timedelta(weeks=-(-(now - RESET) // timedelta(weeks=1)))
    start, out = end - timedelta(weeks=1), {}
    for f in glob.glob(LOGS + '/**/*.jsonl', recursive=True):
        if os.path.getmtime(f) < start.timestamp(): continue
        parts = os.path.relpath(f, LOGS).split(os.sep)
        key = (parts[0], parts[1].removesuffix('.jsonl'))  # a subagent's log counts for its chat
        c = out.setdefault(key, {'title': '', 'last': None, 'size': 0, 'msgs': {}})
        main, title = len(parts) == 2, ''
        with open(f, encoding='utf-8', errors='replace') as fh:
            for line in fh:
                if '"usage"' not in line and 'itle"' not in line: continue
                try: d = json.loads(line)
                except ValueError: continue
                if not isinstance(d, dict): continue
                title = d.get('customTitle') or d.get('aiTitle') or title
                m = d.get('message')
                u = m.get('usage') if isinstance(m, dict) else None
                if not u or not d.get('timestamp') or m.get('model') == '<synthetic>': continue
                t = datetime.fromisoformat(d['timestamp'].replace('Z', '+00:00'))
                i, o = u.get('input_tokens', 0), u.get('output_tokens', 0)
                r, n = u.get('cache_read_input_tokens', 0), u.get('cache_creation_input_tokens', 0)
                h = (u.get('cache_creation') or {}).get('ephemeral_1h_input_tokens', 0)
                if main and not d.get('isSidechain') and (not c['last'] or t >= c['last']):
                    c['last'], c['size'] = t, i + r + n + o
                if start <= t < end:
                    w = next((v for k, v in WEIGHT.items() if k in (m.get('model') or '')), 1.0)
                    c['msgs'][m.get('id')] = w * (i + 1.25 * (n - h) + 2 * h + .05 * r + 5 * o)
        if main: c['title'] = title
    rows = [(c['last'], c['title'] or k[1][:8], k[0].split('-Projects-')[-1][:30], c['size'], sum(c['msgs'].values()))
            for k, c in out.items() if c['last'] and c['last'] >= start]
    return sorted(rows, reverse=True), start, end

def chats_html():
    rows, start, end = chats()
    total = sum(r[4] for r in rows) or 1
    body = ''.join(f'<tr><td>{e(title)}</td><td>{e(proj)}</td><td>{last.astimezone():%a %d %H:%M}</td>'
                   f'<td class="{"big" if size > 200_000 else ""}">{size // 1000}k</td>'
                   f'<td><i style="width:{100 * use / total:.0f}px"></i>{100 * use / total:.1f}%</td></tr>'
                   for last, title, proj, size, use in rows)
    return (f'<h2>Chats</h2><p class="n">Week {start.astimezone():%d %b %H:%M} to {end.astimezone():%d %b %H:%M}. '
            'Usage is each chat\'s share of what this PC used, not of the weekly limit. Size is the context at the last reply.</p>'
            f'<table><tr><th>Chat</th><th>Project</th><th>Last activity</th><th>Size</th><th>Usage</th></tr>{body}</table>')

STYLE = '''body{font:15px/1.4 sans-serif;max-width:980px;margin:24px auto;padding:0 16px;background:#14141a;color:#eee}
table{border-collapse:collapse;width:100%}td,th{border-bottom:1px solid #333;padding:4px 8px;text-align:left}
i{display:inline-block;height:8px;background:#6a8;margin-right:6px}.big{color:#f96}.n{color:#9ab;font-size:13px}'''

def main():
    page = (f'<!DOCTYPE html><meta charset="utf-8"><title>OpenWorld dashboard</title><style>{STYLE}</style>'
            f'<h1>Dashboard</h1><p class="n">Made {datetime.now():%d %b %H:%M}. Run dashboard.py again to refresh.</p>'
            + chats_html())
    with open(OUT, 'w', encoding='utf-8') as fh: fh.write(page)
    print(OUT)
    if '--open' in sys.argv: os.startfile(OUT)

if __name__ == '__main__':
    main()
