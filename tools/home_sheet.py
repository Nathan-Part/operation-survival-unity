"""Assemble tools/work/cap/accueil-nouveau.jpg à partir du test PlayMode Game.Runtime.PlayTests.HomeHubCaptures."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
FONT = ImageFont.truetype(str(ROOT.parent / "Assets/_Game/Art/UI/Fonts/BarlowCondensed-Bold.ttf"), 52)
W, HEAD = 1920, 80
CAP = ROOT / "work/cap/accueil"
rows = [
    [("Image choisie", ROOT / "work/futur/hub/accueil-valide.png"), ("Dans le jeu (16:9, Aeterna C1)", CAP / "utopia-1920-aeterna-blue-soldier.png")],
    [("Téléphone 20:9, Raptor X5", CAP / "utopia-2400-raptor-robot.png")],
    [("Orion, Ember-6", CAP / "orion-1920-ember-robot.png"), ("Arène urbaine, Raptor X5", CAP / "urban-1920-raptor-titane.png")],
    [("Quêtes", CAP / "ecran-quests.png"), ("Succès", CAP / "ecran-achievements.png"), ("Classement", CAP / "ecran-scores.png")],
]
strips = []
for row in rows:
    w = W // len(row)
    images = [Image.open(p).convert("RGB") for _, p in row]
    images = [im.resize((w, im.height * w // im.width), Image.LANCZOS) for im in images]
    strip = Image.new("RGB", (W, max(i.height for i in images) + HEAD), (18, 19, 30))
    for k, ((title, _), im) in enumerate(zip(row, images)):
        ImageDraw.Draw(strip).text((k * w + 20, 10), title, font=FONT, fill="white")
        strip.paste(im, (k * w, HEAD))
    strips.append(strip)
sheet = Image.new("RGB", (W, sum(s.height for s in strips)))
y = 0
for s in strips:
    sheet.paste(s, (0, y)); y += s.height
sheet.save(ROOT / "work/cap/accueil-nouveau.jpg", quality=88)
print(sheet.size)
