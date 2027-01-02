"""Card 81: cuts the finished pieces of the bounty board into final/ and draws 3_States.png. Run from the repo root: python Tools/Redesign/Bounties/export.py

Pieces carry no words except the seal's letter; the game writes the rest. Where each goes: BUILD_BRIEF.md."""
import os, sys
from PIL import Image, ImageDraw
sys.path.insert(0, 'Tools/Redesign/Bounties')
import screens as s81
from screens import Page, POSTERS, RANK, BROWN, RED, CREAM, F16, F32, DARK, HERE, board_large, button, doubled, frame, grey, lock, monster, nail, picture, rows, seal, sheet, wood

OUT = HERE + 'final/'
RANK.update(B=((234, 158, 52), (158, 88, 26)), A=((214, 60, 62), (124, 28, 40)), S=((232, 188, 84), (40, 28, 48)))   # as on the Guild map
X, Y, W, H, PAD = 54, 58, 168, 234, 8      # the first poster on the board; PAD: room for edge and shadow in its picture


class Bit(Page):
    """An empty see-through canvas with the same tools."""
    def __init__(s, w, h): s.im = Image.new('RGBA', (w, h)); s.d = ImageDraw.Draw(s.im); s.d.fontmode = '1'


def save(s, name): (s.im if hasattr(s, 'im') else s).save(OUT + name)


def paper(seed, on):
    s = Bit(W + PAD * 2, H + PAD * 2); sheet(s, PAD, PAD, W, H, seed, on)
    s.d.rectangle((PAD + 12, PAD + 38, PAD + W - 13, PAD + 121), s81.SHEET[1], BROWN[1]); s.d.line((PAD + 12, PAD + 146, PAD + W - 13, PAD + 146), BROWN[2])
    return s


def stamp(s, x, y, t):   # top left corner
    w = round(F16.getlength(t)) + 12; s.d.rectangle((x, y, x + w, y + 18), None, RED); s.d.rectangle((x + 1, y + 1, x + w - 1, y + 17), s81.SHEET[0], RED); s.text(x + w // 2 + 1, y + 8, t, RED, anchor='mm')


def gap(s, i):
    """Where a poster hung: nail holes and paler wood."""
    x = X + i * 182; s.im.alpha_composite(Image.new('RGBA', (W, H), (236, 206, 160, 26)), (x, Y)); s.d.rectangle((x, Y, x + W - 1, Y + H - 1), None, (92, 60, 46)); nail(s, x + W // 2, Y + 5)


def pieces():
    os.makedirs(OUT + 'monsters', exist_ok=True)
    s = Page(); wood(s, 36, 42, 568, 274); save(s, 'Board.png')
    s = Bit(W, H); s.im.alpha_composite(Image.new('RGBA', (W, H), (236, 206, 160, 26))); s.d.rectangle((0, 0, W - 1, H - 1), None, (92, 60, 46)); nail(s, W // 2, 5); save(s, 'Gap.png')
    for i in range(3):
        for on, n in ((False, ''), (True, '_Chosen')): p = paper(11 + i, on); nail(p, PAD + W // 2, PAD + 5); save(p, f'Poster_{i + 1}{n}.png')
        p = paper(11 + i, False); grey(p, 0, 0, W + PAD * 2, H + PAD * 2); nail(p, PAD + W // 2, PAD + 5); save(p, f'Poster_{i + 1}_Locked.png')
    for r in RANK: b = Bit(34, 34); seal(b, 16, 16, r); save(b, f'Seal_{r}.png')
    b = Bit(20, 24); lock(b, 10, 13); save(b, 'Lock.png')
    for t in ('TAKEN', 'SLAIN'): b = Bit(round(F16.getlength(t)) + 13, 19); stamp(b, 0, 0, t); save(b, f'Stamp_{t.title()}.png')
    for kind in ('Medium', 'Dasher', 'Spitter', 'Splitter', 'Sticky'):
        for c in ('Red', 'Green', 'Blue'):
            im = monster(f'Slime/Slime_{kind}_{c}', (0, 0, 32, 32), 2, False); im.save(f'{OUT}monsters/Slime_{kind}_{c}.png')
            b = Bit(*im.size); b.im = im.copy(); grey(b, 0, 0, *im.size); b.im.save(f'{OUT}monsters/Slime_{kind}_{c}_Locked.png')


def states():
    """Left taken, middle slain and not yet paid, right an empty place."""
    s = Page(); wood(s, 36, 42, 568, 274); frame(s); gap(s, 2)
    for i, t in ((0, 'TAKEN'), (1, 'SLAIN')):
        m = POSTERS[i]; x = X + i * 182; on = i == 0; y = sheet(s, x, Y, W, H, 11 + i, on, 4 if on else 0)
        s.text(x + W // 2, y + 20, 'WANTED', BROWN[0], F32, 'mm'); picture(s, x + 12, y + 38, W - 24, 84, m, False); s.text(x + W // 2, y + 135, m[3], RED, anchor='mm'); s.d.line((x + 12, y + 146, x + W - 13, y + 146), BROWN[2])
        rows(s, x + 12, y + 159, W - 24, m); seal(s, x + W - 20, y + 40, m[8]); nail(s, x + W // 2, y + 5); stamp(s, x + 17, y + 43, t)
        if t == 'SLAIN': s.text(x + W // 2, y + 224, 'Collect at the desk', RED, anchor='mm')
    button(s, 212, 330, 120, 'F  Hang back', True); button(s, 338, 330, 90, 'Not now'); s.save().save(HERE + '3_States.png')


if __name__ == '__main__': pieces(); states(); print(len(os.listdir(OUT)), 'pieces,', len(os.listdir(OUT + 'monsters')), 'monsters')
