"""Card 92: mockups of Bertram's Forge tab and of ready element swords in his wares, 1920x1080. Run: py -3.14 mock.py
Draws with the helpers of card 91 (../Shop_Selling/mock.py). Bag, money and numbers are examples. The element pictures in the bag stand in for shard pictures that are not drawn yet."""
import os, types
H = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(H, '..', 'Shop_Selling', 'mock.py')
src = open(SRC, encoding='utf-8').read(); src = src[:src.index('for f in (today')]   # its helpers only: draws none of its pictures
K = types.ModuleType('K'); K.__file__ = SRC; exec(compile(src, 'mock91', 'exec'), K.__dict__)
M, INK, SOFT, CREAM, GOLD, STRIP, QUIET, QS, RED, PRICE = K.M, K.INK, K.SOFT, K.CREAM, K.GOLD, K.STRIP, K.QUIET, K.QS, K.RED, K.PRICE
OFF = (150, 136, 126); BLUE = (58, 92, 160)
EL = ['Fire', 'Ice', 'Wind', 'Lightning']; WORD = {'Fire': (186,60,20), 'Ice': (28,104,150), 'Wind': (44,116,72), 'Lightning': (122,70,168)}
GOOD = {'Fire': 'warriors', 'Ice': 'mages', 'Wind': 'archers', 'Lightning': 'slimes'}
for e in EL: K.ic[e] = M.rgba(M.RE + 'Loot_Icons/cut/Element_%s.png' % e)
K.ic['iron_sword'] = K.SW.crop((0, 32, 32, 64))

class S(K.S):
    def out(s, name):
        p = K.os.path.join; K.H = H; super().out(K.BERT, K.FB, name)
    def tabs(s, on):
        for x, w, n in ((125, 35, 'Buy'), (163, 38, 'Sell'), (204, 44, 'Forge')):
            s.flat(x, 132, w, n, GOLD if n == on else QUIET, STRIP if n == on else QS, h=21)
    def badge(s, x, y, e): s.pic(K.ic[e].resize((10, 10), 0), x + 3, y + 3)
    def small(s, y, lines, c=INK):
        for i, t in enumerate(lines): s.text(320, y + 11 * i, t, c, True)

def bag(shards, dim=True):
    o = {}
    things = [('steel:M', 0), ('rusty', 0), ('F', 14), ('E', 3), ('D', 1)]
    for i, (k, n) in enumerate(things): o[i] = dict(item=k, count=n, fade=.35 if i > 1 and dim else 1)
    o[0]['mark'] = K.MARK
    if shards:
        for i, (e, n) in enumerate((('Fire', 5), ('Ice', 1), ('Lightning', 4))): o[5 + i] = dict(item=e, count=n)
    return o

def forge(name, shards):
    s = S(); s.frame('BERTRAM', 340); s.tabs('Forge')
    s.grid(392, 156, bag(shards)); have = {'Fire': 5, 'Ice': 1, 'Wind': 0, 'Lightning': 4}
    s.slot(22, 157, 'steel:M', K.MARK); s.text(66, 172, 'Fine Steel Sword', BLUE); s.text(66, 186, 'Damage 20, no element yet', SOFT)
    for i, e in enumerate(EL):
        y = 200 + i * 27; on = e == 'Fire'; ok = not shards or have[e] >= 3
        s.box(22, y, 226, 25, INK); s.box(24, y + 2, 222, 21, GOLD if on else QUIET); s.box(24, y + 21, 222, 2, STRIP if on else QS)
        s.pic(K.ic[e], 26, y + 1); s.text(50, y + 15, e, WORD[e] if ok else OFF); s.text(112, y + 15, 'vs ' + GOOD[e], INK if ok else OFF)
        if shards: t = '%d/3' % have[e]; s.text(242 - M.FONT.getlength(t), y + 15, t, INK if ok else RED)
    s.deal(); s.slot(302, 136, 'steel:M'); s.badge(302, 136, 'Fire')
    s.small(186, ['Steel Sword']); s.small(200, ['Fire damage 20'], WORD['Fire']); s.small(214, ['Its lines stay'], SOFT)
    s.small(234, ['Costs'])
    if shards: s.text(305, 250, '3 x', INK); s.pic(K.ic['Fire'], 323, 236); s.coins(320, 268, 50, INK, mid=True)
    else: s.coins(320, 250, 250, INK, mid=True)
    s.flat(275, 285, 90, 'Forge', GOLD, STRIP); s.out(name)

def wares():
    s = S(); s.frame('BERTRAM', 340); s.flat(126, 132, 58, 'Buy', GOLD, STRIP, h=21); s.flat(188, 132, 58, 'Sell', h=21)
    g = {0: K.P('rusty', 10), 1: K.P('steel', 150), 2: K.P('iron_sword', 600), 3: K.P('cap', 60), 4: K.P('trousers', 90), 5: K.P('vest', 120)}
    for i in range(4): g[6 + i] = K.P('steel', 300)
    for i in range(4): g[12 + i] = K.P('iron_sword', 900)
    g[6]['mark'] = K.MARK; s.grid(22, 156, g)
    for r in (1, 2):
        for i, e in enumerate(EL): s.badge(22 + i * 38, 156 + r * 38, e)
    b = bag(False, False); b[0].pop('mark'); s.grid(392, 156, b)
    s.deal(); s.slot(302, 136, 'steel'); s.badge(302, 136, 'Fire'); s.small(184, ['Steel Sword']); s.small(197, ['Fire damage 20'], WORD['Fire']); s.coins(320, 211, 300, SOFT, mid=True)
    s.small(236, ['The element', 'never changes'], SOFT); s.coins(320, 279, 300, INK, mid=True, before='Total '); s.flat(275, 285, 90, 'Buy', GOLD, STRIP); s.out('C_Ready_Swords.png')
forge('A_Forge_Shards.png', True); forge('B_Forge_Money.png', False); wares()
