"""Matières semi-réalistes de la map Urban, répétables et générées ici (murs, sols et tôles s'appuient sur des photos CC0 de Poly Haven si le dossier est fourni).
python tools/city_textures.py dossier [dossier_polyhaven/tex] -> <nom>_c.jpg|png (couleur), <nom>_n.jpg (relief, OpenGL), <nom>_r.jpg (glTF : V rugosité, B métal)"""
import sys, os, numpy as np, cv2
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True); N = 1024; rng = np.random.default_rng(11)
Y, X = np.mgrid[0:N, 0:N]/N
def noise(cx, cy=None):
    cy = cy or cx; g = rng.random((cy, cx)); u = X*cx; v = Y*cy; i, j = u.astype(int), v.astype(int); f, h = u-i, v-j; f, h = f*f*(3-2*f), h*h*(3-2*h); a, b = (i+1) % cx, (j+1) % cy
    return (g[j, i]*(1-f)+g[j, a]*f)*(1-h)+(g[b, i]*(1-f)+g[b, a]*f)*h
def fbm(c, o=5, cy=None): return sum(noise(c*2**k, (cy or c)*2**k)*.5**k for k in range(o))/sum(.5**k for k in range(o))
def cells(n):
    p = rng.random((n, 2)); w = np.concatenate([p+(i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)]); q = np.stack([X, Y], -1)+(np.stack([fbm(8, 3), fbm(8, 3)], -1)-.5)*.05
    d, k = cKDTree(w).query(q.reshape(-1, 2), 2, workers=-1); return d[:, 0].reshape(N, N), (d[:, 1]-d[:, 0]).reshape(N, N), (k[:, 0] % n).reshape(N, N)
def ss(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def cracks(n, w=.004, amount=.5): e = cells(n)[1]; return (1-ss(0, w, e))*ss(1-amount, 1-amount+.12, fbm(3, 3))
def mix(a, b, t): t = np.asarray(t)[..., None]; return a*(1-t)+b*t
def rgb(h): return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], float)[None, None]*np.ones((N, N, 1))
PH = sys.argv[2] if len(sys.argv) > 2 else None
def scan(name, base, amount=1.):   # photo : couleur ramenée à la teinte voulue, relief et rugosité mesurés
    if not PH: return None
    I = lambda k: cv2.resize(cv2.imread(f'{PH}/{name}_{k}.jpg'), (N, N), interpolation=cv2.INTER_AREA)[..., ::-1].astype(float)
    d = I('Diffuse'); n = I('nor_gl')/127.5-1; return np.clip(rgb(base)*(d/d.mean((0, 1)))**amount, 0, 255), n[..., :2], I('arm')[..., 1]/255
def save(name, c, h, rough, strength=6., metal=0., alpha=None, ph=None):
    c = np.clip(c, 0, 255).astype('u1')[..., ::-1]
    if alpha is None: cv2.imwrite(f'{OUT}/{name}_c.jpg', c, [1, 91])
    else: cv2.imwrite(f'{OUT}/{name}_c.png', np.dstack([c, np.clip(alpha*255, 0, 255).astype('u1')]))
    gx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*N/200*strength; gy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*N/200*strength; n = np.dstack([-gx, gy, np.ones_like(h)]); n[..., :2] += 0 if ph is None else ph[1]*1.3; n /= np.linalg.norm(n, axis=2, keepdims=True)
    cv2.imwrite(f'{OUT}/{name}_n.jpg', ((n*.5+.5)*255).round().astype('u1')[..., ::-1], [1, 95]); z = np.zeros((N, N)); cv2.imwrite(f'{OUT}/{name}_r.jpg', (np.dstack([z+metal, np.clip(rough, .04, 1), z])*255).astype('u1'), [1, 90]); print(name)
grain = lambda s=.6: gaussian_filter(rng.standard_normal((N, N)), s, mode='wrap')
def seams(rows, cols, w=.0022, shift=.37):
    r = np.zeros((N, N)); off = 0
    for i, y in enumerate(rows): r = np.maximum(r, 1-ss(0, w, abs(((Y-y+.5) % 1)-.5)))
    ys = list(rows)+[rows[0]+1]
    for i in range(len(rows)):
        band = ((Y-ys[i]) % 1) < (ys[i+1]-ys[i])
        for x in cols: r = np.maximum(r, band*(1-ss(0, w, abs(((X-x-i*shift+.5) % 1)-.5))))
    return r
def concrete(name, base, dark, light, seam=None, dirt=.5, pits=.5, crack=.35, rough=.88, photo=None):
    ph = scan(photo, base, 1.5) if photo else None; a, b, f = fbm(3), fbm(9), fbm(40, 4); st = fbm(26, 4, 3)       # st : coulures verticales
    if ph: f = .5+(f-.5)*.25
    c = mix(ph[0] if ph else rgb(base), rgb(light), ss(.45, .8, a)*(.35 if ph else .8)); c = mix(c, rgb(dark), ss(.35, .95, .5*a+.5*b)*dirt*.75); c = mix(c, rgb(dark), ss(.55, .85, st)*ss(.4, .7, fbm(3, 3))*dirt*.7); c *= (.80+.40*f)[..., None]; c *= (1+.035*np.clip(grain(.7)*2, -2, 2))[..., None]
    k = cracks(16, .005, crack); p = ss(1.9, 2.7, grain(1.6)*4.2)*pits; h = (b*.12+f*.10+grain(.8)*.02)*(.25 if ph else 1)-k*.12-p*.10
    peel = ss(.62, .66, fbm(6, 5))*dirt; c = mix(c, rgb(light)*.93, peel*.55); h = h-peel*.05       # enduit écaillé
    if seam is not None: s = seam; h = h-s*.16; c = mix(c, rgb(dark)*.6, s*.7); c = mix(c, rgb(dark), gaussian_filter(s, 6, mode='wrap')*1.6*dirt)
    c = mix(c, rgb(dark)*.45, np.clip(k*.8+p*.6, 0, 1)); save(name, c, h, rough+.1*(b-.5)-.08*peel if ph is None else ph[2]*.5+rough*.5, 5.5, ph=ph)
concrete('plaster', 'aea395', '5f574e', 'c4bbae', seams((.0, .34, .67), (.1, .6)), .6, photo='plastered_wall_04')
concrete('plaster2', 'a0978b', '564f48', 'b8afa3', seams((.0, .5), (.3,)), .75, crack=.5, photo='concrete_wall_008')
concrete('concrete', 'a39a8d', '5f5850', 'bcb3a5', None, .6, .8, photo='concrete_wall_008')
concrete('roof', '9c8d7b', '574e45', 'b3a48f', seams((.0, .25, .5, .75), (.0, .25, .5, .75), .003, 0), .7, photo='concrete_floor_worn_001')
# dalles de trottoir
s = seams((.0, .333, .667), (.0, .5), .004, .5); concrete('sidewalk', '9d9284', '5a5148', 'b5aa9a', s, .7, .6, .5, photo='concrete_floor_worn_001')
# bitume humide : granulats, fissures, zones lisses
g = grain(1.1); g /= g.std(); a, b = fbm(3), fbm(12); d, e, k = cells(16000); k2 = cracks(9, .0035, .6); wet = ss(.5, .66, a*.75+b*.25)
ph = scan('asphalt_02', '5a5551', 1.3); c = (ph[0] if ph else rgb('45403d'))*(.72+.5*b[..., None]); c *= (1+.13*np.clip(g, -2, 2)*(1-.6*wet))[..., None]; st = rng.random(16000)[k]; c = mix(c, rgb('77706a'), (st > .93)*(0 if ph else .4)*(1-wet)); patch = ss(.6, .63, fbm(3, 2)); c *= (1-.16*patch)[..., None]; c = mix(c, rgb('17151a'), k2*.85); c *= (1-.36*wet)[..., None]
h = (.02*g+.06*(1-ss(0, .02, d)))*(1-.85*wet)*(.15 if ph else 1)-k2*.12+b*.06; save('asphalt', c, h, .84-.62*wet+.08*(b-.5), 4., ph=ph and (ph[0], ph[1]*(1-.8*wet)[..., None], ph[2]))
# peinture au sol usée (transparence découpée)
w = fbm(10, 6); al = ss(.33, .36, w)*(1-cracks(14, .006, .7)); save('paint', rgb('d8d0c2')*(.75+.4*fbm(14))[..., None], fbm(40, 3)*.05, np.full((N, N), .7), 3, alpha=al)
# bois : planches
bd = 6; i = (Y*bd).astype(int); fr = fbm(3, 5, 48); tone = rng.random(bd)[i]; gap = 1-ss(0, .012, np.minimum((Y*bd) % 1, 1-(Y*bd) % 1)/bd*2); gr = np.stack([np.roll(fr[..., None][:, :, 0], q*171, 1) for q in range(bd)])[i, (Y*N).astype(int), (X*N).astype(int)]
c = mix(rgb('8a6c50'), rgb('644b36'), ss(.3, .75, gr))*(.8+.35*tone)[..., None]; c = mix(c, rgb('9a8f80'), ss(.5, .8, fbm(5))*.35); c = mix(c, rgb('1c140e'), gap*.9); save('wood', c, gr*.14-gap*.3, .78+.1*(gr-.5), 5)
# rideau métallique / tôle ondulée
def metalsheet(name, base, n, prof, rust=.3, rough=.5, metal=.6):
    p = (Y*n) % 1; h = prof(p); r = ss(.56, .72, fbm(5, 6))*rust*2; c = mix(rgb(base)*(.8+.3*fbm(8))[..., None], rgb('6b4128')*(.7+.6*fbm(30, 3))[..., None], np.clip(r, 0, 1)); c *= (.72+.28*ss(0, .2, p)*ss(0, .2, 1-p))[..., None]; c = mix(c, rgb('4a4038'), ss(.55, .8, fbm(30, 4, 3))*.45)
    save(name, c, h+fbm(40, 3)*.02, rough+.35*np.clip(r, 0, 1)+.1*(fbm(9)-.5), 9, np.where(r > .4, 0, metal))
metalsheet('shutter', '8f8a82', 12, lambda p: .10*np.sin(np.pi*p)**.5, .22)
metalsheet('corrugated', '7f97a8', 10, lambda p: .10*np.sin(2*np.pi*p), .28); metalsheet('container', '35587a', 8, lambda p: .12*ss(.1, .25, p)*ss(.1, .25, 1-p), .35, .6, .2)
# tissu de store, métal peint, carrosserie
wv = .5+.5*np.sin(X*2*np.pi*170)*np.sin(Y*2*np.pi*170); f = fbm(5); c = mix(rgb('a3362f'), rgb('c4685a'), ss(.45, .8, f)*.6)*(.85+.2*wv)[..., None]; c = mix(c, rgb('5b2420'), ss(.55, .85, fbm(24, 4, 3))*.5); save('fabric', c, wv*.02+f*.1, np.full((N, N), .86), 4)
r = ss(.62, .72, fbm(9, 6)); save('metal', mix(rgb('4b4744')*(.8+.35*fbm(8))[..., None], rgb('6e4429'), r*.8), fbm(40, 3)*.05+r*.03, .55+.3*r, 4, np.where(r > .5, 0, .5))
save('bark', mix(rgb('6b5a48'), rgb('2f261d'), ss(.35, .65, fbm(20, 5, 3))), fbm(20, 5, 3)*.35, np.full((N, N), .92), 6)
save('soil', mix(rgb('6d5a44'), rgb('3a2f24'), fbm(14)), fbm(30, 5)*.2, np.full((N, N), .95), 5)
# ---------- feuillages : grappes sur fond transparent ----------
def leaf(im, al, nz, x, y, L, w, ang, col):
    t = np.linspace(0, 1, 14); wd = w*np.sin(np.pi*t**.8); dx, dy = np.cos(ang), np.sin(ang); m = np.stack([x+dx*L*t, y+dy*L*t], 1); q = np.array([-dy, dx]); P = np.concatenate([m+q*wd[:, None], (m-q*wd[:, None])[::-1]])
    cv2.fillPoly(im, [(P*16).astype(int)], col, cv2.LINE_AA, 4); cv2.fillPoly(al, [(P*16).astype(int)], 255, cv2.LINE_AA, 4); half = np.concatenate([m, (m-q*wd[:, None])[::-1]]); cv2.fillPoly(im, [(half*16).astype(int)], tuple(v*.82 for v in col), cv2.LINE_AA, 4)
def foliage(name, cols, n, L, w, stems=26, bg='3c4426', flower=None):
    im = np.full((N, N, 3), [int(bg[i:i+2], 16) for i in (4, 2, 0)], 'u1').copy(); al = np.zeros((N, N), 'u1'); c0 = np.array([N/2, N*.94]); r2 = np.random.default_rng(3)
    for s in range(stems):
        a = -np.pi/2+r2.normal(0, .75); LL = N*r2.uniform(.4, .8); p = c0+(r2.normal(0, 40), 0); prev = p.copy()
        for k in range(16):
            a += r2.normal(0, .09); p = p+np.array([np.cos(a), np.sin(a)])*LL/16
            if not (60 < p[0] < N-60 and 60 < p[1] < N-10): break
            cv2.line(im, tuple(prev.astype(int)), tuple(p.astype(int)), (45, 66, 82), 4, cv2.LINE_AA); cv2.line(al, tuple(prev.astype(int)), tuple(p.astype(int)), 255, 4, cv2.LINE_AA); prev = p.copy()
            for q in range(n):
                sh = (.55+.45*k/16)*r2.uniform(.75, 1.15); col = cols[r2.integers(len(cols))]
                if flower and k > 7 and r2.random() < .75: col = flower[r2.integers(len(flower))]
                h = [int(col[i:i+2], 16)*sh for i in (4, 2, 0)]; l = L*r2.uniform(.7, 1.2); leaf(im, al, None, *p, l, w*r2.uniform(.8, 1.2), a+r2.choice((-1, 1))*r2.uniform(.3, 1.2), tuple(min(255, v) for v in h))
    A = al/255.; hh = gaussian_filter(im.mean(2)/255., 1.5); globals().update(); save(name, im[..., ::-1].astype(float), hh*.25, np.full((N, N), .97), 3, alpha=A)
foliage('olive', ('7d8658', '66703f', '949c74', '525c34', 'a3a982'), 4, 62, 9, 34); foliage('ivy', ('4d6330', '5f7a38', '38491f', '708844'), 3, 58, 24, 24, '26301a'); foliage('bougain', ('4d6330', '5f7a38'), 3, 54, 23, 26, '4a2338', ('c2337f', 'd94f97', 'a82468', 'e070ac')); foliage('grass', ('7c8a3c', '97a04f', '5d6c2c'), 1, 190, 5, 60)
im = np.full((N, N, 3), (30, 52, 46), 'u1').copy(); al = np.zeros((N, N), 'u1'); r2 = np.random.default_rng(5)   # palme : nervure de bas en haut
for k in range(64):
    t = k/63; y = N*(.97-.9*t); L = N*.43*np.sin(np.pi*(.12+.8*t))**.7
    for s in (-1, 1): h = np.array([r2.uniform(60, 82), r2.uniform(112, 146), r2.uniform(98, 130)])*r2.uniform(.7, 1.08); leaf(im, al, None, N/2, y, L*r2.uniform(.9, 1.06), 9.5, -np.pi/2+s*(1.15-.65*t+r2.normal(0, .04)), tuple(h*np.array([.8, 1, 1])))
cv2.line(im, (N//2, N), (N//2, int(N*.08)), (70, 110, 130), 12, cv2.LINE_AA); cv2.line(al, (N//2, N), (N//2, int(N*.08)), 255, 12, cv2.LINE_AA); save('palm', im[..., ::-1].astype(float), gaussian_filter(im.mean(2)/255., 1.5)*.25, np.full((N, N), .9), 3, alpha=al/255.)
