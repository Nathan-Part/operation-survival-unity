"""Assemble tools/work/cap/fonds-par-carte.jpg à partir du test PlayMode Game.Runtime.PlayTests.LobbyBackdropCaptures."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
FONT = str(ROOT.parent / "Assets/_Game/Art/UI/Fonts/BarlowCondensed-Bold.ttf")
W, HEAD = 1600, 84


def shot(name, box=None):
    im = Image.open(ROOT / f"work/cap/fonds/{name}.png").convert("RGB")
    if box:
        im = im.crop(box)
    return im.resize((W, im.height * W // im.width), Image.LANCZOS)


# pieds : le socle est centré à 48 % de la largeur, 27 % de la hauteur depuis le bas
FEET = (560, 560, 1280, 965)
rows = [(name, shot(f"{key}-1920-accueil")) for name, key in (("Utopia", "utopia"), ("Orion", "orion"), ("Arène urbaine", "urban"))]
rows += [("Boutique sur Orion", shot("orion-1920-boutique")), ("Orion, téléphone 20:9", shot("orion-2400-accueil"))]
rows += [(f"Pieds sur le socle : {name}", shot(f"{key}-1920-accueil", FEET)) for name, key in (("Utopia", "utopia"), ("Orion", "orion"), ("Arène urbaine", "urban"))]
sheet = Image.new("RGB", (W, sum(im.height + HEAD for _, im in rows)), (18, 19, 30))
draw, y = ImageDraw.Draw(sheet), 0
for title, im in rows:
    draw.text((20, y + 12), title, font=ImageFont.truetype(FONT, 52), fill="white")
    sheet.paste(im, (0, y + HEAD))
    y += im.height + HEAD
sheet.save(ROOT / "work/cap/fonds-par-carte.jpg", quality=88)
print(sheet.size)
