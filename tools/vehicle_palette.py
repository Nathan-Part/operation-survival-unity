"""python vehicle_palette.py modele.glb sortie.glb couleur=r,g,b/r,g,b … : règle les lampes (coeur/bord, en linéaire) dans un GLB déjà cuit, sans repasser par Blender."""
import sys, io, re, json, struct, os; from PIL import Image
f, o = sys.argv[1:3]; b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n]); B = bytearray(b[28+n:])
src = open(os.environ['SCRIPT'], encoding='utf-8').read(); i = src.index('lampes('); fact = float(re.match(r'lampes\(([\d.]+)', src[i:]).group(1)); names = re.findall(r"'([^']+)': \(\(", src[i:src.index('})', i)])
m = next(m for m in j['materials'] if m['name'] == 'Signal'); t = j['textures'][m['emissiveTexture']['index']]['source']; v = j['bufferViews'][j['images'][t]['bufferView']]; im = Image.open(io.BytesIO(bytes(B[v.get('byteOffset', 0):v.get('byteOffset', 0)+v['byteLength']]))).convert('RGB'); W, H = im.size; assert W == 16*len(names), (W, names)
enc = lambda v: 1.055*v**(1/2.4)-.055 if v > .0031 else v*12.92; px = im.load(); fact = m['emissiveFactor'][0]
for a in sys.argv[3:]:
    k, c = a.split('='); C, E = [[float(x) for x in q.split(',')] for q in c.split('/')]; x0 = names.index(k)*16
    for y in range(H):
        s = abs((y+.5)/H-.5)*2; s = max(0, min(1, (s-.18)/.72)); s = s*s*(3-2*s)
        for x in range(x0, x0+16): px[x, y] = tuple(round(255*enc(min(1, max(0, (u*(1-s)+w*s)/fact)))) for u, w in zip(C, E))
q = io.BytesIO(); im.save(q, 'PNG'); q = q.getvalue(); B += b'\0'*(-len(B) % 4); j['bufferViews'].append({'buffer': 0, 'byteOffset': len(B), 'byteLength': len(q)}); j['images'][t].update(bufferView=len(j['bufferViews'])-1, mimeType='image/png'); B += q; B += b'\0'*(-len(B) % 4); j['buffers'][0]['byteLength'] = len(B)
h = json.dumps(j, separators=(',', ':')).encode(); h += b' '*(-len(h) % 4); open(o, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28+len(h)+len(B))+struct.pack('<II', len(h), 0x4E4F534A)+h+struct.pack('<II', len(B), 0x004E4942)+bytes(B)); print('palette', o, names)
