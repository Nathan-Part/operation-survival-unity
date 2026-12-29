"""python vehicle_ombre.py modele.glb sortie.glb demi_longueur demi_largeur rayon x,y [x,y…] : ajoute un nœud « Shadow », ombre de contact douce posée au sol (caisse floue + appuis). x vers l'avant, y à gauche."""
import sys, io, json, struct, numpy as np; from PIL import Image
f, o, L, W, r = sys.argv[1], sys.argv[2], *map(float, sys.argv[3:6]); pts = [tuple(map(float, a.split(','))) for a in sys.argv[6:]]
b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n]); D = bytearray(b[28+n:]); assert not any(q.get('name') == 'Shadow' for q in j['nodes'])
M = .7; X, Y = L+M, W+M; w, h = 256, 128; x = ((np.arange(w)+.5)/w*2-1)*X; y = ((np.arange(h)+.5)/h*2-1)*Y; y, x = np.meshgrid(y, x, indexing='ij')
s = lambda t: np.clip(t, 0, 1)**2*(3-2*np.clip(t, 0, 1)); d = np.hypot(np.maximum(abs(x)-L+.5, 0), np.maximum(abs(y)-W+.5, 0)); a = .62*s(1-d/1.05)
for px, py in pts: a = 1-(1-a)*(1-.80*s(1-np.hypot((x-px)/r, (y-py)/(r*.72))))
edge = s((X-abs(x))/.15)*s((Y-abs(y))/.15); a = a*edge; im = np.zeros((h, w, 4), np.uint8); im[..., 3] = (a*255+.5).astype(np.uint8); q = io.BytesIO(); Image.fromarray(im).save(q, 'PNG')
def view(d, **k): D.extend(b'\0'*(-len(D) % 4)); j['bufferViews'].append({'buffer': 0, 'byteOffset': len(D), 'byteLength': len(d), **k}); D.extend(d); return len(j['bufferViews'])-1
def acc(v, c, t, **k): j['accessors'].append({'bufferView': view(v.tobytes(), target=34963 if t == 'SCALAR' else 34962), 'componentType': c, 'count': len(v), 'type': t, **k}); return len(j['accessors'])-1
P = np.array([(sy*Y, .040, sx*X) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))], np.float32); U = np.array([((sx+1)/2, (sy+1)/2) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))], np.float32); N = np.tile(np.array([0, 1, 0], np.float32), (4, 1)); I = np.array([0, 1, 2, 0, 2, 3], np.uint16)
if np.cross(P[1]-P[0], P[2]-P[0])[1] < 0: I = I.reshape(2, 3)[:, ::-1].ravel()
p = {'attributes': {'POSITION': acc(P, 5126, 'VEC3', min=P.min(0).tolist(), max=P.max(0).tolist()), 'NORMAL': acc(N, 5126, 'VEC3'), 'TEXCOORD_0': acc(U, 5126, 'VEC2')}, 'indices': acc(I.copy(), 5123, 'SCALAR')}
j['images'].append({'bufferView': view(q.getvalue()), 'mimeType': 'image/png', 'name': 'Ombre'}); j['textures'].append({'source': len(j['images'])-1})
j['materials'].append({'name': 'Ombre', 'alphaMode': 'BLEND', 'extensions': {'KHR_materials_unlit': {}}, 'pbrMetallicRoughness': {'baseColorTexture': {'index': len(j['textures'])-1}, 'metallicFactor': 0, 'roughnessFactor': 1}}); e = j.setdefault('extensionsUsed', []); 'KHR_materials_unlit' in e or e.append('KHR_materials_unlit')
p['material'] = len(j['materials'])-1; j['meshes'].append({'name': 'Shadow', 'primitives': [p]}); j['nodes'].append({'name': 'Shadow', 'mesh': len(j['meshes'])-1}); j['scenes'][j.get('scene', 0)]['nodes'].append(len(j['nodes'])-1)
D.extend(b'\0'*(-len(D) % 4)); j['buffers'][0]['byteLength'] = len(D); t = json.dumps(j, separators=(',', ':')).encode(); t += b' '*(-len(t) % 4)
open(o, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28+len(t)+len(D))+struct.pack('<II', len(t), 0x4E4F534A)+t+struct.pack('<II', len(D), 0x004E4942)+bytes(D)); print('ombre', o)
