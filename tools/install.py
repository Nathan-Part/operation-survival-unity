"""Copie les modèles validés de tools/work/obj vers Assets et écrit les icônes détourées (face avant, 256 px) des boosts et consommables."""
import json, os, shutil, numpy as np
from PIL import Image
A='Assets/_Game/Art/'; O='tools/work/obj/'; w=list(json.load(open('tools/weapons.json')))+['raptor-x5', 'hornet-pdw', 'storm-9', 'phantom-l115', 'specter-p', 'thunderer-lmg', 'lame-franche', 'cyclone-mk3', 'breacher-mk2', 'jackal-45', 'devastator-870', 'eclipse-sr'];   # les 12 derniers : model_weapons.sh
m={**json.load(open('tools/masks.json')),**json.load(open('tools/masks3.json'))}; o=json.load(open('tools/objects.json'))
os.makedirs(A+'UI/Objects',exist_ok=True); n=0
for k,d in [(k,'Weapons/') for k in w]+[(k,'Accessories/') for k in list(m)+list(o)]:
    s=f'{O}{k}/{k}.glb'
    if not os.path.exists(s): print('absent',k); continue
    assert os.path.getsize(s)<2e6,k; shutil.copyfile(s,A+d+k+'.glb'); n+=1
for k,c in o.items():
    if '/boost/' not in c['src'] and '/grenade/' not in c['src']: continue
    x=np.asarray(Image.open(f'{O}{k}/mask.png').convert('RGB')).astype(int); a=~((x[...,0]>250)&(x[...,1]<5)&(x[...,2]>250)); half=x.shape[1]//2
    import scipy.ndimage as nd
    l,q=nd.label(a&(x.sum(-1)>0)); cols=np.nonzero((a&(x.sum(-1)>0)).any(0))[0]; gap=np.nonzero(np.diff(cols)>15)[0]
    fw=json.load(open(f'{O}{k}/front.json')) if os.path.exists(f'{O}{k}/front.json') else None
    x0,y0,x1,y1=fw; im=np.dstack([x[y0:y1,x0:x1],a[y0:y1,x0:x1]*255]).astype('u1'); p=Image.fromarray(im); s=max(p.size); q=Image.new('RGBA',(s,s)); q.paste(p,((s-p.width)//2,(s-p.height)//2)); q.resize((256,256),Image.LANCZOS).save(f'{A}UI/Objects/{k}.png')
print(n,'modeles', len(os.listdir(A+'UI/Objects')),'icones')
