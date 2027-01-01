"""Puts the town's wide portraits (cut/town) on one sheet per person for the game, four across, in the order of EldaArtBuilder.TownCloseFaces. py Tools/Redesign/Wide_Portraits/town_sheets.py"""
from pathlib import Path
from PIL import Image
here = Path(__file__).parent
FACES = {'Bertram': 'calm appraising approving', 'Bram': 'calm firm puzzled fond', 'Tilly': 'calm surprised proud flat happy', 'Innkeeper': 'calm curious smile'}
(here / 'final').mkdir(exist_ok=True)
for person, faces in FACES.items():
    faces = faces.split(); sheet = Image.new('RGBA', (384, (len(faces) + 3) // 4 * 96))
    for i, face in enumerate(faces):
        cell = Image.open(here / f'cut/town/{person}_{face}.png').convert('RGBA'); assert cell.size == (96, 96)
        sheet.paste(cell, (i % 4 * 96, i // 4 * 96))
    sheet.save(here / f'final/{person}_Wide_Faces.png'); print(person, sheet.size)
