"""blender -b --factory-startup --python vehicle_hx47_mixte.py -- apercu|final sortie.glb : HX-47 d'origine, avec vraies lampes, écrans, pales et moyeu refaits."""
import os; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'vehicle_kit.py'), encoding='utf-8').read())
SEG = 2; VERRE = .86; C.update(metal=(.105, .107, .113), paint=(.017, .0175, .020), steel=(.085, .088, .095))       # noir usé
lampes(7., {'orange': ((4.4, .40, .03), (3.2, .15, .004), (.30, .09, .01)), 'anneau': ((1.7, .20, .012), (1.2, .09, .003), (.20, .05, .01)), 'redl': ((4.6, .19, .02), (3.8, .045, .004), (.25, .02, .01)), 'white': ((3.4, 3.8, 4.2), (.6, 1.4, 2.6), (.5, .6, .7)), 'mark': ((0, 0, 0), (0, 0, 0), (.50, .51, .53)), 'screen': ((.30, .95, 1.25), (.10, .50, .80), (.02, .05, .07)), 'ecran': ((.004, .020, .030), (.004, .020, .030), (.006, .016, .022)), 'lueur': ((.030, .036, .042), (.022, .028, .034), (.16, .165, .175)), 'ambre': ((.16, .060, .004), (.12, .045, .003), (.34, .15, .012)), 'cadran': ((1.3, .30, .03), (1.1, .18, .01), (.08, .03, .01)), 'optique': ((.05, .16, .30), (.02, .05, .12), (.01, .02, .04))})
WARP['Body'] = lambda x, y, z: V(x, y*(1+.15*min(1, max(0, (x+3.35)/.8))), z)       # cabine plus large, raccord exact avec la poutre
ROT, TAIL, GUN = (0, 0, 3.78), (-7.05, 0, 2.55), (4.0, 0, .76); POD = (1.95, 1.38)
def fp(mat, pts, k=0., **o):
    """Panneau de fuselage : normale tournée vers l'extérieur de la section ; k : part vers l'avant."""
    n = len(pts); o.setdefault('t', .04); panel(mat, pts, out=(k, sum(p[1] for p in pts)/n, sum(p[2] for p in pts)/n-1.75), **o)
def rivets(a, b, n, r=.009, off=(0, .004, 0)):
    for i in range(n):
        f = (i+.5)/n; p = [a[j]+(b[j]-a[j])*f for j in range(3)]; d = V(*off).normalized()*.008; tube('steel', p, [p[j]+d[j] for j in range(3)], r, n=6, both=True)
def qframe(q, fu, fv, s, lift=.012):
    """Repère posé sur un panneau (a, b en bas ; d, c en haut), côté s."""
    a, b, c, d = [V(x, y*s, z) for x, y, z in q]; o = a.lerp(b, fu).lerp(d.lerp(c, fu), fv); u = (b-a)*(1 if s > 0 else -1); v = d-a; M = frame(o, u, v); return M @ Matrix.Translation((0, 0, lift))
# ---------- fuselage : sections (quille, bouchain, flanc, épaule, toit) ----------
ST = {4.74: [(.22, 1.17), (.52, 1.22), (.63, 1.45), (.53, 1.62), (.32, 1.69)], 4.25: [(.38, .98), (.72, 1.18), (.86, 1.50), (.76, 1.82), (.50, 1.94)], 3.15: [(.48, .86), (.92, 1.06), (1.08, 1.52), (.97, 2.06), None],
      1.90: [(.50, .82), (.98, 1.04), (1.15, 1.58), (1.04, 2.22), None], .85: [(.50, .82), (1.0, 1.05), (1.17, 1.64), (1.05, 2.34), (.62, 3.05)], -1.05: [(.48, .85), (.92, 1.10), (1.08, 1.70), (.96, 2.40), (.60, 3.08)],
      -2.55: [(.36, 1.15), (.64, 1.36), (.74, 1.86), (.65, 2.42), (.42, 2.88)], -3.35: [(.20, 1.78), (.34, 1.88), (.40, 2.16), (.35, 2.50), (.22, 2.72)]}
X = list(ST); Q = lambda i, j: (X[i], *ST[X[i]][j])
MB = [['dark', 'metal', 'metal', 'paint'], ['paint', 'metal', 'metal', None], ['paint', 'metal', 'metal', None], ['paint', 'paint', 'metal', None], ['paint', 'paint', 'paint', 'metal'], ['paint', 'paint', 'metal', 'paint'], ['paint', 'metal', 'paint', 'metal']]
for i in range(7):
    for j in range(4):
        m = MB[i][j]
        if not m: continue
        a, b, c, d = Q(i, j), Q(i+1, j), Q(i+1, j+1), Q(i, j+1); k = .5 if i == 0 else .1
        if i in (3, 4) and j == 2: fp(m, [a, b, c, d], k)                 # grands panneaux plans : marquage
        elif (i+j) % 2: fp(m, [a, b, c], k); fp('paint' if m == 'metal' and i % 3 else m, [a, c, d], k)
        else: fp(m, [a, b, d], k); fp('metal' if m == 'paint' and j else m, [b, c, d], k)
    a, b = Q(i, 0), Q(i+1, 0); panel('dark', [a, b, (b[0], -b[1], b[2]), (a[0], -a[1], a[2])], both=False, out=(0, 0, -1), t=.04)
    if i >= 4: a, b = Q(i, 4), Q(i+1, 4); panel('paint', [a, b, (b[0], -b[1], b[2]), (a[0], -a[1], a[2])], both=False, out=(0, 0, 1), t=.04)
# nez court : lèvre en casquette, creux sombre dessous
NA, NB = (4.92, .30, 1.51), (4.92, .46, 1.46); fp('metal', [Q(0, 4), Q(0, 3), NB, NA], 2, lift=.004); fp('metal', [Q(0, 3), Q(0, 2), NB], 2); m_ = lambda p: (p[0], -p[1], p[2])
panel('metal', [Q(0, 4), NA, m_(NA), m_(Q(0, 4))], both=False, out=(1, 0, 1)); panel('dark', [NA, (4.74, .30, 1.19), (4.74, -.30, 1.19), m_(NA)], both=False, out=(1, 0, -.6)); fp('paint', [NB, Q(0, 2), Q(0, 1), (4.74, .30, 1.19), NA], 1.5)
strip('metal', (4.93, .47, 1.468), (4.93, -.47, 1.468), .06, .05, (0, 0, 1), both=False, bevel=.010); [strip('steel', (4.885-i*.045, .24, 1.41-i*.055), (4.885-i*.045, -.24, 1.41-i*.055), .018, .05, (0, 0, 1), both=False) for i in range(4)]; bolts_ = [tube('steel', (4.80, y, 1.605), (4.812, y, 1.625), .011, n=6) for y in (-.24, -.08, .08, .24)]
panel('metal', [Q(0, 4), Q(1, 4), m_(Q(1, 4)), m_(Q(0, 4))], both=False, out=(.3, 0, 1)); panel('dark', [(4.64, .20, 1.742), (4.36, .30, 1.884), (4.36, -.30, 1.884), (4.64, -.20, 1.742)], both=False, out=(.4, 0, 1), lift=.012, back=False)
for i in range(4): strip('steel', (4.60-i*.066, .20, 1.782+i*.034), (4.60-i*.066, -.20, 1.782+i*.034), .03, .012, (1, 0, 0), both=False)
# ---------- verrière ----------
W0, S1, S2, S3, S4, T4 = Q(1, 4), Q(1, 3), Q(2, 3), Q(3, 3), Q(4, 3), Q(4, 4); R1, R2, R3 = (2.80, .48, 2.76), (1.95, .58, 3.0), (1.35, .61, 3.04); B3 = (1.35, 1.045, 2.285); M2 = (3.42, .80, 2.17)
fp('metal', [W0, S1, S2, M2], .3); GL = lambda q, o=(.3, 1, .6): glassp(q, True, o)
glassp([W0, R1, (R1[0], -R1[1], R1[2]), (W0[0], -W0[1], W0[2])], False, (1, 0, 1)); glassp([R1, R2, (R2[0], -R2[1], R2[2]), (R1[0], -R1[1], R1[2])], False, (.2, 0, 1)); GL([W0, M2, R1]); GL([M2, S2, S3, R2, R1]); GL([S3, B3, R3, R2])
F = lambda a, b, m='metal', w=.075, up=(0, .5, 1): strip(m, a, b, w, .055, up, bevel=.009)
F(W0, R1); F(R1, R2); F(M2, R1, 'paint'); F(S3, R2, 'metal', .085, (1, 0, 0)); F(M2, W0, 'paint', .06); F(S2, M2, 'paint', .07); F(S2, S3, 'metal', .07); F(S3, B3, 'paint', .07); F(R2, R3, 'metal', .08); F(B3, R3, 'paint', .10, (1, 0, 0))
strip('metal', W0, (W0[0], -W0[1], W0[2]), .07, .05, (1, 0, .4), both=False, bevel=.008); strip('paint', R1, (R1[0], -R1[1], R1[2]), .08, .05, (1, 0, 0), both=False, bevel=.008); strip('dark', (3.55, 0, 2.36), (2.80, 0, 2.79), .03, .03, (0, 1, 0), both=False); strip('paint', (2.80, 0, 2.785), (1.95, 0, 3.02), .05, .04, (0, 1, 0), both=False)
for s in (1, -1): strip('dark', (4.20, s*.10, 1.985), (3.72, s*.34, 2.275), .018, .016, both=False)
_in = lambda p: (p[0]-.05, p[1]*.90, p[2]-.055)
for a, b in ((W0, R1), (M2, R1), (R1, R2), (S3, R2), (S2, S3), (M2, W0), (S2, M2)): strip('lueur', _in(a), _in(b), .075, .018, (0, .5, 1))
strip('lueur', _in(R1), _in((R1[0], -R1[1], R1[2])), .08, .018, (1, 0, 0), both=False); strip('lueur', (2.80, 0, 2.735), (1.95, 0, 2.965), .05, .018, (0, 1, 0), both=False)
fp('metal', [B3, S4, T4, R3]); panel('paint', [R2, R3, T4, (T4[0], -T4[1], T4[2]), (R3[0], -R3[1], R3[2]), (R2[0], -R2[1], R2[2])], both=False, out=(0, 0, 1), t=.04)
# hublots bas, lames rouges, marquages, triangle d'alerte
def inset(q, k): c = [sum(p[j] for p in q)/len(q) for j in range(3)]; return [tuple(c[j]+(p[j]-c[j])*k for j in range(3)) for p in q]
low = [(3.95, .88, 1.60), (3.20, 1.045, 1.64), (3.05, 1.005, 1.90), (3.72, .885, 1.84)]; fp('dark', low, .2, lift=.030, back=False); q = inset(low, .82); GL([(x, y+.034, z) for x, y, z in q])
fp('dark', [(4.74, .655, 1.425), (4.03, .945, 1.470), (4.00, .925, 1.590), (4.66, .665, 1.520)], .6, lift=.020, t=.03, back=False, bevel=.006); lamp('redl', [(4.68, .690, 1.468), (4.42, .800, 1.492), (4.09, .952, 1.530)], [.026, .046, .062], (.42, 1, .42), .008, True, .010); lamp('redl', [(4.66, .688, 1.436), (4.36, .815, 1.452)], .008, (.42, 1, .20), .003, True, .004)
red = [(2.62, 1.125, 1.46), (2.40, 1.13, 1.47), (2.15, 1.075, 1.22), (2.34, 1.07, 1.21)]; fp('dark', inset(red, 1.35), 0, lift=.018, back=False); fp('red', red, 0, lift=.024, t=.02, back=False, bevel=.004); lamp('redl', [(2.525, 1.182, 1.442), (2.265, 1.110, 1.232)], [.050, .030], (0, 1, -.12), .008, True, .012); lamp('redl', [(2.40, 1.176, 1.455), (2.225, 1.150, 1.450)], .014, (0, 1, -.1), .004, True, .005)
D = [Q(4, 2), Q(5, 2), Q(5, 3), Q(4, 3)]; E_ = [Q(3, 2), Q(4, 2), Q(4, 3), Q(3, 3)]
for s in (1, -1):
    emblem(.44, qframe(E_, .60, .52, s)); text('HX-47', .27, qframe(D, .27, .38, s)); text('ORION', .06, qframe(D, .62, .17, s))
    f = qframe([(3.2, .92, 1.07), (2.4, .955, 1.05), (2.4, 1.12, 1.56), (3.2, 1.075, 1.51)], .5, .35, s, .03)
    bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in ((-.042, -.033, 0), (.042, -.033, 0), (0, .042, 0))]); bm.transform(f); add(bm, 'ambre', 0, orient=False); text('!', .046, f @ Matrix.Translation((0, -.024, .002)), 'dark')
rivets((.75, 1.165, 1.72), (-.95, 1.075, 1.78), 11); rivets((.75, 1.062, 2.27), (-.95, .972, 2.33), 11); rivets((1.8, 1.155, 1.65), (.95, 1.17, 1.70), 6); rivets((3.05, 1.09, 1.58), (2.0, 1.15, 1.64), 7); rivets((3.05, .945, 1.12), (.95, 1.01, 1.11), 13)
for x0, z0 in ((1.55, 1.18), (-.35, 1.22)): fp('dark', [(x0, 1.025, z0), (x0-.62, 1.02, z0+.01), (x0-.56, 1.105, z0+.32), (x0-.10, 1.115, z0+.31)], 0, lift=.02, back=False); [strip('steel', (x0-.10-i*.09, 1.055, z0+.03), (x0-.13-i*.09, 1.125, z0+.27), .03, .015, (1, 0, 0)) for i in range(6)]
lamp('redl', [(.64, 1.062, 1.000), (.26, 1.062, 1.000)], .030, (0, 1, 0), .007, True, .010); box('dark', .22, .68, .98, 1.035, .955, 1.04, .008, True)
for i in range(7):
    for j in (1, 2):
        if j == 2 and i in (1, 3, 4): continue
        a, b, c, d = Q(i, j), Q(i+1, j), Q(i+1, j+1), Q(i, j+1); T_ = ([a, b, c], [a, c, d]) if (i+j) % 2 else ([a, b, d], [b, c, d])
        for n_, t_ in enumerate(T_):
            if (i+j+n_) % 3 != 1: fp(('metal', 'paint')[(i+n_) % 2], inset(t_, .56), .1, lift=.020, t=.03, back=False, bevel=.010)
for x0, x1, z0, z1, y0, y1 in ((-.42, -1.95, 1.98, 2.17, 1.02, 1.44), (-.62, -1.75, 2.17, 2.30, .98, 1.30)):
    for s in (1, -1): loft('metal' if z0 < 2.1 else 'paint', [[V(x, s*y, z) for y, z in ((y0-.25, z0), (y1-e_, z0), (y1-e_*.4, (z0+z1)/2), (y1-.14-e_, z1), (y0-.25, z1))] for x, e_ in ((x0+.10, .16), (x0-.06, .0), (x1+.10, .0), (x1-.12, .20))], .012, 2)
for x0, x1, z0, z1 in ((2.02, 1.18, 1.16, 1.50), (.62, -.10, 1.20, 1.54)):
    fp('dark', [(x0, 1.02, z0), (x1, 1.04, z0+.02), (x1+.10, 1.145, z1), (x0-.14, 1.135, z1)], 0, lift=.024, back=False); [strip('metal', (x0-.20-i*.13, 1.075, z0+.05), (x0-.27-i*.13, 1.165, z1-.05), .05, .02, (1, 0, 0), bevel=.004) for i in range(4)]
# ---------- capteurs du nez, support du canon ----------
box('dark', 4.24, 4.64, -.26, .26, .92, 1.24, .02); beam_ = loft('paint', [[V(x, y, z) for y, z in ((-w, .97), (-w+.07, .90), (w-.07, .90), (w, .97), (w, 1.16), (w-.06, 1.22), (-w+.06, 1.22), (-w, 1.16))] for x, w in ((4.44, .31), (4.80, .34), (4.90, .30))], .016, 2)
for y, z, r, m in ((.17, 1.115, .092, 'optique'), (-.065, 1.135, .070, 'dark'), (-.20, 1.03, .072, 'dark'), (.02, .975, .046, 'dark'), (.20, .965, .036, 'dark')): tube('steel', (4.87, y, z), (4.965, y, z), r, r*.94, n=24, hole=r*.72, bevel=.003); tube(m, (4.87, y, z), (4.915, y, z), r*.70, n=18)
[lamp(m_c, [(4.926, y+r_*math.cos(i*math.pi/12), z+r_*math.sin(i*math.pi/12)) for i in range(24)], w_, (1, 0, 0), .003, False, 0, closed=True) for y, z, r_, w_, m_c in ((-.20, 1.03, .044, .009, 'orange'), (.17, 1.115, .030, .007, 'screen'), (.20, .965, .018, .008, 'redl'))]
strip('metal', (4.93, .30, 1.235), (4.93, -.30, 1.235), .10, .022, (1, 0, 0), both=False, bevel=.005); [box('metal', 4.52, 4.80, *sorted((s*.335, s*.362)), .97, 1.15, .010) for s in (1, -1)]; [tube('steel', (4.66, s*.36, 1.06), (4.66, s*.378, 1.06), .05, n=16) for s in (1, -1)]
for s in (1, -1): tube('paint', (4.36, s*.46, 1.04), (4.56, s*.46, 1.04), .11, .09, n=10, bevel=.01); tube('dark', (4.56, s*.46, 1.04), (4.60, s*.46, 1.04), .065, n=12)
tube('dark', (3.72, 0, .70), (3.72, 0, .98), .23, .28, n=16, bevel=.012); box('paint', 3.45, 4.02, -.17, .17, .64, .87, .03); box('dark', 3.30, 3.62, .14, .32, .66, .88, .02); strip('steel', (3.45, .25, .86), (3.35, .36, 1.02), .07, .05, both=False, bevel=.006); tube('steel', (3.95, 0, .895), (4.55, 0, .895), .030, n=10); [strip('dark', (x, 0, .80), (x, 0, .90), .05, .05, (1, 0, 0), both=False) for x in (4.10, 4.42)]
with grp('Gun_Barrel'), at(*GUN):
    for i in range(6): a = i*math.pi/3; tube('steel', (0, .056*math.cos(a), .056*math.sin(a)), (1.28, .056*math.cos(a), .056*math.sin(a)), .021, n=10, hole=.013)
    for x, r, w in ((-.02, .105, .16), (.42, .092, .05), (.82, .092, .05), (1.18, .098, .09)): tube('dark' if w > .1 else 'steel', (x, 0, 0), (x+w, 0, 0), r, n=20, bevel=.006)
    tube('steel', (0, 0, 0), (1.2, 0, 0), .022, n=8)
# ---------- turbines ----------
for s in (1, -1):
    with at(0, s*1.02, 2.72):
        hexa = lambda x, k, dz=0.: [V(x, s*y*k, z*k+dz) for y, z in ((-.36, -.30), (.16, -.34), (.40, -.08), (.38, .16), (.14, .36), (-.36, .36))]
        loft('metal', [hexa(1.10, .80, -.02), hexa(.62, 1.02), hexa(-.30, 1.06)], .014); loft('paint', [hexa(-.32, 1.03), hexa(-.95, 1.04), hexa(-1.55, .92)], .014); loft('metal', [hexa(-1.57, .90), hexa(-2.05, .74, .02)], .012); loft('dark', [hexa(-.28, .98), hexa(-.34, .98)], 0); loft('dark', [hexa(-1.54, .86), hexa(-1.6, .86)], 0)
        loft('dark', [hexa(1.105, .66, -.02), hexa(1.112, .66, -.02)], 0); loft('steel', [hexa(1.10, .82, -.02), hexa(1.18, .78, -.02), hexa(1.18, .66, -.02), hexa(1.10, .66, -.02)], .004, caps=False)
        for i in range(6): box('steel', 1.112, 1.150, *sorted((s*-.22, s*.23)), -.20+i*.068, -.178+i*.068, .003)
        loft('steel', [hexa(-2.05, .68, .02), hexa(-2.20, .62, .02), hexa(-2.20, .52, .02), hexa(-2.05, .52, .02)], .004, caps=False); loft('dark', [hexa(-2.055, .50, .02), hexa(-2.065, .50, .02)], 0); lamp('orange', [tuple(p) for p in hexa(-2.206, .57, .02)], .012, (-1, 0, 0), .004, False, .004, closed=True); [box('dark', -2.10, -2.075, *sorted((s*-.16, s*.18)), -.12+i*.075, -.085+i*.075, .002) for i in range(4)]
        solid('red', [V(.32, s*.418, -.07), V(.12, s*.424, -.07), V(-.06, s*.408, .17), V(.14, s*.402, .17)], [V(.32, s*.436, -.07), V(.12, s*.442, -.07), V(-.06, s*.426, .17), V(.14, s*.420, .17)], .002); solid('red', [V(.14, s*.400, .175), V(-.06, s*.406, .175), V(-.10, s*.160, .378), V(.10, s*.156, .374)], [V(.14, s*.418, .185), V(-.06, s*.424, .185), V(-.10, s*.172, .394), V(.10, s*.168, .390)], .002)
        for i in range(5): strip('dark', (-.52-i*.17, s*.425, -.05), (-.60-i*.17, s*.408, .15), .05, .016, (1, 0, 0), both=False)
box('dark', -1.6, .7, .55, .80, 2.40, 2.95, .02, True)
# capotage du mât
loft('metal', [[V(1.0, .46, 3.02), V(1.0, -.46, 3.02), V(-1.5, -.44, 3.03), V(-1.5, .44, 3.03)], [V(.62, .40, 3.24), V(.62, -.40, 3.24), V(-1.05, -.38, 3.24), V(-1.05, .38, 3.24)]], .014); loft('paint', [[V(.50, .34, 3.24), V(.50, -.34, 3.24), V(-.75, -.32, 3.24), V(-.75, .32, 3.24)], [V(.30, .24, 3.42), V(.30, -.24, 3.42), V(-.42, -.24, 3.42), V(-.42, .24, 3.42)]], .012)
for i in range(4): strip('dark', (.36-i*.26, .400, 3.10), (.26-i*.26, .372, 3.20), .12, .05, (1, 0, 0))
loft('paint', [[V(1.55, .36, 3.04), V(1.55, -.36, 3.04), V(1.02, -.44, 3.04), V(1.02, .44, 3.04)], [V(1.38, .28, 3.12), V(1.38, -.28, 3.12), V(.98, -.36, 3.20), V(.98, .36, 3.20)]], .01)
loft('paint', [[V(-1.5, .40, 3.0), V(-1.5, -.40, 3.0), V(-2.7, -.30, 2.80), V(-2.7, .30, 2.80)], [V(-1.35, .26, 3.17), V(-1.35, -.26, 3.17), V(-2.5, -.16, 2.96), V(-2.5, .16, 2.96)]], .012)
tube('steel', (0, 0, 3.30), (0, 0, 3.74), .30, n=28); [tube('steel', (.52*math.cos(a), .52*math.sin(a), 3.34), (.40*math.cos(a), .40*math.sin(a), 3.70), .045, n=10) for a in [k*math.pi/3+.3 for k in range(6)]]; tube('dark', (0, 0, 3.66), (0, 0, 3.72), .52, n=28, bevel=.012); [tube('dark', (0, 0, z), (0, 0, z+.035), .215, n=24, bevel=.006) for z in (3.42, 3.52)]; loft('metal', [[V(x*k, y*k, z) for x, y in ((.40, .16), (.16, .34), (-.22, .34), (-.46, .16), (-.46, -.16), (-.22, -.34), (.16, -.34), (.40, -.16))] for k, z in ((1.10, 3.39), (.95, 3.46), (.62, 3.50))], .012)
for i in range(4): a = math.radians(45+90*i); tube('steel', (.24*math.cos(a), .24*math.sin(a), 3.40), (.20*math.cos(a), .20*math.sin(a), 3.70), .022, n=8)
# ---------- rotor principal ----------
with grp('Rotor_Main'), at(*ROT):
    with at(rx=90):
        XF[-1] = XF[-1] @ Matrix.Diagonal((1.80, 1.75, 1.80, 1)); lathe('steel', [(.001, -.10), (.20, -.10), (.26, -.05), (.26, .06), (.001, .06)], 16, bevel=.006); lathe('dark', [(.001, .06), (.18, .06), (.18, .12), (.001, .12)], 16); lathe('paint', [(.001, .11), (.36, .11), (.46, .15), (.46, .21), (.36, .27), (.20, .30), (.001, .30)], 12, bevel=.010, smooth=20); lathe('metal', [(.10, .30), (.24, .295), (.20, .325), (.10, .325)], 12, smooth=20)
    for i in range(4):
        with at(rz=i*90+45): XF[-1] = XF[-1] @ Matrix.Diagonal((1.29, 1.29, 1.30, 1)); box('dark', .575, .640, -.17, .17, .196, .290, .008); lamp('orange', [(.645, -.115, .240), (.645, .115, .240)], .030, (1, 0, 0), .006, False, .006); box('metal', .40, .60, -.20, .20, .286, .330, .010); [tube('steel', (.50, y, .33), (.50, y, .338), .016, n=6) for y in (-.14, .14)]
        with at(rz=i*90):
            XF[-1] = XF[-1] @ Matrix.Rotation(math.radians(15), 4, 'X') @ Matrix.Diagonal((.90, 1.95, 2.7, 1))
            strip('steel', (.16, 0, 0), (.62, 0, .01), .20, .11, (0, 1, 0), both=False, bevel=.014); strip('paint', (.50, 0, .012), (1.25, 0, .025), .30, .085, (0, 1, 0), both=False, bevel=.014); strip('dark', (.62, 0, .055), (1.12, 0, .064), .14, .04, (0, 1, 0), both=False, bevel=.006)
            box('metal', .42, 1.02, -.185, .185, -.050, .036, .012); box('paint', .98, 1.62, -.160, .160, -.034, .058, .012); box('dark', .70, 1.30, -.205, .205, -.024, .016, .008)
            for y in (.150, -.150): tube('steel', (.36, y, -.060), (1.30, y, -.030), .022, n=10); tube('dark', (.60, y, -.053), (.95, y, -.042), .034, n=12)
            for x in (.58, .74, 1.02, 1.18): [tube('steel', (x, y, .05), (x, y, .074+x*.004), .022, n=8) for y in (.11, -.11)]
            for y in (.13, -.13): tube('steel', (.30, y, -.03), (.85, y, .0), .018, n=8)
            bl = lambda x, y0, y1, t, z: [V(x, y0, z), V(x, y0+(y1-y0)*.30, z+t), V(x, y0+(y1-y0)*.62, z+t*.8), V(x, y1, z), V(x, y0+(y1-y0)*.5, z-t*.7)]
            loft('metal', [bl(1.22, -.16, .16, .034, .024), bl(1.55, -.24, .20, .036, .03), bl(3.0, -.25, .21, .030, .055)], .004); loft('paint', [bl(3.012, -.25, .21, .030, .055), bl(5.3, -.24, .20, .024, .10), bl(5.72, -.16, .20, .020, .108)], .004); loft('metal', [bl(5.73, -.16, .20, .020, .108), bl(6.0, -.02, .20, .010, .115)], .003)
            zb = lambda x: .03+(x-1.5)*.0185
            for a, b, m, y, w_ in ((4.15, 5.35, 'orange', .085, .040), (1.85, 2.55, 'redl', .115, .028)):
                lamp(m, [(a, y, zb(a)-.0235), (b, y, zb(b)-.0190)], w_, (0, 0, -1), .005, False, .010); lamp(m, [(a, y, zb(a)+.0285), (b, y, zb(b)+.0225)], w_*.6, (0, 0, 1), .004, False, .006)
            lamp('redl', [(5.76, .188, zb(5.76)+.004), (5.95, .188, zb(5.95)+.004)], .016, (0, 1, 0), .006, False, .005)
            for x0, x1, m in ((1.62, 2.30, 'paint'), (2.36, 2.96, 'paint'), (3.10, 3.95, 'paint'), (4.02, 4.80, 'paint'), (4.86, 5.60, 'paint')):      # plaques dessus et dessous
                for sz, dz in ((1, .031), (-1, .026)): solid(m, [V(x0, -.205, zb(x0)+sz*dz*.80), V(x1, -.200, zb(x1)+sz*dz*.62), V(x1-.05, .035, zb(x1)+sz*dz*.80), V(x0+.05, .035, zb(x0)+sz*dz*1.02)], [V(x0, -.205, zb(x0)), V(x1, -.200, zb(x1)), V(x1-.05, .035, zb(x1)), V(x0+.05, .035, zb(x0))], .004, 1)
            strip('steel', (1.50, -.244, zb(1.50)), (5.55, -.242, zb(5.55)), .030, .020, (0, 0, 1), both=False, bevel=.006)
            box('metal', .60, 1.10, -.135, .135, .062, .092, .010); box('metal', 1.14, 1.42, -.150, .150, .058, .078, .008); [tube('steel', (x, y, .09), (x, y, .100), .014, n=6) for x in (.66, 1.04) for y in (-.095, .095)]
with grp('Body.b'):
    # ---------- poutre ----------
    BO = [(-3.35, 1.0, 2.25), (-4.4, .82, 2.32), (-5.4, .68, 2.40), (-6.35, .60, 2.48)]; prof = [(.20, -.47), (.34, -.37), (.40, -.09), (.35, .25), (.22, .47)]
    bp = lambda i, j: (BO[i][0], prof[j][0]*BO[i][1], BO[i][2]+prof[j][1]*BO[i][1])
    for i in range(3):
        for j in range(4): panel(('metal' if (i+j) % 2 else 'paint'), [bp(i, j), bp(i+1, j), bp(i+1, j+1), bp(i, j+1)], out=(0, 1, (j-1.5)*.8), t=.03)
        for j, o in ((0, -1), (4, 1)): a, b = bp(i, j), bp(i+1, j); panel('paint', [a, b, (b[0], -b[1], b[2]), (a[0], -a[1], a[2])], both=False, out=(0, 0, o), t=.03)
        a = bp(i+1, 2); rivets((bp(i, 2)[0]-.1, bp(i, 2)[1], bp(i, 2)[2]+.04), (a[0]+.1, a[1], a[2]+.04), 7)
    for x, w in ((-3.95, .16), (-4.20, .05)):
        i = 0; f = (x+3.35)/(-1.05)
        for j in (2, 3): a, b = [V(*bp(0, k)).lerp(V(*bp(1, k)), f) for k in (j, j+1)]; strip('red', a, b, w, .012, (1, 0, 0))
    strip('dark', (-3.3, 0, 2.77), (-6.2, 0, 2.80), .10, .07, (0, 1, 0), both=False, bevel=.012); box('paint', -4.85, -4.45, -.09, .09, 2.76, 2.90, .02); lamp('redl', [(-4.74, 0, 2.905), (-4.56, 0, 2.905)], .040, (0, 0, 1), .008, False, .008)
    for s in (1, -1): solid('metal', [V(-5.05, s*.22, 2.42), V(-5.85, s*.20, 2.42), V(-5.80, s*1.45, 2.46), V(-5.40, s*1.45, 2.46)], [V(-5.05, s*.22, 2.50), V(-5.85, s*.20, 2.47), V(-5.80, s*1.45, 2.485), V(-5.40, s*1.45, 2.50)], .008); box('paint', -5.92, -5.32, *sorted((s*1.44, s*1.50)), 2.38, 2.58, .012); lamp('orange', [(-5.33, s*1.508, 2.48), (-5.56, s*1.508, 2.48)], .026, (0, s, 0), .006, False, .006)
    sidep('paint', [(-4.95, 2.12), (-5.40, 2.14), (-5.75, 1.58), (-5.50, 1.56)], .10, .14, .008)
    # ---------- queue : carénage, anneau lumineux, dérive ----------
    with at(*TAIL):
        lathe('metal', [(.80, -.17), (.80, .17), (.90, .21), (1.03, .11), (1.03, -.11), (.90, -.21)], 8, 22.5, 382.5, 20, .014); lathe('steel', [(.74, -.15), (.72, 0), (.74, .15), (.86, .192), (.86, -.192)], 48); lathe('dark', [(.735, -.03), (.735, .03), (.76, .03), (.76, -.03)], 40)
        for s in (1, -1):
            for a in range(0, 360, 60): lamp('orange', [(.768*math.cos(math.radians(t)), s*.186, .768*math.sin(math.radians(t))) for t in range(a+4, a+57, 4)], .026, (0, s, 0), .006, False, .008)
            for a in range(0, 360, 45): tube('steel', (.87*math.cos(math.radians(a)), s*.18, .87*math.sin(math.radians(a))), (.87*math.cos(math.radians(a)), s*.212, .87*math.sin(math.radians(a))), .014, n=8)
        for a in (20, 140, 260):
            with at(ry=a): strip('dark', (.10, -.10, 0), (.76, -.10, 0), .06, .035, (0, 0, 1), both=False, bevel=.006)
        tube('dark', (0, -.14, 0), (0, -.05, 0), .15, n=20)
    loft('paint', [[V(-6.25, .13, 2.14), V(-6.25, .13, 2.82), V(-6.25, -.13, 2.82), V(-6.25, -.13, 2.14)], [V(-6.16-.06, .15, 2.05), V(-6.22, .15, 2.95), V(-6.22, -.15, 2.95), V(-6.22, -.15, 2.05)]], .01)
    sidep('paint', [(-6.15, 2.80), (-6.50, 2.90), (-6.95, 3.42), (-6.80, 3.56), (-6.55, 3.42)], .03, .13, .01)
    sidep('paint', [(-6.72, 3.42), (-7.62, 3.32), (-8.22, 4.78), (-7.62, 4.86)], -.075, .075, .012, False); sidep('metal', [(-6.70, 3.44), (-6.86, 3.44), (-7.74, 4.86), (-7.58, 4.88)], -.088, .088, .010, False); sidep('red', [(-7.66, 3.62), (-7.42, 3.60), (-7.50, 3.80), (-7.74, 3.82)], .0745, .079, 0)
    for s in (1, -1): emblem(.46, frame((-7.62, s*.077, 4.18), (-s, 0, 0), (0, 0, 1)))
    sidep('paint', [(-6.62, 1.72), (-7.45, 1.66), (-7.72, .98), (-7.30, .92)], -.07, .07, .012, False); box('dark', -7.74, -7.26, -.05, .05, .87, .96, .012)
    [(lamp('redl', [(-8.02, s*.080, 4.745), (-8.15, s*.080, 4.735)], .036, (0, s, 0), .008, False, .008), lamp('redl', [(-7.64, s*.075, 1.02), (-7.72, s*.075, 1.01)], .030, (0, s, 0), .007, False, .007)) for s in (1, -1)]; lamp('redl', [(-8.095, 0, 2.48), (-8.095, 0, 2.64)], .034, (-1, 0, 0), .008, False, .008)
    # ---------- nacelles à roquettes ----------
    hx = lambda x, k: [(x, POD[0]+y*k, POD[1]+z*k) for y, z in ((-.24, -.33), (.24, -.33), (.45, -.02), (.26, .33), (-.24, .33), (-.45, 0))]
    for s in (1, -1):
        XF.append(Matrix.Translation((.20, s*POD[0], POD[1])) @ Matrix.Diagonal((1.38, 1.2, 1.2, 1)) @ Matrix.Translation((-.20, -s*POD[0], -POD[1]))); L = lambda *q: [[V(x, y*s, z) for x, y, z in hx(*k)] for k in q]
        loft('dark', L((1.18, .84), (-1.05, .84)), 0); loft('metal', L((1.50, .90), (1.44, .97), (.42, 1.0)), .012, caps=False); loft('steel', L((1.50, .90), (1.53, .87), (1.53, .81), (1.20, .81)), .004, caps=False); loft('paint', L((.34, 1.05), (-.02, 1.05)), .014); loft('metal', L((-.08, 1.0), (-.92, 1.0), (-1.12, .86)), .014); loft('dark', L((-1.10, .72), (-1.17, .66)), .008); loft('dark', L((.45, .93), (-.12, .93)), 0)
        for x0, x1, k_ in ((1.40, .96, 1.0), (.92, .48, 1.0), (-.14, -.50, 1.0), (-.54, -.88, 1.0)):          # plaques rapportées sur chaque pan
            for i in range(6): (p0,), (p1,) = [[[(x, y*s, z) for x, y, z in hx(x0, k_)][q]] for q in (i, (i+1) % 6)]; m0 = (0, (p0[1]+p1[1])/2-s*POD[0], (p0[2]+p1[2])/2-POD[1]); panel('metal' if (i+(x0 > .5)) % 3 else 'paint', [p0, p1, (x1, *p1[1:]), (x1, *p0[1:])], .02, .012, .006, False, m0, False, .016)
        T = [(y*.165, .165) for y in (-1, 0, 1)]+[(y*.165-.083, .015) for y in (-1, 0, 1, 2)]+[(y*.165, -.135) for y in (-1, 0, 1)]
        for y, z in T: c = (POD[0]+y)*s, POD[1]+z; tube('steel', (1.17, *c), (1.44, *c), .070, n=18, hole=.056); o_ = lambda r, x: [V(x, c[0]+r*math.cos(i*math.pi/9), c[1]+r*math.sin(i*math.pi/9)) for i in range(18)]; lamp('anneau', [(1.4425, *p.yz) for p in o_(.0625, 0)], .0095, (1, 0, 0), .003, False, 0, closed=True); tube('dark', (1.19, *c), (1.25, *c), .052, .008, n=10)
        for x0, m in ((1.33, 'orange'), (-.99, 'redl')): box('dark', x0-.045, x0+.045, *sorted((s*(POD[0]+.40), s*(POD[0]+.445))), POD[1]-.13, POD[1]+.11, .006); lamp(m, [(x0, s*(POD[0]+.452), POD[1]-.095), (x0, s*(POD[0]+.452), POD[1]+.075)], .034, (0, s, 0), .008, False, .006)
        box('dark', -.55, 1.0, *sorted((s*(POD[0]-.13), s*(POD[0]+.13))), POD[1]+.30, POD[1]+.385, .02); [tube('steel', (x, s*(POD[0]-.44), POD[1]+.18), (x-.25, s*(POD[0]-.44), POD[1]+.18), .02, n=8) for x in (1.1, .7)]
        XF.pop(); solid('paint', [V(.85, s*1.0, 1.62), V(-.70, s*1.0, 1.62), V(-.52, s*1.98, 1.66), V(.60, s*1.98, 1.66)], [V(.85, s*1.0, 1.84), V(-.70, s*1.0, 1.84), V(-.52, s*1.98, 1.80), V(.60, s*1.98, 1.80)], .014); solid('metal', [V(.70, s*1.04, 1.84), V(-.60, s*1.04, 1.84), V(-.48, s*1.72, 1.815), V(.46, s*1.72, 1.815)], [V(.56, s*1.04, 1.94), V(-.52, s*1.04, 1.94), V(-.42, s*1.52, 1.89), V(.38, s*1.52, 1.89)], .012)
    # ---------- patins ----------
    for s in (1, -1):
        y = s*1.42; loft('metal', [[V(x, y+dy, z) for dy, z in ((-.085, .02), (.085, .02), (.10, .09), (.05, .15), (-.05, .15), (-.10, .09))] for x in (-1.95, 2.05)], .01)
        for x0, x1, h in ((1.98, 2.62, .24), (-1.90, -2.32, .19)): solid('paint', [V(x0, y-.11, .015), V(x0, y+.11, .015), V(x0, y+.10, .17), V(x0, y-.10, .17)], [V(x1, y-.05, .10), V(x1, y+.05, .10), V(x1, y+.05, h), V(x1, y-.05, h)], .014)
        for x, d in ((1.35, .42), (-1.05, -.34)):
            strip('metal', (x+d*.0, s*.82, .98), (x+d, s*1.36, .20), .36, .15, (1, 0, 0), both=False, bevel=.022); strip('dark', (x+d*.22, s*.99, .84), (x+d*.80, s*1.31, .37), .19, .09, (1, 0, 0), both=False, bevel=.006); box('steel', x+d-.20, x+d+.20, *sorted((y-.115, y+.115)), .06, .21, .016); tube('steel', (x+d*.5, s*.55, .92), (x+d, s*1.33, .26), .035, n=10); box('paint', x-.20, x+.20, *sorted((s*.62, s*.95)), .84, 1.03, .02)
            for q in (-.13, .13): tube('steel', (x+d+q, y+s*.10, .14), (x+d+q, y+s*.125, .14), .02, n=8)
    for x in (1.35, -1.05): box('dark', x-.08, x+.08, -.70, .70, .76, .86, .012)
with grp('Rotor_Tail'), at(*TAIL):
    tube('steel', (0, -.05, 0), (0, .12, 0), .15, .12, n=20, bevel=.008); tube('orange', (0, .118, 0), (0, .124, 0), .05, n=12)
    for i in range(9):
        with at(ry=i*40): solid('steel', [V(.12, -.03, -.045), V(.12, -.018, -.045), V(.12, .042, .045), V(.12, .030, .045)], [V(.70, -.022, -.075), V(.70, -.012, -.075), V(.70, .030, .075), V(.70, .020, .075)], .002)
# ---------- cockpit ----------
box('inter', 1.25, 4.2, -.80, .80, 1.10, 1.14, 0); frontp('inter', [(-.95, 1.1), (.95, 1.1), (1.0, 2.2), (.55, 2.95), (-.55, 2.95), (-1.0, 2.2)], 1.28, 1.34, 0)
with at(2.30, 0, 1.16):
    box('dark', -.24, .24, -.22, .22, 0, .16, .015); box('inter', -.27, .28, -.27, .27, .15, .31, .05, seg=2); sidep('inter', [(-.17, .26), (-.32, .28), (-.50, .96), (-.40, .99), (-.30, .92)], -.26, .26, .04, False); sidep('inter', [(-.40, 1.0), (-.50, 1.0), (-.54, 1.22), (-.45, 1.23)], -.15, .15, .025, False)
    for s in (1, -1): sidep('dark', [(-.15, .32), (-.26, .32), (-.42, .86), (-.29, .86)], s*.23, s*.29, .015, False); strip('red', (-.235, s*.10, .90), (-.13, s*.10, .33), .05, .012, (0, 1, 0), both=False); box('dark', -.10, .70, *sorted((s*.36, s*.62)), 0, .42, .02); [box('orange' if (i+j) % 3 else 'screen', .06+i*.10, .11+i*.10, *sorted((s*(.40+j*.07), s*(.44+j*.07))), .42, .428, 0) for i in range(6) for j in range(3)]
C.update(inter=(.085, .086, .092))
OB, UB, NB_ = V(3.02, 0, 1.57), V(.447, 0, .894), V(-.894, 0, .447)
P3 = lambda y, h, d=0.: OB+UB*h+NB_*d+V(0, y, 0)
def trait(col, a, b, w=.007): strip(col, tuple(P3(*a, .0175)), tuple(P3(*b, .0175)), w, .002, tuple(UB) if abs(a[0]-b[0]) > abs(a[1]-b[1]) else (0, 1, 0), both=False)
def arc(col, y, h, r, a0, a1, w=.007, k=24): q = [(y+r*math.cos(math.radians(a0+(a1-a0)*i/k)), h+r*math.sin(math.radians(a0+(a1-a0)*i/k))) for i in range(k+1)]; [trait(col, a, b, w) for a, b in zip(q, q[1:])]
def ecrit(t, h, y, z, col='screen'): text(t, h, frame(tuple(P3(y, z, .0185)), (0, -1, 0), tuple(UB)), col)
with grp('Body.b'):
    sidep('inter', [(3.95, 1.90), (3.36, 2.01), (3.22, 1.975), (3.02, 1.57), (3.20, 1.42), (3.95, 1.40)], -.80, .80, .02, False)
    strip('dark', (3.18, .80, 2.00), (3.18, -.80, 2.00), .15, .035, (1, 0, 0), both=False, bevel=.010)
    for y0, y1 in ((-.75, -.27), (-.24, .24), (.27, .75)):
        c = (y0+y1)/2; strip('steel', tuple(P3(c, .055, .002)), tuple(P3(c, .410, .002)), y1-y0, .020, (0, 1, 0), both=False, bevel=.006); strip('ecran', tuple(P3(c, .078, .0125)), tuple(P3(c, .387, .0125)), y1-y0-.045, .006, (0, 1, 0), both=False)
        [box_ for box_ in [tube('steel', tuple(P3(c+k*.075, .062, .008)), tuple(P3(c+k*.075, .062, .020)), .012, n=10) for k in range(-2, 3)]]
    # gauche : moteurs
    ecrit('ENGINE', .034, .51, .345); arc('screen', .62, .215, .078, -40, 220, .010); arc('cadran', .62, .215, .060, 130, 220, .010); ecrit('92', .052, .62, .197); ecrit('RPM', .024, .62, .118)
    for y, n_, t_ in ((.47, 7, 'N1'), (.40, 6, 'N2'), (.33, 5, 'OIL')): [trait('cadran' if i == 6 else 'screen', (y+.022, .140+i*.024), (y-.022, .140+i*.024), .015) for i in range(n_)]; ecrit(t_, .022, y, .096)
    # centre : horizon, altitude, vitesse
    ecrit('HX-47', .032, 0, .345); arc('screen', 0, .215, .098, 0, 360, .007, 40); trait('cadran', (-.085, .215), (-.026, .215), .011); trait('cadran', (.026, .215), (.085, .215), .011); trait('cadran', (0, .200), (0, .222), .009)
    [trait('screen', (-w_, .215+d_), (w_, .215+d_), .006) for d_, w_ in ((.032, .030), (.062, .046), (-.032, .030), (-.062, .046))]
    ecrit('ALT', .024, -.165, .285); ecrit('120', .038, -.165, .225); ecrit('SPD', .024, .165, .285); ecrit('085', .038, .165, .225); ecrit('HDG 270', .026, 0, .090)
    # droite : carte tactique, armes
    ecrit('TACTICAL', .034, -.51, .345); arc('screen', -.44, .205, .105, 0, 360, .006, 40); arc('screen', -.44, .205, .052, 0, 360, .005, 28); trait('screen', (-.44, .10), (-.44, .31), .004); trait('screen', (-.335, .205), (-.545, .205), .004); trait('screen', (-.44, .205), (-.385, .285), .009)
    [arc('cadran', y, z, .010, 0, 360, .009, 10) for y, z in ((-.49, .26), (-.40, .165), (-.475, .15))]; ecrit('GUN', .028, -.645, .285); ecrit('RDY', .030, -.645, .245, 'cadran'); ecrit('RKT', .028, -.645, .185); ecrit('x20', .030, -.645, .145, 'cadran')
    lamp('cadran', [tuple(P3(.76, .425, .012)), tuple(P3(-.76, .425, .012))], .008, tuple(NB_), .003, False, .005, 'steel')
box('dark', 3.28, 3.52, -.15, .15, 1.96, 2.05, .012); strip('dark', (2.72, 0, 1.16), (2.80, 0, 1.52), .035, .035, (0, 1, 0), both=False); tube('inter', (2.80, 0, 1.50), (2.78, 0, 1.66), .026, .030, n=10); box('red', 2.765, 2.80, -.012, .012, 1.655, 1.675, .002); tube('steel', (2.20, .33, 1.30), (2.62, .33, 1.52), .016, n=8); tube('inter', (2.62, .33, 1.52), (2.76, .33, 1.59), .026, n=10)
for y in (.16, -.16): box('steel', 3.40, 3.44, y-.06, y+.06, 1.22, 1.36, .006)
EMPTY.update({'Seat_Pilot': (2.30, 0, 1.47), 'Cam_FirstPerson': (2.42, 0, 2.20), 'Exit_L': (1.6, 2.9, .05), 'Exit_R': (1.6, -2.9, .05), 'Muzzle_Gun': (GUN[0]+1.29, 0, GUN[2]), 'Muzzle_RocketL': (2.04, POD[0], POD[1]), 'Muzzle_RocketR': (2.04, -POD[0], POD[1]), 'FX_Smoke': (-1.2, 0, 3.2), 'Light_Belly': (.45, 0, .80)})
finish({'HX47_Fuselage': ['Body'], 'HX47_Structure': ['Body.b'], 'HX47_Rotors': ['Rotor_Main', 'Rotor_Tail', 'Gun_Barrel']}, {}, {'Rotor_Main': ROT, 'Rotor_Tail': TAIL, 'Gun_Barrel': GUN}, {'HX47_Fuselage': 2048, 'HX47_Structure': 2048, 'HX47_Rotors': 2048})
bx = lambda x0, x1, y, z0, z1, k=1., xa=0, xb=0: [(x, s*yy, z) for s in (1, -1) for x, yy, z in ((x0, y, z0), (x1, y, z0), (x0+xa, y*k, z1), (x1-xb, y*k, z1))]
if MODE == 'collision': collision([bx(-2.6, 4.2, 1.1, .82, 2.3, .95, .3, .3), bx(-2.4, 3.6, 1.35, 2.2, 3.4, .35, .8, 2.3), bx(3.4, 4.97, .75, .75, 1.95, .7, 0, .5), bx(-6.4, -2.4, .36, 1.9, 2.85), bx(-8.1, -6.0, .21, 1.5, 3.6), bx(-8.2, -6.7, .09, 3.6, 4.85, 1, 0, .9), bx(-1.65, 2.05, 2.5, .95, 1.85), bx(-2.3, 2.6, 1.53, 0, .85, .6)], os.path.dirname(os.path.abspath(OUTF))+'/hx-47-collision.glb')
