"""Local dashboard: one HTML page from files on disk (chats, choices waiting). No network, no AI.
python Tools/Dashboard/dashboard.py          writes dashboard.html and choices.html beside this file
python Tools/Dashboard/dashboard.py --watch  rewrites them about every 20 seconds until the window is closed
python Tools/Dashboard/dashboard.py --open   writes it and opens it"""
import base64, glob, html, importlib.util, json, math, os, pathlib, platform, re, sys, time
from datetime import datetime, timedelta, timezone

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'dashboard.html')
LOGS = os.path.expanduser('~/.claude/projects')
RESET = datetime(2027, 1, 1, 6, tzinfo=timezone.utc)  # Friday 14:00 Manila, as in usage-watch/week.py
WEIGHT = {'opus': 1.0, 'sonnet': .5, 'haiku': .2, 'fable': 2.0}
e = html.escape
# Estimate of the weekly limit: the app showed 98% used (2% left) on 31 Dec 2026 around 16:00, when this PC's
# logs held 126.8 million weighted units since the reset. If the real figure drifts, change these two numbers.
PCT_PER_UNIT = 98 / 126_761_442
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

PICK = os.path.join(ROOT, 'Tools', 'Voice', 'pick.html')  # the voice chats' own page of takes

def pick_sections(page=PICK):
    """The lines of the voice pick page whose takes are still on disk, ready to show here."""
    try:
        with open(page, encoding='utf-8') as fh: text = fh.read()
    except OSError: return ''
    folder, out = os.path.dirname(page), ''
    for part in re.findall(r'<section data-line=.*?</section>', text, re.S):
        if not any(os.path.exists(os.path.join(folder, x)) for x in re.findall(r'src="([^"]+)"', part)): continue
        out += re.sub(r'src="([^"]+)"', lambda m: f'src="{pathlib.Path(os.path.abspath(os.path.join(folder, m[1]))).as_uri()}"', part)
    return out

# done lines are only hidden, in this browser; a line with new takes counts as new again
VOICE = """const lines=[...document.querySelectorAll('section[data-q],section[data-line]')]
if(lines.length){
  const key=s=>(s.dataset.line||s.dataset.q)+'|'+[...s.querySelectorAll('audio,img')].map(a=>a.src.split('/').pop()).join(',')
  const load=k=>{try{return JSON.parse(localStorage.getItem(k))||[]}catch(e){return []}},save=(k,v)=>{try{localStorage.setItem(k,JSON.stringify(v))}catch(e){}}
  const done=new Set(load('done'));let show=false
  const $=id=>document.getElementById(id)
  function draw(){
    let left=0,gone=0,picked=0,takes=0
    lines.forEach(s=>{const d=done.has(key(s));d?gone++:left++;s.hidden=d&&!show;s.classList.toggle('done',d)
      if(!d&&s.dataset.line){takes++;if(s.querySelector('input:checked'))picked++}
      s.querySelector('.mark').textContent=d?'Undo done':'Done'})
    document.querySelectorAll('.group-of').forEach(g=>g.hidden=![...g.querySelectorAll('section[data-q]')].some(s=>!s.hidden))
    if($('count')){$('count').textContent=takes+' to pick, '+picked+' chosen';$('alldone').hidden=!takes}
    $('showdone').textContent=(show?'Hide done':'Show done')+' ('+gone+')';$('showdone').hidden=!gone
    $('empty').hidden=!!left||show
  }
  const mark=(list,on)=>{list.forEach(s=>{on?done.add(key(s)):done.delete(key(s));if(on)s.querySelectorAll('input').forEach(i=>i.checked=false)});save('done',[...done]);draw()}
  lines.forEach(s=>{const b=document.createElement('button');b.type='button';b.className='mark soft';b.onclick=()=>mark([s],!done.has(key(s)));s.append(b)
    s.addEventListener('change',draw)})
  if($('alldone'))$('alldone').onclick=()=>mark(lines.filter(s=>s.dataset.line),true)
  $('donepicked').onclick=()=>mark(lines.filter(s=>s.querySelector('input:checked')),true)
  $('showdone').onclick=()=>{show=!show;draw()}
  draw()
}"""

def choices_html():
    found = choices()
    image = [any(p.lower().endswith(IMAGE) for _, p in c[3]) for c in found]
    body = ''
    for head, want in (('Layouts and other choices', True), ('Voices', False)):
        part = ''.join(choice_html(n, *c) for n, c in enumerate(found)
                       if (image[n] or not any(p for _, p in c[3])) == want)
        if part: body += f'<div class="group-of"><h2>{head}</h2>{part}</div>'
    takes = pick_sections()
    if takes:
        body += ('<div class="head"><h2>Voice takes</h2><span id="count" role="status"></span>'
                 '<button type="button" class="soft" id="alldone">Mark all done</button></div>'
                 '<p class="n">Play, pick a take on each line, copy your picks into the chat, then mark them done to clear them from this page.</p>'
                 f'{takes}')
    if found or takes:
        body += ('<p id="empty" class="n" hidden>Everything here is done.</p>'
                 '<div class="bar"><button onclick="copyPicks()">Copy my picks</button>'
                 '<button type="button" class="soft" id="donepicked">Mark picked as done</button>'
                 '<button type="button" class="soft" id="showdone"></button>'
                 + ' <span id="s" role="status"></span><textarea id="o"></textarea></div>')
    else:
        body = '<h2>Nothing to pick</h2><p class="n">When a chat needs you to choose a picture or a voice take, it shows up here.</p>'
    return body

SCRIPT = '''function copyPicks(){
  const out=[...document.querySelectorAll('section[data-q]:not([hidden]),section[data-line]:not([hidden])')].map(s=>{const c=s.querySelector('input:checked');return c?(s.dataset.q||s.dataset.line)+' => '+c.value:null}).filter(Boolean)
  const t=out.length?'My picks:\\n'+out.join('\\n'):'My picks: none'
  const o=document.getElementById('o'),s=document.getElementById('s')
  navigator.clipboard.writeText(t).then(()=>s.textContent='Copied '+out.length,()=>{o.style.display='block';o.value=t;o.select();s.textContent='Press Ctrl+C'})
}
document.addEventListener('play',e=>document.querySelectorAll('audio').forEach(a=>a!==e.target&&a.pause()),true)'''

def records():
    """The desktop app's own session records."""
    for base in (os.environ.get('LOCALAPPDATA', '') + '/Claude-Data/*', os.environ.get('APPDATA', '') + '/Claude*'):
        for f in glob.glob(base + '/claude-code-sessions/*/*/local_*.json'):
            try:
                with open(f, encoding='utf-8') as fh: yield json.load(fh)
            except (OSError, ValueError): continue

def log_end(d):
    """'answered' if the chat's log ends with a message to it, 'asking' if it ends with a question still open."""
    for f in glob.glob(f'{LOGS}/*/{d.get("cliSessionId")}.jsonl'):
        with open(f, 'rb') as fh:
            fh.seek(max(os.path.getsize(f) - 200_000, 0))
            lines = fh.read().decode('utf-8', 'replace').splitlines()
        for line in reversed(lines):
            try: x = json.loads(line)
            except ValueError: continue
            if not isinstance(x, dict) or x.get('type') not in ('user', 'assistant') or x.get('isSidechain') or x.get('isMeta'): continue
            body = (x.get('message') or {}).get('content')
            parts = [b for b in body if isinstance(b, dict)] if isinstance(body, list) else []
            if x['type'] == 'user': return '' if any(b.get('type') == 'tool_result' for b in parts) else 'answered'
            return 'asking' if any(b.get('name') in ('AskUserQuestion', 'ExitPlanMode') for b in parts) else ''
    return ''

def waiting_card(found=None):
    """Open chats waiting for the user: a question stays until it is answered, anything else until it is read."""
    rows = []
    for d in records() if found is None else found:
        if d.get('isArchived'): continue
        note, end = d.get('postTurnSummary') or {}, log_end(d)
        if note.get('summarizes_uuid') != d.get('lastAssistantUuid'): note = {}  # about an earlier reply: out of date
        blocked = note.get('status_category') in ('blocked', 'needs_input')
        need = note.get('needs_action') or (note.get('status_detail') if blocked else '')
        if end == 'asking': need = need or 'Asked you a question.'  # asked mid-turn, before the app writes a note
        elif end == 'answered' or not need: continue
        elif not blocked and d.get('lastFocusedAt', 0) > d.get('lastActivityAt', 0): continue  # opened since it replied: read
        rows.append((d.get('lastActivityAt', 0), d.get('title') or 'Untitled', need, d.get('sessionId', '')))
    body = ''.join(f'<li><a href="claude://claude.ai/epitaxy/{e(i)}">{e(title)}</a><span>{e(need)}</span></li>'
                   for _, title, need, i in sorted(rows, reverse=True))
    return (f'<section class="card col-12 wait"><h2>Waiting for you{f" ({len(rows)})" if rows else ""}</h2>'
            + (f'<ul>{body}</ul>' if rows else '<p class="n">No chat is waiting for your answer.</p>') + '</section>')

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
    if re.match(r'\s*(build|new) card\b', low): return 'Workers'  # the user's name for a worker, whoever started it
    if 'orchestrator' in low: return 'Orchestrator'
    if 'token manager' in low: return 'Token manager'
    if 'director' in low: return 'Directors'
    return 'Workers' if started else 'Other chats'

IMPORTS = os.path.join(HERE, 'imports')  # summaries exported on another PC; Import.cmd puts them here
PC = platform.node() or 'this PC'
IMPORTED, LOCAL = {}, {}  # filled by chats(): imported chat id -> (archived, started), and this PC's own chats

def merge_imports(out):
    """Add the chats of other PCs, from the newest summary of each, to the ones read here."""
    newest = {}
    for f in glob.glob(IMPORTS + '/*.json'):
        try:
            with open(f, encoding='utf-8-sig') as fh: d = json.load(fh)
            if d['pc'] != PC and d['made'] > newest.get(d['pc'], {}).get('made', ''): newest[d['pc']] = d
        except (OSError, ValueError, KeyError, TypeError): continue
    here = {k[1] for k in out}
    IMPORTED.clear()
    for pc, d in newest.items():
        for c in d['chats']:
            if c['id'] in here: continue
            msgs = {h: (datetime.fromisoformat(h), tok, units) for h, (tok, units) in c['hours'].items()}
            out['on ' + pc, c['id']] = {'title': c['title'], 'last': datetime.fromisoformat(c['last']), 'size': c['size'], 'msgs': msgs}
            IMPORTED[c['id']] = False, c['started']

def summary():
    """This PC's usage by chat and by hour, for the Export button. Names and figures only, no chat text."""
    started = {d.get('cliSessionId'): bool(d.get('spawnedFrom')) for d in records()}
    found = []
    for (folder, sid), c in LOCAL.items():
        if not c['last']: continue
        hours = {}
        for t, tok, units in c['msgs'].values():
            h = t.astimezone(timezone.utc).replace(minute=0, second=0, microsecond=0).isoformat()
            a = hours.setdefault(h, [0, 0])
            a[0] += tok
            a[1] += round(units)
        if hours:
            found.append({'id': sid, 'title': c['title'] or sid[:8], 'last': c['last'].isoformat(), 'size': c['size'],
                          'started': started.get(sid, False), 'hours': hours})
    return {'pc': PC, 'made': datetime.now(timezone.utc).isoformat(), 'chats': found}

def export_card():
    data = json.dumps(summary()).replace('</', '<\\/')
    name = 'dashboard-' + re.sub(r'[^A-Za-z0-9_-]', '-', PC) + '.json'
    others = sorted({k for k in IMPORTED})
    note = f'{len(others)} chats from another PC are included.' if others else 'Nothing imported yet.'
    return (f'<div class="grid"><section class="card col-12"><h2>Two PCs</h2><p class="n">Export here, then drop the file onto '
            f'Import.cmd on the other PC. {note}</p><button type="button" id="export" data-name="{e(name)}">Export summary</button>'
            f'</section></div><script type="application/json" id="summary">{data}</script>'
            "<script>document.getElementById('export').onclick=e=>{const a=document.createElement('a');"
            "a.href=URL.createObjectURL(new Blob([document.getElementById('summary').textContent],{type:'application/json'}));"
            "a.download=e.target.dataset.name;a.click()}</script>")

def month_start(now):
    """The month runs from the 25th at 14:00 to the next one, as the user set it."""
    m = now.astimezone().replace(day=25, hour=14, minute=0, second=0, microsecond=0)
    if m > now: m = (m.replace(day=1) - timedelta(days=1)).replace(day=25)
    return m

PARSED = {}  # log path -> (its time and size when read, what it held); the --watch loop re-reads only changed logs

def read_log(f, main):
    """One log file: its title, the last reply (time, context size) and every reply's usage."""
    st = os.stat(f)
    stamp = st.st_mtime_ns, st.st_size
    if f in PARSED and PARSED[f][0] == stamp: return PARSED[f][1]
    title, last, size, msgs = '', None, 0, {}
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
            if main and not d.get('isSidechain') and (not last or t >= last): last, size = t, i + r + n + o
            w = next((v for k, v in WEIGHT.items() if k in (m.get('model') or '')), 1.0)
            msgs[m.get('id')] = t, i + o + r + n, w * (i + 1.25 * (n - h) + 2 * h + .05 * r + 5 * o)
    PARSED[f] = stamp, (title, last, size, msgs)
    return PARSED[f][1]

def chats():
    now = datetime.now(timezone.utc)
    end = RESET + timedelta(weeks=-(-(now - RESET) // timedelta(weeks=1)))
    start, out = end - timedelta(weeks=1), {}
    month = month_start(now)
    since, today = min(start, month), now.astimezone().date()
    for f in glob.glob(LOGS + '/**/*.jsonl', recursive=True):
        if os.path.getmtime(f) < since.timestamp(): continue
        parts = os.path.relpath(f, LOGS).split(os.sep)
        key = (parts[0], parts[1].removesuffix('.jsonl'))  # a subagent's log counts for its chat
        c = out.setdefault(key, {'title': '', 'last': None, 'size': 0, 'msgs': {}})
        main = len(parts) == 2
        title, last, size, msgs = read_log(f, main)
        c['msgs'].update((i, m) for i, m in msgs.items() if since <= m[0])
        if main: c['title'], c['last'], c['size'] = title, last, size
    LOCAL.clear()
    LOCAL.update(out)
    merge_imports(out)
    rows = []
    for k, c in out.items():
        if not c['last'] or c['last'] < since: continue
        week = [m for m in c['msgs'].values() if start <= m[0] < end]
        day = [m for m in c['msgs'].values() if m[0].astimezone().date() == today]
        rows.append((c['last'], c['title'] or k[1][:8], k[0].split('-Projects-')[-1][:30], c['size'],
                     sum(m[2] for m in week), sum(m[2] for m in day), k[1],
                     sum(m[1] for m in week), sum(m[1] for m in day),
                     sum(m[1] for m in c['msgs'].values() if m[0] >= month),
                     sum(m[2] for m in c['msgs'].values() if m[0] >= month)))
    return sorted(rows, reverse=True), start, end

WATCH = os.path.expanduser('~/.claude/usage-watch/watch.py')  # the existing 5-hour estimate

def five_hour_ring():
    """The 5-hour window, worked out as watch.py does it but writing nothing, so its alerts are not disturbed."""
    try:
        spec = importlib.util.spec_from_file_location('watch', WATCH)
        w = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(w)
        now = datetime.now(timezone.utc)
        msgs = w.read(now)[0]
        try:
            with open(w.STATE) as fh: start = w.ts(json.load(fh)['start'])
        except (OSError, ValueError, KeyError): start = w.ANCHOR
        total, span = 0.0, timedelta(hours=5)
        for t, cost, _ in msgs:
            if t < start: continue
            if t >= start + span: start, total = t.replace(minute=t.minute // 10 * 10, second=0, microsecond=0), 0.0
            total += cost
        if now >= start + span: used, note = 0, 'No window running: it starts with your next message.'
        else: used, note = total * w.PCT_PER_UNIT, f'Resets about {(start + span).astimezone():%H:%M}.'
    except Exception: return ''  # no watch script here, or it changed: leave the card out
    tip = f'5-hour limit: about {min(used, 100):.0f}% used. {note} An estimate from this PC\'s logs: use elsewhere can move the reset time.'
    return (f'<div class="five{" high" if used >= 80 else ""}" style="--p:{min(used, 100):.0f}" tabindex="0" role="img" '
            f'title="{e(tip)}" aria-label="{e(tip)}"><div>{min(used, 100):.0f}%</div><span>5-hour</span></div>')

def whole_up(percent):
    """Used figures count up: 98.1% used is already 99%. (98.00 stays 98.)"""
    return math.ceil(round(percent, 2))

def lim(units, digits=1):
    """A figure that is a percent of the weekly limit; the page redoes it if you typed the app's real number."""
    return f'<span class="lim" data-u="{units:.0f}" data-d="{digits}">{units * PCT_PER_UNIT:.{digits}f}%</span>'

def split(values, tenths=1000):
    """Shares in tenths of a percent, by size; the largest remainders round up, so they add up to `tenths`."""
    whole = sum(values)
    if not whole: return [0] * len(values)
    exact = [tenths * v / whole for v in values]
    out = [int(x) for x in exact]
    for i in sorted(range(len(out)), key=lambda i: out[i] - exact[i])[:tenths - sum(out)]: out[i] += 1
    return out

def chats_html():
    rows, start, end = chats()
    month_tokens = sum(r[9] for r in rows)
    in_month, in_day = [r for r in rows if r[9]], [r for r in rows if r[8]]  # archived and cleared included
    rows = [r for r in rows if r[0] >= start]  # the table is this week's chats
    week = sum(r[4] for r in rows) * PCT_PER_UNIT  # hidden chats still count as used
    today = sum(r[5] for r in rows) * PCT_PER_UNIT
    keep = open_chats()
    every, known = rows, {**IMPORTED, **(keep or {})}
    if keep is not None: rows = [r for r in rows if r[6] in keep and not keep[r[6]][0]]
    def tok(n): return f'{n / 1e9:.2f}B' if n >= 1e9 else f'{n / 1e6:.1f}M' if n >= 1e6 else f'{n / 1e3:.0f}k'
    def kind(r): return group(r[1], known.get(r[6], (False, False))[1])
    def table(rows):
        top = max((r[4] for r in rows), default=0) or 1
        body = ''
        parts = [(n, sorted((r for r in rows if kind(r) == n), key=lambda r: -r[4])) for n in GROUPS]
        parts = [(n, part) for n, part in parts if part]
        gone = sum(r[7] for r in every) - sum(r[7] for r in rows)  # this week's tokens of chats not listed
        shares = split([sum(r[7] for r in part) for _, part in parts] + [gone])  # of the week's tokens
        for (name, part), share in zip(parts, shares):
            body += (f'<tbody><tr class="group"><th colspan="3" scope="rowgroup"><button type="button" class="fold" aria-expanded="true">'
                     f'{name} <span>{len(part)}</span></button></th>'
                     f'<td class="num">{lim(sum(r[4] for r in part))}</td>'
                     f'<td class="num">{share / 10:.1f}%</td><td class="num">{tok(sum(r[7] for r in part))}</td></tr>')
            for (last, title, proj, size, use, _, _, week_tok, day_tok, _, _), own in zip(part, split([r[7] for r in part], share)):
                other = '' if proj == 'OpenWorld' else f'<small>{e(proj)}</small>'
                long = '<em>long</em> ' if size > 200_000 else ''
                body += (f'<tr><td>{e(title)}{other}</td><td class="when">{last.astimezone():%a %H:%M}</td>'
                         f'<td class="num">{long}{size // 1000}k</td>'
                         f'<td class="num"><i style="width:{60 * use / top:.0f}px"></i>{lim(use)}</td>'
                         f'<td class="num">{own / 10:.1f}%</td><td class="num">{tok(week_tok)}<small>{tok(day_tok)} today</small></td></tr>')
            body += '</tbody>'
        if gone:
            body += f'<tbody><tr><td colspan="4">Closed chats</td><td class="num">{shares[-1] / 10:.1f}%</td><td></td></tr></tbody>'
        return ('<div class="scroll"><table><thead><tr><th>Chat</th><th>Last active</th><th class="num">Size</th>'
                f'<th class="num">Week (of limit)</th><th class="num">Share of week</th><th class="num">Tokens this week</th></tr></thead>{body}</table></div>')
    def period(rows, units, tokens, when, of_limit, name_of):
        def cells(part, share):
            used = sum(r[units] for r in part)
            limit = f'<td class="num">{lim(used)}</td>' if of_limit else ''
            return f'<td class="num">{share / 10:.1f}%</td>{limit}<td class="num">{tok(sum(r[tokens] for r in part))}</td>'
        body = ''
        parts = [(n, sorted((r for r in rows if kind(r) == n), key=lambda r: -r[units])) for n in GROUPS]
        parts = [(n, part) for n, part in parts if part]
        for (name, part), share in zip(parts, split([sum(r[units] for r in part) for _, part in parts])):
            body += (f'<tbody><tr class="group"><th colspan="3" scope="rowgroup"><button type="button" class="fold" aria-expanded="true">'
                     f'{name} <span>{len(part)}</span></button></th>{cells(part, share)}</tr>')
            body += ''.join(f'<tr><td>{e(r[1])}' + ('' if r[2] == 'OpenWorld' else f'<small>{e(r[2])}</small>')
                            + f'</td><td class="when">{r[0].astimezone():{when}}</td><td class="num">{r[3] // 1000}k</td>{cells([r], own)}</tr>'
                            for r, own in zip(part, split([r[units] for r in part], share))) + '</tbody>'
        limit = '<th class="num">Of weekly limit</th>' if of_limit else ''
        return ('<div class="scroll"><table><thead><tr><th>Chat</th><th>Last active</th><th class="num">Size</th>'
                f'<th class="num">Share of {name_of}</th>{limit}<th class="num">Tokens</th></tr></thead>{body}</table></div>')
    day = 100 * today / DAY_SHARE
    week_units, today_units = week / PCT_PER_UNIT, today / PCT_PER_UNIT
    lead = 'No use yet this week.'
    if every:
        sums = {n: sum(r[4] for r in every if kind(r) == n) for n in GROUPS}
        most = max(sums, key=sums.get)
        big = max(every, key=lambda r: r[4])
        lead = (f'{most} used the most this week ({lim(sums[most])} of the limit). '
                f'The costliest chat was {e(big[1])} ({lim(big[4])}).')
    overview = (
        f'<div class="grid">{waiting_card()}<section class="card hero col-7"><h2>This week</h2>'
        f'<p class="big-value"><span class="rest" data-u="{week_units:.0f}">{max(100 - whole_up(week), 0)}%</span> left</p>'
        f'<u role="img" aria-label="{whole_up(week)}% of the weekly limit used"><s style="width:{min(week, 100):.0f}%"></s></u>'
        f'<p><span class="up" data-u="{week_units:.0f}">{whole_up(week)}%</span> used. Resets {end.astimezone():%A %H:%M}.</p><p class="n">{lead}</p>'
        f'<details id="calbox"><summary title="Enter the app\'s real figure" aria-label="Enter the app\'s real figure">&middot;&middot;&middot;</summary><form id="cal" data-week="{week_units:.0f}" data-built="{PCT_PER_UNIT}"><label for="real">The app says</label> '
        '<input id="real" type="number" min="0" max="100" step="1"> % left <button>Use it</button>'
        '<button type="button" id="uncal" hidden>Back to estimate</button></form></details></section>'
        f'<section class="card col-5"><h2>Today</h2><div class="gauge{" over" if day > 100 else ""}" style="--p:{min(day, 100):.0f}">'
        f'<div><b>{lim(today_units * 100 / DAY_SHARE, 0)}</b><span>of a day\'s share</span></div></div>'
        f'<p class="n center">{lim(today_units)} of the week used; an even day is {DAY_SHARE:.1f}%.</p></section>'
        + ''.join(f'<section class="card col-4"><p class="n">{name}</p><p class="value">{tok(value)}</p><p class="n">{note}</p></section>'
                  for name, value, note in (
                      ('Tokens today', sum(r[8] for r in every), 'since midnight'),
                      ('Tokens this week', sum(r[7] for r in every), f'since {start.astimezone():%a %d %b %H:%M}'),
                      ('Tokens this month', month_tokens, f'since {month_start(datetime.now(timezone.utc)):%d %b %H:%M}, from the logs still on this PC')))
        + '<p class="n col-12">Tokens count everything sent and received, mostly text each chat re-reads from cache, which is cheap.</p></div>')
    chats_card = (
        '<div class="grid"><section class="card col-12"><h2>Chats</h2>'
        f'<input type="radio" name="view" id="now" checked><label for="now">Open now ({len(rows)})</label>'
        f'<input type="radio" name="view" id="today"><label for="today">Today ({len(in_day)})</label>'
        f'<input type="radio" name="view" id="all"><label for="all">Week ({len(every)})</label>'
        f'<input type="radio" name="view" id="month"><label for="month">Month ({len(in_month)})</label>'
        '<button type="button" id="foldall">Fold all</button>'
        f'<div class="panel p-now">{table(rows)}</div><div class="panel p-today">{period(in_day, 5, 8, "%H:%M", True, "today")}</div>'
        f'<div class="panel p-all">{table(every)}</div><div class="panel p-month">{period(in_month, 10, 9, "%d %b %H:%M", False, "month")}</div>'
        '</section></div>'
        "<script>document.querySelectorAll('.fold').forEach(b=>b.onclick=()=>{"
        "const open=b.getAttribute('aria-expanded')!=='true';b.setAttribute('aria-expanded',open);"
        "b.closest('tbody').classList.toggle('shut',!open)});"
        "document.getElementById('foldall').onclick=e=>{const t=e.target,fold=t.textContent==='Fold all';"
        "document.querySelectorAll('.fold').forEach(b=>{if((b.getAttribute('aria-expanded')==='true')===fold)b.click()});"
        "t.textContent=fold?'Unfold all':'Fold all'}</script>")
    return overview, chats_card + export_card()

# The look follows the user's villa app (C:/Projects/villa-cornitz-app, tokens.css): icon rail, forest green and sand, bento cards.
FONT = 'C:/Projects/villa-cornitz-app/src/fonts/Geist-Variable.woff2'  # used if there
STYLE = '''*{box-sizing:border-box}
body{margin:0;font:400 15px/1.5 "Geist","Segoe UI",system-ui,sans-serif;letter-spacing:-.01em;background:#f2f4ef;color:#16211a}
.app{display:grid;grid-template-columns:80px minmax(0,1fr);min-height:100vh}
aside{position:sticky;top:0;height:100vh;display:flex;flex-direction:column;align-items:center;gap:8px;padding:20px 0;background:#fff;box-shadow:0 1px 2px rgba(22,33,26,.04)}
aside a{display:flex;flex-direction:column;align-items:center;gap:2px;width:64px;padding:10px 0;border-radius:14px;color:#5b6a60;font-size:.75rem;text-decoration:none}
aside a:hover{background:#edf1ea;color:#16211a}aside a[aria-current]{background:#1f4d36;color:#fff}
:focus-visible{outline:3px solid #c98a2e;outline-offset:2px}
svg{width:20px;height:20px;fill:none;stroke:currentColor;stroke-width:1.75;stroke-linecap:round;stroke-linejoin:round}
main{padding:32px;width:100%;max-width:1160px;margin:0 auto;min-width:0}a{color:#1f4d36}h1{margin:0;font-size:2rem;font-weight:600}h2{margin:0 0 8px;font-size:1.125rem;font-weight:600}h3{margin:0;font-size:1rem}
p{margin:4px 0}.n{color:#5b6a60;font-size:.875rem}.center{text-align:center}
.grid{display:grid;grid-template-columns:repeat(12,minmax(0,1fr));gap:20px;margin-top:20px}.col-4{grid-column:span 4}.value{font-size:2rem;font-weight:600;margin:0}.col-5{grid-column:span 5}.col-7{grid-column:span 7}.col-12{grid-column:span 12}
.card{background:#fff;border-radius:20px;padding:24px;box-shadow:0 1px 2px rgba(22,33,26,.04)}
.hero{background:#1f4d36;color:#fff}.hero .n{color:#cfe0d4;margin-top:16px}.big-value{margin:0;font-size:3.5rem;line-height:1.1;font-weight:600}
u{display:block;height:10px;background:rgba(255,255,255,.18);border-radius:999px;margin:14px 0;text-decoration:none}s{display:block;height:10px;background:#e0a94f;border-radius:999px;text-decoration:none}
.gauge{width:140px;height:140px;margin:8px auto 12px;border-radius:50%;background:conic-gradient(#1f4d36 calc(var(--p)*1%),#e3eee5 0);display:flex;align-items:center;justify-content:center}
.gauge div{width:112px;height:112px;border-radius:50%;background:#fff;display:flex;flex-direction:column;align-items:center;justify-content:center}.gauge b{font-size:1.5rem}.gauge div>span{font-size:.75rem;color:#5b6a60}
input[name=view]{position:absolute;opacity:0}label{display:inline-block;cursor:pointer;padding:8px 16px;margin:0 6px 12px 0;border-radius:999px;background:#edf1ea;font-size:.875rem;font-weight:600}
input[name=view]:checked+label{background:#1f4d36;color:#fff}input:focus-visible+label{outline:3px solid #c98a2e}
#foldall{float:right;background:#edf1ea;color:#16211a;padding:8px 16px;font-size:.875rem}.panel{display:none}#now:checked~.p-now,#today:checked~.p-today,#all:checked~.p-all,#month:checked~.p-month{display:block}
.scroll{overflow-x:auto}table{border-collapse:collapse;width:100%}td,th{border-bottom:1px solid #e2e7df;padding:11px 10px;text-align:left}thead th{color:#5b6a60;font-size:.75rem}
tbody tr:hover td{background:#f2f4ef}.num{text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}.when{white-space:nowrap;color:#5b6a60}small{display:block;color:#5b6a60;font-size:.75rem}
.group th,.group td,.group:hover td{background:#e3eee5;font-weight:600;color:#1f4d36;border:0}.fold span{font-weight:400;margin-left:4px}
.fold{all:unset;cursor:pointer;display:block;width:100%}.fold::before{content:"\\25BE";display:inline-block;width:18px}
.fold[aria-expanded=false]::before{content:"\\25B8"}.fold:focus-visible{outline:3px solid #c98a2e}.shut tr:not(.group){display:none}
i{display:inline-block;height:6px;border-radius:999px;background:#c98a2e;margin-right:8px;vertical-align:middle}
em{font-style:normal;font-size:.75rem;background:#fbe9e9;color:#a32f2f;border-radius:999px;padding:2px 8px;margin-right:4px}
section section{background:#edf1ea;border-radius:14px;padding:14px 18px;margin:12px 0}
.t{display:flex;flex-wrap:wrap;gap:16px}img{display:block;max-width:440px;max-height:320px;border-radius:14px}audio{display:block}
textarea{width:100%;height:120px;display:none}button{font:inherit;font-weight:600;background:#1f4d36;color:#fff;border:0;border-radius:999px;padding:10px 20px;cursor:pointer}
section[data-line]{display:grid;grid-template-columns:repeat(auto-fill,minmax(230px,1fr));gap:10px;position:relative;background:#f7f9f5;border:1px solid #e2e7df}
section[hidden],.group-of[hidden]{display:none}section[data-q]{position:relative}section[data-q] h3{padding-right:100px}section[data-line] h3,section[data-line] .w{grid-column:1/-1;margin:0}section[data-line] h3{font-size:.75rem;color:#5b6a60;padding-right:100px}.w{font-size:1.05rem;font-weight:600}
section[data-line] .t{display:block;background:#fff;border:2px solid #e2e7df;border-radius:14px;padding:10px}section[data-line] .t:has(input:checked){border-color:#1f4d36;background:#e3eee5}
section[data-line] .t label{display:block;margin:0 0 6px;padding:2px 0;background:none;color:#16211a}section[data-line] input{accent-color:#1f4d36;width:18px;height:18px;vertical-align:middle;margin-right:6px}
section[data-line] audio{width:100%;height:36px}section[data-line] small{margin-top:4px}
.mark{position:absolute;top:10px;right:12px}.done{opacity:.6}
button.soft{background:#e3eee5;color:#1f4d36;padding:6px 14px;font-size:.875rem}button[hidden]{display:none}
.head{display:flex;flex-wrap:wrap;gap:10px;align-items:center}.head h2{margin:0}.head #count{color:#5b6a60;font-size:.875rem;margin-right:auto}
.bar{position:sticky;bottom:0;background:#fff;border-top:1px solid #e2e7df;padding:14px 0;margin-top:12px;display:flex;flex-wrap:wrap;gap:10px;align-items:center}
#cal{margin-top:14px;display:flex;flex-wrap:wrap;gap:8px;align-items:center;font-size:.875rem}#cal label{background:none;color:inherit;margin:0;padding:0}
#real{width:72px;font:inherit;padding:6px 10px;border-radius:10px;border:0}#cal button{background:#e0a94f;color:#16211a;padding:6px 14px;font-size:.875rem}
.five{margin-top:auto;display:flex;flex-direction:column;align-items:center;gap:4px;cursor:help;font-size:.75rem;color:#5b6a60}
.five div{width:48px;height:48px;border-radius:50%;background:radial-gradient(closest-side,#fff 72%,transparent 74%),conic-gradient(#1f4d36 calc(var(--p)*1%),#e3eee5 0);display:flex;align-items:center;justify-content:center;font-weight:600;color:#16211a}
.five.high div{background:radial-gradient(closest-side,#fff 72%,transparent 74%),conic-gradient(#c93c3c calc(var(--p)*1%),#fbe9e9 0)}
#calbox summary{list-style:none;cursor:pointer;width:max-content;margin-left:auto;padding:0 6px;opacity:.35}#calbox summary::-webkit-details-marker{display:none}#calbox summary:hover,#calbox[open] summary{opacity:.8}
.wait ul{list-style:none;margin:0;padding:0}.wait li{padding:8px 0;border-top:1px solid #e2e7df}.wait a{font-weight:600}.wait span{display:block;color:#5b6a60;font-size:.875rem}
.gauge.over{background:#c93c3c}.gauge.over b{color:#c93c3c}
@keyframes card-rise{from{opacity:0;transform:translateY(14px) scale(.985)}to{opacity:1;transform:none}}
@keyframes grow{from{transform:scaleX(0)}to{transform:none}}@keyframes page-in{from{opacity:0}to{opacity:1}}
.intro .card{animation:card-rise 520ms cubic-bezier(.22,1,.36,1) backwards}.intro s,.intro i{transform-origin:left;animation:grow 900ms cubic-bezier(.22,1,.36,1) backwards}
.card{transition:transform 150ms ease,box-shadow 150ms ease}.card:not(.col-12):hover{transform:translateY(-2px);box-shadow:0 6px 24px rgba(22,33,26,.06)}
.panel{animation:page-in 160ms ease-out}aside a{transition:background-color 150ms ease,transform 120ms ease-out}aside a:hover{transform:scale(1.05)}
@media(prefers-reduced-motion:reduce){*{animation:none!important;transition:none!important}}
@media(max-width:800px){.col-4,.col-5,.col-7{grid-column:span 12}main{padding:20px 14px}.when{display:none}thead th:nth-child(2){display:none}}'''

def icon(page, label, shape, here):
    now = ' aria-current="page"' if page == here else ''
    return f'<a href="{page}" title="{label}" aria-label="{label}"{now}><svg viewBox="0 0 24 24" aria-hidden="true">{shape}</svg>{label}</a>'

PAGES = (('dashboard.html', 'Overview', '<rect x="3" y="3" width="7" height="7" rx="2"/><rect x="14" y="3" width="7" height="7" rx="2"/>'
          '<rect x="3" y="14" width="7" height="7" rx="2"/><rect x="14" y="14" width="7" height="7" rx="2"/>'),
         ('choices.html', 'Choices', '<path d="M9 11l3 3 8-8M20 12v7a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h9"/>'))

def font_css():
    try:
        with open(FONT, 'rb') as fh: data = base64.b64encode(fh.read()).decode()
    except OSError: return ''
    return f'@font-face{{font-family:Geist;src:url(data:font/woff2;base64,{data}) format("woff2");font-weight:100 900}}'

REFRESH = '''const keep=(k,v)=>{try{if(v===undefined)return JSON.parse(localStorage.getItem(k));localStorage.setItem(k,JSON.stringify(v))}catch(e){}}
const seen=keep('view');if(seen&&document.getElementById(seen))document.getElementById(seen).checked=true
document.querySelectorAll('input[name=view]').forEach(i=>i.onchange=()=>keep('view',i.id))
const folds=[...document.querySelectorAll('.fold')],name=b=>b.firstChild.textContent.trim(),shut=new Set(keep('shut')||[])
folds.forEach(b=>{if(shut.has(name(b)))b.click();b.addEventListener('click',()=>{b.getAttribute('aria-expanded')==='true'?shut.delete(name(b)):shut.add(name(b));keep('shut',[...shut])})})
const fa=document.getElementById('foldall');if(fa&&folds.every(b=>shut.has(name(b))))fa.textContent='Unfold all'
setInterval(()=>{const typing=document.getElementById('real');if(typing&&(document.getElementById('calbox').open||typing.value||typing===document.activeElement))return
if(!document.querySelector('section input[type=radio]:not([name=view]):checked')&&![...document.querySelectorAll('audio')].some(a=>!a.paused)){sessionStorage.setItem('quiet','1');location.reload()}},20000)
// your real figure: kept in this browser as a percent-per-unit rate, so it carries into later weeks
const cal=document.getElementById('cal')
if(cal){
  const rate=+keep('rate'),built=+cal.dataset.built,r=rate>0?rate:built,week=+cal.dataset.week
  if(rate>0){
    document.querySelectorAll('.lim').forEach(x=>x.textContent=(x.dataset.u*r).toFixed(+x.dataset.d)+'%')
    document.querySelectorAll('.rest').forEach(x=>x.textContent=Math.max(0,100-Math.ceil(+(x.dataset.u*r).toFixed(2)))+'%')
    document.querySelectorAll('.up').forEach(x=>x.textContent=Math.ceil(+(x.dataset.u*r).toFixed(2))+'%')
    document.querySelector('.hero s').style.width=Math.min(100,week*r)+'%'
    const g=document.querySelector('.gauge');g.style.setProperty('--p',Math.min(100,parseFloat(g.textContent)));g.classList.toggle('over',parseFloat(g.textContent)>100)
    document.getElementById('uncal').hidden=false
  }
  cal.onsubmit=e=>{e.preventDefault();const v=document.getElementById('real').value;if(v===''||v<0||v>100||!week)return
    keep('rate',(100-v)/week);location.reload()}
  document.getElementById('uncal').onclick=()=>{keep('rate',0);location.reload()}
}
// the villa app's motion: cards rise one after another and figures count up. Not replayed by the automatic refresh.
const quiet=sessionStorage.getItem('quiet');sessionStorage.removeItem('quiet')
if(!quiet&&!matchMedia('(prefers-reduced-motion: reduce)').matches){
  document.documentElement.classList.add('intro')
  document.querySelectorAll('.card').forEach((c,i)=>c.style.animationDelay=i*70+'ms')
  const count=(el,paint)=>{const m=/^([\\d.]+)(.*)$/.exec(el.textContent);if(!m)return
    const v=+m[1],d=(m[1].split('.')[1]||'').length,t0=performance.now()
    const step=now=>{const t=Math.min(1,(now-t0)/900),k=1-Math.pow(1-t,4);el.textContent=(v*k).toFixed(d)+m[2];if(paint)paint(k);if(t<1)requestAnimationFrame(step)}
    step(t0)}
  document.querySelectorAll('.big-value,.value').forEach(el=>count(el))
  const g=document.querySelector('.gauge')
  if(g){const p=+g.style.getPropertyValue('--p');count(g.querySelector('b'),k=>g.style.setProperty('--p',p*k))}
}'''

def main():
    overview, table = chats_html()
    bodies = (overview + table, f'<div class="grid"><section class="card col-12">{choices_html()}</section></div>'
              f'<script>{SCRIPT}\n{VOICE}</script>')
    style = font_css() + STYLE
    for (page, title, _), body in zip(PAGES, bodies):
        nav = ''.join(icon(*p, page) for p in PAGES)
        path = os.path.join(HERE, page)
        with open(path + '.tmp', 'w', encoding='utf-8') as fh:
            fh.write(f'<!DOCTYPE html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{title} - OpenWorld dashboard</title><style>{style}</style>'
                     f'<div class="app"><aside>{nav}{five_hour_ring()}</aside><main><h1>{title}</h1>'
                     f'<p class="n">Updated {datetime.now():%a %H:%M}. Refreshes about every 20 seconds while the Dashboard window is open.</p>'
                     f'{body}</main></div><script>{REFRESH}</script>')
        os.replace(path + '.tmp', path)  # a reloading browser never sees half a page

def watch():
    main()
    print(OUT)
    if '--open' in sys.argv: os.startfile(OUT)
    if '--watch' not in sys.argv: return
    print('Refreshing about every 20 seconds. Close this window to stop.')
    took = 0
    while True:
        time.sleep(max(1, 20 - took))  # a rebuild every 20 s, its own time counted in
        start = time.monotonic()
        try: main()
        except Exception as err: print(f'{datetime.now():%H:%M} not refreshed: {err!r}')
        took = time.monotonic() - start

if __name__ == '__main__':
    try: watch()
    except KeyboardInterrupt: pass
