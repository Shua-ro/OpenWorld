"""Elda with one hand up (the guards stop), made from the side picture of ../Elda_Chibi_Sheet.png: only an arm is added in her own colours."""
from pathlib import Path
from PIL import Image
H = Path(__file__).parent
a = Image.open(H.parent / "Elda_Chibi_Sheet.png").convert("RGBA").crop((0, 48, 48, 96))
LINE, TEAL, DARK, CUFF, SHADE, SKIN, SKIN2, EDGE = "18303d", "2a7275", "214c5b", "f7f4e7", "cac1c1", "fbd9b5", "e8a98c", "592432"
def dot(x, y, c): a.putpixel((x, y), tuple(bytes.fromhex(c)) + (255,))
def row(y, x, *cs):
    for i, c in enumerate(cs):
        if c: dot(x + i, y, c)
row(16, 36, EDGE, EDGE)
row(17, 35, EDGE, SKIN, SKIN, EDGE)
row(18, 34, EDGE, SKIN, SKIN, SKIN, EDGE)
row(19, 34, EDGE, SKIN, SKIN, SKIN2, EDGE)
row(20, 34, EDGE, SKIN2, SKIN, SKIN2, EDGE)
row(21, 34, LINE, CUFF, CUFF, SHADE, LINE)
row(22, 33, LINE, TEAL, TEAL, DARK, LINE)
row(23, 32, LINE, TEAL, TEAL, DARK, LINE)
row(24, 31, LINE, TEAL, TEAL, DARK, LINE)
row(25, 29, LINE, TEAL, TEAL, TEAL, DARK, LINE)
row(26, 27, TEAL, TEAL, TEAL, TEAL, DARK, LINE)
row(27, 27, DARK, TEAL, TEAL, DARK, LINE)
row(28, 27, LINE, DARK, DARK, LINE)
a.save(H / "Elda_Raise.png")
