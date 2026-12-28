"""python shrink_glb.py source.glb sortie.glb [taille] : réduit seulement les textures d'un GLB (maillage, squelette et clips intacts)."""
import sys, json, struct, numpy as np, cv2
sys.path.insert(0, __file__.rsplit('\\', 1)[0].rsplit('/', 1)[0])
import glb
src, out = sys.argv[1:3]; size = int(sys.argv[3]) if len(sys.argv) > 3 else 1024
j, B = glb.read(src); imgs = {i['bufferView']: i for i in j.get('images', [])}; buf = bytearray()
for k, v in enumerate(j['bufferViews']):
    d = bytes(glb.view(j, B, k))
    if k in imgs:
        im = cv2.imdecode(np.frombuffer(d, 'u1'), cv2.IMREAD_COLOR); s = size/max(im.shape[:2]); print(imgs[k].get('name'), im.shape)
        if s < 1: im = cv2.resize(im, None, fx=s, fy=s, interpolation=cv2.INTER_AREA)
        d = cv2.imencode('.jpg', im, [cv2.IMWRITE_JPEG_QUALITY, 90])[1].tobytes(); imgs[k]['mimeType'] = 'image/jpeg'
    buf += b'\0'*(-len(buf) % 4); v['byteOffset'] = len(buf); v['byteLength'] = len(d); buf += d
w = glb.Writer(); w.j = j; w.b = buf; w.save(out); print(out, round(len(buf)/1e6, 2), 'Mo', json.dumps(j['materials'])[:300])
