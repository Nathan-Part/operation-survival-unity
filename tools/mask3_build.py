"""Casque vu de face, de profil (nez à gauche) et de dos -> GLB. python mask3_build.py nom... ; réglages : tools/masks3.json (pixels de la planche).
Volume = coque en super-ellipse tirée des silhouettes, plus des pièces rapportées (barres = antennes, disques = filtres, boîtes)."""
import sys, os, json, numpy as np, cv2
from scipy import ndimage as nd
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake, object_build as ob
ROOT = ob.ROOT
def build(name, c):
    W = f'{ROOT}/work/obj/{name}'; os.makedirs(W, exist_ok=True)
    if os.path.exists(f'{W}/{name}.glb'): os.remove(f'{W}/{name}.glb')
    q = cv2.imdecode(np.fromfile(f'{ROOT}/work/matte/{c["src"]}.png', 'u1'), cv2.IMREAD_UNCHANGED); m = q[..., 3] > 120; rgb = q[..., 2::-1].astype('f4')
    y0, y1 = c['rows']; k = c['size']/(y1-y0); cx, cz, cb, cy = c['cx'], c['cz'], c['cb'], c['cy']; vx = .0026
    n, lb, st, _ = cv2.connectedComponentsWithStats(m.astype('u1')); part = lambda x: lb == lb[cy, x]
    F, S, B = part(int(cx)), part(int(cz)), part(int(cb))
    X, Z, Y = np.arange(-.19, .19, vx), np.arange(-.22, .22, vx), np.arange((cy-y1)*k-.01, (cy-c['top'])*k+.01, vx)
    gx, gz = np.meshgrid(X, Z, indexing='ij'); wid = np.array(c['width'], float); vol = np.full((len(Y), len(X), len(Z)), -3., 'f4'); R = []
    rows = np.arange(y0, y1+1); hw = np.minimum([max(1, np.ptp(np.nonzero(F[r])[0])/2 if F[r].any() else 1) for r in rows], np.interp(rows, wid[:, 0], wid[:, 1]))
    zr = np.array([(np.nonzero(S[r])[0][[0, -1]]) for r in rows], float); lim = np.array(c['back'], float); zr[:, 1] = np.minimum(zr[:, 1], np.interp(rows, lim[:, 0], lim[:, 1]))
    hw, za, zb = [nd.gaussian_filter1d(v, 3, mode='nearest') for v in (hw, zr[:, 0], zr[:, 1])]; p = c.get('power', 2.5)
    for i, y in enumerate(Y):
        r = cy-y/k; v = np.full(gx.shape, -3.)
        if y0 <= r <= y1:
            h, a, b = [np.interp(r, rows, t) for t in (hw, za, zb)]; zf, zk = (cz-a)*k, (cz-b)*k; zm, hz, hx = (zf+zk)/2, (zf-zk)/2, h*k
            v = np.maximum(v, (1-(np.abs(gx/hx)**p+np.abs((gz-zm)/hz)**p)**(1/p))*min(hx, hz)/vx); v = np.minimum(v, min(r-y0, y1-r)*k/vx+.5)
        for t in c['bars']:                     # axe vu de face (px, à gauche de l'image) et de profil, demi-largeurs
            (ax, ay), (bx, by) = t['front']; (sx, sy), (tx, ty) = t['side']; u = (r-ay)/(by-ay); w = (r-sy)/(ty-sy); nx = np.hypot(bx-ax, by-ay)/abs(by-ay); nz = np.hypot(tx-sx, ty-sy)/abs(ty-sy)
            d = np.minimum((t['half'][0]*nx-np.abs(np.abs(gx)/k-(cx-(ax+u*(bx-ax)))))/nx, (t['half'][1]*nz-np.abs((cz-(sx+w*(tx-sx)))-gz/k))/nz); d = np.minimum(d, min(r-ay, by-r)); v = np.maximum(v, d*k/vx)
        for t in c['discs']: d = np.minimum(t['r']-np.hypot(cz-gz/k-t['z'], r-t['y']), np.minimum(np.abs(gx)/k-t['x'][0], t['x'][1]-np.abs(gx)/k)); v = np.maximum(v, d*k/vx)
        for t in c['boxes']: d = np.minimum(np.minimum(cz-gz/k-t['z'][0], t['z'][1]-(cz-gz/k)), np.minimum(np.minimum(np.abs(gx)/k-t['x'][0], t['x'][1]-np.abs(gx)/k), min(r-t['y'][0], t['y'][1]-r))); v = np.maximum(v, d*k/vx)
        vol[i] = np.clip(v, -3, 3)
    tf, ts, tb = [bake.bleed(rgb, w & (q[..., 3] > 240), 2) for w in (F, S, B)]
    def texfn(P, N, v, f):
        x, y, z = P[..., 0], P[..., 1], P[..., 2]; r = cy-y/k; e = 4; a, b, s = np.clip(N[..., 2], 0, 1)**e*1.2, np.clip(-N[..., 2], 0, 1)**e, np.abs(N[..., 0])**e; t = np.abs(N[..., 1])**e*.3
        return (bake.sample(tf, cx+x/k, r)*(a+t*(z > 0))[..., None]+bake.sample(tb, cb-x/k, r)*(b+t*(z <= 0))[..., None]+bake.sample(ts, cz-z/k, r)*s[..., None])/np.maximum(a+b+s+t, 1e-6)[..., None]
    ob.finish(name, W, vol, (X, Y, Z), texfn, c, c.get('tris', 8000), 1024)
if __name__ == '__main__':
    C = json.load(open(f'{ROOT}/masks3.json', encoding='utf-8'))
    for n in (sys.argv[1:] or C): build(n, C[n])
