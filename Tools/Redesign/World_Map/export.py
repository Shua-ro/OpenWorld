"""Card 105: makes the finished pictures of the Guild map for the game, in Assets/_Project/Art/UI/GuildMap: the map in two stages of fog and the sheet of gate icons. Needs map_*.png from world_map.py. Run from the repo root: python Tools/Redesign/World_Map/export.py [spots]

LOOK, MIST and ICON are the user's picks. With "spots" it also draws every place of GuildRules.cs into spots_check.png."""
import os, re, sys
from PIL import Image
sys.path.insert(0, 'Tools/Redesign/World_Map')
import screens
from screens import fog, icon, names, words, HERE, K, RANK, NEAR, VIEW

LOOK, MIST, ICON = 'land', 'dark', 1
OUT = 'Assets/_Project/Art/UI/GuildMap/'
# the rest of the Caldmere Empire, once he is C Rank
EMPIRE = [(838, 262), (872, 226), (925, 236), (968, 268), (1040, 284), (1120, 288), (1160, 300), (1196, 352), (1204, 430), (1216, 500), (1232, 548), (1196, 596), (1110, 606), (1060, 652), (990, 700), (950, 730), (930, 768), (880, 776), (820, 752), (760, 750), (716, 738), (740, 690), (766, 640), (772, 580), (776, 520), (830, 486), (880, 440), (904, 400), (890, 385), (868, 335)]


def stage(hole):
    screens.NEAR[:] = hole
    return names(fog(Image.open(f'{HERE}map_{LOOK}.png').convert('RGB'), MIST), True, True)


def main():
    os.makedirs(OUT, exist_ok=True); near = list(NEAR)
    first = stage(near); first.save(OUT + 'guild_map_1.png'); second = stage(EMPIRE); second.save(OUT + 'guild_map_2.png')
    sheet = Image.new('RGBA', (34 * 7, 42 * 4))   # columns F to S; rows: open, chosen, cleared, locked
    for i, r in enumerate('FEDCBAS'):
        for j, s in enumerate((None, 'on', 'done', 'locked')): sheet.paste(icon(ICON, r, s), (i * 34, j * 42))
    sheet.save(OUT + 'gate_icons.png')
    if 'spots' in sys.argv:
        im = second.copy(); rules = open('Assets/_Project/Scripts/Guild/GuildRules.cs', encoding='utf8').read()
        for n, x, y, c in re.findall(r'new\("([^"]+)", (\d+), (\d+)(, true)?\)', rules):
            g = icon(ICON, 'D' if c else 'E'); im.paste(g, (int(x) - 17, int(y) - 36), g); words(im, int(x), int(y) + 7, n.replace(' Gate', ''))
        im.crop((700, 200, 1260, 790)).resize((1120, 1180), 0).save(sys.argv[2] if len(sys.argv) > 2 else HERE + 'spots_check.png')


if __name__ == '__main__': main()
