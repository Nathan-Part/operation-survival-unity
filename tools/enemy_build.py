"""Étapes 2-5 : silhouettes + relief -> maillage skinné -> GLB (squelette de guard.glb, mêmes noms que enemie-generic).
Usage : python enemy_build.py <type> [...]    Réglages par type : tools/enemies.json (pixels de la planche 1024 px de haut)."""
import sys, os, json, subprocess, numpy as np, cv2
from scipy import ndimage as nd
from skimage import measure
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import glb, bake
ROOT = os.path.dirname(os.path.abspath(__file__)); GAME = f'{ROOT}/../Assets/_Game/Art'
BLENDER = os.environ.get('BLENDER', r'C:\Program Files\Blender Foundation\Blender 5.1\blender.exe')
VOX = 0.006; HEIGHT = 1.70; TRIS = 13500; TEX = 1024

def smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def unit(v): return v/np.linalg.norm(v)
def rot_between(a, b):
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3)+K+K@K/(1+c)

class Views:
    """Images ramenées en mètres : x à gauche du perso (+X), y en haut, z devant."""
    def __init__(s, kind, cfg):
        d = np.load(f'{ROOT}/work/{kind}/views.npz'); s.cfg = cfg; s.v = {}
        for n in ('front', 'side', 'back'):
            m = d[n+'_mask']; ys = np.nonzero(m.any(1))[0]
            s.v[n] = dict(rgb=d[n+'_rgb'], mask=m, depth=d[n+'_depth'], org=d[n+'_org'].astype(float), top=ys[0], bot=ys[-1]+1)
        f = s.v['front']; s.k = {n: cfg.get('height', HEIGHT)/(v['bot']-v['top']) for n, v in s.v.items()}
        s.cx = cfg.get('cx') or s.center('front'); s.dir = -1 if cfg.get('profile', 'left') == 'left' else 1
        # axe du dos : recalé sur la face en maximisant le recouvrement des silhouettes
        s.cb = s.center('back')
    def center(s, n):
        v = s.v[n]; H = v['bot']-v['top']; r = []
        for a, b in ((.02, .10), (.60, .97)):
            m = v['mask'][int(v['top']+a*H):int(v['top']+b*H)]; x = np.nonzero(m.any(0))[0]; r.append((x[0]+x[-1])/2)
        return v['org'][0]+np.mean(r)
    def px(s, n, x, y, z):
        v = s.v[n]; k = s.k[n]; Y = v['bot']-y/k
        if n == 'front': X = s.cx-v['org'][0]+x/k
        elif n == 'back': X = s.cb-v['org'][0]-x/k
        else: X = s.cz-v['org'][0]+s.dir*z/k
        return X, Y

def build(kind, cfg):
    W = f'{ROOT}/work/{kind}'; V = Views(kind, cfg); fr = V.v['front']; sd = V.v['side']; bk = V.v['back']; kf = V.k['front']; ks = V.k['side']
    fpx = lambda p: np.array([(p[0]-V.cx)*kf, (fr['bot']+fr['org'][1]-p[1])*kf])   # px planche -> mètres (x,y)
    rig, RB = glb.read(f'{GAME}/Characters/guard.glb'); names = [rig['nodes'][q]['name'] for q in rig['skins'][0]['joints']]
    ibm = glb.acc(rig, RB, rig['skins'][0]['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
    J = {n: np.linalg.inv(m)[:3, 3] for n, m in zip(names, ibm)}
    # --- grille
    xs = np.arange(-1.15, 1.15, VOX); ys = np.arange(-.02, HEIGHT+.02, VOX); zs = np.arange(-.62, .62, VOX)
    X, Y = np.meshgrid(xs, ys)
    # profil : étendue z par hauteur
    k = ks; rows = []; m = sd['mask']
    foot = m[int(sd['bot']-.10*(sd['bot']-sd['top'])):sd['bot']]
    ranges = np.full((len(ys), 2), np.nan)
    hipband = m[int(sd['bot']-.62*(sd['bot']-sd['top'])):int(sd['bot']-.45*(sd['bot']-sd['top']))]
    xx = np.nonzero(hipband.any(0))[0]; V.cz = sd['org'][0]+np.median(np.nonzero(hipband)[1]) if 'cz' not in cfg else cfg['cz']
    for i, y in enumerate(ys):
        r = int(sd['bot']-y/k)
        if 0 <= r < m.shape[0] and m[r].any():
            c = np.nonzero(m[r])[0]; z = V.dir*(np.array([c[0], c[-1]+1])+sd['org'][0]-V.cz)*k; ranges[i] = sorted(z)
    for c in range(2):
        ok = ~np.isnan(ranges[:, c]); ranges[:, c] = np.interp(np.arange(len(ys)), np.nonzero(ok)[0], ranges[ok, c])
    for lim in cfg.get('zlimit', []):       # [y0,y1,'back'|'front', z_px] : corps sans sac/équipement
        y0, y1 = [(sd['bot']+sd['org'][1]-q)*k for q in lim[:2]]; b = (ys > min(y0, y1)) & (ys < max(y0, y1)); z = V.dir*(lim[3]-V.cz)*k
        if lim[2] == 'back': ranges[b, 0] = np.maximum(ranges[b, 0], z)
        else: ranges[b, 1] = np.minimum(ranges[b, 1], z)
    zb, zf = nd.gaussian_filter1d(ranges[:, 0], 1.2), nd.gaussian_filter1d(ranges[:, 1], 1.2)
    # --- masques de face
    def grid(n, img, order=cv2.INTER_LINEAR):
        a, b = V.px(n, X, Y, 0); return cv2.remap(img.astype('f4'), a.astype('f4'), b.astype('f4'), order, borderValue=0)
    MF = grid('front', fr['mask']) > .5; MB = grid('back', bk['mask']) > .5
    print(f'  {kind}: recouvrement face/dos {(MF & MB).sum()/(MF | MB).sum():.3f}  cx={V.cx:.0f} cz={V.cz:.0f}')
    seps = {}
    for side, sg in (('Right', -1), ('Left', 1)):
        p = cfg['sep']; p = p.get(side, p['Right']) if isinstance(p, dict) else p
        p = np.array([fpx(q) for q in p]);
        if not (isinstance(cfg['sep'], dict) and side in cfg['sep']) and sg > 0: p[:, 0] = -p[:, 0]
        o = np.argsort(p[:, 1]); seps[side] = (p[o, 1], p[o, 0])
    armR = MF & (X < np.interp(Y, *seps['Right'])) & (Y > seps['Right'][0][0]) & (Y < seps['Right'][0][-1])
    armL = MF & (X > np.interp(Y, *seps['Left'])) & (Y > seps['Left'][0][0]) & (Y < seps['Left'][0][-1])
    def keep_main(a):
        l, n = nd.label(a); return a if n < 2 else l == 1+np.argmax(nd.sum(a, l, range(1, n+1)))
    armR, armL = keep_main(armR), keep_main(armL); body = MF & ~armR & ~armL
    l, n = nd.label(body); main = 1+np.argmax(nd.sum(body, l, range(1, n+1)))      # bouts de doigts sous la ligne : rendus au bras
    for i in range(1, n+1):
        if i == main: continue
        q = l == i; body &= ~q; cx_, cy_ = xs[np.nonzero(q)[1]].mean(), ys[np.nonzero(q)[0]]
        if not (nd.binary_dilation(q, iterations=2) & (armR | armL)).any(): continue
        sd_ = 'Right' if cx_ < 0 else 'Left'
        if sd_ == 'Right': armR |= q
        else: armL |= q
        Y0, X0 = seps[sd_]
        if cy_.min() < Y0[0]: seps[sd_] = (np.concatenate([[cy_.min()-.006], Y0]), np.concatenate([[X0[0]], X0]))
    # --- relief
    amp = cfg.get('relief', .22)
    def relief(n, mask, sig):
        d = grid(n, sd['depth']*0 if n == 'side' else V.v[n]['depth']); w = mask.astype('f4')
        lo = nd.gaussian_filter(d*w, sig)/np.maximum(nd.gaussian_filter(w, sig), 1e-3); return (d-lo)*w*amp
    yi = np.clip(((Y-ys[0])/VOX).round().astype(int), 0, len(ys)-1)
    vol = np.zeros((len(ys), len(xs), len(zs)), 'f4')
    def add(mask, front, back):
        nonlocal vol
        # champ signé approché (en voxels) ; borné pour rester lisse à l'union
        a = np.minimum((front[..., None]-zs), (zs-back[..., None]))/VOX
        e = np.where(mask, 1, -1)[..., None]*3.; vol = np.maximum(vol, np.clip(np.minimum(a, np.where(mask[..., None], a, e)), -3, 3)+3)
    def slab(mask, zm, hf, hb, rf, n, sig=9, pw=1.):
        dt = nd.distance_transform_edt(mask)*VOX
        out = []
        for h, src, sgn in ((hf, 'front', 1), (hb, 'back', -1)):
            R = np.maximum(.012, np.minimum(h*rf, nd.maximum_filter(dt, 25)*1.0)); t = np.clip(dt/R, 0, 1)
            e = np.sqrt(1-(1-t)**2)**pw; r = relief(src, mask, sig)*smooth(0, .03, dt)
            out.append(zm+sgn*np.clip(h*e+r, .3*h*e, h*np.maximum(e, .2)*1.06+.0))
        return out
    zm = nd.gaussian_filter1d((zf+zb)/2, 6)
    hf, hb = np.maximum(zf-zm, .02), np.maximum(zm-zb, .02)
    f, b = slab(body, zm[yi], hf[yi], hb[yi], cfg.get('round', .95), 'body', 12); add(body, f, b)
    # --- articulations dans l'espace image
    P = {}; H = HEIGHT; s0 = H/1.66
    ay = {'Hips': 1.002, 'Spine02': 1.109, 'Spine01': 1.216, 'Spine': 1.324, 'neck': 1.395, 'Head': 1.462, 'head_end': 1.66}
    ay = {a: v*s0 for a, v in ay.items()}; ay.update({a: fpx((0, q))[1] for a, q in cfg.get('jy', {}).items() if a in ay})
    zmid = lambda y: float(np.interp(y, ys, zm))
    for a, y in ay.items(): P[a] = np.array([0, y, zmid(y)])
    P['headfront'] = P['Head']+[0, 0, .14]
    ly = {'UpLeg': .904*s0, 'Leg': .514*s0, 'Foot': .178*s0, 'ToeBase': .038}; ly.update({a: fpx((0, q))[1] for a, q in cfg.get('jy', {}).items() if a in ly})
    for sg, side in ((-1, 'Right'), (1, 'Left')):
        for a, y in ly.items():
            r = np.argmin(abs(ys-y)); c = np.nonzero(body[r] & (sg*xs > .015))[0]
            x = (xs[c[0]]+xs[c[-1]])/2 if len(c) else sg*.12
            if a == 'UpLeg': x = np.clip(abs(x), .10, .15)*sg if 'hipx' not in cfg else sg*abs(fpx((cfg['hipx'], 0))[0])
            z = zmid(y)
            if a == 'Foot': z = float(np.interp(y+.04, ys, zm))
            if a == 'ToeBase': z = P[side+'Foot'][2]+.45*(zf[r]-P[side+'Foot'][2])
            P[side+a] = np.array([x, y, z])
    # --- bras
    zpts = np.array(cfg['armz']); zy = (sd['bot']+sd['org'][1]-zpts[:, 1])*k; zz = V.dir*(zpts[:, 0]-V.cz)*k; o = np.argsort(zy); zy, zz = zy[o], zz[o]
    for sg, side, arm in ((-1, 'Right', armR), (1, 'Left', armL)):
        sh = cfg['shoulder']; sh = sh.get(side, sh['Right']) if isinstance(sh, dict) else sh
        S = fpx(sh); S = np.array([sg*abs(S[0]), S[1]]); yy, xx = np.nonzero(arm); low = yy < np.percentile(yy, 2)
        T = np.array([xs[xx[low]].mean(), ys[yy[low]].mean()])
        if cfg.get('tpose'): far = sg*xs[xx] > np.percentile(sg*xs[xx], 98); T = np.array([xs[xx[far]].mean(), ys[yy[far]].mean()])   # bras horizontaux
        D = T-S; L = np.linalg.norm(D); u = D/L; q = np.array([-u[1], u[0]])
        t = ((X-S[0])*u[0]+(Y-S[1])*u[1])/L; w = (X-S[0])*q[0]+(Y-S[1])*q[1]
        tb = np.linspace(-.3, 1.05, 60); lo, hi = np.full(60, np.nan), np.full(60, np.nan)
        for i, tt in enumerate(tb):
            c = arm & (abs(t-tt) < .02)
            if c.any(): lo[i], hi[i] = w[c].min(), w[c].max()
        ok = ~np.isnan(lo); lo, hi = [nd.gaussian_filter1d(np.interp(tb, tb[ok], a[ok]), 1.5) for a in (lo, hi)]
        half = np.interp(t, tb, (hi-lo)/2); mid = lambda tt: S+u*tt*L+q*np.interp(tt, tb, (lo+hi)/2)
        zc = np.interp(Y, zy, zz); hz = np.maximum(half*cfg.get('armdepth', 1.0), .018)
        lim = np.interp(Y, ys, (zf-zb)/2)*1.0; hz = np.minimum(hz, np.maximum(lim, .03))
        hand = smooth(.80, .88, t); hz = hz*(1-hand)+np.minimum(hz, .034)*hand
        f, b = slab(arm, zc, hz, hz, 1.0, 'arm', 7); add(arm, f, b)
        E, Wr = [mid(v) for v in cfg.get('armt', (.36, .72))]
        arm3 = lambda p: np.array([p[0], p[1], np.interp(p[1], zy, zz)])
        P[side+'Arm'] = arm3(S); P[side+'ForeArm'] = arm3(E); P[side+'Hand'] = arm3(Wr); P[side+'_tip'] = arm3(T)
        P[side+'Shoulder'] = np.array([sg*.04, P['Spine'][1]+.05, zmid(P['Spine'][1])])
    for p in cfg.get('parts', []): add_part(p, V, fpx, sd, k, xs, ys, zs, X, Y, add)
    # --- surface
    g = nd.gaussian_filter(vol-3, cfg.get('blur', .9)); g[0] = g[-1] = -3
    v, f, _, _ = measure.marching_cubes(g, 0.0); v = np.stack([xs[0]+v[:, 1]*VOX, ys[0]+v[:, 0]*VOX, zs[0]+v[:, 2]*VOX], -1)
    lab = connected(len(v), f); big = lab == np.argmax(np.bincount(lab)); f = f[big[f].all(1)]; used = np.unique(f); re = np.zeros(len(v), int); re[used] = np.arange(len(used)); v, f = v[used], re[f]
    if signed(v, f) < 0: f = f[:, ::-1]
    print(f'  pièces détachées retirées : {(~big).sum()} sommets ; brut {len(f)} tris')
    np.savez(f'{W}/raw.npz', v=v, f=f)
    r = subprocess.run([BLENDER, '-b', '--factory-startup', '--python', f'{ROOT}/blender_remesh.py', '--', f'{W}/raw.npz', f'{W}/low.npz', str(cfg.get('tris', TRIS))], capture_output=True, text=True, errors='replace')
    if 'REMESH' not in r.stdout: raise RuntimeError(r.stdout[-800:]+r.stderr[-800:])
    q = np.load(f'{W}/low.npz'); v, n, f, uv = q['v'], q['n'], q['f'], q['uv']
    if signed(v, f) < 0: f = f[:, ::-1]; uv = uv[:, ::-1]
    n = normals(v, f)
    wts = weights(v, f, P, seps, names, cfg)
    tex = texture(V, v, f, n, uv, W, cfg)
    A = transforms(P, J, names, ibm, cfg)
    write(kind, rig, RB, names, ibm, A, v, n, f, uv, wts, W)
    np.savez(f'{W}/debug.npz', names=np.array(list(P)), P=np.array(list(P.values())))

def signed(v, f): a, b, c = v[f].transpose(1, 0, 2); return np.einsum('ij,ij->', a, np.cross(b, c))
def connected(n, f):
    from scipy.sparse import coo_matrix, csgraph
    e = np.concatenate([f[:, :2], f[:, 1:]]); return csgraph.connected_components(coo_matrix((np.ones(len(e)), e.T), (n, n)), False)[1]
def normals(v, f):
    a, b, c = v[f].transpose(1, 0, 2); fn = np.cross(b-a, c-a); n = np.zeros_like(v)
    for i in range(3): np.add.at(n, f[:, i], fn)
    return n/np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)

def add_part(p, V, fpx, sd, k, xs, ys, zs, X, Y, add):
    """Pièce ajoutée : {view:'back'|'front', rect:[x0,y0,x1,y1] px de la vue, z:[z0,z1] px du profil, round:m}."""
    r = p['rect']; n = p.get('view', 'front')
    if n == 'front': x = [(q-V.cx)*V.k['front'] for q in (r[0], r[2])]
    else: x = [-(q-V.cb)*V.k['back'] for q in (r[0], r[2])]
    vv = V.v[n]; y = [(vv['bot']+vv['org'][1]-q)*V.k[n] for q in (r[1], r[3])]; z = sorted(V.dir*(q-V.cz)*k for q in p['z'])
    x, y = sorted(x), sorted(y); m = (X > x[0]) & (X < x[1]) & (Y > y[0]) & (Y < y[1])
    if p.get('shape') == 'ellipse': m = ((X-sum(x)/2)/((x[1]-x[0])/2))**2+((Y-sum(y)/2)/((y[1]-y[0])/2))**2 < 1
    dt = nd.distance_transform_edt(m)*VOX; R = p.get('round', .03); t = np.clip(dt/R, 0, 1); e = R*(1-np.sqrt(1-(1-t)**2))
    add(m, np.where(m, z[1]-e, -9), np.where(m, z[0]+e, 9))

def weights(v, f, P, seps, names, cfg):
    N = {n: i for i, n in enumerate(names)}; w = np.zeros((len(v), len(names))); x, y, z = v.T
    # colonne vertébrale + tête
    b = [('Hips', None), ('Spine02', .06), ('Spine01', .06), ('Spine', .06), ('neck', .035), ('Head', .035)]
    cum = np.ones(len(v))
    for i, (n, h) in enumerate(b):
        nxt = smooth(P[b[i+1][0]][1]-b[i+1][1], P[b[i+1][0]][1]+b[i+1][1], y) if i+1 < len(b) else np.zeros(len(v))
        w[:, N[n]] = cum*(1-nxt); cum = cum*nxt
    # jambes
    hip = (P['LeftUpLeg'][1]+P['RightUpLeg'][1])/2; crotch = fcrotch(v, hip); hh = cfg.get('hipblend', .10)
    leg = 1-smooth(hip-hh, hip+hh*.6, y); lr = smooth(*((-.10, .10) if cfg.get('skirt') else (-.035, .035)), x)
    lr = np.where(y < crotch-.01, (x > 0).astype(float), lr)
    if cfg.get('skirt'): leg = leg*(1-.45*smooth(crotch, hip, y))     # jupe : retenue par le bassin, sinon elle gonfle quand les jambes s'écartent
    w *= (1-leg)[:, None]
    if cfg.get('skirt'): h = leg < 1; w[h & (y < hip-hh)] = 0; w[h & (y < hip-hh), N['Hips']] = (1-leg)[h & (y < hip-hh)]
    for s, m in (('Left', leg*lr), ('Right', leg*(1-lr))):
        kn, an, to = [P[s+a] for a in ('Leg', 'Foot', 'ToeBase')]
        a = 1-smooth(kn[1]-.06, kn[1]+.06, y); c = 1-smooth(an[1]-.045, an[1]+.035, y); d = smooth(to[2]-.03, to[2]+.03, z)*c
        w[:, N[s+'UpLeg']] += m*(1-a); w[:, N[s+'Leg']] += m*a*(1-c); w[:, N[s+'Foot']] += m*a*c*(1-d); w[:, N[s+'ToeBase']] += m*a*c*d
    # bras : appartenance par la ligne de séparation, puis position le long de l'axe
    for s, sg in (('Right', -1), ('Left', 1)):
        Y0, X0 = seps[s]; d = sg*(x-np.interp(y, Y0, X0)); S, E, W, T = [P[s+a][:2] for a in ('Arm', 'ForeArm', 'Hand', '_tip')]
        ab = cfg.get('armblend', .045); a = smooth(-ab, ab, d)*(y > Y0[0]-.01)
        a *= 1-smooth(Y0[-1]-.03, Y0[-1]+.03, y)*(abs(x) < abs(S[0]))
        low = y < S[1]-.17; a = np.where(low, (d > 0)*(y > Y0[0]-.01)*1., a)     # sous l'aisselle : séparation franche
        p = v[:, :2]; te = ((p-S) @ unit(E-S)); u1 = unit(unit(E-S)+unit(W-E)); u2 = unit(unit(W-E)+unit(T-W))
        fe = smooth(-.05, .05, (p-E) @ u1); hd = smooth(-.03, .03, (p-W) @ u2); sh = 1-smooth(-.06, .05, te)
        w *= (1-a)[:, None]
        w[:, N[s+'Shoulder']] += a*sh*(1-fe); w[:, N[s+'Arm']] += a*(1-sh)*(1-fe); w[:, N[s+'ForeArm']] += a*fe*(1-hd); w[:, N[s+'Hand']] += a*fe*hd
    from scipy.sparse import coo_matrix, diags
    e = np.concatenate([f[:, :2], f[:, 1:], f[:, ::2]]); e = np.concatenate([e, e[:, ::-1]]); A = coo_matrix((np.ones(len(e)), e.T), (len(v),)*2).tocsr(); A = diags(1/np.maximum(A.sum(1).A1 if hasattr(A.sum(1), 'A1') else np.asarray(A.sum(1)).ravel(), 1)) @ A
    for _ in range(cfg.get('wsmooth', 4)): w = .5*w+.5*(A @ w)
    o = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, o, 1); ww[ww < .01] = 0; return o, ww/ww.sum(1, keepdims=True)

def fcrotch(v, hip):
    c = v[(abs(v[:, 0]) < .012) & (v[:, 1] > .3)]; return float(c[:, 1].min()) if len(c) else hip-.08

def texture(V, v, f, n, uv, W, cfg):
    at = np.concatenate([v[f], n[f]], -1); img, m = bake.raster(uv, at, TEX); p, nn = img[..., :3], img[..., 3:]; nn = nn/np.maximum(np.linalg.norm(nn, axis=-1, keepdims=True), 1e-6)
    x, y, z = p[..., 0], p[..., 1], p[..., 2]; col = np.zeros((TEX, TEX, 3)); tot = np.zeros((TEX, TEX)); pw = 3.0
    for view, ax, sg in (('front', 2, 1), ('back', 2, -1), ('side', 0, 1), ('side', 0, -1)):
        c = V.v[view]; w = np.clip(sg*nn[..., ax], 0, 1)**pw
        if view == 'side':
            w *= cfg.get('sidew', 1.0) if sg == (1 if V.dir < 0 else -1) else cfg.get('sidew_mirror', cfg.get('sidew', 1.0))
            w *= smooth(.55, .8, abs(nn[..., 0]))
        w *= bake.zbuffer(v, f, ax, sg)(p, .03 if view != 'side' else .015)
        a, b = V.px(view, x, y, z); e = c.setdefault('ext', bake.bleed(c['rgb'].astype('f4'), c['mask'], 2))
        col += bake.sample(e, a, b)*w[..., None]; tot += w
    # texels sans vue directe : face ou dos selon la normale, échantillonné sur la silhouette
    r = np.clip(.06-tot, 0, .06)
    for view, sg in (('front', 1), ('back', -1)):
        c = V.v[view]; a, b = V.px(view, x, y, z); w = r*(.5+.5*np.clip(sg*nn[..., 2]*3, -1, 1)); col += bake.sample(c['ext'], a, b)*w[..., None]; tot += w
    t = np.clip(col/np.maximum(tot, 1e-6)[..., None], 0, 255)
    if 'nobg' in cfg:                       # restes du fond gris de l'image entre les jambes -> tissu
        bg = nd.binary_opening((t.min(-1) > 115) & (np.ptp(t, axis=-1) < 28), iterations=2); bg = nd.binary_dilation(bg, iterations=8) & (t.min(-1) > 85) & (np.ptp(t, axis=-1) < 30); t[bg] = cfg['nobg']
    t = bake.dilate_tex(t, m)
    t = np.clip(t, 0, 255).astype('u1'); cv2.imwrite(f'{W}/tex.jpg', t[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 90]); return t

def transforms(P, J, names, ibm, cfg):
    """Affine image -> pose de repos du squelette, par os."""
    s = 1.66/HEIGHT; A = {}; bulk = cfg.get('bulk', 1.); bulkarm = cfg.get('bulkarm', bulk)     # carrure : épaisseur seule, longueurs inchangées
    def aff(R, a, b): M = np.eye(4); M[:3, :3] = R; M[:3, 3] = b-R @ a; return M
    chain = ['Hips', 'Spine02', 'Spine01', 'Spine', 'neck', 'Head']
    for i, n in enumerate(chain):
        nx = chain[i+1] if i+1 < len(chain) else 'head_end'
        sy = (J[nx][1]-J[n][1])/(P[nx][1]-P[n][1]) if n != 'Head' else s
        A[n] = aff(np.diag([s*bulk, sy, s*bulk]) if n not in ('neck', 'Head') else np.diag([s, sy, s]), P[n], J[n]*[0, 1, 1]+[.004, 0, 0])
    A['head_end'] = A['headfront'] = A['Head']
    for sd in ('Left', 'Right'):
        for a, b in (('UpLeg', 'Leg'), ('Leg', 'Foot'), ('Arm', 'ForeArm'), ('ForeArm', 'Hand')):
            p, q, r, t = P[sd+a], P[sd+b], J[sd+a], J[sd+b]; d = unit(q-p); g = np.linalg.norm(t-r)/np.linalg.norm(q-p)
            S = s*(bulkarm if 'Arm' in a else bulk)*(np.eye(3)-np.outer(d, d))+g*np.outer(d, d); A[sd+a] = aff(rot_between(q-p, t-r) @ S, p, r)
        h = unit(P[sd+'_tip']-P[sd+'Hand']); R = rot_between(P[sd+'Hand']-P[sd+'ForeArm'], J[sd+'Hand']-J[sd+'ForeArm']); A[sd+'Hand'] = aff(R*s, P[sd+'Hand'], J[sd+'Hand'])
        A[sd+'Shoulder'] = aff(np.eye(3)*s, P[sd+'Arm'], J[sd+'Arm'])
        ft = np.diag([s, J[sd+'Foot'][1]/P[sd+'Foot'][1], s]); A[sd+'Foot'] = A[sd+'ToeBase'] = aff(ft, P[sd+'Foot'], J[sd+'Foot'])
    return [A[n] for n in names]

def write(kind, rig, RB, names, ibm, A, v, n, f, uv, wts, W):
    key = np.concatenate([f.reshape(-1, 1).astype(float), np.round(uv.reshape(-1, 2), 6)], 1); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    vi = f.reshape(-1)[first]; tex = uv.reshape(-1, 2)[first].copy(); tex[:, 1] = 1-tex[:, 1]; idx = inv.reshape(-1, 3)
    w = glb.Writer(); j = w.j; o, ww = wts; wq = np.round(ww[vi]*255).astype(int); wq[:, 0] += 255-wq.sum(1)
    at = {'POSITION': w.add(v[vi].astype('f4'), 'VEC3', 34962, True), 'NORMAL': w.add(n[vi].astype('f4'), 'VEC3', 34962), 'TEXCOORD_0': w.add(tex.astype('f4'), 'VEC2', 34962),
          'JOINTS_0': w.add(o[vi].astype('u1'), 'VEC4', 34962), 'WEIGHTS_0': w.add(wq.astype('u1'), 'VEC4', 34962)}
    j['accessors'][at['WEIGHTS_0']]['normalized'] = True
    ix = w.add(idx.astype('u2').reshape(-1, 1) if len(vi) < 65535 else idx.astype('u4').reshape(-1, 1), 'SCALAR', 34963)
    im = w.raw(open(f'{W}/tex.jpg', 'rb').read())
    M = np.stack([b @ a for b, a in zip(ibm, A)]).transpose(0, 2, 1).astype('f4')
    j.update(images=[{'mimeType': 'image/jpeg', 'name': f'enemie-{kind}', 'bufferView': im}], samplers=[{'magFilter': 9729, 'minFilter': 9987}], textures=[{'source': 0, 'sampler': 0}],
        materials=[{'name': f'enemie-{kind}', 'emissiveFactor': [.45]*3, 'emissiveTexture': {'index': 0}, 'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}, 'metallicFactor': 0, 'roughnessFactor': .8}}],
        meshes=[{'name': 'char1', 'primitives': [{'attributes': at, 'indices': ix, 'material': 0}]}], nodes=rig['nodes'], scenes=rig['scenes'], scene=0)
    j['skins'] = [dict(rig['skins'][0], inverseBindMatrices=w.add(M.reshape(-1, 16), 'MAT4'))]
    # une animation est conservée : glTFast garde alors la racine « Armature » dont dépendent les chemins des clips
    an = rig['animations'][0]; cache = {}
    def cp(i):
        if i not in cache:
            a = rig['accessors'][i]; cache[i] = w.add(glb.acc(rig, RB, i), a['type'], None, 'min' in a)
        return cache[i]
    j['animations'] = [{'name': an['name'], 'channels': an['channels'], 'samplers': [dict(q, input=cp(q['input']), output=cp(q['output'])) for q in an['samplers']]}]
    out = f'{W}/enemie-{kind}.glb'; w.save(out); print(f'  {out} : {len(f)} tris, {len(vi)} sommets, {os.path.getsize(out)/1e6:.2f} Mo')

if __name__ == '__main__':
    C = json.load(open(f'{ROOT}/enemies.json', encoding='utf-8'))
    for kd in sys.argv[1:]: build(kd, {**C.get('default', {}), **C[kd]})
