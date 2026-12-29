"""Fonds de l'accueil, un par carte → Assets/_Game/Art/UI/LobbyBackdrops/Resources/LobbyBackdrops.

Refaire les photos dans les vraies cartes (scènes jamais sauvegardées), puis les installer :
    bash tools/unity.sh run Game.Runtime.Editor.LobbyBackdropPhoto.Shoot -photoWidth 3840 -photoOnly orion-2,urban-0 -photoOut tools/work/futur/hub/fonds/4k
    tools/.venv/Scripts/python tools/lobby_backdrops.py
Pour une autre image : remplacer tools/work/futur/hub/fonds/fond-orion.png ou fond-urban.png, puis ajouter --sans-4k.
Place du socle et lumière du personnage : Assets/_Game/Data/Config/LobbyBackdrops.asset.
"""
import shutil
import sys
import uuid
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent
UI = ROOT.parent / "Assets/_Game/Art/UI"
OUT = UI / "LobbyBackdrops/Resources/LobbyBackdrops"
PHOTOS = ROOT / "work/futur/hub/fonds"
SIZE = (1920, 1080)
CHOSEN = {"orion": "orion-2", "urban": "urban-0"}


def meta(path):
    """Mêmes réglages d'import que background.png, en texture simple."""
    target = path.with_name(path.name + ".meta")
    if target.exists():
        return
    text = (UI / "background.png.meta").read_text(encoding="utf8")
    text = text.replace("2067f48bd1f91fb4c9c347e4b7572785", uuid.uuid4().hex)
    text = text.replace("textureType: 8", "textureType: 0").replace("spriteMode: 2", "spriteMode: 0").replace("alphaIsTransparency: 1", "alphaIsTransparency: 0")
    target.write_text(text, encoding="utf8", newline="\n")


OUT.mkdir(parents=True, exist_ok=True)
shutil.copyfile(UI / "background.png", OUT / "utopia.png")
meta(OUT / "utopia.png")
for name, shot in CHOSEN.items():
    photo, final = PHOTOS / "4k" / f"{shot}.png", PHOTOS / f"fond-{name}.png"
    if "--sans-4k" not in sys.argv:
        Image.open(photo).convert("RGB").resize(SIZE, Image.LANCZOS).save(final)
    shutil.copyfile(final, OUT / f"{name}.png")
    meta(OUT / f"{name}.png")
    print(name, Image.open(final).size)
