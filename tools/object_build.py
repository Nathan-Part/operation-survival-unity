"""Objets à 3 vues (face, trois-quarts, dos) -> GLB statique. python object_build.py nom [...] ; réglages : tools/objects.json"""
import sys, os, json, glob, subprocess, numpy as np, cv2
from scipy import ndimage as nd
from skimage import measure
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import glb, bake, enemy_views as ev, enemy_build as eb
ROOT = eb.ROOT; GAMES = 'C:/wamp64/www/projet/games'

def segment(im, c={}, n=3):
    """n plus grosses silhouettes, de gauche à droite (les légendes sont plus petites)."""
    h, w = im.shape[:2]; lab = cv2.cvtColor(im, cv2.COLOR_BGR2LAB).astype('f4'); yy, xx = np.mgrid[0:h, 0:w].astype('f4'); X, Y = xx/w*2-1, yy/h*2-1
    A = np.stack([Y**i*X**j for i in range(6) for j in range(4)], -1); ok = (xx < 12) | (xx > w-13) | (yy < 5) | (yy > h-6)
    for _ in range(6):
        co = np.linalg.lstsq(A[ok][::max(1, ok.sum()//20000)], lab[ok][::max(1, ok.sum()//20000)], rcond=None)[0]; d = lab-A @ co
        e = np.sqrt((d[..., 0]*.7)**2+(d[..., 1]*2)**2+(d[..., 2]*2)**2); ok = cv2.GaussianBlur(e, (0, 0), 2) < 9
    # l'ombre portée est neutre et peu contrastée : exclue sauf si texturée
    tex = cv2.GaussianBlur(np.abs(cv2.Laplacian(lab[..., 0], cv2.CV_32F)), (0, 0), 3)
    shadow = (np.hypot(d[..., 1], d[..., 2]) < 5) & (d[..., 0] > -75) & (d[..., 0] < 0) & (tex < 2.2)
    fg = ((e > c.get('thr', 14)) & ~shadow).astype('u1'); fg = cv2.morphologyEx(fg, cv2.MORPH_OPEN, np.ones((3, 3), 'u1')); fc = cv2.morphologyEx(fg, cv2.MORPH_CLOSE, np.ones((c.get('close', 9),)*2, 'u1'))
    if c.get('split'):                       # vues composées de plusieurs morceaux (paires) : bornes données en fraction de largeur
        lim = [int(q*w) for q in [0]+c['split']+[1]]
        for q in lim[1:3]: fc[:, q-2:q+2] = 0
        k, lb, st, _ = cv2.connectedComponentsWithStats(fc); lb2 = np.zeros_like(lb)
        for q in range(1, k):
            if st[q, 4] > c.get('minpart', 6000): lb2[lb == q] = 1+int(np.searchsorted(lim, st[q, 0]+st[q, 2]/2)-1)
        lb = lb2; big = [1, 2, 3]
    else: k, lb, st, _ = cv2.connectedComponentsWithStats(fc); big = sorted(np.argsort(-st[1:, 4])[:n]+1, key=lambda i: st[i, 0])
    out = []
    if c.get('matte'):                       # détourage BiRefNet (tools/matte.py), pour le blanc sur gris clair
        q = cv2.imdecode(np.fromfile(f"{ROOT}/work/matte/{c['matte']}.png", 'u1'), cv2.IMREAD_UNCHANGED)[..., 3] > 128; k, lb, st, _ = cv2.connectedComponentsWithStats(q.astype('u1'))
        return [(lb == i, tuple(int(t) for t in st[i][:4])) for i in sorted(np.argsort(-st[1:, 4])[:n]+1, key=lambda i: st[i, 0])]
    for i in big:
        m = nd.binary_fill_holes((lb == i) & (fc > 0)) if True else lb == i
        holes = m & (e < 9); hl, hn = nd.label(nd.binary_opening(holes, iterations=2))   # vrais trous (anses, anneaux)
        for q in range(1, hn+1):
            if (hl == q).sum() > 250 and (c.get('holes', 1) == 1 or np.nonzero(hl == q)[0].mean() < np.nonzero(m)[0].min()+c['holes']*np.ptp(np.nonzero(m)[0])): m &= ~nd.binary_dilation(hl == q, iterations=2, mask=holes)
        m = cv2.morphologyEx(m.astype('u1'), cv2.MORPH_OPEN, np.ones((5, 5), 'u1')) > 0
        if c.get('rowfill') is not None:     # objet clair sur fond clair : contour sûr, intérieur rempli ligne à ligne
            yr = np.nonzero(m)[0]; y1_ = int(yr.min()+c['rowfill']*np.ptp(yr))
            for y in range(y1_, yr.max()+1):
                xr = np.nonzero(m[y])[0]
                if len(xr): m[y, xr[0]:xr[-1]+1] = True
        # ombre au sol : languettes horizontales fines dans le bas de la silhouette
        yy_ = np.nonzero(m)[0]; hh = np.ptp(yy_); y0 = int(yy_.max()-hh*.14); t = max(5, int(hh*c.get('sliver', .05))); low = m.copy(); low[:y0] = m[:y0]
        soft = (np.hypot(d[..., 1], d[..., 2]) < 6) & (tex < c.get('soft', 5)) & (d[..., 0] < 0); low[y0:] &= ~soft[y0:]
        low = cv2.morphologyEx(low.astype('u1'), cv2.MORPH_CLOSE, np.ones((7, 7), 'u1')); op = cv2.morphologyEx(low, cv2.MORPH_OPEN, np.ones((t, 5), 'u1')) > 0; m = m.copy(); m[y0:] = op[y0:] & m[y0:]
        g = int(np.ptp(np.nonzero(m)[1])*c.get('gap', .14))   # base dentelée : rebouche les petits creux horizontaux
        if g > 2: q0 = m[y0:].astype('u1'); m[y0:] |= cv2.morphologyEx(np.pad(q0, ((0, 0), (g, g))), cv2.MORPH_CLOSE, np.ones((1, g), 'u1'))[:, g:-g] > 0
        m = nd.binary_fill_holes(m) & ~(holes & ~m) if c.get('holes', 1) == 1 else m
        if not c.get('split'): l, q = nd.label(m); m = l == 1+np.argmax(nd.sum(m, l, range(1, q+1)))
        ys, xs = np.nonzero(m); out.append((m, (xs.min(), ys.min(), xs.max()+1-xs.min(), ys.max()+1-ys.min())))
    return out

def views(src, W, c):
    rows = c.get('rows')
    im = cv2.imdecode(np.fromfile(src, 'u1'), cv2.IMREAD_COLOR)
    if rows: im = im[int(rows[0]*im.shape[0]):int(rows[1]*im.shape[0])]
    r = []; s = segment(im, c)
    for i in ((0, 0) if c.get('back') == 'front' else (0, 2)):
        m, (x, y, w, h) = s[i]; p = 20; y0, y1, x0, x1 = max(0, y-p), y+h+p, max(0, x-p), x+w+p; rgb = im[y0:y1, x0:x1, ::-1].copy(); mm = m[y0:y1, x0:x1]
        f = rgb.copy(); f[~mm] = 190; d = ev.depth(f); lo, hi = np.percentile(d[mm], [2, 98]); ys, xs = np.nonzero(mm)
        r.append(dict(rgb=rgb, mask=mm, depth=np.clip((d-lo)/(hi-lo+1e-6), -.2, 1.2), box=(xs.min(), ys.min(), xs.max()+1, ys.max()+1)))
    q = [np.pad(np.where(v['mask'][..., None], v['rgb'], [255, 0, 255]).astype('u1'), ((0, 1100-v['rgb'].shape[0]), (0, 0), (0, 0))) for v in r]
    cv2.imwrite(f'{W}/mask.png', np.hstack(q)[..., ::-1]); return r

def finish(name, W, vol, axes, texfn, c, tris, tex):
    xs, ys, zs = axes; g = nd.gaussian_filter(vol, c.get('blur', .8)); v, f, _, _ = measure.marching_cubes(g, 0.0)
    v = np.stack([np.interp(v[:, 1], range(len(xs)), xs), np.interp(v[:, 0], range(len(ys)), ys), np.interp(v[:, 2], range(len(zs)), zs)], -1)
    lab = eb.connected(len(v), f); cnt = np.bincount(lab); keep = cnt[lab] > cnt.max()*c.get('keep', .02); f = f[keep[f].all(1)]
    if eb.signed(v, f) < 0: f = f[:, ::-1]
    np.savez(f'{W}/raw.npz', v=v, f=f)
    r = subprocess.run([eb.BLENDER, '-b', '--factory-startup', '--python', f'{ROOT}/blender_remesh.py', '--', f'{W}/raw.npz', f'{W}/low.npz', str(tris)], capture_output=True, text=True, errors='replace')
    if 'REMESH' not in r.stdout: raise RuntimeError(r.stdout[-600:]+r.stderr[-600:])
    q = np.load(f'{W}/low.npz'); v, f, uv = q['v'], q['f'], q['uv']
    if eb.signed(v, f) < 0: f = f[:, ::-1]; uv = uv[:, ::-1]
    n = eb.normals(v, f); img, m = bake.raster(uv, np.concatenate([v[f], n[f]], -1), tex); nn = img[..., 3:]; nn = nn/np.maximum(np.linalg.norm(nn, axis=-1, keepdims=True), 1e-6)
    t = np.clip(bake.dilate_tex(np.clip(texfn(img[..., :3], nn, v, f), 0, 255), m), 0, 255).astype('u1'); cv2.imwrite(f'{W}/tex.jpg', t[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 88])
    save(name, W, v, n, f, uv, c)

def save(name, W, v, n, f, uv, c):
    key = np.concatenate([f.reshape(-1, 1).astype(float), np.round(uv.reshape(-1, 2), 6)], 1); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); vi = f.reshape(-1)[first]; tx = uv.reshape(-1, 2)[first].copy(); tx[:, 1] = 1-tx[:, 1]
    w = glb.Writer(); at = {'POSITION': w.add(v[vi].astype('f4'), 'VEC3', 34962, True), 'NORMAL': w.add(n[vi].astype('f4'), 'VEC3', 34962), 'TEXCOORD_0': w.add(tx.astype('f4'), 'VEC2', 34962)}
    ix = w.add(inv.reshape(-1, 1).astype('u2'), 'SCALAR', 34963); im = w.raw(open(f'{W}/tex.jpg', 'rb').read())
    w.j.update(images=[{'mimeType': 'image/jpeg', 'name': name, 'bufferView': im}], samplers=[{'magFilter': 9729, 'minFilter': 9987}], textures=[{'source': 0, 'sampler': 0}],
        materials=[{'name': name, 'emissiveFactor': [c.get('glow', .5)]*3, 'emissiveTexture': {'index': 0}, 'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}, 'metallicFactor': c.get('metal', .1), 'roughnessFactor': .6}}],
        meshes=[{'name': name, 'primitives': [{'attributes': at, 'indices': ix, 'material': 0}]}], nodes=[{'name': name, 'mesh': 0}], scenes=[{'name': 'Scene', 'nodes': [0]}], scene=0)
    w.save(f'{W}/{name}.glb'); print(f'  {name}: {len(f)} tris, {os.path.getsize(f"{W}/{name}.glb")/1e6:.2f} Mo, taille {np.round(np.ptp(v, axis=0), 3)}')

def build(name, c):
    W = f'{ROOT}/work/obj/{name}'; os.makedirs(W, exist_ok=True)
    if os.path.exists(f'{W}/{name}.glb'): os.remove(f'{W}/{name}.glb')   # jamais de modèle périmé en cas d'échec
    F, B = views(f"{GAMES}/{c['src']}", W, c)
    json.dump([int(q) for q in F['box']], open(f'{W}/front.json', 'w'))
    x0, y0, x1, y1 = F['box']; k = c['size']/max(x1-x0, y1-y0); wd, ht = (x1-x0)*k, (y1-y0)*k; vx = max(wd, ht)/150; D = c['depth']*wd
    p = 4*vx; xs = np.arange(-wd/2-p, wd/2+p, vx); ys = np.arange(-ht/2-p, ht/2+p, vx); zs = np.arange(-D*.75-p, D*.75+p, vx); X, Y = np.meshgrid(xs, ys)
    def px(v, x, y, back):
        a, b, e, g = v['box']; s = -1 if back else 1; return (a+e)/2+s*x*(e-a)/wd, (b+g)/2-y*(g-b)/ht
    def grid(v, img, back): a, b = px(v, X, Y, back); return cv2.remap(img.astype('f4'), a.astype('f4'), b.astype('f4'), cv2.INTER_LINEAR)
    M = grid(F, F['mask'], False) > .5; Mb = grid(B, B['mask'], True) > .5; print(f'  {name}: recouvrement {(M & Mb).sum()/(M | Mb).sum():.3f}')
    dt = nd.distance_transform_edt(M)*vx; sh = c.get('shape', 'slab')
    if sh == 'round':                        # révolution : demi-épaisseur selon la corde de la ligne
        half = np.zeros(M.shape); mid = np.zeros(M.shape)
        for i in range(len(ys)):
            j = np.nonzero(M[i])[0]
            if len(j): a, b = xs[j[0]]-vx/2, xs[j[-1]]+vx/2; r = (b-a)/2; half[i] = np.sqrt(np.maximum(0, 1-((X[i]-(a+b)/2)/r)**2))*r*c['depth']
        half = np.minimum(half, dt*3+vx)     # anses et goupilles gardent une section fine
    elif sh == 'dome': half = D/2*np.sqrt(1-(1-np.clip(dt/dt.max(), 0, 1))**2)
    else: R = c.get('edge', .25)*D; half = D/2-R+R*np.sqrt(1-(1-np.clip(dt/R, 0, 1))**2); half = np.minimum(half, np.maximum(dt*2.2+vx, 0))
    def rel(v, back):
        d = grid(v, v['depth'], back); m = M.astype('f4'); s = c.get('sig', 14); lo = nd.gaussian_filter(d*m, s)/np.maximum(nd.gaussian_filter(m, s), 1e-3); return (d-lo)*c.get('relief', .18)*D*np.clip(dt/(4*vx), 0, 1)
    fr, bk = half+rel(F, False), half+rel(B, True); a = np.minimum(fr[..., None]-zs, zs+bk[..., None])/vx; vol = np.where(M[..., None], np.clip(a, -3, 3), -3.)
    ef, ebk = bake.bleed(F['rgb'].astype('f4'), F['mask'], 2), bake.bleed(B['rgb'].astype('f4'), B['mask'], 2); depth = 2*half.max()
    def texfn(P, N, v, f):
        x, y, z = P[..., 0], P[..., 1], P[..., 2]; pw = 3; wf, wb = np.clip(N[..., 2], 0, 1)**pw, np.clip(-N[..., 2], 0, 1)**pw; ws = np.abs(N[..., 0])**pw*c.get('side', 1.); wu = np.abs(N[..., 1])**pw*.3
        S = lambda e, v, xx, back: bake.sample(e, *px(v, xx, y*.985, back)); xs_ = np.clip(z/depth, -.5, .5)*wd*.96
        side = S(ebk, B, xs_*np.sign(N[..., 0]), True) if c.get('sidetex', 'back') == 'back' else S(ef, F, xs_*np.sign(N[..., 0]), False)
        col = S(ef, F, x*.985, False)*(wf+wu*(z >= 0))[..., None]+S(ebk, B, x*.985, True)*(wb+wu*(z < 0))[..., None]+side*ws[..., None]
        return col/np.maximum(wf+wb+wu+ws, 1e-6)[..., None]
    if 'pitch' in c: pass
    finish(name, W, vol, (xs, ys, zs), texfn, c, c.get('tris', 5000), c.get('tex', 512))

if __name__ == '__main__':
    C = json.load(open(f'{ROOT}/objects.json', encoding='utf-8'))
    for n in (sys.argv[1:] or C):
        try: build(n, C[n])
        except Exception as e: print('ECHEC', n, repr(e)[:300])
