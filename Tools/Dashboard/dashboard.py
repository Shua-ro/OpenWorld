"""Local dashboard: one HTML page from files on disk (chats, choices waiting). No network, no AI.
python Tools/Dashboard/dashboard.py          writes dashboard.html and choices.html beside this file
python Tools/Dashboard/dashboard.py --open   writes it and opens it"""
import base64, glob, html, json, os, pathlib, sys
from datetime import datetime, timedelta, timezone

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'dashboard.html')
LOGS = os.path.expanduser('~/.claude/projects')
RESET = datetime(2027, 1, 1, 6, tzinfo=timezone.utc)  # Friday 14:00 Manila, as in usage-watch/week.py
WEIGHT = {'opus': 1.0, 'sonnet': .5, 'haiku': .2, 'fable': 2.0}
e = html.escape
# Estimate of the weekly limit: the app showed about 96% used on 31 Dec 2026 around 15:10, when this PC's
# logs held 125.4 million weighted units since the reset. If the real figure drifts, change these two numbers.
PCT_PER_UNIT = 96 / 125_369_238
DAY_SHARE = 100 / 7  # a day's even share of the week, in percent of the weekly limit
ROOT = os.path.dirname(os.path.dirname(HERE))
CHOICES = os.path.join(HERE, 'choices')  # format: README.md beside this file
IMAGE = ('.png', '.jpg', '.jpeg', '.gif', '.webp')

def url(path):
    full = os.path.join(ROOT, path)
    return pathlib.Path(os.path.abspath(full)).as_uri(), os.path.exists(full)

def choices():
    out = []
    for f in sorted(glob.glob(CHOICES + '/*.json'), key=os.path.getmtime):
        name = os.path.basename(f)
        try:
            with open(f, encoding='utf-8-sig') as fh: d = json.load(fh)
            out.append((name, d['question'], d.get('chat', ''), [(o['label'], o.get('file', '')) for o in d['options']]))
        except (OSError, ValueError, KeyError, TypeError) as err:
            out.append((name, f'Cannot read this file: {err!r}', '', []))
    return out

def choice_html(n, name, question, chat, options):
    takes = ''
    for label, path in options:
        media = ''
        if path:
            src, there = url(path)
            if not there: media = f'<p class="big">Missing file: {e(path)}</p>'
            elif path.lower().endswith(IMAGE): media = f'<a href="{src}" target="_blank"><img src="{src}" alt="{e(label)}"></a>'
            else: media = f'<audio controls preload="none" src="{src}"></audio>'
        takes += f'<div><label><input type="radio" name="c{n}" value="{e(label)}"> {e(label)}</label>{media}</div>'
    return (f'<section data-q="{e(chat or name)}: {e(question)}"><h3>{e(question)}</h3>'
            f'<p class="n">{e(chat or name)}</p><div class="t">{takes}</div></section>')

def choices_html():
    found = choices()
    image = [any(p.lower().endswith(IMAGE) for _, p in c[3]) for c in found]
    body = ''
    for head, want in (('Layouts and other choices', True), ('Voices', False)):
        part = ''.join(choice_html(n, *c) for n, c in enumerate(found)
                       if (image[n] or not any(p for _, p in c[3])) == want)
        body += f'<h2>{head}</h2>' + (part or '<p class="n">Nothing waiting.</p>')
    old = url('Tools/Voice/pick.html')
    if old[1]: body += f'<p><a href="{old[0]}">Older voice page: E Rank gate takes</a></p>'
    return body + '<p><button onclick="copyPicks()">Copy my picks</button> <span id="s"></span><textarea id="o"></textarea></p>'

SCRIPT = '''function copyPicks(){
  const out=[...document.querySelectorAll('section')].map(s=>{const c=s.querySelector('input:checked');return c?s.dataset.q+' => '+c.value:null}).filter(Boolean)
  const t=out.length?'My picks:\\n'+out.join('\\n'):'My picks: none'
  const o=document.getElementById('o'),s=document.getElementById('s')
  navigator.clipboard.writeText(t).then(()=>s.textContent='Copied '+out.length,()=>{o.style.display='block';o.value=t;o.select();s.textContent='Press Ctrl+C'})
}
document.addEventListener('play',e=>document.querySelectorAll('audio').forEach(a=>a!==e.target&&a.pause()),true)'''

def open_chats():
    """Log names of the chats the desktop app lists as not archived; None if it has no records here."""
    found, out = False, {}
    for base in (os.environ.get('LOCALAPPDATA', '') + '/Claude-Data/*', os.environ.get('APPDATA', '') + '/Claude*'):
        for f in glob.glob(base + '/claude-code-sessions/*/*/local_*.json'):
            try:
                with open(f, encoding='utf-8') as fh: d = json.load(fh)
            except (OSError, ValueError): continue
            found = True
            out[d.get('cliSessionId')] = bool(d.get('isArchived')), bool(d.get('spawnedFrom'))  # archived, started by a chat
    return out if found else None

GROUPS = ('Orchestrator', 'Token manager', 'Directors', 'Workers', 'Other chats')

def group(title, started):
    low = title.lower()
    if 'orchestrator' in low: return 'Orchestrator'
    if 'token manager' in low: return 'Token manager'
    if 'director' in low: return 'Directors'
    return 'Workers' if started else 'Other chats'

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
                    c['msgs'][m.get('id')] = t, w * (i + 1.25 * (n - h) + 2 * h + .05 * r + 5 * o)
        if main: c['title'] = title
    rows = [(c['last'], c['title'] or k[1][:8], k[0].split('-Projects-')[-1][:30], c['size'], sum(u for _, u in c['msgs'].values()),
             sum(u for t, u in c['msgs'].values() if t.astimezone().date() == now.astimezone().date()), k[1])
            for k, c in out.items() if c['last'] and c['last'] >= start]
    return sorted(rows, reverse=True), start, end

def chats_html():
    rows, start, end = chats()
    week = sum(r[4] for r in rows) * PCT_PER_UNIT  # hidden chats still count as used
    today = sum(r[5] for r in rows) * PCT_PER_UNIT
    keep = open_chats()
    every, known = rows, keep or {}
    if keep is not None: rows = [r for r in rows if r[6] in keep and not keep[r[6]][0]]
    top = max((r[4] for r in rows), default=0) or 1
    def table(rows):
        top = max((r[4] for r in rows), default=0) or 1
        body = ''
        for name in GROUPS:
            part = [r for r in rows if group(r[1], known.get(r[6], (False, False))[1]) == name]
            if not part: continue
            body += (f'<tr class="group"><td colspan="4">{name} ({len(part)})</td>'
                     f'<td>{sum(r[4] for r in part) * PCT_PER_UNIT:.1f}%</td><td>{sum(r[5] for r in part) * PCT_PER_UNIT:.1f}%</td></tr>')
            body += ''.join(f'<tr><td>{e(title)}</td><td>{e(proj)}</td><td>{last.astimezone():%a %d %H:%M}</td>'
                            f'<td class="{"big" if size > 200_000 else ""}">{size // 1000}k</td>'
                            f'<td><i style="width:{80 * use / top:.0f}px"></i>{use * PCT_PER_UNIT:.1f}%</td>'
                            f'<td>{spent * PCT_PER_UNIT:.1f}%</td></tr>'
                            for last, title, proj, size, use, spent, _ in part)
        return ('<table><tr><th>Chat</th><th>Project</th><th>Last activity</th><th>Size</th><th>Week</th><th>Today</th></tr>'
                f'{body}</table>')
    day = 100 * today / DAY_SHARE
    sums = []  # (group, chats, week %, today %) over every chat of the week
    for name in GROUPS:
        part = [r for r in every if group(r[1], known.get(r[6], (False, False))[1]) == name]
        if part: sums.append((name, len(part), sum(r[4] for r in part) * PCT_PER_UNIT, sum(r[5] for r in part) * PCT_PER_UNIT))
    sums.sort(key=lambda x: -x[2])
    lead = f'{sums[0][0]} used the most this week ({sums[0][2]:.1f}% of the limit).' if sums else 'No use yet this week.'
    if every:
        big = max(every, key=lambda r: r[4])
        lead += f' The costliest chat was {e(big[1])} ({big[4] * PCT_PER_UNIT:.1f}%).'
    summary = (f'<section class="card col-12"><h2>Week summary</h2><p class="n">{lead}</p>'
               '<table><tr><th>Group</th><th>Chats</th><th>Whole week</th><th>Today</th></tr>'
               + ''.join(f'<tr><td>{n}</td><td>{c}</td><td><i style="width:{2 * w:.0f}px"></i>{w:.1f}%</td><td>{t:.1f}%</td></tr>'
                         for n, c, w, t in sums) + '</table></section>')
    kpis = ''.join(f'<section class="card kpi col-4"><p class="label">{name}</p><p class="value">{value}</p></section>'
                   for name, value in (('Left this week', f'{max(100 - week, 0):.0f}%'), ('Used today', f'{today:.1f}%'),
                                       ('Chats open', len(rows))))
    return (f'<div class="grid"><section class="card hero col-7"><p class="label">This week\'s usage</p>'
            f'<p class="big-value">{week:.0f}%</p><p class="label">of the weekly limit, resets {end.astimezone():%a %d %H:%M}</p>'
            f'<u><s style="width:{min(week, 100):.0f}%"></s></u><p class="n">Estimate from this PC\'s logs only; other devices are not counted.</p></section>'
            f'<section class="card col-5"><h2>Today against a day</h2><div class="gauge" style="--p:{min(day, 100):.0f}">'
            f'<div><b>{day:.0f}%</b><span>of a day\'s share</span></div></div>'
            f'<p class="n">A day\'s share is {DAY_SHARE:.1f}% of the week (100 / 7).</p></section>{kpis}{summary}'
            '</div>',
            '<div class="grid"><section class="card col-12"><h2>Chats</h2><p class="n">Week and Today are percent of the weekly limit. '
            'Size is the context at the last reply. Only chats still open in the app are listed, unless you tick Whole week. Workers are chats another chat started; '
            'a chat\'s own helper agents are counted inside it.</p>'
            f'<input type="checkbox" id="all"><label for="all"> Whole week: also the archived and cleared chats ({len(every) - len(rows)} more)</label>'
            f'<div class="open">{table(rows)}</div><div class="every">{table(every)}</div></section></div>')

# The look follows the user's villa app (C:/Projects/villa-cornitz-app, tokens.css): icon rail, forest green and sand, bento cards.
FONT = 'C:/Projects/villa-cornitz-app/src/fonts/Geist-Variable.woff2'  # used if there
STYLE = '''*{box-sizing:border-box}
body{margin:0;font:400 15px/1.5 "Geist","Segoe UI",system-ui,sans-serif;letter-spacing:-.01em;background:#f2f4ef;color:#16211a}
.app{display:grid;grid-template-columns:76px 1fr;min-height:100vh}
aside{position:sticky;top:0;height:100vh;display:flex;flex-direction:column;align-items:center;gap:12px;padding:20px 0;background:#fff;box-shadow:0 1px 2px rgba(22,33,26,.04)}
aside a{display:flex;align-items:center;justify-content:center;width:44px;height:44px;border-radius:999px;color:#5b6a60}
aside a:hover{background:#edf1ea;color:#16211a}aside a[aria-current]{background:#1f4d36;color:#fff}
svg{width:20px;height:20px;fill:none;stroke:currentColor;stroke-width:1.75;stroke-linecap:round;stroke-linejoin:round}
main{padding:32px;width:100%;max-width:1200px;margin:0 auto}a{color:#1f4d36}h1{margin:0;font-size:2rem;font-weight:600}h2{margin:0 0 4px;font-size:1.125rem;font-weight:600}h3{margin:0;font-size:1rem}
.n,.label{color:#5b6a60;font-size:.875rem;margin:4px 0}
.grid{display:grid;grid-template-columns:repeat(12,1fr);gap:20px;margin:24px 0 20px}.col-4{grid-column:span 4}.col-5{grid-column:span 5}.col-7{grid-column:span 7}.col-12{grid-column:span 12;overflow-x:auto}
.card{background:#fff;border-radius:20px;padding:24px;box-shadow:0 1px 2px rgba(22,33,26,.04);transition:.15s}.card:hover{box-shadow:0 6px 24px rgba(22,33,26,.06)}
.hero{background:#1f4d36;color:#fff}.hero .label,.hero .n{color:#cfe0d4}.big-value{margin:0;font-size:4.5rem;line-height:1.1;font-weight:600}
.value{margin:0;font-size:2rem;font-weight:600}u{display:block;height:10px;background:rgba(255,255,255,.18);border-radius:999px;margin:14px 0}s{display:block;height:10px;background:#e0a94f;border-radius:999px}
.gauge{width:150px;height:150px;margin:12px auto;border-radius:50%;background:conic-gradient(#1f4d36 calc(var(--p)*1%),#e3eee5 0);display:flex;align-items:center;justify-content:center}
.gauge div{width:118px;height:118px;border-radius:50%;background:#fff;display:flex;flex-direction:column;align-items:center;justify-content:center}.gauge b{font-size:1.5rem}.gauge span{font-size:.75rem;color:#5b6a60}
table{border-collapse:collapse;width:100%}td,th{border-bottom:1px solid #e2e7df;padding:10px 8px;text-align:left}th{color:#7d8b82;font-size:.75rem;font-weight:600}tr:hover td{background:#edf1ea}.every,#all:checked~.open{display:none}#all:checked~.every{display:block}label{cursor:pointer}.group td{background:#e3eee5;font-weight:600;color:#1f4d36}
i{display:inline-block;height:8px;border-radius:999px;background:#c98a2e;margin-right:6px}.big{color:#c93c3c;font-weight:600}
section section{background:#edf1ea;border-radius:14px;padding:14px 18px;margin:12px 0}
.t{display:flex;flex-wrap:wrap;gap:16px}img{display:block;max-width:440px;max-height:320px;border-radius:14px}audio{display:block}
textarea{width:100%;height:120px;display:none}button{font:inherit;font-weight:600;background:#1f4d36;color:#fff;border:0;border-radius:999px;padding:10px 20px;cursor:pointer}
@media(max-width:800px){.col-4,.col-5,.col-7{grid-column:span 12}}'''

def icon(page, label, shape, here):
    now = ' aria-current="page"' if page == here else ''
    return f'<a href="{page}" title="{label}" aria-label="{label}"{now}><svg viewBox="0 0 24 24">{shape}</svg></a>'

PAGES = (('dashboard.html', 'Overview', '<rect x="3" y="3" width="7" height="7" rx="2"/><rect x="14" y="3" width="7" height="7" rx="2"/>'
          '<rect x="3" y="14" width="7" height="7" rx="2"/><rect x="14" y="14" width="7" height="7" rx="2"/>'),
         ('choices.html', 'Choices', '<path d="M9 11l3 3 8-8M20 12v7a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h9"/>'))

def font_css():
    try:
        with open(FONT, 'rb') as fh: data = base64.b64encode(fh.read()).decode()
    except OSError: return ''
    return f'@font-face{{font-family:Geist;src:url(data:font/woff2;base64,{data}) format("woff2");font-weight:100 900}}'

def main():
    overview, table = chats_html()
    bodies = (overview + table, f'<div class="grid"><section class="card col-12">{choices_html()}</section></div>'
              f'<script>{SCRIPT}</script>')
    style = font_css() + STYLE
    for (page, title, _), body in zip(PAGES, bodies):
        nav = ''.join(icon(*p, page) for p in PAGES)
        with open(os.path.join(HERE, page), 'w', encoding='utf-8') as fh:
            fh.write(f'<!DOCTYPE html><meta charset="utf-8"><title>{title} - OpenWorld dashboard</title><style>{style}</style>'
                     f'<div class="app"><aside>{nav}</aside><main><h1>{title}</h1>'
                     f'<p class="n">OpenWorld, made {datetime.now():%d %b %H:%M}. Open Dashboard.cmd again to refresh.</p>'
                     f'{body}</main></div>')
    print(OUT)
    if '--open' in sys.argv: os.startfile(OUT)

if __name__ == '__main__':
    main()
