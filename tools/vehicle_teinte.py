"""python vehicle_teinte.py modele.glb sortie.glb materiau gain ajout : éclaircit la couleur de base d'un matériau déjà cuit (en linéaire : couleur*gain+ajout), sans repasser par Blender."""
import sys, io, json, struct, numpy as np; from PIL import Image
f, o, nom, g, a = sys.argv[1:6]; g, a = float(g), float(a); b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n]); B = b[28+n:]
m = next(m for m in j['materials'] if m['name'] == nom); t = j['images'][j['textures'][m['pbrMetallicRoughness']['baseColorTexture']['index']]['source']]; cible = t['bufferView']
lit = lambda v: B[v.get('byteOffset', 0):v.get('byteOffset', 0)+v['byteLength']]
im = Image.open(io.BytesIO(lit(j['bufferViews'][cible]))); fmt = im.format; x = np.asarray(im.convert('RGB'), np.float32)/255
l = np.where(x > .04045, ((x+.055)/1.055)**2.4, x/12.92)*g+a; y = np.clip(np.where(l > .0031308, 1.055*np.maximum(l, 1e-6)**(1/2.4)-.055, l*12.92), 0, 1); r = Image.fromarray((y*255+.5).astype(np.uint8)); q = io.BytesIO()
r.save(q, fmt, **({'quality': 93} if fmt == 'JPEG' else {})); D = bytearray()
for i, v in enumerate(j['bufferViews']):
    d = q.getvalue() if i == cible else lit(v); D += b'\0'*(-len(D) % 4); v['byteOffset'] = len(D); v['byteLength'] = len(d); D += d
D += b'\0'*(-len(D) % 4); j['buffers'][0]['byteLength'] = len(D); h = json.dumps(j, separators=(',', ':')).encode(); h += b' '*(-len(h) % 4)
open(o, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28+len(h)+len(D))+struct.pack('<II', len(h), 0x4E4F534A)+h+struct.pack('<II', len(D), 0x004E4942)+bytes(D)); print(nom, fmt, im.size, 'moyenne', x.mean().round(3), '->', y.mean().round(3))
