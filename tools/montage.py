"""python montage.py : réunit tools/work/s0..5.png en t0.jpg et t1.jpg"""
import os
from PIL import Image
W0='tools/work/'; a=[Image.open(f'{W0}s{i}.png').convert('RGB') if os.path.exists(f'{W0}s{i}.png') else None for i in range(6)]
for k in (0,1):
    b=[x for x in a[k*3:k*3+3] if x]
    if not b: continue
    W=Image.new('RGB',(sum(x.width for x in b)+40,max(x.height for x in b)),'white'); X=0
    for x in b: W.paste(x,(X,0)); X+=x.width+20
    W.thumbnail((2000,1400)); W.save(f'{W0}t{k}.jpg',quality=90)
