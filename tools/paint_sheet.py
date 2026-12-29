"""Assemble la planche des couleurs : tools/work/cap/couleurs-boutique.jpg.
Les captures viennent du test PlayMode Game.Runtime.PlayTests.PaintCaptures.
Usage : tools/.venv/Scripts/python tools/paint_sheet.py"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
SRC = ROOT / "work/cap/couleurs"
FONT = str(ROOT.parent / "Assets/_Game/Art/UI/Fonts/BarlowCondensed-Bold.ttf")
W, GAP = 1600, 16
COLORS = [("origine", "D'origine"), ("red", "Rouge"), ("yellow", "Jaune"), ("black", "Noir")]


def load(name, width, crop=None):
    im = Image.open(SRC / f"{name}.png").convert("RGB")
    if crop:
        w, h = im.size
        im = im.crop((int(crop[0] * w), int(crop[1] * h), int(crop[2] * w), int(crop[3] * h)))
    return im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)


def tag(im, text):
    d, f = ImageDraw.Draw(im, "RGBA"), ImageFont.truetype(FONT, 40)
    d.rectangle((0, 0, d.textlength(text, font=f) + 32, 58), fill=(10, 11, 20, 225))
    d.text((16, 5), text, font=f, fill="white")
    return im


def grid(prefix, crop):
    half = (W - GAP) // 2
    cells = [tag(load(f"{prefix}-{k}", half, crop), t) for k, t in COLORS]
    h = cells[0].height
    out = Image.new("RGB", (W, 2 * h + GAP), (18, 19, 30))
    for i, c in enumerate(cells):
        out.paste(c, (i % 2 * (half + GAP), i // 2 * (h + GAP)))
    return out


rows = [
    ("Boutique : couleur de l'arme", load("boutique-1920-arme-rouge", W)),
    ("Boutique : couleur du personnage", load("boutique-1920-perso-rose", W)),
    ("En partie : personnage et arme", grid("perso", (0.1, 0.22, 0.9, 0.92))),
    ("En partie, première personne : Aeterna C1", grid("vue1-aeterna", (0.35, 0.3, 1, 1))),
    ("En partie, première personne : Raptor X5", grid("vue1-raptor", (0.35, 0.3, 1, 1))),
]
HEAD = 84
sheet = Image.new("RGB", (W, sum(im.height + HEAD for _, im in rows)), (18, 19, 30))
draw, y = ImageDraw.Draw(sheet), 0
for title, im in rows:
    draw.text((20, y + 12), title, font=ImageFont.truetype(FONT, 52), fill="white")
    sheet.paste(im, (0, y + HEAD))
    y += im.height + HEAD
sheet.save(ROOT / "work/cap/couleurs-boutique.jpg", quality=88)
print(sheet.size)
