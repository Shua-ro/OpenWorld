"""Puts the wide portraits of the town (cut/town) and of the hero in his hoodie (cut/hoodie) on one sheet each for the game, four across, in the orders of EldaArtBuilder (TownCloseFaces, CloseFaces). py Tools/Redesign/Wide_Portraits/town_sheets.py"""
from pathlib import Path
from PIL import Image
here = Path(__file__).parent
FACES = {'Bertram': 'calm appraising approving', 'Bram': 'calm firm puzzled fond', 'Tilly': 'calm surprised proud flat happy', 'Innkeeper': 'calm curious smile'}
(here / 'final').mkdir(exist_ok=True)
HOODIE = 'serious deadpan half_smile resolute puzzled wonder uneasy sorrow shocked awkward tired stunned confused scared proud frozen_smile'
SHEETS = [(p, f, f'cut/town/{p}_') for p, f in FACES.items()] + [('Swordsman_Hoodie', HOODIE, 'cut/hoodie/')]
for person, faces, cut in SHEETS:
    faces = faces.split(); sheet = Image.new('RGBA', (384, (len(faces) + 3) // 4 * 96))
    for i, face in enumerate(faces):
        cell = Image.open(here / f'{cut}{face}.png').convert('RGBA'); assert cell.size == (96, 96)
        sheet.paste(cell, (i % 4 * 96, i // 4 * 96))
    sheet.save(here / f'final/{person}_Wide_Faces.png'); print(person, sheet.size)
