"""Numbers behind PROPOSAL.md. Reads nothing from Unity: the values are typed in from the code (2026-12-24)."""
import math, random
HERO = 40 / 48 * 1.5                # drawn height in tiles (40 px at 48 px a unit, shown 1.5 times as big; in Ashford without the 1.5)
SETS = {  # walk sprint | wind-up, hit, follow-through, pause | freeze | power | dash tiles, time, cooldown, i-frames
 'now':    dict(walk=5.0, sprint=7.0, w=0.0,  h=.117, r=.017, p=.05, stop=0,   power=1.0, d=3.5, dt=.25, cd=.6, inv=.12),
 'soft':   dict(walk=4.3, sprint=6.0, w=.05, h=.09,  r=.11,  p=.05, stop=.03, power=1.8, d=2.9, dt=.23, cd=.7, inv=.13),
 'medium': dict(walk=3.6, sprint=5.0, w=.08, h=.10,  r=.17,  p=.05, stop=.05, power=2.4, d=2.4, dt=.22, cd=.8, inv=.15),
 'strong': dict(walk=3.2, sprint=4.4, w=.12, h=.10,  r=.23,  p=.05, stop=.06, power=3.0, d=2.0, dt=.20, cd=.9, inv=.16)}
cyc = lambda s: s['w'] + s['h'] + s['r'] + s['p']
HEROES = {  # weapon, damage multiplier, crit, crit damage, attack speed, move speed
 'level 1, sword 10': (10, 1.00, .05, 1.5, 1.00, 1.00),
 'level 5, sword 20': (20, 1.24, .11, 1.5, 1.24, 1.00),
 'level 10, sword 30': (30, 1.64, .20, 1.7, 1.56, 1.10),
 'speed build, sword 30': (30, 1.20, .30, 1.7, 1.71, 1.24)}
road = [(20,31),(20,21),(20,16),(15,11),(13,4),(17,-3),(23,-8),(23,-14),(23,-21),(20,-26),(13,-33),(11,-42),(14,-48),(14,-52),(22,-60),(26,-68),(24,-78),(20,-86),(20,-98)]
length = lambda ps: sum(math.dist(a, b) for a, b in zip(ps, ps[1:]))
TRIPS = {'forest road': length(road), 'town, side to side': 28,
         'dungeon, straight to the boss': length([(20,2.25),(20,8),(22.5,17),(23,20),(20,25),(20,28)]), 'one screen': 20}

def hit(h, s, rng):
    wpn, mul, crit, cd, *_ = h
    return wpn * s['power'] * mul * (cd if rng.random() < crit else 1)
def slime(h, s, rng, life=100):
    n = 0
    while life > 0: life -= hit(h, s, rng); n += 1
    return n, s['w'] / h[4] + (n - 1) * (cyc(s) + s['stop']) / h[4]
def travel(s, h, dist):          # sprint and dash whenever it is ready
    v = s['sprint'] * h[5]; avg = (s['d'] + v * max(0, s['cd'] - s['dt'])) / s['cd']
    return dist / avg
def boss(h, s, rng, life=1400):  # hits only in the safe openings; walks back in first
    t = 1.2; last = None; bag = []; full = life; half = False
    while True:
        if not half and life <= full / 2: half = True; t += .8
        if not bag: bag = ['jump', 'spit', 'rush']
        a = 'jump' if last is None else rng.choice([x for x in bag if x != last] or bag)
        bag.remove(a); last = a
        if a == 'jump': lead, gap, opening = 1.8 * (2 if half else 1) + .2 * half, rng.uniform(.3, 1.5), .2 + 1.5 + .35
        elif a == 'spit': lead, gap, opening = 1.5, rng.uniform(.3, 2), 1.0 + .35 + .3
        else: lead, gap, opening = .7 + .6 + .9, rng.uniform(1, 9), .2 + 1.5 + .35
        t += lead; u = travel(s, h, gap) + s['w'] / h[4]
        while u < opening:
            life -= hit(h, s, rng)
            if life <= 0: return t + u
            u += (cyc(s) + s['stop']) / h[4]
        t += opening

if __name__ == '__main__':
    rng = random.Random(1)
    print('SPEED      ' + ''.join(f'{k:>9}' for k in SETS))
    def row(n, f, d=2): print(f'{n:<34}' + ''.join(f'{f(s):>9.{d}f}' for s in SETS.values()))
    row('walk, hero heights / s', lambda s: s['walk'] / HERO, 1); row('walk, % of screen width / s', lambda s: s['walk'] / 20 * 100, 0)
    row('sprint, hero heights / s', lambda s: s['sprint'] / HERO, 1)
    row('dash, hero heights', lambda s: s['d'] / HERO, 1); row('dash tiles / s', lambda s: s['d'] / s['dt'], 1)
    row('sprint + dash spam, tiles / s', lambda s: 1 / travel(s, HEROES['level 1, sword 10'], 1), 1)
    row('swings / s in the air', lambda s: 1 / cyc(s)); row('swings / s that hit', lambda s: 1 / (cyc(s) + s['stop']))
    row('... at +71% attack speed', lambda s: 1.71 / (cyc(s) + s['stop']))
    row('damage / s against now', lambda s: s['power'] / (cyc(s) + s['stop']) * cyc(SETS['now']))
    for n, d in TRIPS.items(): row(f'{n} ({d:.0f}), walk s', lambda s: d / s['walk'], 0); row('   sprint s', lambda s: d / s['sprint'], 0)
    print('\nSLIME, 100 life: hits, seconds')
    for n, h in HEROES.items():
        for tag, pw in (('power as proposed', 1), ('power left at 1', 0)):
            out = []
            for s in SETS.values():
                z = dict(s, power=s['power'] if pw else 1); r = [slime(h, z, rng) for _ in range(3000)]
                out.append(f"{sum(x[0] for x in r)/3000:5.1f} {sum(x[1] for x in r)/3000:5.2f}s")
            print(f'{n:<24}{tag:<20}' + '  '.join(out))
    print('\nBOSS, 1400 life: seconds')
    for n, h in HEROES.items():
        for tag, pw in (('power as proposed', 1), ('power left at 1', 0)):
            print(f'{n:<24}{tag:<20}' + ''.join(f"{sum(boss(h, dict(s, power=s['power'] if pw else 1), rng) for _ in range(800))/800:9.0f}" for s in SETS.values()))
    print('\nESCAPE, worst case: hero in the middle, notices after 0.25 s. Seconds left over (minus = hit)')
    R = .25
    def dash_out(s, d): return s['d'] and (d / (s['d'] / s['dt']) if d <= s['d'] else s['dt'] + (d - s['d']) / s['walk'])
    for n, warn, d in (('jump, up/down', .7, 1.53), ('jump, sideways', .7, 2.31), ('spit, up/down', .9, .63), ('spit, sideways', .9, .94), ('rush lane, boss touching', .6, .875)):
        row(n + ' walk', lambda s: warn - R - d / s['walk']); row(n + ' dash', lambda s: warn - R - dash_out(s, d))
        row(n + ' sprint', lambda s: warn - R - d / s['sprint'])
    row('dash through the rush: needs s', lambda s: 3.4 / (13 + s['d'] / s['dt'])); row('   has i-frames', lambda s: s['inv'])
    print('\nONE SLIME between two hits: steps closer (1 tile/s, stunned .15 s) - pushed back .3')
    row('net tiles closer per swing', lambda s: cyc(s) + s['stop'] - .15 - s['stop'] - .3)
    print('\nINTELLECT to reach the .4 s dash limit'); row('points', lambda s: (s['cd'] / .4 - 1) / .03, 0)
