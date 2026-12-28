"""Masque / casque vu de trois-quarts (une image) -> GLB symétrique. python mask_build.py nom... ; réglages : tools/masks.json
yaw = angle de la vue (degrés, + = le nez pointe vers la droite de l'image) ; side = moitié du visage la plus visible dans l'image (-1 gauche, +1 droite)."""
import sys, os, json, numpy as np, cv2
from scipy import ndimage as nd
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake, enemy_views as ev, object_build as ob
ROOT = ob.ROOT
def build(name, c):
    W = f'{ROOT}/work/obj/{name}'; os.makedirs(W, exist_ok=True)
    if os.path.exists(f'{W}/{name}.glb'): os.remove(f'{W}/{name}.glb')
    q = cv2.imdecode(np.fromfile(f'{ROOT}/work/matte/{c.get("src", name)}.png', 'u1'), cv2.IMREAD_UNCHANGED); q = np.pad(q, ((20, 20), (20, 20), (0, 0))); m = q[..., 3] > 120; l, n = nd.label(m); m = l == 1+np.argmax(nd.sum(m, l, range(1, n+1)))
    ys, xs = np.nonzero(m); p = 14; y0, y1, x0, x1 = ys.min()-p, ys.max()+p, xs.min()-p, xs.max()+p; q, m = q[y0:y1, x0:x1], m[y0:y1, x0:x1]; rgb = q[..., 2::-1].astype('f4'); h, w = m.shape
    full = m.copy()
    for a, b, a1, b1 in c.get('erase', []): m[int(b*h):int(b1*h), int(a*w):int(a1*w)] = False   # partie recréée par symétrie
    f = rgb.copy(); f[~m] = 110; d = ev.depth(f.astype('u1')); a, b = np.percentile(d[m], [3, 97]); d = np.clip((d-a)/(b-a), 0, 1.05)
    k = c['size']/(h-2*p); cx = c.get('cx', .5)*w; vx = c['size']/150; yaw = np.radians(c['yaw']); sd = c['side']; cs, sn = np.cos(yaw), np.sin(yaw)
    Hx, Hy, Hz = c['half']; e = 5*vx; X = np.arange(-Hx-.05-e, Hx+.05+e, vx); Y = np.arange(-c['size']/2-e, c['size']/2+e, vx); Z = np.arange(-Hz-e, c['front']+.05+e, vx)
    # repère de l'objet : nez vers +Z ; repère de vue : u = droite de l'image, t = vers la caméra
    def view(x, z): return x*cs+z*sn, -x*sn+z*cs
    px = lambda u, y: (cx+u/k, h/2-y/k); S = lambda im, u, y: cv2.remap(im.astype('f4'), *[np.ascontiguousarray(t, 'f4') for t in px(u, y)], cv2.INTER_LINEAR)
    dist2 = (nd.distance_transform_edt(full)-nd.distance_transform_edt(~full))*k
    dist = (nd.distance_transform_edt(m)-nd.distance_transform_edt(~m))*k; surf = cv2.GaussianBlur(bake.bleed(np.repeat(d[..., None], 3, 2).astype('f4'), m, 3)[..., 0], (0, 0), 2)*c['relief']+c['front']-c['relief']
    vol = np.empty((len(Y), len(X), len(Z)), 'f4')
    for i, y in enumerate(Y):
        A, B = np.meshgrid(np.abs(X)*sd, Z, indexing='ij'); u, t = view(A, B); yy = np.full_like(u, y)
        u2, t2 = view(-A, B)                    # silhouette de l'autre moitié : la tête doit tenir dans les deux
        s = np.minimum(S(dist, u, yy), S(surf, u, yy)-t); s = np.minimum(s, S(dist2, u2, yy)+c.get('slack', .02))
        top = c.get('top', 9)                   # au-dessus : antennes, fines ; en dessous : calotte arrondie
        r = np.sqrt((A/Hx)**2+(np.clip((y-c.get('cy', 0))/Hy, -1.5, 1.5))**2+(np.minimum(B-c.get('cz', .02), 0)/Hz)**2); ell = (1-r)*min(Hx, Hz)+np.where(B > c.get('cz', .02), .03+(B-c.get('cz', .02))*1.5, 0)
        ant = t-(S(surf, u, yy)-c.get('thick', .05)); s = np.minimum(s, np.maximum(ell, np.minimum(ant, y-top)) if top < 9 else ell); vol[i] = np.clip(s/vx, -3, 3)
    tex = bake.bleed(rgb, m & (q[..., 3] > 240), 2); back = np.array(c.get('back', [40, 40, 42]), 'f4')
    def texfn(P, N, v, f):
        x = np.abs(P[..., 0])*sd; nx = np.where(P[..., 0]*sd >= 0, N[..., 0], -N[..., 0]); u, _ = view(x, P[..., 2]); _, nt = view(nx, N[..., 2]); a, b = px(u, P[..., 1]); C = bake.sample(tex, a, b)
        wt = np.clip((nt+.12)/.35, 0, 1)[..., None]; q0 = c.get('patch', [0, .06]); noise = bake.sample(tex, *px(q0[0]+(np.abs(P[..., 0])*.35+P[..., 2]*.2)*sd, q0[1]+P[..., 1]*.3)); return C*wt+(noise*.45+back*.55)*(1-wt)
    ob.finish(name, W, vol, (X, Y, Z), texfn, c, c.get('tris', 7000), 1024)
if __name__ == '__main__':
    C = json.load(open(f'{ROOT}/masks.json', encoding='utf-8'))
    for n in (sys.argv[1:] or C):
        try: build(n, C[n])
        except Exception: import traceback; print('ECHEC', n, traceback.format_exc()[-500:])
