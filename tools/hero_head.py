"""Tête seule d'un héros (pour porter un costume, qui remplace tout le corps) -> GLB statique, même convention que les masques :
origine au centre de la tête, visage vers +Z, tête de 0,25 m (voir HeadAccessory.ComputeFit). python hero_head.py source.glb sortie.glb [texture px]"""
import sys, io, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import glb
from PIL import Image
src, out, px = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 1024
j, B = glb.read(src); sk = j['skins'][0]; names = [j['nodes'][q]['name'] for q in sk['joints']]; ibm = glb.acc(j, B, sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
J = {n: np.linalg.inv(m)[:3, 3] for n, m in zip(names, ibm)}; a, t, f = J['Head'], J['head_end'], J['headfront']
skull, depth = t[1]-a[1], f[2]-a[2]; scale = .5*(skull*1.27+depth*1.9)/.25; center = np.array([a[0], a[1]+skull*.34, a[2]+depth*.12])
w = glb.Writer(); prims = []; ids = [names.index('Head')]; neck = names.index('neck')
for p in j['meshes'][0]['primitives']:
    A = p['attributes']; v, n, uv, jo, we = [glb.acc(j, B, A[k]) for k in ('POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0')]; we = we.astype(float); we /= we.sum(1, keepdims=True)
    F = glb.acc(j, B, p['indices']).reshape(-1, 3).astype(int); h = (we*np.isin(jo, ids)).sum(1); k = h+(we*(jo == neck)).sum(1)
    keep = (k > .3) & (v[:, 1] > J['neck'][1]-.3*skull) & ((h > .5) | ((abs(v[:, 0]-a[0]) < .085*scale) & (v[:, 2] > J['neck'][2]-.13*scale))); F = F[keep[F].all(1)]; u, inv = np.unique(F, return_inverse=True); print(src, len(F), 'tris', np.round(scale, 3))
    at = {'POSITION': w.add(((v[u]-center)/scale).astype('f4'), 'VEC3', 34962, True), 'NORMAL': w.add(n[u].astype('f4'), 'VEC3', 34962), 'TEXCOORD_0': w.add(uv[u].astype('f4'), 'VEC2', 34962)}
    prims.append({'attributes': at, 'indices': w.add(inv.reshape(-1, 1).astype('u2' if len(u) < 65535 else 'u4'), 'SCALAR', 34963), 'material': p.get('material', 0)})
used = []
for i in j['images']:
    im = Image.open(io.BytesIO(glb.view(j, B, i['bufferView']))).convert('RGB').resize((px, px), Image.LANCZOS); b = io.BytesIO(); im.save(b, 'JPEG', quality=88); used.append({'mimeType': 'image/jpeg', 'bufferView': w.raw(b.getvalue())})
[m.update(doubleSided=True) for m in j['materials']]
w.j.update(images=used, samplers=j.get('samplers', [{}]), textures=j['textures'], materials=j['materials'], meshes=[{'name': 'head', 'primitives': prims}], nodes=[{'name': 'head', 'mesh': 0}], scenes=[{'nodes': [0]}], scene=0)
w.save(out); print(out, os.path.getsize(out)//1024, 'Ko')
