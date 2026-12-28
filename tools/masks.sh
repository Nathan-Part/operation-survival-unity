#!/usr/bin/env bash
cd "$(dirname "$0")/.."; export PYTHONUTF8=1; O=tools/work/obj
tools/.venv/Scripts/python tools/mask_build.py squelette-soldier & tools/.venv/Scripts/python tools/mask3_build.py & wait
bash tools/glbview.sh tools/work/w.png 0 0,-40,40,90,180 $O/insect-viber/insect-viber.glb $O/squelette-soldier/squelette-soldier.glb; tools/.venv/Scripts/python -c "
from PIL import Image
x=Image.open('tools/work/w.png').convert('RGB'); x.thumbnail((1800,900)); y=[Image.open(f'tools/work/matte/{n}.png') for n in ('masque-insect3','squelette-soldier')]
W=Image.new('RGB',(2150,x.height),(200,200,200)); W.paste(x,(0,0))
for i,z in enumerate(y): z=z.crop(z.getchannel('A').point(lambda v:255*(v>120)).getbbox()); z.thumbnail((340,340)); W.paste(z.convert('RGB'),(1805,i*360+5),z.getchannel('A'))
W.save('tools/work/w.jpg',quality=90)"
