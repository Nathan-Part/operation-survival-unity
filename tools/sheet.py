"""python sheet.py sortie.jpg colonnes largeur image... : planche contact."""
import sys, os
from PIL import Image, ImageDraw
out, n, w = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]); ims = []
for f in sys.argv[4:]:
    try: a = Image.open(f).convert('RGB')
    except Exception as e: print('illisible', f, e); continue
    a = a.resize((w, round(a.height*w/a.width))); ImageDraw.Draw(a).text((4, 2), os.path.basename(f)+f' {a.size}', fill=(255, 0, 0)); ims.append(a)
h = max(a.height for a in ims); W = Image.new('RGB', (n*w, h*((len(ims)+n-1)//n)))
for i, a in enumerate(ims): W.paste(a, (i % n*w, i//n*h))
W.save(out, quality=88)
