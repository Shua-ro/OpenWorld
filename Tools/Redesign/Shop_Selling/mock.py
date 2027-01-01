"""Card 91: mockups of easier selling, 1920x1080 on the nearer camera of card 86. Canvas 640x360, drawn 3x. Run: py -3.14 mock.py
The room is a real screenshot put on the new pixel grid; bag, prices and numbers are examples with the real prices."""
import os, sys
from PIL import Image, ImageChops
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(H, '..', 'Elda_Trade'))
import types
src = open(os.path.join(H, '..', 'Elda_Trade', 'mock.py'), encoding='utf-8').read().replace('version_a(); version_b()', '')
M = types.ModuleType('M'); M.__file__ = os.path.join(H, '..', 'Elda_Trade', 'mock.py'); exec(compile(src, 'mock', 'exec'), M.__dict__)
A = M.ROOT + 'Assets/_Project/Art/'; L = lambda p: M.rgba(A + p)
INK, CREAM = M.INK, M.CREAM
DARK, SOFT, PRICE, GOLD, STRIP, QUIET, QS, RED, RULE = (38,30,34), (112,90,78), (255,216,110), (228,174,81), (184,128,52), (222,204,188), (180,160,144), (170,60,60), (190,170,152)
RARE = {'M': (120,170,255), 'R': (255,214,84)}
SW = L('Items/SwordSet.png'); COINS = L('UI/LiteUI/Coins.png'); sw = lambda x: SW.crop((x, 0, x + 32, 32))
ic = {'F': L('Items/ManaStones/ManaStone_F.png'), 'E': L('Items/ManaStones/ManaStone_E.png'), 'D': L('Items/ManaStones/ManaStone_D.png'),
      'core': L('Items/Materials/SlimeCore.png'), 'iron': L('Items/Materials/SwallowedIron.png'), 'moss': L('Items/Materials/HealingMoss.png'),
      'potion': L('Items/HealthPotion.png').crop((0,0,32,32)), 'wave': L('Items/Tomes/TomeCrescentWave.png'), 'whirl': L('Items/Tomes/TomeWhirlwind.png'),
      'rusty': sw(32), 'steel': sw(64), **{k: L('Items/Armour/WornLeather%s.png' % n) for k, n in (('cap','Cap'),('trousers','Trousers'),('vest','Vest'))}}
NAME = {'F': 'F Rank Mana Stone', 'core': 'Slime Core', 'steel': 'Steel Sword'}

class S(M.Screen):
    def out(s, base, face, name):
        b = Image.alpha_composite(base, Image.new('RGBA', base.size, (0, 0, 0, 115))); b.alpha_composite(s.im.resize(b.size, 0))
        b.alpha_composite(face.resize((288, 288), Image.LANCZOS), (162 * 3, 34 * 3)); b.convert('RGB').save(os.path.join(H, name)); print(name)
    def lined(s, x, b, t, c):
        for i in (-1, 0, 1):
            for j in (-1, 0, 1): s.text(x + i, b + j, t, DARK)
        s.text(x, b, t, c)
    def coins(s, x, b, total, c, right=False, mid=False, lined=False, before=''):
        """A number and its coin for each kind. x = left, right end or middle."""
        parts = [(str(n), k) for n, k in ((total // 10000, 2), (total // 100 % 100, 1), (total % 100, 0)) if n] or [('0', 0)]
        w = sum(M.FONT.getlength(n) + 10 for n, _ in parts) + 3 * (len(parts) - 1) + M.FONT.getlength(before)
        x = round(x - w if right else x - w / 2 if mid else x)
        if before: s.text(x, b, before, c); x += round(M.FONT.getlength(before))
        for n, k in parts:
            (s.lined if lined else s.text)(x, b, n, c); x += round(M.FONT.getlength(n)) + 1
            s.pic(COINS.crop((k * 10, 0, k * 10 + 9, 9)), x, b - 8); x += 12
    def slot(s, x, y, item=None, mark=None, fade=1.0):
        q = M.nine('LiteUI/Slot.png', 4, 2, 36, 36)
        if mark: q = ImageChops.multiply(q, Image.new('RGBA', q.size, mark + (255,)))
        s.pic(q, x, y)
        if not item: return
        k, rar = (item.split(':') + [None])[:2]
        if rar:
            f = Image.new('RGBA', (32, 32), RARE[rar] + (50,)); e = Image.new('RGBA', (32, 32), RARE[rar] + (255,)); e.paste((0,0,0,0), (2, 2, 30, 30)); e.paste(f.crop((2,2,30,30)), (2, 2)); e.putalpha(e.getchannel('A').point(lambda v: int(v * fade))); s.pic(e, x + 2, y + 2)
        i = ic[k].copy(); i.putalpha(i.getchannel('A').point(lambda v: int(v * fade))); s.pic(i, x + 18 - i.width // 2, y + 18 - i.height // 2)
    def grid(s, x, y, things):
        """things: place -> dict(item, count, money, mark, fade)"""
        for i in range(24):
            t = things.get(i, {}); px, py = x + i % 6 * 38, y + i // 6 * 38
            s.slot(px, py, t.get('item'), t.get('mark'), t.get('fade', 1))
        for i, t in things.items():
            px, py = x + i % 6 * 38, y + i // 6 * 38
            if t.get('count'):
                n = str(t['count']); s.lined(px + 3 if t.get('money') else px + 33 - round(M.FONT.getlength(n)), py + (13 if t.get('money') else 33), n, CREAM if t.get('fade', 1) == 1 else (190,178,168))
            if t.get('money'):
                m = t['money']
                if m % 100 and m > 99: s.coins(px + 34, py + 22, m // 100 * 100, PRICE, True, lined=True); m %= 100
                s.coins(px + 34, py + 33, m, PRICE, True, lined=True)
    def flat(s, x, y, w, t, f=QUIET, e=QS, c=INK, h=24):
        s.box(x, y, w, h, INK); s.box(x + 2, y + 2, w - 4, h - 4, f); s.box(x + 2, y + h - 4, w - 4, 2, e); s.text(x + w / 2, y + h // 2 + 3, t, c, True)
    def frame(s, who, money, tabs=None):
        for x, n, px in ((8, who, 22), (378, 'BAG', 500)):
            s.lite('Panel', x, 128, 254, 190); s.lite('Title_Panel_1', px, 116, 100, 34); s.text(px + 50, 136, n, CREAM, True)
        s.coins(394, 149, money, INK); s.close(604, 131)
        if tabs:
            for i, n in enumerate(('Buy', 'Sell')):
                on = n == tabs; s.flat(126 + i * 62, 132, 58, n, GOLD if on else QUIET, STRIP if on else QS, h=21)
    def deal(s): s.lite('Panel_2', 265, 128, 110, 190)
    def item(s, k, each, rar=None):
        s.lite('Slot', 302, 136, 36, 36, 4); i = ic[k]; s.pic(i, 320 - i.width // 2, 154 - i.height // 2)
        ls = {'F': ['F Rank', 'Mana Stone']}.get(k, [NAME.get(k, k)]); 
        for n, t in enumerate(ls): s.text(320, 184 + 11 * n + (5 if len(ls) == 1 else 0), t, INK, True)
        s.coins(304, 209, each, SOFT, mid=True); s.text(314, 209, 'each', SOFT)

def room(pic, left, top):
    im = Image.open(M.RE + pic).convert('RGB')
    small = im.resize((640, 360), 0) if 'Room_Day' in pic else im
    b = small.crop((left, top, left + 480, top + 270)) if small.size == (640, 360) else small
    b = b.resize((1920, 1080), 0).convert('RGBA'); hud = M.rgba(M.ROOT + 'Tools/Controls/pictures/hud_mouse.png'); old = M.rgba(M.RE + 'Elda_Actions/game/Size_1_Room.png')
    for q in ((22,982,174,1058), (1416,982,1492,1058), (1518,982,1898,1058)): b.paste(hud.crop(q), q[:2])
    b.paste(old.crop((28,28,494,142)), (28,28)); return b
ELDA = room('Pixel_Setup/base/shop_480x270.png', 0, 0); BERT = room('Armour_Shop/Room_Day.png', 80, 40)
FE = M.rgba(A + 'Npc/Elda/Elda_Expressions.png').crop(M.FACECUT); FB = M.rgba(M.RE + 'Armour_Shop/game/../final/Bertram_Portrait.png')
P = lambda i, m: dict(item=i, money=m)
EW = {0: P('F',2), 1: P('E',20), 2: P('D',400), 3: P('potion',10), 4: P('wave',400), 5: P('whirl',400)}
BW = {0: P('rusty',10), 1: P('cap',60), 2: P('trousers',90), 3: P('vest',120), 4: P('steel',150)}
BAG = [('F',14,1), ('E',3,10), ('core',6,5), ('iron',1,50), ('moss',4,0), ('steel:M',0,0), ('D',1,200), ('cap',0,0), ('rusty:R',0,0), ('whirl',0,0)]
MARK = (232,184,88)
def bag(pays=lambda i: BAG[i][2], gone=(), mark=(), money=False):
    o = {}
    for i, (k, n, _) in enumerate(BAG):
        w = pays(i); o[i] = dict(item=k, count=n, fade=.35 if not w or i in gone else 1, mark=MARK if i in mark or i in gone else None)
        if money and w: o[i]['money'] = w * max(1, n)
    return o

def today():
    s = S(); s.frame('ELDA', 240); s.grid(22, 156, EW); s.grid(392, 156, bag(mark=(0,))); s.deal(); s.item('F', 1)
    s.flat(275,214,24,'-'); s.text(320,229,'14',INK,True); s.flat(341,214,24,'+'); s.flat(275,241,43,'1'); s.flat(322,241,43,'All'); s.coins(320,279,14,INK,mid=True,before='Total '); s.flat(275,285,90,'Sell',GOLD,STRIP); s.out(ELDA, FE, '0_Today.png')
def a_empty():
    s = S(); s.frame('ELDA', 240, 'Sell'); s.grid(22, 156, {}); s.grid(392, 156, bag()); s.deal()
    for n, t in enumerate(('Click things in', 'your bag to', 'sell them')): s.text(320, 162 + 12 * n, t, INK, True)
    for n, t in enumerate(('Ctrl + click', 'sells at once')): s.text(320, 212 + 12 * n, t, SOFT, True)
    s.flat(275,241,90,'Add all'); s.coins(320,279,0,(150,136,126),mid=True,before='Total '); s.flat(275,285,90,'Sell',(176,160,146),(150,134,122),(120,106,96)); s.out(ELDA, FE, 'A1_Empty.png')
def a_offer():
    s = S(); s.frame('ELDA', 240, 'Sell'); s.grid(22, 156, {0: dict(item='E',count=3,money=30), 1: dict(item='core',count=6,money=30), 2: dict(item='iron',count=1,money=50), 3: dict(item='D',count=1,money=200), 4: dict(item='F',count=14,money=14,mark=MARK)})
    s.grid(392, 156, bag(gone=(0,1,2,3,6))); s.deal(); s.item('F', 1); s.flat(275,214,24,'-'); s.text(320,229,'14',INK,True); s.flat(341,214,24,'+')
    s.flat(275,241,90,'Take all back'); s.coins(320,279,324,INK,mid=True,before='Total '); s.flat(275,285,90,'Sell',GOLD,STRIP); s.out(ELDA, FE, 'A2_Offer.png')
def a_ask():
    s = S(); s.frame('BERTRAM', 240, 'Sell'); s.grid(22, 156, {0: P('cap',1), 1: P('steel:M',3), 2: P('rusty:R',10)})
    g = {5: 3, 7: 1, 8: 10}; s.grid(392, 156, bag(lambda i: g.get(i, 0), gone=(5,7,8))); s.deal()
    for n, t in enumerate(('1 Rare piece', 'is in it.', 'Really sell?')): s.text(320, 170 + 12 * n, t, INK, True)
    s.coins(320,240,14,INK,mid=True,before='Total '); s.flat(275,257,90,'Sell it',RED,(132,42,44),CREAM); s.flat(275,285,90,'Keep it'); s.out(BERT, FB, 'A3_Bertram_Asks.png')
def b_marks():
    s = S(); s.frame('ELDA', 240); s.grid(22, 156, EW); s.grid(392, 156, bag(mark=(0,1,2,3), money=True)); s.deal(); s.item('F', 1)
    s.flat(275,214,24,'-'); s.text(320,229,'14',INK,True); s.flat(341,214,24,'+'); s.flat(275,241,90,'Clear'); s.coins(320,279,124,INK,mid=True,before='Total '); s.flat(275,285,90,'Sell',GOLD,STRIP); s.out(ELDA, FE, 'B_Marked_In_Bag.png')
def c_once():
    s = S(); s.frame('ELDA', 364, 'Sell'); s.im.paste((0,0,0,0), (0,0,0,0)); s.flat(188,132,58,'Sold',GOLD,STRIP,h=21)
    s.grid(22, 156, {0: dict(item='iron',count=1,money=50), 1: dict(item='core',count=6,money=30), 2: dict(item='E',count=3,money=30), 3: dict(item='F',count=14,money=14)})
    b = {k: v for k, v in bag(money=True).items() if k > 3}; s.grid(392, 156, b); s.deal()
    for n, t in enumerate(('One click in', 'your bag sells', 'the whole stack')): s.text(320, 156 + 12 * n, t, INK, True)
    for n, t in enumerate(('Click a sold', 'thing to get it', 'back for the', 'same money')): s.text(320, 206 + 12 * n, t, SOFT, True)
    s.flat(275,285,90,'Sell all',GOLD,STRIP); s.out(ELDA, FE, 'C_Sold_At_Once.png')
for f in (today, a_empty, a_offer, a_ask, b_marks, c_once): f()
