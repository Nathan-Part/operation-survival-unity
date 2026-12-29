"""Berline anguleuse des années 70-80 pour la map Urban, sans marque.
blender -b --factory-startup --python tools/city_car.py -- sortie.glb [saleté 0..1, défaut 1]

Design inspiré de « Dirty car » de 3D Error 404 (CC BY) ; tout le maillage et les textures sont produits ici."""
import sys, math, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import city_car_kit as K
from city_car_kit import *
ARG = sys.argv[sys.argv.index('--')+1:]; DIRT = float(ARG[1]) if len(ARG) > 1 else 1.
XF, XR, RW, RA = 1.42, -1.20, .305, .350          # essieux, rayon de roue, rayon de passage

# ---------- forme ----------
DECK = curve([-2.3, -2.12, -1.8, -1.45, -.4, .5, .9, 1.3, 1.7, 2.0, 2.2], [.942, .955, .972, .980, .958, .945, .935, .900, .856, .812, .775])
NOSE = curve([.1, .22, .34, .50, .60, .77, .82, 1.0], [1.98, 2.03, 2.06, 2.075, 2.080, 2.100, 2.095, 2.05])
TAIL = curve([.1, .22, .34, .50, .62, .85, .95, 1.1], [1.98, 2.04, 2.08, 2.10, 2.105, 2.125, 2.13, 2.12])
SIDE = curve([.1, .2, .32, .5, .70, .795, .83, .95, 1.1], [.775, .800, .822, .838, .846, .846, .836, .800, .74])
PLAN = curve([-2.3, -1.9, -1.4, -.6, .4, 1.2, 1.7, 2.3], [.050, .024, .008, 0, 0, .006, .020, .050])
def field(p):
    x, y, z = p[..., 0], np.abs(p[..., 1]), p[..., 2]; w = SIDE(z)-PLAN(x)
    for cx in (XF, XR): w = w+.016*np.exp(-((np.hypot(x-cx, z-RW)-RA)/.032)**2)
    top = (z-DECK(x)+.030*(y/.8)**2.4-.007*step(.47, .42, y)*step(.75, 1.05, x))*.98            # bossage central du capot
    ends = smax((x-NOSE(z)+.075*(y/.85)**2.4)*.98, (-x-TAIL(z)+.060*(y/.85)**2.6)*.98, .05)
    low = smax(smax(smax(y-w, top, .055), ends, .085), .185+.050*(step(1.72, 2.0, x)+step(-1.55, -1.95, x))-z, .05)
    ws = (x-.90+.09*y*y+(z-.935)*1.50)*.555; rw = (-x-1.45+.07*y*y+(z-.98)*1.72)*.503          # pare-brise, lunette
    roof = z-1.388+.030*((x+.22)/.55)**2+.040*(y/.6)**2
    gs = (y-(.768-.44*(z-.95)-.020*((x+.20)/1.0)**2))*.915
    cab = smax(smax(smax(smax(ws, rw, .05), roof, .065), gs, .065), .7-z, .05)
    return smin(low, cab, .022)
K.field = field

X, Y, Z = (lambda p: p[..., 0]), (lambda p: np.abs(p[..., 1])), (lambda p: p[..., 2]); far = lambda c, v: np.where(c, v, .5)
side2 = lambda f, y0=.42: (lambda p: far(Y(p) > y0, f(X(p), Z(p))))
front2 = lambda f, x0=1.9: (lambda p: far(X(p) > x0, f(Y(p), Z(p)))); rear2 = lambda f, x0=-1.95: (lambda p: far(X(p) < x0, f(Y(p), Z(p))))
DLO = side2(poly([(.725, .955), (.245, 1.310), (-.22, 1.332), (-.79, 1.314), (-1.145, .985), (-.3, .966)], .02), .45)
SW1 = side2(poly([(.640, .976), (.235, 1.290), (-.165, 1.311), (-.205, .983)], .012), .45)
SW2 = side2(poly([(-.258, .984), (-.218, 1.312), (-.655, 1.298), (-.690, .993)], .012), .45)
SW3 = side2(poly([(-.716, .994), (-.682, 1.297), (-.780, 1.292), (-1.095, 1.001)], .012), .45)
def screen(s, x0, pts, r, k): f = poly(pts, r); return lambda p: far((s*(X(p)-x0) > 0) & (Z(p) > .92), f(p[..., 1], Z(p)+k*p[..., 1]**2))
WS = screen(1, .20, [(-.70, .968), (.70, .968), (.555, 1.352), (-.555, 1.352)], .035, .05); RG = screen(-1, -.72, [(-.66, 1.025), (.66, 1.025), (.545, 1.340), (-.545, 1.340)], .045, .04)
D1 = side2(poly([(.80, .262), (.80, .950), (.275, 1.336), (-.212, 1.358), (-.212, .262)], .02), .4)
D2 = side2(poly([(-.212, .262), (-.212, 1.358), (-.80, 1.340), (-1.165, .995), (-1.140, .86), (-1.045, .72), (-.90, .60), (-.815, .46), (-.80, .262)], .02), .4)
def hood(p): return np.maximum.reduce([Y(p)-.735+.03*np.clip(X(p)-1, 0, 2)**2, .905-X(p)-.09*Y(p)**2, .779-Z(p)])
def trunk(p): return np.maximum.reduce([Y(p)-.655, X(p)+1.50-.07*Y(p)**2, .632-Z(p)])
_fu = box2(-1.70, -1.535, .665, .80, .025); FUEL = lambda p: far(Y(p) > .5, _fu(X(p), Z(p)))
GAP = lambda p: np.min([np.abs(D1(p)), np.abs(D2(p)), np.abs(hood(p)), np.abs(trunk(p)), np.abs(FUEL(p))], 0)-.0026
PANEL = lambda p: np.maximum(np.abs(Z(p)-.682)-.084, 1.955-X(p))                                # bandeau noir : calandre, phares, clignotants
IND = lambda p: np.maximum.reduce([np.abs(Z(p)-.682)-.070, .742-Y(p), 1.970-X(p)])
H1, H2 = front2(box2(.420, .568, .614, .750, .018)), front2(box2(.582, .730, .614, .750, .018)); GR = front2(box2(-.4, .404, .612, .752, .008))
TLB = lambda p: np.maximum.reduce([np.abs(Z(p)-.752)-.088, .395-Y(p), X(p)+1.985]); TLG = lambda p: TLB(p)+.012
MARK = side2(box2(1.735, 1.805, .690, .722, .010), .5)
ARCH = lambda cx: (lambda p: far(Y(p) > .5, np.hypot(X(p)-cx, Z(p)-RW)-RA)); SILL = lambda p: Z(p)-.225

# ---------- repères de texture ----------
S = 455                                                                                          # pixels par mètre dans l'atlas de carrosserie (2048)
def uv_paint(T, n):
    """Projection par la face dominante : flanc (commun aux deux côtés), dessus, avant, arrière."""
    x, y, z = T[..., 0], T[..., 1], T[..., 2]; a = np.abs(n); k = np.where((a[:, 1] >= a[:, 0]) & (a[:, 1] >= a[:, 2]*.9), 0, np.where(a[:, 2] >= a[:, 0], 1, np.where(n[:, 0] > 0, 2, 3)))[:, None]
    u = np.choose(k, [(x+2.25)*S, (x+2.25)*S, (y+.9)*S, (y+.9)*S+1024]); v = np.choose(k, [(1.42-z)*S, 622+(y+.9)*S, 1445+(1.32-z)*S, 1445+(1.32-z)*S]); return np.stack([u/2048, 1-v/2048], -1)
def grime(p):
    """Saleté entre 0 et 1 selon la position : bas de caisse, projections derrière les roues, pare-chocs."""
    x, z = p[..., 0], p[..., 2]; g = .92*step(.52, .20, z)+.10*step(.95, .5, z)
    for cx in (XF, XR): d = np.hypot(x-cx, z-RW); g = np.maximum(g, .85*np.exp(-np.maximum(d-RA, 0)/.045)*step(.85, .45, z)); g = np.maximum(g, .55*np.exp(-((x-cx+.45)/.20)**2)*step(.62, .30, z))
    return np.clip(g, 0, 1)
SW = dict(black=((.022, .022, .023), 0, .58), rubber=((.026, .025, .024), 0, .86), chrome=((.62, .62, .62), 1, .22), wheel=((.40, .40, .39), .75, .42), dark=((.018, .017, .016), 0, .85), seat=((.085, .070, .055), 0, .92), dash=((.040, .037, .034), 0, .75), liner=((.30, .28, .25), 0, .95), red=((.36, .008, .008), 0, .16),
          amber=((.80, .27, .02), 0, .16), white=((.72, .72, .70), 0, .22), steel=((.20, .19, .18), .8, .5), plate=((.72, .72, .68), 0, .45), lamp=((.95, .97, 1), .9, .10), reflect=((.62, .64, .66), 1, .20), seat2=((.13, .11, .085), 0, .95), bumper=((.030, .029, .028), 0, .50), hub=((.050, .049, .047), .3, .45), mirror=((.70, .74, .78), 1, .05), glow=((.55, .58, .60), 1, .25))
NAMES = list(SW); CLEAN = {'dark', 'seat', 'dash', 'liner', 'seat2', 'mirror', 'lamp'}
def uv_trim(T, n, sw):
    """Chaque matière a sa case : abscisse = grain, ordonnée = degré de saleté."""
    i = NAMES.index(sw); q = (T[..., 0]*2.3+T[..., 1]*1.7+T[..., 2]*3.1) % 2; q = np.where(q > 1, 2-q, q); g = np.zeros(T.shape[:2]) if sw in CLEAN else grime(T)
    if sw in ('wheel', 'hub', 'rubber', 'steel'): g = np.full(T.shape[:2], .0 if sw == 'rubber' else .16); q = q if sw != 'rubber' else np.clip(np.abs(T[..., 1])*4-2.4, 0, 1)
    return np.stack([(i % 8+.06+.88*q)/8, 1-(i//8+.05+.90*g)/4], -1)
K.uv_paint, K.uv_trim = uv_paint, uv_trim

# ---------- carrosserie ----------
V, Q = surface_net([-2.3, -.95, .1], [2.3, .95, 1.48], .020); V = project(V, 4); V, F = decimate(V, Q, .032); V = project(V, 4); tag = np.zeros(len(F), int)
V, F, tag, m = cut(V, F, tag, lambda p: p[:, 1], snap=.004); F, tag = F[~m], tag[~m]; V[np.abs(V[:, 1]) < .004, 1] = 0
V, F, tag = refine(V, F, tag, [DLO, SW1, SW2, SW3, WS, RG, GAP, PANEL, TLB, ARCH(XF), ARCH(XR)], .10); V, F, tag = refine(V, F, tag, [H1, H2, IND, TLB, FUEL, MARK, ARCH(XF), ARCH(XR)], .05)
print('base', len(F), 'volume', np.sum(facen(V, F)*V[F].mean(1))/6)
NM = ['paint', 'gone', 'dlo', 'glass', 'scr', 'panel', 'hl', 'ind', 'grille', 'tail', 'taillens', 'gap', 'under', 'mark']; R = {n: i for i, n in enumerate(NM)}
def region(f, name, only=('paint',), **k):
    global V, F, tag
    V, F, tag, m = cut(V, F, tag, f, **k); tag[m & np.isin(tag, [R[o] for o in only])] = R[name]
for c in (XF, XR): region(ARCH(c), 'gone')
region(SILL, 'under'); region(DLO, 'dlo'); region(WS, 'scr'); region(RG, 'scr')
for f in (SW1, SW2, SW3): region(f, 'glass', ('dlo',))
for f in (WS, RG): region(lambda p, f=f: f(p)+.013, 'glass', ('scr',))
region(PANEL, 'panel'); region(IND, 'ind', ('panel',)); region(H1, 'hl', ('panel',)); region(H2, 'hl', ('panel',)); region(GR, 'grille', ('panel',))
region(TLB, 'tail'); region(TLG, 'taillens', ('tail',)); region(MARK, 'mark')
for f in (D1, D2, hood, trunk, FUEL): V, F, tag, _ = cut(V, F, tag, f, snap=.0003)      # axe des joints d'abord : sans lui, une bande de 5 mm échappe aux grands triangles
region(GAP, 'gap', snap=.0004)
print('decoupe', len(F))
def faces(*n): return F[np.isin(tag, [R[i] for i in n])]
def put(mat, f, sw='black', off=0.0): v, i = compact(V, f); n = normal(v); both(mat, v+n*off, i, n, sw)
def inset(f, depth, floor, wall, start=0.0, direction=None):
    """Enfonce une zone de start à depth ; les parois relient les deux bords."""
    if not len(f): return
    v, i = compact(V, f); n = normal(v); d = -n if direction is None else np.asarray(direction, float); a, w = v-n*start, v+d*depth
    if floor: both('trim', w, i, n if direction is None else smooth_normals(w, i), floor)
    E = np.array([e for e in boundary(i) if not (abs(v[e[0], 1]) < 1e-6 and abs(v[e[1], 1]) < 1e-6)])
    if len(E): k = len(v); both('trim', np.concatenate([a, w]), tris(np.stack([E[:, 1], E[:, 0], E[:, 0]+k, E[:, 1]+k], 1)), None, wall)
put('paint', faces('paint')); v, i = decimate(*compact(V, faces('under')), .35); both('trim', v, i, normal(v), 'dark'); put('trim', faces('gap'), 'dark', -.0015)
inset(faces('dlo', 'scr'), .0015, 'black', 'black'); inset(faces('glass'), .006, None, 'black'); put('glass', faces('glass'), off=-.005)
inset(faces('mark'), -.004, 'amber', 'amber')
# bandeau avant : fond noir, optiques en retrait, verre
inset(faces('panel', 'hl', 'ind', 'grille'), .014, None, 'black'); put('trim', faces('panel'), 'black', -.014); inset(faces('grille'), .050, 'dark', 'black', .014)
inset(faces('hl'), .058, 'reflect', 'glow', .014, (-1, 0, 0)); inset(faces('ind'), .020, 'amber', 'amber', .014); v, i = compact(V, faces('hl')); n = normal(v); both('glass', v-n*.010, i, n)
at = lambda y, z, s=1, back=0: ray((0, y, z), (s, 0, 0))-np.array([s*back, 0, 0])
def frame(y0, y1, z0, z1, w, back, sw):
    """Cadre rectangulaire en relief suivant la face avant."""
    c = [(y0, z0), (y1, z0), (y1, z1), (y0, z1)]; o = [at(y, z, 1, back) for y, z in c]; ym, zm = (y0+y1)/2, (z0+z1)/2; i = [at(y+math.copysign(w, ym-y), z+math.copysign(w, zm-z), 1, back) for y, z in c]; q = [p-np.array([.02, 0, 0]) for p in i]; l = [p-np.array([.02, 0, 0]) for p in o]
    W = np.array(o+i+q+l); T = tris([(k, (k+1) % 4, (k+1) % 4+4, k+4) for k in range(4)]+[(k+4, (k+1) % 4+4, (k+1) % 4+8, k+8) for k in range(4)]+[(k+12, (k+1) % 4+12, (k+1) % 4, k) for k in range(4)]); T = T if facen(W, T)[0, 0] > 0 else T[:, ::-1]; soft('trim', (W, T), sw, ang=30)
for a, b in ((.414, .574), (.576, .736)):
    frame(a, b, .608, .756, .010, .006, 'black'); c = at((a+b)/2, .682, 1, .040); T = np.linspace(0, math.pi/2, 6)
    v, i = lathe([(-.030*math.cos(t)-.004, max(.050*math.sin(t), 1e-4)) for t in T], 20); v = np.stack([v[:, 1], v[:, 0], v[:, 2]], 1); soft('trim', (v+c, i if facen(v, i)[:, 0].sum() > 0 else i[:, ::-1]), 'reflect'); v, i = outward(lathe([(-math.cos(t)*.013, max(math.sin(t)*.013, 1e-4)) for t in np.linspace(0, math.pi, 7)], 10)); both('trim', v+c-[.006, 0, 0], i, v/.013, 'lamp')
for k in range(7):                                       # lames de calandre
    z = .622+k*.0200; P = np.array([at(y, z, 1, .016) for y in np.linspace(0, .402, 7)]); soft('trim', outward(grid([P+[-.022, 0, .007], P+[0, 0, .0045], P+[0, 0, -.0045], P+[-.022, 0, -.003]]), [1, 0, 0]), 'black', ang=30)
for y in (.0, .20): P = [at(y, z, 1, .022) for z in (.612, .752)]; soft('trim', rbox((np.mean(P, 0)-[.008, 0, 0]), (.012, .007, .14), .002, 1), 'black')
# feux arrière : amovibles par bandes verticales, sous cadre noir
inset(faces('tail', 'taillens'), .010, None, 'black'); put('trim', faces('tail'), 'black', -.010); KEEP = V, F, tag
for a, b, sw in ((.40, .485, 'white'), (.485, .690, 'red'), (.690, 1, 'amber')):
    V, F, tag, _ = cut(*KEEP, lambda p: Y(p)-b); V, F, tag, _ = cut(V, F, tag, lambda p: a-Y(p)); y = V[F].mean(1)[:, 1]; f = F[(tag == R['taillens']) & (y > a) & (y < b)]; inset(f, .003, sw, sw)
V, F, tag = KEEP
for z in (.708, .752, .796): P = np.array([at(y, z, -1, .001) for y in np.linspace(.41, .76, 8)]); soft('trim', outward(grid([P+[0, 0, .003], P+[-.003, 0, 0], P+[0, 0, -.003]]), [-1, 0, 0]), 'red', ang=30)
# doublure intérieure de l'habitacle
f = faces('paint', 'dlo', 'scr', 'gap'); c = V[f].mean(1); f = f[(c[:, 0] < .84) & (c[:, 0] > -1.38) & (c[:, 2] > .30) & ~((c[:, 2] < 1.0) & (c[:, 1] < .62))]; v, i = compact(V, f); v, i = decimate(v, i, .22); n = normal(v); both('trim', v-n*.026, i[:, ::-1], -n, 'liner')

# ---------- passages de roues ----------
for cx in (XF, XR):
    rim = []
    for t in np.linspace(-.30, math.pi+.30, 41):
        x, z = cx+math.cos(t)*RA, RW+math.sin(t)*RA; y = np.linspace(.95, .55, 1200); k = np.nonzero(field(np.stack([np.full_like(y, x), y, np.full_like(y, z)], 1)) < 0)[0]
        if z > .195 and len(k): rim.append([x, y[k[0]], z])
    rim = np.array(rim); n = len(rim); C = np.array([cx, 0, RW]); rad = (rim-C)*[1, 0, 1]; rad /= np.linalg.norm(rad, axis=1, keepdims=True)
    r2 = rim-[0, .028, 0]-rad*.004; r3 = r2+rad*.02; r4 = r3.copy(); r4[:, 1] = .52; T0 = tris([(i, i+1, i+1+n, i+n) for i in range(n-1)])
    for p, q, mat in ((rim, r2, 'paint'), (r2, r3, 'trim'), (r3, r4, 'trim')):
        W = np.concatenate([p, q]); T = T0; nn = smooth_normals(W, T); ref = -np.tile(rad, (2, 1)) if q is not r3 else np.array([0, 1., 0])
        if np.sum(nn*ref) < 0: T = T[:, ::-1]; nn = -nn
        both(mat, W, T, nn, 'dark')
    W = np.concatenate([r4, [C+[0, .52, 0]]]); T = np.array([(i, i+1, n) for i in range(n-1)]); both('trim', W, T if facen(W, T)[0, 1] > 0 else T[:, ::-1], None, 'dark')

# ---------- roues : jantes acier ajourées, flancs hauts ----------
def wheel(cx, cy):
    o = np.array([cx, cy, RW]); face = [0, 1, 0]; out = lambda VF, sw, ang=40: soft('trim', (VF[0]+o, VF[1]), sw, True, ang)
    P = [(-.082, .180), (-.088, .205), (-.092, .240), (-.088, .275), (-.079, .291), (-.068, .3015)]
    for y in (-.036, 0, .036): P += [(y-.005, .305), (y, .297), (y+.005, .305)]
    P += [(.068, .3015), (.079, .291), (.088, .275), (.0905, .262), (.0890, .259), (.0925, .238), (.0910, .215), (.0925, .212), (.0900, .198), (.084, .183)]
    lug = {4, 5, 15, 16}; out(outward(lathe(P, 36, lambda i, j: -.006 if j in lug and i % 2 else 0)), 'rubber', 32)
    out(outward(lathe([(.084, .186), (.090, .187), (.091, .181), (.084, .174), (.062, .168), (.056, .163), (.058, .157)], 30), face), 'wheel'); out(outward(lathe([(.058, .157), (.036, .155)], 30), face), 'wheel')
    out(outward(lathe([(.062, .119), (.066, .112), (.070, .095), (.072, .062), (.064, .055)], 30), face), 'wheel'); out(outward(lathe([(.036, .121), (.062, .119)], 30), face), 'wheel'); out(outward(lathe([(.030, .160), (.030, .110)], 24), face), 'dark')
    for k in range(20):                                  # ponts entre les ajours
        a = 2*math.pi*k/20; e, u = np.array([math.cos(a), 0, math.sin(a)]), np.array([-math.sin(a), 0, math.cos(a)]); g = [[e*r+u*w*(r/.138)+[0, h, 0] for w, h in ((-.0125, .040), (-.0105, yt), (.0105, yt), (.0125, .040))] for r, yt in ((.116, .0635), (.138, .0625), (.160, .0585))]; out(outward(grid(g), face), 'wheel', 35)
    out(outward(lathe([(.064, .058), (.084, .054), (.090, .046), (.091, .0005)], 24), face), 'hub', 35)
    for k in range(4): a = 2*math.pi*(k+.5)/4; v, i = lathe([(.066, .010), (.080, .009), (.081, .0005)], 6); out(outward((v+[math.cos(a)*.077, 0, math.sin(a)*.077], i), face), 'steel', 20)
    for k in range(6): a = 2*math.pi*k/6; out(rbox((math.cos(a)*.030, .091, math.sin(a)*.030), (.030, .008, .011), .002, 1, (0, -a, 0)), 'hub')
for cx in (XF, XR): wheel(cx, .705); soft('trim', tube([(cx, -.6, RW), (cx, .6, RW)], .032, 8), 'dark', False)

# ---------- pare-chocs et baguettes ----------
def girdle(z, s, xe, gap, n=26):
    """Trace le contour de la caisse à la hauteur z, du flanc jusqu'au milieu ; s = 1 avant, -1 arrière."""
    x0 = 1.2; P = []
    for a in np.concatenate([np.linspace(0, .62, 7)[:-1], np.linspace(.62, .98, 13), np.linspace(1.0, math.pi/2, n-19+1)[1:]]): d = (s*math.sin(math.pi/2-a), math.sin(a), 0); P.append(ray((s*x0, 0, z), d))
    P = np.array(P); P = P[s*P[:, 0] > xe]; N = normal(P)*[1, 1, 0]; N /= np.linalg.norm(N, axis=1, keepdims=True); P[0, 1] = 0; N[0] = [s, 0, 0]; return P+N*gap, N
PROF = [(-.030, .058), (.030, .062), (.046, .052), (.050, .030), (.044, .020), (.044, -.012), (.052, -.022), (.050, -.050), (.034, -.062), (-.030, -.058)]
for s, z, xe in ((1, .505, 1.80), (-1, .520, 1.60)):
    P, N = girdle(z, s, xe, .022); P2 = np.concatenate([P[:0:-1]*[1, -1, 1], P]); N2 = np.concatenate([N[:0:-1]*[1, -1, 1], N]); soft('trim', sweep(P2, N2, PROF), 'bumper', False, 32)
    q = ray((0, .43, z), (s, 0, 0)); soft('trim', rbox(q+[s*.045, 0, .004], (.085, .058, .168), .014, 3), 'bumper')
def strip(x0, x1, z, sw='black', h=.022, d=.012):
    P = np.array([ray((x, 0, z), (0, 1, 0), .4, 1.1) for x in np.linspace(x0, x1, 9)]); soft('trim', outward(grid([P+[0, -.003, h], P+[0, d*.75, h*.8], P+[0, d, 0], P+[0, d*.75, -h*.8], P+[0, -.003, -h]]), [0, 1, 0]), sw, ang=25)
    for q, s in ((P[0], 1), (P[-1], -1)): W = q+np.array([(0, -.003, h), (0, d*.75, h*.8), (0, d, 0), (0, d*.75, -h*.8), (0, -.003, -h)]); T = np.array([(0, 1, 2), (0, 2, 3), (0, 3, 4)]); both('trim', W, T if facen(W, T)[0, 0]*s*np.sign(x0-x1) > 0 else T[:, ::-1], None, sw)
for a, b in ((1.045, .806), (.794, -.206), (-.218, -.805)): strip(a, b, .490)

# ---------- accessoires ----------
# rétroviseurs anguleux
c = np.array([.60, .885, 1.010]); soft('trim', rbox(c, (.075, .185, .105), .016, 2, (0, 0, .10), (.80, .92)), 'black'); soft('trim', rbox(c-[.0385, -.004, 0], (.004, .160, .082), .0015, 1, (0, 0, .10), (1, .92)), 'mirror')
soft('trim', tube([(.655, .735, .972), (.640, .790, .975), (.615, .83, .985)], [.026, .020, .017], 8), 'black')
# poignées encastrées et serrures
for x0, z in ((-.035, .868), (-.875, .876)):
    y = ray((x0-.075, 0, z), (0, 1, 0), .4, 1.1)[1]; soft('trim', rbox((x0-.075, y-.004, z), (.165, .016, .044), .006, 2), 'black'); soft('trim', rbox((x0-.075, y+.010, z+.006), (.140, .014, .018), .005, 2), 'chrome')
y = ray((-.12, 0, .775), (0, 1, 0), .4, 1.1)[1]; v, i = lathe([(0, .013), (.005, .012), (.006, .008), (.003, .007), (.003, .0005)], 14); soft('trim', outward((v+[-.12, y-.001, .775], i), [0, 1, 0]), 'black')
# essuie-glaces, gicleurs
on_ws = lambda y, z, off: (lambda p: p+normal(p[None])[0]*off)(ray((0, y, z), (1, 0, 0), 0, 1.3))
for y0, y1 in ((.56, .02), (-.04, -.58)):
    soft('trim', tube([on_ws(y0+(y1-y0)*t, .990+.020*t, .010) for t in np.linspace(0, 1, 9)], .0055, 6), 'black', False); soft('trim', tube([on_ws(y0-.02, .955, .014), on_ws(y0-.10, .972, .024), on_ws((y0+y1)/2, 1.004, .018)], [.012, .008, .006], 6), 'black', False)
for y in (.22,): p = ray((1.02, y, .5), (0, 0, 1), 0, 1); soft('trim', rbox(p+[0, 0, .004], (.022, .016, .010), .003, 1), 'black')
# plaque arrière et son logement, éclairage, échappement, antenne
p = at(0, .735, -1); soft('trim', rbox(p+[-.002, 0, 0], (.010, .56, .135), .004, 1), 'black', False); soft('trim', rbox(p+[-.010, 0, 0], (.006, .52, .11), .002, 1), 'plate', False, 30); q = at(0, .505, 1); soft('trim', rbox(q+[.076, 0, 0], (.006, .52, .11), .002, 1), 'plate', False, 30)
v, i = lathe([(0, .022), (.20, .022), (.202, .020), (.198, .019), (.04, .019), (.04, .001)], 16); soft('trim', outward((np.stack([-v[:, 1]-2.0, v[:, 0]-.50, v[:, 2]+.235], 1), i)), 'steel', False)
p = ray((.86, -.76, .5), (0, 0, 1), 0, .8); soft('trim', tube([p, p+[-.03, 0, .02]], [.012, .008], 8), 'black', False); soft('trim', tube([p+[-.025, 0, .015], p+[-.42, .06, .46]], [.0030, .0016], 6), 'chrome', False)

# ---------- habitacle ----------
T1 = lambda VF, sw: soft('trim', VF, sw, False)
for y in (.35, -.35):
    T1(rbox((.05, y, .47), (.50, .50, .16), .05, 2, (0, -.12, 0)), 'seat'); T1(rbox((-.24, y, .75), (.13, .48, .58), .05, 2, (0, -.24, 0), (.75, .84)), 'seat'); T1(rbox((-.175, y, .73), (.05, .30, .40), .02, 2, (0, -.24, 0)), 'seat2')
    T1(rbox((-.335, y, 1.095), (.08, .25, .15), .035, 2, (0, -.2, 0)), 'seat'); [T1(tube([(-.30, y+d, .97), (-.33, y+d, 1.05)], .006, 6), 'chrome') for d in (-.05, .05)]
T1(rbox((-.82, 0, .47), (.48, 1.24, .18), .05, 2, (0, -.10, 0)), 'seat'); T1(rbox((-1.07, 0, .76), (.14, 1.24, .54), .05, 2, (0, -.34, 0)), 'seat'); T1(rbox((-1.26, 0, .955), (.36, 1.22, .03), .01, 1), 'dash')
T1(rbox((.71, 0, .845), (.36, 1.36, .19), .035, 2, (0, .10, 0)), 'dash'); T1(rbox((.58, .35, .930), (.16, .38, .06), .018, 2), 'dash'); T1(rbox((.36, 0, .48), (.66, .18, .26), .03, 2), 'dash'); T1(rbox((0, 0, .335), (2.2, 1.4, .03), .01, 1), 'dark')
t = math.radians(24); ax = lambda u, v: (.40+v*math.sin(t), .35+u, .885+v*math.cos(t)); T1(tube([ax(math.cos(q)*.19, math.sin(q)*.19) for q in np.linspace(0, 2*math.pi, 29)[:-1]], .012, 8, True), 'black'); T1(rbox((.41, .35, .885), (.045, .13, .09), .015, 2, (0, t, 0)), 'black')
for q in (0, math.pi, -math.pi/2): T1(tube([ax(math.cos(q)*.05, math.sin(q)*.05), ax(math.cos(q)*.185, math.sin(q)*.185)], .011, 6), 'black')
T1(tube([(.41, .35, .875), (.65, .35, .79)], .03, 8), 'black'); T1(rbox((.30, 0, 1.262), (.022, .21, .055), .010, 2), 'black'); T1(tube([(.30, 0, 1.28), (.29, 0, 1.33)], .006, 6), 'black')

# ---------- textures ----------
MUD = np.array([.120, .088, .056])
def paint_maps():
    n = 2048; J, I = np.meshgrid(np.arange(n, dtype=np.float32), np.arange(n, dtype=np.float32)); P = np.zeros((n, n, 3), np.float32); a, b, c = I < 620, (I >= 620) & (I < 1443), I >= 1443
    P[a] = np.stack([J[a]/S-2.25, np.full(a.sum(), .8), 1.42-I[a]/S], -1); P[b] = np.stack([J[b]/S-2.25, (I[b]-622)/S-.9, np.full(b.sum(), .95)], -1)
    P[c] = np.stack([np.where(J[c] < 1024, 2.1, -2.1), (J[c] % 1024)/S-.9, 1.32-(I[c]-1445)/S], -1)
    seam = np.full((n, n), .5, np.float32); q = P[a]; seam[a] = np.minimum(np.abs(D1(q)), np.abs(D2(q))); q = P[b | c]; seam[b | c] = np.minimum(np.abs(hood(q)), np.abs(trunk(q)))
    N1, N2, N3 = noise(n, n, 9, 9, 1, 6), noise(n, n, 60, 60, 2, 4), noise(n, n, 5, 150, 3, 3); lo = grime(P).astype(np.float32); lo[b] = 0; z = P[..., 2]
    d = np.clip(lo*1.05+(N1-.5)*1.1*np.clip(lo*3, 0, 1)+(N2-.5)*.7*np.clip(lo*3, 0, 1), 0, 1)
    d[c] = np.maximum(d[c], lo[c]*.75); d = np.maximum(d, .55*np.exp(-seam/.010)*(.4+N2)); drip = np.where(a, step(.50, .74, N3)*step(.30, .62, N1)*.22*step(1.0, .8, z), 0); film = .10+.16*step(.42, .70, N1)
    chip = (step(.68, .72, N2)*np.exp(-seam/.020)+step(.715, .75, N2)*np.clip(lo*1.5, 0, 1)*np.where(c, .35, 1))*.62; g = np.clip(np.maximum.reduce([d*.88, drip, film]), 0, 1)*DIRT; chip = np.clip(chip, 0, 1)*DIRT
    base = np.array([.37, .37, .355])*(1-.05*DIRT*(N1-.5)[..., None]*2); C = base*(1-g[..., None])+MUD*(.75+.5*N2[..., None])*g[..., None]; C = C*(1-chip[..., None])+np.array([.10, .038, .016])*chip[..., None]
    M = np.zeros((n, n, 3), np.float32); M[..., 0] = 1; M[..., 1] = np.clip(.30+.08*DIRT+.60*g+.4*chip, 0, 1)
    A = np.zeros((n, n, 4), np.float32)
    edge = np.full((n, n), .5, np.float32); q = P[a]; edge[a] = -np.minimum.reduce([SW1(q), SW2(q), SW3(q)]); dust = np.clip(.10+.42*np.exp(-np.maximum(edge, 0)/.030)*N1*1.5+.25*step(.5, .8, N1), 0, .6)
    wx = (P[..., 0]-.86)/.60; arc = np.minimum(np.abs(np.hypot(P[..., 1]-.54, wx*.62)-.30), np.abs(np.hypot(P[..., 1]+.06, wx*.62)-.30)); clean = b & (P[..., 0] > 0) & (arc < .22); dust = np.where(clean, dust*.35, dust+.06*b)*DIRT
    al = .34+.66*dust*.9; A[..., :3] = np.array([.028, .034, .032])*(1-dust[..., None])+np.array([.20, .17, .13])*dust[..., None]; A[..., 3] = al
    return image('voiture_c', C), image('voiture_mr', M[::2, ::2], True), image('vitre_c', A[::2, ::2], ext='png')
def trim_maps():
    C, M = np.zeros((1024, 1024, 3), np.float32), np.zeros((1024, 1024, 3), np.float32); M[..., 0] = 1
    for k, nm in enumerate(NAMES):
        rgb, me, ro = SW[nm]; r, c = k//8*256, k % 8*128; g = np.clip((np.arange(256)/256-.05)/.90, 0, 1)[:, None]; n = noise(256, 128, 14, 10, 20+k, 4); n2 = noise(256, 128, 40, 36, 60+k, 3)
        d = np.clip(g*1.0+(n-.5)*1.3*np.clip(g*3, 0, 1)+(n2-.5)*.6*np.clip(g*3, 0, 1), 0, 1)*.80*DIRT*(nm not in CLEAN); q = np.array(rgb)*(.88+.24*n2[..., None]); C[r:r+256, c:c+128] = q*(1-d[..., None])+MUD*.85*d[..., None]; M[r:r+256, c:c+128, 1] = ro+(.92-ro)*d; M[r:r+256, c:c+128, 2] = me*(1-d)
    return image('garniture_c', C), image('garniture_mr', M, True)
pc, pm, gc = paint_maps(); tc, tm = trim_maps()
export(ARG[0], dict(paint=material('voiture_peinture', pc, pm), trim=material('voiture_garniture', tc, tm), glass=material('voiture_vitre', gc, rough=.12, blend=True)))
