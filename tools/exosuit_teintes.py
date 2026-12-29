"""Variantes de couleur de l'EXOSUIT : facteur baseColorFactor (linéaire) sur le seul matériau Exo_Blindage.
python tools/exosuit_teintes.py dossier : écrit exosuit-teintes.json et une copie .glb par teinte dans dossier."""
import sys,json,struct
W='tools/work/vehicules/'; T={'vert':[.20,.36,.13,1],'rouge':[.55,.045,.035,1],'bleu':[.06,.19,.55,1]}
json.dump({'materiau':'Exo_Blindage','propriete':'baseColorFactor','espace':'lineaire','teintes':T},open(W+'exosuit-teintes.json','w'),indent=1)
d=open(W+'exosuit-mk2.glb','rb').read(); n=struct.unpack('<I',d[12:16])[0]
for k,c in T.items():
    j=json.loads(d[20:20+n]); m=next(m for m in j['materials'] if m['name']=='Exo_Blindage'); m['pbrMetallicRoughness']['baseColorFactor']=c
    s=json.dumps(j,separators=(',',':')).encode(); s+=b' '*(-len(s)%4); r=d[20+n:]
    open(f'{sys.argv[1]}/exo-{k}.glb','wb').write(struct.pack('<4sII',b'glTF',2,20+len(s)+len(r))+struct.pack('<I4s',len(s),b'JSON')+s+r)
