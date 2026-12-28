"""Objets vus de côté (une seule image) -> GLB : silhouette en relief arrondi, même image sur les deux faces. Canon vers +Z, poignée à l'origine.
python weapon_build.py nom... ; réglages : tools/weapons.json (size = longueur en m, depth = épaisseur/longueur, grip = [x,y] en fraction de la boîte, rot = redressement en degrés, flip = canon à droite dans l'image)"""
import sys, os, json, numpy as np, cv2
from scipy import ndimage as nd
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake, enemy_views as ev, object_build as ob
ROOT = ob.ROOT
def build(name, c):
    W = f'{ROOT}/work/obj/{name}'; os.makedirs(W, exist_ok=True)
    if os.path.exists(f'{W}/{name}.glb'): os.remove(f'{W}/{name}.glb')
    q = cv2.imdecode(np.fromfile(f'{ROOT}/work/matte/{c.get("src", name)}.png', 'u1'), cv2.IMREAD_UNCHANGED); h, w = q.shape[:2]
    for a, b, a1, b1 in c.get('erase', []): q[int(b*h):int(b1*h), int(a*w):int(a1*w), 3] = 0   # reste de câble
    if c.get('rot'): R = cv2.getRotationMatrix2D((w/2, h/2), c['rot'], 1); s = int(np.hypot(w, h)); R[:, 2] += [(s-w)/2, (s-h)/2]; q = cv2.warpAffine(q, R, (s, s), flags=cv2.INTER_CUBIC)
    if c.get('flip'): q = q[:, ::-1]
    m = q[..., 3] > 110; k = c.get('cut', 0)
    if k:                                    # câbles posés sur l'établi : plus fins que l'objet
        e = lambda r: cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (r, r)); m &= cv2.dilate(cv2.morphologyEx(m.astype('u1'), cv2.MORPH_OPEN, e(k)), e(int(k*1.3))) > 0
    l, n = nd.label(m); m = l == 1+np.argmax(nd.sum(m, l, range(1, n+1))); ys, xs = np.nonzero(m); p = 12; x0, x1, y0, y1 = xs.min(), xs.max()+1, ys.min(), ys.max()+1
    q = np.pad(q, ((p, p), (p, p), (0, 0)))[y0:y1+2*p, x0:x1+2*p]; m = np.pad(m, p)[y0:y1+2*p, x0:x1+2*p]; rgb = q[..., 2::-1].astype('f4'); f = rgb.copy(); f[~m] = 90; d = ev.depth(f.astype('u1'))
    w, h = x1-x0, y1-y0; k = c['size']/w; vx = c['size']/c.get('res', 190); H, D = h*k, c['size']*c['depth']; pad = 4*vx
    X = np.arange(-c['size']/2-pad, c['size']/2+pad, vx); Y = np.arange(-H/2-pad, H/2+pad, vx); T = np.arange(-D*.8-pad, D*.8+pad, vx); A, B = np.meshgrid(X, Y)
    px = lambda a, b: (p+w/2+a/k, p+h/2-b/k); S = lambda im: cv2.remap(im.astype('f4'), *[z.astype('f4') for z in px(A, B)], cv2.INTER_LINEAR)
    M = S(cv2.GaussianBlur(m.astype('f4'), (0, 0), max(.6, vx/k*.5))) > .5; dt = nd.distance_transform_edt(M)*vx; R = c.get('edge', .5)*D/2
    half = D/2-R+R*np.sqrt(1-(1-np.clip(dt/max(R, 1e-6), 0, 1))**2); half = np.minimum(half, dt*c.get('slope', 1.1)+vx*.9)
    g = m.astype('f4'); sg = min(w, h)*.12; lo = nd.gaussian_filter(np.where(m, d, 0), sg)/np.maximum(nd.gaussian_filter(g, sg), 1e-3); rel = np.where(m, d-lo, 0); rel = rel/(np.percentile(np.abs(rel[m]), 97)+1e-6)
    half = np.maximum(half+np.clip(S(rel), -1, 1)*c.get('relief', .16)*D*np.clip(dt/(3*vx), 0, 1), vx*.8); vol = np.where(M[..., None], np.clip((half[..., None]-np.abs(T))/vx, -3, 3), -3.); vol[~M] = -3
    # axes de l'objet : image x -> gauche = canon ; construit en (x=longueur, y, z=épaisseur) puis tourné : canon (-x) -> +Z
    gx, gy = c.get('grip', [.5, .5]); G0 = np.array([(gx-.5)*c['size'], (.5-gy)*H, 0]); tex = bake.bleed(rgb, m & (q[..., 3] > 235), 2)
    def turn(v): u = v-G0 if v.ndim == 2 else v; return np.stack([u[..., 2], u[..., 1], -u[..., 0]], -1)
    def texfn(P, N, v, f):
        a, b = px(P[..., 0]*.992, P[..., 1]*.992); return bake.sample(tex, a, b)
    sv = ob.save
    ob.save = lambda nm, W_, v, n, f, uv, c_: sv(nm, W_, turn(v), np.stack([n[:, 2], n[:, 1], -n[:, 0]], -1), f, uv, c_)
    try: ob.finish(name, W, vol, (X, Y, T), texfn, c, c.get('tris', 6000), c.get('tex', 1024))
    finally: ob.save = sv
if __name__ == '__main__':
    C = json.load(open(f'{ROOT}/weapons.json', encoding='utf-8'))
    for n in (sys.argv[1:] or C):
        try: build(n, C[n])
        except Exception as e: import traceback; print('ECHEC', n, traceback.format_exc()[-400:])
