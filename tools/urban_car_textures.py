"""Textures des voitures garées d'Urban : 4 teintes de carrosserie, plaque vierge. D'après « Dirty car », 3D Error 404, CC BY 4.0 (modifié).
python tools/urban_car_textures.py dossier_textures_extraites dossier_sortie"""
import sys, numpy as np
from PIL import Image, ImageFilter
S, O = sys.argv[1:]; L = lambda k: np.asarray(Image.open(f'{S}/{k}.png').convert('RGB'), np.float32)/255
def step(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def save(A, n, size=None, q=90):
    im = Image.fromarray((np.clip(A, 0, 1)*255+.5).astype(np.uint8)); im = im.resize(size, Image.LANCZOS) if size else im; im.save(f'{O}/{n}.jpg', quality=q, subsampling=0)
base, nor, mr = L(1).copy(), L(0).copy(), np.asarray(Image.open(f'{S}/2.png').convert('RGB').resize((2048, 2048), Image.BILINEAR), np.float32)/255
# plaque : lettres effacées, liseré gardé
y0, y1, x0, x1 = 888, 1238, 1880, 1950; base[y0:y1, x0:x1] = np.array([.60, .60, .57])*(1+.04*np.random.default_rng(3).standard_normal((y1-y0, x1-x0, 1))); nor[y0:y1, x0:x1] = (.5, .5, 1)
# peinture = zone mate de la carrosserie, claire et sans couleur : rouille, boue, phares, joints et chromes restent d'origine
hi, lo = base.max(-1), base.min(-1); sat = (hi-lo)/np.maximum(hi, .01); w = step(.16, .06, np.abs(mr-np.array([1, .55, .45])).max(-1))*step(.20, .42, hi)*step(.30, .12, sat); w[850:1250, 1860:1965] = 0
w = np.asarray(Image.fromarray((w*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.7)), np.float32)[..., None]/255
for n, c in dict(blanc=None, gris=(.335, .345, .355), bleu=(.105, .155, .245), rouge=(.40, .135, .115)).items():
    save(base if c is None else base*(1-w)+base.mean(-1, keepdims=True)/.61*np.array(c)*w, f'car-body-{n}', q=88)
save(nor, 'car-body_n'); save(mr, 'car-body_r', (512, 512)); save(L(3), 'car-glass', (512, 512)); save(L(4), 'car-glass_r', (256, 256)); save(L(6), 'car-wheels'); save(L(5), 'car-wheels_n')
