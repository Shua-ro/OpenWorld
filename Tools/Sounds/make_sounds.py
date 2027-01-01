"""
Makes every sound effect of the game from maths: no downloads, no licences, plain Python.

    python Tools/Sounds/make_sounds.py            writes listen.html beside this file: open it to hear them all
    python Tools/Sounds/make_sounds.py --install  also writes the WAV files into the game

To change a sound: edit its recipe below, run it, listen, then run it with --install.
A recipe is a list of layers. Every "curve" is a number, or points (second, value) joined by lines.
"""
import base64, io, json, math, random, sys, wave
from multiprocessing import Pool, cpu_count
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE.parent.parent / "Assets/_Project/Resources/Sounds"
RATE = 44100
LOUDER = 3   # dB added to every sound; the numbers in the list only compare them with each other

# ---------------------------------------------------------------- building blocks

def curve(c, smooth=False):
    """A number or [(t, v), ...] as a function of time. smooth = even musical glide, for pitches."""
    if not isinstance(c, (list, tuple)): return lambda t: c
    def at(t):
        if t <= c[0][0]: return c[0][1]
        for (t0, a), (t1, b) in zip(c, c[1:]):
            if t < t1:
                p = (t - t0) / (t1 - t0)
                return a * (b / a) ** p if smooth else a + (b - a) * p
        return c[-1][1]
    return at

def tone(pitch, loud, shape="square", low=9000, at=0.0, wobble=(0, 0), duty=0.5):
    """A note. low = everything above this pitch is softened; wobble = (times a second, how far 0..1)."""
    return dict(kind="tone", pitch=pitch, loud=loud, shape=shape, low=low, high=0, at=at, wobble=wobble, duty=duty)

def noise(loud, low=4000, high=0, grain=22000, at=0.0):
    """Hiss, wind, crunch. low/high = the band that is kept; a low grain sounds rougher, more 8-bit."""
    return dict(kind="noise", pitch=grain, loud=loud, low=low, high=high, at=at)

def hit(peak, length, start=0.002):
    """A loudness curve that starts at once and rings out."""
    return [(0, 0), (start, peak)] + [(start + length * i / 8, peak * (1 - i / 8) ** 2.2) for i in range(1, 9)]

def swell(peak, up, down):
    return [(0, 0), (up * .5, peak * .35), (up, peak), (up + down * .5, peak * .3), (up + down, 0)]

def bubble(at, f0, f1, length, peak=1.0):
    """A blip that rises: the slimes' voice."""
    return tone([(0, f0), (length, f1)], hit(peak, length, .006), "sine", at=at)

def notes(pitches, step, length, peak=.5, shape="square", low=5000, duty=.25, at=0.0):
    return [tone(p, hit(peak, length, .004), shape, low, at + i * step, duty=duty) for i, p in enumerate(pitches)]

def choir(pitches, loud, voices=3, at=0.0):
    """People singing "aah": a few slightly different voices per note, each with its own vibrato."""
    return dict(kind="choir", pitches=pitches, loud=loud, voices=voices, at=at)

def bell(pitch, peak, length, at=0.0):
    """Struck metal: overtones that don't quite fit, the high ones dying first."""
    return [tone(pitch * p, hit(peak * v, length * l), "sine", 16000, at)
            for p, v, l in ((1, 1, 1), (2, .6, .8), (2.4, .3, .55), (3, .35, .5), (4.5, .2, .3), (5.33, .15, .25))]

def sing(l, count, rng):
    """One choir layer as sound: buzzing voices through the shape of an open mouth."""
    loud, out, start = curve(l["loud"]), [0.0] * count, int(l["at"] * RATE)
    end = min(count, start + int(l["loud"][-1][0] * RATE))
    for p in l["pitches"]:
        for _ in range(l["voices"]):
            f, phase = p * (1 + rng.uniform(-.007, .007)), rng.random()
            speed, late, share = rng.uniform(4.6, 5.8), rng.uniform(0, 6), (330 / p) ** .35
            for i in range(start, end):
                t = (i - start) / RATE
                phase = (phase + f * (1 + .006 * min(1, t * 2) * math.sin(2 * math.pi * speed * t + late)) / RATE) % 1
                out[i] += (2 * phase - 1) * share
    mouth = [0.0] * count
    for f, wide, gain in ((800, 110, 1), (1150, 130, .7), (2800, 220, .45), (3700, 300, .3)):
        q = math.exp(-math.pi * wide / RATE); b, c = 2 * q * math.cos(2 * math.pi * f / RATE), -q * q
        g, y1, y2 = (1 - q) * 2 * gain, 0.0, 0.0
        for i in range(start, end):
            y = g * out[i] + b * y1 + c * y2; y2, y1 = y1, y; mouth[i] += y
    mouth = [m + o * .03 for m, o in zip(mouth, out)]
    even = .22 / math.sqrt(sum(v * v for v in mouth) / max(1, end - start)) # as strong however many sing
    return [m * even * loud(i / RATE - l["at"]) for i, m in enumerate(mouth)]

def hall(x, wet, ring, rng):
    """The echo of a cathedral: ring = seconds until it has died away."""
    n = len(x); total = [0.0] * n
    for ms in (29.7, 37.1, 41.1, 43.7, 53.3, 61.9):
        size = int((ms + rng.uniform(-1.5, 1.5)) * RATE / 1000); line, at, soft = [0.0] * size, 0, 0.0
        back = 10 ** (-3 * size / RATE / ring)
        for i in range(n):
            y = line[at]; soft += .55 * (y - soft); line[at] = x[i] + soft * back
            at = at + 1 if at + 1 < size else 0; total[i] += y / 6
    for ms in (5.0, 1.7):
        size = int((ms + rng.uniform(-.3, .3)) * RATE / 1000); line, at = [0.0] * size, 0
        for i in range(n):
            y = line[at]; v = total[i] + y * .7; line[at] = v; total[i] = y - v * .7
            at = at + 1 if at + 1 < size else 0
    fade = int(.8 * RATE)
    return [(a + b * wet) * min(1, (n - i) / fade) for i, (a, b) in enumerate(zip(x, total))]

def seconds(layer):
    return layer["at"] + (layer["loud"][-1][0] if isinstance(layer["loud"], list) else 0)

def render(layers, speed, rng):
    count = int((max(seconds(l) for l in layers) + .01) * RATE / speed)
    out = [0.0] * count
    for l in layers:
        if l["kind"] == "choir":
            for i, v in enumerate(sing(l, count, rng)): out[i] += v
            continue
        pitch, loud, low, high = curve(l["pitch"], True), curve(l["loud"]), curve(l["low"], True), curve(l["high"])
        end = l["loud"][-1][0] if isinstance(l["loud"], list) else 0
        phase, value, a1, a2, h1 = 0.0, 0.0, 0.0, 0.0, 0.0
        for i in range(int(l["at"] * RATE / speed), count):
            t = i * speed / RATE - l["at"]
            if t > end: break
            step = pitch(t) * speed / RATE
            if l["kind"] == "tone":
                times, far = l["wobble"]
                if far: step *= 1 + far * math.sin(2 * math.pi * times * t)
                phase = (phase + step) % 1.0
                s = l["shape"]
                if s == "sine": value = math.sin(2 * math.pi * phase)
                elif s == "triangle": value = 4 * abs(phase - .5) - 1
                elif s == "saw": value = 2 * phase - 1
                else: value = (1 if phase < l["duty"] else -1) - (2 * l["duty"] - 1)   # centred: no thump
            else:
                phase += step
                if phase >= 1: phase %= 1.0; value = rng.uniform(-1, 1)
            k = 1 - math.exp(-2 * math.pi * low(t) * speed / RATE)
            a1 += k * (value - a1); a2 += k * (a1 - a2)
            sound = a2
            if high(t):
                h1 += (1 - math.exp(-2 * math.pi * high(t) * speed / RATE)) * (sound - h1); sound -= h1
            out[i] += sound * loud(t)
    return out

# ---------------------------------------------------------------- loudness

def loudness(x, window=.05):
    """How loud the loudest 50 ms are, in dB. Low rumble counts less, roughly like for the ear."""
    y, slow, k = [], 0.0, 1 - math.exp(-2 * math.pi * 200 / RATE)
    for v in x:
        slow += k * (v - slow); y.append((v - slow * .75) ** 2)
    n = int(window * RATE); total = best = 0.0
    for i, v in enumerate(y):
        total += v - (y[i - n] if i >= n else 0); best = max(best, total)
    return 10 * math.log10(max(best / n, 1e-12))

def finish(x, target, loops=False):
    # No rumble nobody hears, no jump at either end.
    slow, k = 0.0, 1 - math.exp(-2 * math.pi * 30 / RATE)
    for i, v in enumerate(x): slow += k * (v - slow); x[i] = v - slow
    fade_in, fade_out = int(.001 * RATE), int(.01 * RATE)
    if loops: fade_in = fade_out = 0
    for i in range(min(fade_in, len(x))): x[i] *= i / fade_in
    for i in range(min(fade_out, len(x))): x[-1 - i] *= i / fade_out
    for _ in range(4): # to the target; peaks are rounded off, not cut
        gain = 10 ** ((target - loudness(x)) / 20)
        x = [.89 * math.tanh(v * gain / .89) for v in x]
    return x

# ---------------------------------------------------------------- the sounds
# name: (group, when it plays, loudness in dB, how many variants, recipe)
# The loudness is baked into the files, so the game needs no volume table.

C5, D5, E5, G5, A5, C6, D6, E6, G6, C7 = 523.3, 587.3, 659.3, 784, 880, 1046.5, 1174.7, 1318.5, 1568, 2093
FS5 = 740

def crowd(r):
    """People talking a little way off: murmured phrases without words over a soft bed. It loops (LOOPS)."""
    layers = [noise([(0, .16), (11, .16)], low=700, high=180, grain=9000)]
    for _ in range(26):
        at, pitch = r.uniform(0, 9.6), r.choice((105, 120, 135, 190, 215, 240)) * r.uniform(.94, 1.06)
        near = r.uniform(.12, .4)
        for i in range(r.randint(3, 7)):
            long, p = r.uniform(.09, .2), pitch * r.uniform(.88, 1.14)
            if at + long > 10.9: break
            layers.append(tone([(0, p), (long, p * r.uniform(.88, 1.03))], swell(near, long * .35, long * .65), "saw", r.uniform(450, 950), at))
            at += long + r.uniform(.01, .07)
    return layers

def impact():
    """The deep soft blow the level up opens with."""
    return [tone([(0, 130), (.12, 55), (.6, 40)], hit(1.1, .7, .004), "sine"),
            noise(hit(.8, .35, .004), low=[(0, 2600), (.35, 200)]),
            noise(swell(.12, .4, 1.1), low=[(0, 1500), (.4, 9000), (1.5, 3000)], high=1500)]

def sparkle(r, a, b):
    return sum((bell(r.choice((D6, FS5 * 2, A5 * 2, D6 * 2)) * 2, r.uniform(.012, .03), .5, r.uniform(a, b)) for _ in range(10)), [])

def voice(pitch, mouth):
    """One blip of speech. mouth = the bright part, around 1000 Hz: without it a laptop plays almost nothing."""
    glide = lambda f: [(0, f * 1.06), (.05, f * .94)]
    short = lambda v: [(0, 0), (.006, v), (.035, v * .75), (.065, 0)]
    return [tone(glide(pitch), short(.5), "square", 3500, duty=.35), tone(glide(pitch), short(.5), "triangle"),
            tone(glide(mouth), short(.55), "sine")]

HALL = {"LevelUp": (.55, 3.2)}   # echo: how much, how long. These are stereo.
SEED = {"LevelUp": "LevelUpA"}   # which random choir sings: this one was chosen by ear
TAIL = 1.3   # seconds added for it

# ---- the quiet after Old Gulper (Ashford part 11): these three are built by hand, not from a list of layers

LOOP = 20.0   # seconds of CaveAir
SEAM = 3.0    # the end that is laid over the beginning

def cave_air(v=0):
    """Room tone: low moving air. Made longer than the loop, then folded onto itself."""
    rng, n, s = random.Random("CaveAir"), int(LOOP * RATE), int(SEAM * RATE)
    long = LOOP + SEAM
    dry = render([noise([(0, 1), (long, 1)], low=260, high=50),
                  noise([(0, .16), (long, .16)], low=900, high=280)], 1, rng)[:n + s]
    body = dry[:n]
    for i in range(s):
        p = i / s
        body[i] = dry[i] * math.sqrt(p) + dry[n + i] * math.sqrt(1 - p)
    # it breathes a little: whole numbers of waves in one loop, so the seam fits
    body = [v * (1 + .16 * math.sin(2 * math.pi * 2 * i / n) + .10 * math.sin(2 * math.pi * 5 * i / n + 1.7))
            for i, v in enumerate(body)]
    # finished with a run-up from the end, so the filter in finish() has settled when the loop begins
    target = -46 + LOUDER
    done = finish(body[-RATE:] + body, target, loops=True)
    return done[RATE:]

# take: (pitch of the drop, seconds until the pitch is reached, a second small drop after this long or 0)
DRIPS = [(1250, .030, 0), (980, .038, 0), (1560, .022, .13), (820, .045, .19)]

def drip(v):
    pitch, rise, again = DRIPS[v]
    rng = random.Random(f"Drip{v}")
    layers = []
    for at, p, loud in [(0, pitch, 1)] + ([(again, pitch * 1.32, .35)] if again else []):
        layers += [tone([(0, p * .62), (rise, p * 1.25), (.1, p * 1.32)], hit(loud, .09, .003), "sine", 9000, at),
                   noise(hit(loud * .22, .008, .001), low=6000, high=1800, at=at)]
    dry = render(layers, 1, rng) + [0.0] * int(1.9 * RATE)
    return finish(hall(dry, .75, 1.9, rng), -35 + LOUDER)

def achievement(v=0):
    """A soft pop, then two clean notes a fifth apart. No noise, no choir, no struck metal."""
    E6, B6 = 1318.5, 1975.5
    ring = lambda peak, length: [(0, 0), (.006, peak), (.07, peak * .7), (length * .45, peak * .3), (length, 0)]
    layers = [tone([(0, 420), (.05, 880)], hit(.5, .07, .004), "sine"),
              tone(E6, ring(.55, .38), "sine", 12000, .06), tone(E6 * 2, ring(.09, .2), "sine", 12000, .06),
              tone(B6, ring(.7, 1.05), "sine", 14000, .17), tone(B6 * 2, ring(.08, .45), "sine", 16000, .17),
              tone(B6 * 1.003, ring(.18, 1.05), "sine", 14000, .17)]   # a very slow shimmer
    return finish(render(layers, 1, random.Random("Achievement")), -24 + LOUDER)

SOUNDS = {
 "Swing": ("Sword", "Every sword swing", -30, 3, lambda r: [
    noise(swell(1, .02, .09), low=[(0, 1500), (.02, 3000), (.11, 900)], high=500, grain=14000)]),
 "HeavySwing": ("Sword", "Third Strike skill: the strong third swing", -26, 1, lambda r: [
    noise(swell(1, .025, .17), low=[(0, 900), (.03, 2600), (.2, 600)], high=300),
    tone([(0, 190), (.2, 90)], swell(.4, .025, .14), "triangle", 900)]),
 "Hit": ("Sword", "The sword hits an enemy", -23, 3, lambda r: [
    noise(hit(1, .07), low=[(0, 6000), (.07, 900)], grain=11000),
    tone([(0, 300), (.08, 95)], hit(1, .1), "triangle", 3000)]),
 "Crit": ("Sword", "Critical hit (instead of the normal hit)", -21, 3, lambda r: [
    noise(hit(1, .1), low=[(0, 8000), (.1, 900)], grain=13000),
    tone([(0, 340), (.12, 70)], hit(1.1, .16), "triangle", 3000),
    tone(E6, hit(.18, .14), "square", 6000, .015, duty=.25),
    tone(C7, hit(.12, .14), "square", 7000, .045, duty=.25)]),
 "EnemyDeath": ("Sword", "A slime dies", -22, 2, lambda r: [
    noise(hit(.9, .13), low=[(0, 5000), (.13, 500)], grain=8000),
    tone([(0, 420), (.09, 130), (.2, 70)], hit(1, .22), "triangle", 2500),
    bubble(.08, 320, 900, .06, .5), bubble(.15, 420, 1200, .05, .35)]),

 "Hurt": ("Hero", "The hero is hurt", -21, 2, lambda r: [
    tone([(0, 330), (.05, 210), (.18, 120)], hit(.8, .2), "square", [(0, 3500), (.18, 700)], duty=.35),
    noise(hit(.9, .08), low=2600, grain=7000)]),
 "HeroDeath": ("Hero", "The hero dies", -20, 1, lambda r: [
    noise(hit(.9, .16), low=[(0, 5000), (.16, 400)], grain=7000),
    tone([(0, 392), (.2, 370)], hit(.6, .34), "square", 2600, .06, duty=.35),
    tone([(0, 311), (.2, 294)], hit(.6, .34), "square", 2300, .3, duty=.35),
    tone([(0, 233), (.7, 98)], hit(.75, .95), "square", [(0, 2200), (.8, 400)], .6, (6, .02), .35),
    tone([(0, 116), (.7, 49)], hit(.9, .95), "triangle", 1200, .6)]),
 "Dash": ("Hero", "Dash", -27, 2, lambda r: [
    noise(swell(1, .05, .2), low=[(0, 900), (.06, 3600), (.25, 500)], high=250),
    tone([(0, 180), (.09, 420), (.22, 210)], swell(.22, .04, .16), "triangle", 1500)]),
 "StepGrass": ("Hero", "Footstep outside", -34, 4, lambda r: [
    noise(swell(1, .012, .05), low=2400, high=500, grain=9000),
    noise(hit(.6, .03), low=3500, high=900, grain=6000, at=.022 + r.uniform(0, .012)),
    tone([(0, 120), (.04, 70)], hit(.5, .05), "sine")]),
 "StepStone": ("Hero", "Footstep in the dungeon", -34, 4, lambda r: [
    noise(hit(1, .03), low=4200, high=700, grain=14000),
    tone([(0, 520), (.03, 260)], hit(.6, .045), "triangle", 2600),
    noise(hit(.25, .06), low=1800, high=600, at=.05)]),
 "LevelUp": ("Hero", "Level up: a choir and bells in a cathedral", -18, 1, lambda r: impact()
    + [choir([D5 / 4, A5 / 4, D5 / 2, FS5 / 2, A5 / 2, D5], [(0, 0), (.12, .5), (.55, 1), (1.3, .8), (2.2, 0)])]
    + bell(D5, .2, 1.6, .02) + bell(A5, .14, 1.5, .3) + bell(D6, .14, 1.6, .55) + sparkle(r, .7, 1.8)),
 "Unbroken": ("Hero", "Unbroken skill: saved from a killing blow", -21, 1, lambda r: [
    noise(hit(.6, .06), low=6000, high=800),
    tone(D5, hit(.5, .5), "square", 4500, 0, (6, .008), .25), tone(A5, hit(.4, .55), "square", 5000, .02, (6, .008), .25),
    tone(D5 / 2, hit(.8, .5), "triangle"), tone(D6, hit(.2, .5), "square", 6000, .08, (6, .008), .25)]),
 "Potion": ("Hero", "Drinking a potion", -26, 1, lambda r: [
    bubble(0, 210, 420, .09), bubble(.11, 240, 500, .09), bubble(.22, 280, 640, .1),
    tone(G5, hit(.3, .3), "triangle", at=.33), tone(C6, hit(.3, .35), "triangle", at=.4)]),

 "Pickup": ("Items and world", "Picking up an item", -27, 1, lambda r:
    notes([E5, 987.8], .06, .13, .5, low=4500)),
 "DropRare": ("Items and world", "A Rare item lands on the ground: its light shoots up", -22, 1, lambda r: [
    noise(swell(.3, .06, .3), low=[(0, 900), (.12, 6000), (.36, 2000)], high=700)]
    + notes([G5, C6, E6], .07, .3, .28, "triangle", 7000) + bell(G6, .22, .9, .21)),
 "DropUnique": ("Items and world", "A Unique item lands on the ground", -18, 1, lambda r: [
    tone([(0, 110), (.12, 55), (.6, 41)], hit(1, .7, .004), "sine"),
    noise(swell(.35, .12, .7), low=[(0, 700), (.2, 7000), (.8, 1500)], high=500)]
    + bell(D5, .34, 1.5, .05) + bell(A5, .28, 1.4, .2) + bell(D6, .26, 1.5, .35) + bell(FS5 * 2, .18, 1.6, .5)),
 "Refused": ("Items and world", "Not possible: life full, no potions, bag full, no points", -28, 1, lambda r:
    notes([233, 196], .09, .1, .6, low=4500, duty=.5)),
 "Chest": ("Items and world", "A chest opens", -23, 1, lambda r: [
    tone([(0, 100), (.12, 165)], [(0, 0), (.01, .6), (.09, .45), (.12, 0)], "saw", 900, 0, (23, .12)),
    noise(hit(.7, .07), low=1800, grain=6000, at=.1)]
    + notes([G5, C6, E6, G6], .065, .26, .3, at=.14)),
 "Travel": ("Items and world", "Leaving through an altar", -23, 1, lambda r: [
    tone([(0, 196), (.4, 784)], [(0, 0), (.25, .4), (.4, .6), (.75, 0)], "triangle", 4000, 0, (7, .02)),
    tone([(0, 294), (.4, 1175)], [(0, 0), (.25, .14), (.4, .21), (.75, 0)], "square", 3000, 0, (7, .02), .25),
    noise([(0, 0), (.36, .5), (.7, 0)], low=[(0, 500), (.4, 5000)], high=400)]),
 "Arrive": ("Items and world", "Stepping out of an altar, or back to life", -26, 1, lambda r: [
    tone([(0, 1175), (.3, 588)], hit(.5, .36, .01), "triangle", 4000, 0, (9, .02)),
    noise(hit(.5, .28, .01), low=[(0, 4500), (.28, 900)], high=500)] + notes([G6, D6], .06, .16, .1)),
 "Learn": ("Items and world", "A skill point is spent", -24, 1, lambda r:
    notes([G5 / 2, D5, G5], .05, .3, .45, "triangle", 5000) + notes([D6, G6], .06, .22, .14, at=.13)),

 "MenuMove": ("Menus", "The choice moves", -33, 1, lambda r: notes([C5], .01, .035, .5, low=3500)),
 "Click": ("Menus", "Click, confirm, next line, tab, moving an item", -31, 1, lambda r: notes([C5, G5], .028, .05, .5, low=4000)),
 "WindowOpen": ("Menus", "Bag, skill tree, pause or conversation opens", -31, 1, lambda r: [
    noise(swell(.7, .04, .08), low=[(0, 1200), (.1, 3500)], high=500)] + notes([G5 / 2, C5, E5], .04, .09, .4, "triangle")),
 "WindowClose": ("Menus", "It closes", -32, 1, lambda r: [
    noise(swell(.6, .02, .09), low=[(0, 3200), (.1, 1000)], high=400)] + notes([E5, C5, G5 / 2], .035, .08, .4, "triangle")),

 "VoiceElda": ("Conversations", "Elda's text appears", -29, 3, lambda r: voice(440, 1320)),
 "VoiceHero": ("Conversations", "The Swordsman's text appears (his thoughts in brackets: a little softer)", -28.5, 3, lambda r: voice(220, 880)),
 "VoiceOther": ("Conversations", "Anyone else's text appears", -29, 3, lambda r: voice(311, 1090)),

 "BossWake": ("Old Gulper", "He wakes up: a wet growl", -19, 1, lambda r: [
    tone([(0, 62), (.35, 105), (1.1, 48)], [(0, 0), (.12, .8), (.7, .7), (1.15, 0)], "saw", [(0, 300), (.4, 1500), (1.1, 300)], 0, (19, .14)),
    tone([(0, 93), (.35, 158), (1.1, 72)], [(0, 0), (.12, .4), (.7, .35), (1.15, 0)], "square", [(0, 300), (.4, 1200), (1.1, 300)], 0, (17, .16)),
    noise([(0, 0), (.3, .5), (.8, .3), (1.15, 0)], low=1100, high=150, grain=2500)]
    + [bubble(r.uniform(.05, 1), r.uniform(110, 220), r.uniform(280, 520), .09, .45) for _ in range(7)]),
 "BossHit": ("Old Gulper", "The sword hits him (with the normal hit)", -26, 3, lambda r: [
    noise(hit(.8, .09), low=[(0, 2200), (.09, 400)], grain=5000),
    tone([(0, 190), (.05, 95), (.14, 150)], hit(1, .16), "sine"), bubble(.06, 300, 800, .08, 1)]),
 "BossWarn": ("Old Gulper", "A gurgle: he is about to jump, spit or rush", -24, 2, lambda r: [
    tone([(0, 85), (.3, 150)], [(0, 0), (.05, .6), (.25, .5), (.34, 0)], "saw", 1000, 0, (24, .16))]
    + [bubble(i * .06, 170 + i * 35, 420 + i * 80, .07, .6) for i in range(5)]),
 "BossJump": ("Old Gulper", "He jumps", -21, 1, lambda r: [
    tone([(0, 75), (.28, 330)], swell(1, .08, .24), "triangle", 1500),
    noise(swell(.8, .06, .3), low=[(0, 700), (.2, 2600), (.36, 600)], high=200, grain=9000)]),
 "BossLand": ("Old Gulper", "He lands, or a rush ends at the wall", -16, 2, lambda r: [
    tone([(0, 150), (.07, 62), (.4, 38)], hit(1.3, .45), "triangle", 700),
    tone([(0, 420), (.09, 130)], hit(.7, .14), "triangle", 2500),
    noise(hit(1, .28), low=[(0, 3500), (.28, 250)], grain=5000)]
    + [bubble(.12 + i * .06, r.uniform(150, 260), r.uniform(380, 700), .07, .3) for i in range(4)]),
 "BossSpit": ("Old Gulper", "He spits", -21, 1, lambda r: [
    noise(hit(.9, .16), low=[(0, 1200), (.05, 4000), (.16, 600)], high=250, grain=8000),
    tone([(0, 120), (.06, 480), (.24, 160)], hit(1, .26), "triangle", 1800), bubble(.12, 260, 620, .08, .4)]),
 "Splat": ("Old Gulper", "The three blobs land", -21, 2, lambda r: sum(([
    noise(hit(.8, .11), low=[(0, 3600), (.11, 400)], grain=6000, at=a),
    tone([(0, 260), (.08, 90)], hit(.7, .12), "sine", at=a), bubble(a + .06, 240, 620, .06, .35)] for a in (0, .045, .1)), [])),
 "BossRush": ("Old Gulper", "He rushes across the room (cut short at the wall)", -20, 1, lambda r: [
    noise([(0, 0), (.08, 1), (.8, .8), (1.1, 0)], low=[(0, 500), (.12, 2000), (1.1, 500)], high=120, grain=5000),
    tone([(0, 70), (.15, 130), (.95, 80)], [(0, 0), (.08, .9), (.8, .7), (1.1, 0)], "saw", 700, 0, (14, .1))]
    + [bubble(.08 + i * .11, r.uniform(140, 220), r.uniform(330, 520), .08, .35) for i in range(9)]),
 "BossSplit": ("Old Gulper", "Half life: small slimes break off", -20, 1, lambda r: [
    tone([(0, 290), (.36, 110)], swell(.8, .36, .05), "saw", 1300, 0, (26, .1)),
    noise(hit(1, .2), low=[(0, 4500), (.2, 400)], grain=6000, at=.4),
    tone([(0, 300), (.12, 80)], hit(1, .2), "triangle", 1800, .4),
    bubble(.5, 260, 760, .08, .6), bubble(.6, 330, 950, .08, .6)]),
 "BossDie": ("Old Gulper", "He is beaten: he shivers for 0.8 s", -20, 1, lambda r: [
    tone([(0, 90), (.8, 420)], [(0, 0), (.05, .6), (.75, .9), (.82, 0)], "saw", [(0, 500), (.8, 2400)], 0, (20, .16)),
    noise([(0, 0), (.75, .5), (.82, 0)], low=[(0, 500), (.8, 3000)], high=200, grain=4000)]
    + [bubble(i * .1 + r.uniform(0, .04), 160 + i * 45, 420 + i * 110, .07, .4) for i in range(8)]),
 "BossBurst": ("Old Gulper", "...and bursts", -15.5, 1, lambda r: [
    noise(hit(1.2, .5), low=[(0, 7000), (.12, 2500), (.5, 250)], grain=9000),
    tone([(0, 220), (.1, 70), (.6, 34)], hit(1.4, .65), "triangle", 900)]
    + [bubble(.18 + i * .07 + r.uniform(0, .03), r.uniform(200, 420), r.uniform(600, 1300), .06, .45 - i * .04) for i in range(9)]),
 "BossRoar": ("Old Gulper", "He roars: the fight begins, or he gets angrier", -14, 1, lambda r: [
    tone([(0, 70), (.25, 150), (.9, 120), (1.6, 45)], [(0, 0), (.08, 1), (1, .9), (1.6, 0)], "saw", [(0, 500), (.3, 2600), (1.6, 300)], 0, (27, .22)),
    tone([(0, 47), (.25, 101), (.9, 80), (1.6, 30)], [(0, 0), (.08, .8), (1, .7), (1.6, 0)], "square", [(0, 400), (.3, 1500), (1.6, 200)], 0, (21, .2)),
    noise([(0, 0), (.1, .9), (.9, .7), (1.6, 0)], low=[(0, 900), (.3, 3200), (1.6, 300)], high=150, grain=4000)]
    + [bubble(r.uniform(.2, 1.4), r.uniform(100, 200), r.uniform(260, 500), .1, .4) for _ in range(9)]),
 "BossInhale": ("Old Gulper", "He breathes in and drags the hero to his mouth (cut short by the bite)", -19, 1, lambda r: [
    noise([(0, 0), (.4, .5), (2.4, 1), (2.7, 0)], low=[(0, 400), (2.4, 4200), (2.7, 900)], high=100, grain=14000),
    tone([(0, 60), (2.5, 210)], [(0, 0), (.4, .3), (2.4, .7), (2.7, 0)], "saw", [(0, 300), (2.4, 1300)], 0, (13, .12))]),
 "BossChomp": ("Old Gulper", "His jaws snap shut", -15, 1, lambda r: [
    noise(hit(1.2, .1), low=[(0, 7000), (.1, 900)], high=300, grain=9000),
    tone([(0, 520), (.05, 120), (.3, 45)], hit(1.4, .34), "triangle", 2200), bubble(.12, 160, 420, .12, .6), bubble(.24, 130, 330, .14, .5)]),
 "BossGeyser": ("Old Gulper", "Acid shoots out of the floor", -22, 2, lambda r: [
    noise(swell(1, .05, .28), low=[(0, 900), (.06, 5200), (.33, 700)], high=250, grain=10000),
    tone([(0, 90), (.12, 340), (.3, 140)], hit(.8, .3), "triangle", 1500), bubble(.1, 260, 760, .07, .4)]),
 "Mist": ("Story", "Dark mist closes in around the hero (the clearing)", -26, 1, lambda r: [
    noise([(0, 0), (1.8, .3), (4.2, 1), (5.2, .7), (6.6, 0)], low=[(0, 300), (4.2, 1700), (6.6, 400)], high=80),
    tone([(0, 55), (4.2, 98), (6.6, 52)], [(0, 0), (4, .4), (6.6, 0)], "triangle", 500, 0, (5, .05))]),
 "Crowd": ("Story", "People in the square of Ashford, round and round", -37, 1, crowd),
 "Static": ("Story", "The word he can't say", -27, 2, lambda r: [
    noise([(0, 0), (.004, .9), (.07, .6), (.075, .1), (.1, .1), (.105, 1), (.2, .7), (.205, 0), (.225, 0), (.23, .8), (.3, .4), (.32, 0)], low=5200, high=700, grain=7000),
    tone(92, [(0, 0), (.004, .3), (.2, .25), (.205, 0), (.23, .2), (.32, 0)], "square", 1800, duty=.15)]),
 "StoneCut": ("Story", "A sword cuts words into stone (the clearing, three times)", -20, 3, lambda r: [
    noise(swell(.7, .02, .08), low=[(0, 2500), (.03, 7000), (.1, 2000)], high=900),
    noise(hit(1, .22), low=[(0, 7000), (.22, 1400)], high=500, grain=9000, at=.05),
    tone([(0, 2350), (.3, 2150)], hit(.22, .34), "square", 6000, at=.05, duty=.25),
    tone([(0, 170), (.12, 70)], hit(.7, .14), "triangle", 1200, at=.05)]),
 "Door": ("Story", "A shop door falls shut (Elda's shop)", -24, 1, lambda r: [
    noise(swell(.25, .1, .06), low=[(0, 500), (.12, 1400), (.16, 700)], high=200, grain=9000),
    noise(hit(.9, .07), low=[(0, 2600), (.07, 500)], grain=9000, at=.15),
    tone([(0, 165), (.12, 72)], hit(1, .18), "triangle", 1100, at=.15),
    noise(hit(.35, .03), low=5000, high=1500, at=.2), tone(1250, hit(.12, .05), "square", 4500, .2, duty=.3)]),
 "Lock": ("Story", "Elda turns the key", -26, 1, lambda r: [
    noise(hit(.5, .025), low=6500, high=1800), tone(1900, hit(.2, .04), "square", 6000, duty=.3),
    noise(hit(1, .04), low=[(0, 6000), (.04, 1200)], high=500, at=.11),
    tone([(0, 640), (.05, 300)], hit(.7, .07), "triangle", 3000, .11), tone(2500, hit(.12, .09), "sine", at=.11)]),
 "Punch": ("Story", "Elda punches him in the stomach", -18, 1, lambda r: [
    noise(hit(1, .06), low=[(0, 3800), (.06, 700)], grain=9000),
    tone([(0, 230), (.05, 90), (.2, 48)], hit(1.3, .24), "triangle", 1400),
    noise(swell(.3, .05, .12), low=900, high=200, at=.05)]),
 "Slam": ("Story", "Elda slams her hand on the counter: wood, then the things on it rattle", -17.5, 1, lambda r: [
    noise(hit(1, .05), low=[(0, 7000), (.05, 1200)], grain=11000),
    tone([(0, 260), (.04, 125), (.25, 78)], hit(1.2, .3), "triangle", 1800),
    noise(hit(.4, .2), low=[(0, 1500), (.2, 300)], at=.01)]
    + bell(1900, .1, .3, .05) + bell(2350, .06, .25, .12) + [noise(hit(.18, .03), low=5000, high=1500, at=.08 + i * .06) for i in range(3)]),
 "Rummage": ("Story", "Elda feels about under the counter for the sword", -26, 1, lambda r: [
    noise(swell(.5, .06, .1), low=[(0, 900), (.16, 1800)], high=250, grain=8000, at=a) for a in (0, .2, .42)]
    + [noise(hit(.8, .05), low=[(0, 2600), (.05, 600)], grain=9000, at=a) for a in (.12, .3, .52)]
    + [tone([(0, 210), (.06, 110)], hit(.7, .09), "triangle", 1300, a) for a in (.12, .3, .52)] + bell(1500, .06, .12, .34)),
 "Steel": ("Story", "She pulls the sword out", -22, 1, lambda r: [
    noise(swell(.7, .16, .1), low=[(0, 3500), (.2, 9000), (.26, 6000)], high=1800),
    tone([(0, 1500), (.2, 2900)], swell(.14, .17, .06), "square", 7000, duty=.25)]
    + bell(2100, .3, .7, .19) + bell(3150, .14, .5, .19)),
 "Pour": ("Story", "Tea runs into a cup, higher as it fills", -28, 1, lambda r: [
    noise(swell(.45, .5, .7), low=[(0, 1500), (1.2, 2600)], high=500, grain=5000)]
    + [tone([(0, 520 + i * 22 + r.random() * 160), (.05, 700 + i * 24)], hit(.16, .06), "sine", at=.08 + i * .075) for i in range(13)]),
 "Sip": ("Story", "He drinks", -30, 1, lambda r: [
    noise(swell(.5, .16, .08), low=[(0, 2200), (.24, 4200)], high=900, grain=7000),
    tone([(0, 190), (.07, 120)], hit(.8, .09), "triangle", 900, .42)]),
 "Cup": ("Story", "China set down on wood, or pushed over it", -28, 1, lambda r: [
    noise(hit(.6, .03), low=3000, high=500), tone([(0, 300), (.04, 170)], hit(.6, .06), "triangle", 1500)]
    + bell(2700, .16, .22, .005) + bell(3900, .07, .15, .02)),
 "Page": ("Story", "The ledger: a cover and paper", -28, 1, lambda r: [
    noise(swell(.5, .08, .12), low=[(0, 2500), (.2, 6000)], high=900, grain=9000),
    noise(hit(.7, .06), low=[(0, 1800), (.06, 500)], at=.2), tone([(0, 170), (.06, 100)], hit(.6, .08), "triangle", 900, .2)]),
 "ShopBell": ("Story", "The little bell over Elda's door, as he leaves", -28, 1, lambda r:
    bell(2093, .5, .9) + bell(2637, .28, .7, .11) + bell(2093, .2, .6, .27) + [noise(hit(.15, .02), low=7000, high=2500)]),
 "CaveAir": ("After the boss", "The quiet cave, round and round", -46, 1, cave_air),
 "Drip": ("After the boss", "Water drips now and then", -35, len(DRIPS), drip),
 "Achievement": ("After the boss", "The achievement card slides in", -24, 1, achievement),
}

# These are made whole by their function, loudness and all.
WHOLE = {"CaveAir", "Drip", "Achievement"}

# These play round and round: the last seconds are laid over the first ones, so no seam is heard.
LOOPS = {"Crowd": 1.0}

# ---------------------------------------------------------------- output

PROPOSED = set()   # names listed here are only on the page, not in the game: for trying something new

def wav(sides):
    f, x = io.BytesIO(), [v for pair in zip(*sides) for v in pair]
    with wave.open(f, "wb") as w:
        w.setnchannels(len(sides)); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(b"".join(int(v * 32767).to_bytes(2, "little", signed=True) for v in x))
    return f.getvalue()

def take(job):
    """One version of one sound: its name, the WAV, and a line of measurements."""
    name, v = job
    group, when, target, variants, recipe = SOUNDS[name]
    speed = 1 + (v - (variants - 1) / 2) * .05   # the takes differ a little in pitch too
    if name in WHOLE:
        sides = [recipe(v)]
    elif name in HALL:
        sides, seed = [], SEED.get(name, name)
        for side in "LR": # slightly other voices and echoes left and right
            other = random.Random(seed + side)
            dry = render(recipe(random.Random(seed)), speed, other) + [0.0] * int(TAIL * RATE)
            sides.append(finish(hall(dry, *HALL[name], other), target + LOUDER))
    else:
        rng = random.Random(f"{name}{v}")
        dry = render(recipe(rng), speed, rng)
        if name in LOOPS:
            n = int(LOOPS[name] * RATE)
            dry = [a * math.sqrt(i / n) + b * math.sqrt(1 - i / n) for i, (a, b) in enumerate(zip(dry, dry[-n:]))] + dry[n:-n]
        sides = [finish(dry, target + LOUDER, name in LOOPS)]
    x = sides[0]
    line = f"{name:14}{v + 1:2}{len(x) / RATE:9.2f}{loudness(x):9.1f}{20 * math.log10(max(map(abs, x))):9.1f}{x[0]:8.4f}{x[-1]:8.4f}"
    return f"{name}_{v + 1}" if variants > 1 else name, wav(sides), line

def make():
    jobs = [(name, v) for name, s in SOUNDS.items() for v in range(s[3])]
    print(f"{'sound':14}{'n':>2}{'seconds':>9}{'loud dB':>9}{'peak dB':>9}{'start':>8}{'end':>8}")
    page, files = {}, {}
    with Pool(max(1, (cpu_count() or 2) - 2)) as pool:
        for (name, _), (file, data, line) in zip(jobs, pool.imap(take, jobs)):
            print(line)
            files[file] = data
            page.setdefault(name, dict(name=name, group=SOUNDS[name][0], when=SOUNDS[name][1], takes=[]))["takes"].append(base64.b64encode(data).decode())
    return list(page.values()), files

if __name__ == "__main__":
    page, files = make()
    html = (HERE / "listen_template.html").read_text("utf8").replace("/*SOUNDS*/[]", json.dumps(page))
    (HERE / "listen.html").write_text(html, "utf8")
    if "--install" in sys.argv:
        OUT.mkdir(parents=True, exist_ok=True)
        files = {n: d for n, d in files.items() if n.split("_")[0] not in PROPOSED}
        for name, data in files.items(): (OUT / f"{name}.wav").write_bytes(data)
        for old in OUT.glob("*.wav"):
            if old.stem not in files: print("No longer made, delete it in Unity:", old.name)
        print(len(files), "files written to", OUT)
