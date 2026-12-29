"""blender -b --factory-startup --python vehicle_exosuit_hd.py -- apercu|final sortie.glb : EXOSUIT MK-II, version détaillée (photo de Nathan) ; squelette et animations ajoutés par exosuit_rig.py."""
import os; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'vehicle_kit.py'), encoding='utf-8').read())
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import exosuit_rig as rig
PV = {n: p for n, (_, p) in rig.J.items()}          # pivots déjà à l'échelle
RIVET = False; SEG = 1; VERRE = .80; WEAR = .52; ARETE = .45; REFLET = .24; C.update(armor=(.46, .447, .425), paint=(.055, .056, .060), dark=(.016, .016, .018), steel=(.12, .122, .13), inter=(.045, .045, .048))
lampes(7., {'orange': ((4.4, .40, .03), (3.2, .15, .004), (.30, .09, .01)), 'anneau': ((1.7, .20, .012), (1.2, .09, .003), (.20, .05, .01)), 'white': ((3.4, 3.8, 4.2), (.6, 1.4, 2.6), (.5, .6, .7)), 'mark': ((0, 0, 0), (0, 0, 0), (.80, .79, .76)), 'screen': ((1.3, .30, .03), (.9, .14, .008), (.06, .02, .01)), 'cadran': ((1.3, .30, .03), (1.1, .18, .01), (.08, .03, .01))})
AX, AY = rig.ARMX, rig.ARMY; sg = lambda y: 1 if y > 0 else -1; mixf = lambda a, b, t: a+(b-a)*min(1, max(0, t))
def leg(x, y, z):          # cuisses et mollets larges, pieds écartés : suit les pivots du squelette
    s = sg(y); y = abs(y); q = [(1.36, 0, .24, .30, 1.36, 1.46), (.92, .14, .28, .47, 1.60, 1.78), (.24, -.10, .30, .66, 1.50, 1.72)]; Z = min(1.36, max(.24, z)); a, b = (q[0], q[1]) if Z > .92 else (q[1], q[2]); f = (a[0]-Z)/(a[0]-b[0]); cx, cy, ny, kx, ky = [u+(v-u)*f for u, v in zip(a[1:], b[1:])]
    return V(cx+(x-cx)*kx, s*(ny+(y-cy)*ky), z)
def about(cx, cy, cz, kx, ky, kz): return lambda x, y, z: V(cx+(x-cx)*kx+AX, sg(y)*(cy+(abs(y)-cy)*ky+AY), cz+(z-cz)*kz-rig.BAS)
def torso(x, y, z):        # taille très fine, buste large penché en avant
    k = mixf(.64, .76, (z-1.72)/.18) if z < 1.90 else mixf(.76, 1.07, (z-1.90)/.20); x *= mixf(.62, 1.04, (z-1.72)/.17)*(1.16 if x > 0 else 1); return V(x+.20*max(0, z-1.74), y*k, (z if z < 2.15 else 2.15+(z-2.15)*.84)-rig.BAS*min(1, max(0, (z-1.53)/.20)))
def shoulder(x, y, z): k = mixf(1.34, .97, (z-1.90)/.15); return V(-.07+(x+.07)*k+AX, sg(y)*(.72+(abs(y)-.72)*k+AY), (z if z < 2.1 else 2.1+(z-2.1)*.90)-rig.BAS)
def W(n, f): WARP.update({n+e: (lambda x, y, z: rig.K*f(x, y, z)) for e in ('', '.a')})
W('Hips', lambda x, y, z: V(x, y, z))
for k_ in 'LR': [W(f'{n}_{k_}', leg) for n in ('Thigh', 'Shin', 'Foot')]; W(f'Shoulder_{k_}', shoulder)
def pied(x, y, z): v = leg(x, y, z); return V(-.06+(v.x+.06)*1.16, sg(y)*(.66+(abs(v.y)-.66)*1.10), z*(1.14 if z < .2 else 1.14-.14*min(1, (z-.2)/.06)))
[W(f'Foot_{k_}', pied) for k_ in 'LR']; W('Torso', torso); W('Elbow_R', about(-.03, .735, 1.76, 1.34, 1.34, 1.)); W('Elbow_L', about(.1, .74, 1.76, 1.05, 1.22, 1.22)); W('Cannon', about(0, .74, 1.76, 1., 1.30, 1.34)); [W(n, about(-.02, .74, 1.27, 1.38, 1.38, 1.30)) for n in ('Hand_R', 'Fingers_R', 'Thumb_R')]
NEUF = ['Hips.n', 'Torso.n', 'Shoulder_L.n', 'Shoulder_R.n', 'Elbow_R.n', 'Cannon.n']; W_ = lambda x, y, z: rig.K*V(x, y, z); WARP.update({n+e: W_ for n in NEUF for e in ('', '.a')})
MIR = Matrix.Scale(-1, 4, (0, 1, 0))
class side:                      # pièces dessinées à gauche, recopiées à droite par symétrie
    def __init__(s, k): s.m = MIR if k == 'R' else Matrix()
    def __enter__(s): XF.append(XF[-1] @ s.m)
    def __exit__(s, *a): XF.pop()
def cr(x0, x1, y0, y1, c): return [(x0+c, y0), (x1-c, y0), (x1, y0+c), (x1, y1-c), (x1-c, y1), (x0+c, y1), (x0, y1-c), (x0, y0+c)]
def limb(mat, S_, bevel=.012, seg=2, **k): return loft(mat, [[V(x, y, z) for x, y in cr(*q)] for z, *q in S_], bevel, seg, **k)          # sections horizontales
def beam(mat, S_, bevel=.010, seg=2, **k): return loft(mat, [[V(x, y, z) for y, z in cr(*q)] for x, *q in S_], bevel, seg, **k)          # sections le long de x
def disc(mat, c, r, y0, y1, n=28, bevel=.006, hole=0.): tube(mat, (c[0], y0, c[1]), (c[0], y1, c[1]), r, n=n, bevel=bevel, hole=hole)
def ring(mat, c, r, w, y0, y1, a0=0, a1=360, n=36):
    with at(c[0], 0, c[1]): lathe(mat, [(r, y0), (r, y1), (r+w, y1), (r+w, y0)], n, a0, a1)
def joint(c, r, y0, y1, glow=False):       # articulation : tambour, flasque, vis
    disc('dark', c, r*.92, y0, y1); disc('steel', c, r*.55, y1-.004, y1+.014, 20, .004); disc('dark', c, r*.26, y1+.012, y1+.020, 6, .002); ring('steel', c, r*.74, r*.24, y1-.02, y1+.010)
    if glow: halo('anneau', c, r*.66, r*.085, y1+.0105)
    for i in range(6): a = math.radians(60*i+30); disc('steel', (c[0]+r*.86*math.cos(a), c[1]+r*.86*math.sin(a)), r*.055, y1, y1+.015, 6, 0)
def piston(a, b, r=.020): m = [(p+q)/2 for p, q in zip(a, b)]; tube('dark', a, m, r*1.35, n=12, bevel=.002); tube('steel', m, b, r*.8, n=12); [tube('steel', (p[0], p[1]-r*1.5, p[2]), (p[0], p[1]+r*1.5, p[2]), r*1.5, n=12, bevel=.002) for p in (a, b)]
def cable(pts, r=.011, mat='rubber'):
    P_ = [V(*p) for p in pts]; L = []
    for i in range(len(P_)-1):
        p0, p1, p2, p3 = P_[max(0, i-1)], P_[i], P_[i+1], P_[min(len(P_)-1, i+2)]
        for t in (0, .25, .5, .75): L.append(.5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3))
    L.append(P_[-1]); [tube(mat, a, b, r, n=8) for a, b in zip(L, L[1:])]
def plate(mat, q, out, lift=.0, t=.022, gap=.004, bevel=.006, both=False): panel(mat, q, t, gap, bevel, both, out, False, lift)
def bolts(pts, n, r=.008):
    n = V(*n).normalized()
    for p in pts: p = V(*p); tube('steel', p-n*.004, p+n*.006, r, n=6)
def vents(a, b, n, w, up, mat='dark', t=.010, h=.35):       # lames parallèles entre a et b
    a, b, w = V(*a), V(*b), V(*w)
    for i in range(n): p = a.lerp(b, (i+.5)/n); strip(mat, p-w/2, p+w/2, (b-a).length/n*h, t, up, both=False)
# ---------- coques à facettes ----------
def lerp4(q, u, v): a, b, c, d = q; return a.lerp(b, u).lerp(d.lerp(c, u), v)
def QF(q, out, u, v, lift=0.):           # repère posé sur un pan : u le long de a-b, v vers d-c, normale sortante
    a, b, c, d = q; o = lerp4(q, u, v); x, y = (b-a).lerp(c-d, v).normalized(), (d-a).lerp(c-b, u); n = x.cross(y).normalized()
    if n.dot(V(*out)) < 0: x = -x; n = -n
    return frame(tuple(o+n*lift), tuple(x), tuple(y))
def rect(F, w, h, c): return [F @ V(x, y, 0) for x, y in ((-w/2+c, -h/2), (w/2-c, -h/2), (w/2, -h/2+c), (w/2, h/2-c), (w/2-c, h/2), (-w/2+c, h/2), (-w/2, h/2-c), (-w/2, -h/2+c))]
def pose(mat, F, w, h, z0, z1, c=None, bevel=.003): T_ = Matrix.Translation; c = min(w, h)*.18 if c is None else c; solid(mat, rect(F @ T_((0, 0, z1)), w, h, c), rect(F @ T_((0, 0, z0)), w, h, c), bevel)
def trappe(F, w, h, mat='armor', fente=0, vis=True):      # trappe de visite : joint sombre, plaque, vis, ouïes
    pose('dark', F, w+.014, h+.014, -.008, .0015, bevel=0); pose(mat, F, w, h, -.006, .0075, bevel=.002); e = .0065
    if vis: [tube('steel', F @ V(x*(w/2-.016), y*(h/2-.016), .006), F @ V(x*(w/2-.016), y*(h/2-.016), .0115), e, n=6) for x in (-1, 1) for y in (-1, 1)]
    for i in range(fente): pose('dark', F @ Matrix.Translation((0, (i+.5)/fente*(h-.05)-(h-.05)/2, 0)), w*.62, (h-.05)/fente*.5, .004, .0082, 0, 0)
def rainure(F, L_, w=.007): pose('dark', F, L_, w, -.004, .0016, 0, 0)
def vis(F, pts, e=.0075): [tube('steel', F @ V(x, y, -.003), F @ V(x, y, .0055), e, n=6) for x, y in pts]
def dalle(mat, q, out, cu=(0, 1), cv=(0, 1), gap=.0035, t=.024, lift=0., bevel=.007, mats=None):      # pan découpé en plaques jointives
    q = [V(*p) for p in q]
    for i, (a, b) in enumerate(zip(cu, cu[1:])):
        for j, (c, d) in enumerate(zip(cv, cv[1:])):
            m = mats[(i*(len(cv)-1)+j) % len(mats)] if mats else mat
            if m: plate(m, [tuple(lerp4(q, u, v)) for u, v in ((a, c), (b, c), (b, d), (a, d))], tuple(out), lift, t, gap, bevel)
def creux(q, out, bord=.20, n_=4, mat='armor', cu=None):       # cadre de blindage autour d'un puits sombre à lames
    q = [V(*p) for p in q]; bu, bv = bord if isinstance(bord, tuple) else (bord, bord); i_ = [lerp4(q, u, v) for u, v in ((bu, bv), (1-bu, bv), (1-bu, 1-bv), (bu, 1-bv))]
    for k in range(4): plate(mat, [tuple(p) for p in (q[k], q[(k+1) % 4], i_[(k+1) % 4], i_[k])], tuple(out), 0, .040, .0015, .005)
    n = V(*out).normalized(); plate('dark', [tuple(p) for p in i_], tuple(out), -.030, .02, 0, 0)
    for k in range(n_): a, b = lerp4(i_, .10, (k+.5)/n_), lerp4(i_, .90, (k+.5)/n_); strip('paint', tuple(a-n*.022), tuple(b-n*.022), (i_[3]-i_[0]).length/n_*.55, .012, tuple(i_[3]-i_[0]), both=False, bevel=.002)
def coque(R, mat='armor', sp={}, coeur=.955, t=.024, gap=.0035, bevel=.009, lift=0.):
    """Coque convexe : anneaux de points R ; sp = {(anneau, côté) ou 'debut'/'fin' : matière, None ou fonction(pan, dehors)}."""
    R = [[V(*p) for p in q] for q in R]; al = [p for q in R for p in q]; O = sum(al, Vector())/len(al); n = len(R[0]); loft('dark', [[O+(p-O)*coeur for p in q] for q in R], .006)
    F = [((i, j), [R[i][j], R[i][(j+1) % n], R[i+1][(j+1) % n], R[i+1][j]]) for i in range(len(R)-1) for j in range(n)]+[('debut', R[0]), ('fin', R[-1])]
    for k, q in F:
        m = sp.get(k, mat); out = tuple(sum(q, Vector())/len(q)-O)
        if callable(m): m(q, out)
        elif m: plate(m, [tuple(p) for p in q], out, lift, t, gap, bevel)
def lampv(col, pts, w, n, **k): lamp(col, [tuple(p) for p in pts], w, tuple(n), both=False, **k)
def halo(col, c, r, w, y, s=1, a0=0, a1=360, n=28):        # anneau lumineux dans le plan x-z, face vers y
    m = n if a1-a0 >= 360 else n+1; lamp(col, [(c[0]+r*math.cos(math.radians(a0+(a1-a0)*i/n)), y, c[1]+r*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(m)], w, (0, s, 0), .004, both=False, seat=.005, closed=a1-a0 >= 360)
def verin(a, b, r=.018): piston(a, b, r); m = [(p+q)/2 for p, q in zip(a, b)]; tube('steel', [p+(q-p)*.44 for p, q in zip(a, m)], [p+(q-p)*.52 for p, q in zip(a, m)], r*1.6, n=12, bevel=.002)
WARP.update({'Torso.n'+e: (lambda x, y, z: rig.K*V(x*1.05, y*1.16, z-.11*min(1, max(0, (2.10-z)/.35)))) for e in ('', '.a')})
WARP.update({f'Shoulder_{k_}.n'+e: (lambda x, y, z: rig.K*V(.03+(x-.03)*1.20, sg(y)*(.70+(abs(y)-.70)*1.20), 2.16+(z-2.16)*1.20)) for k_ in 'LR' for e in ('', '.a')})
# ---------- bassin ----------
with grp('Hips'):
    tube('steel', (0, 0, 1.40), (0, 0, 1.53), .115, n=28, bevel=.006); lamp('anneau', [(.120*math.cos(a), .120*math.sin(a), 1.484) for a in [math.radians(i*7.5-60) for i in range(17)]], .010, (1, 0, 0), .002, both=False, seat=0); tube('dark', (0, 0, 1.44), (0, 0, 1.462), .135, n=28, bevel=.004)
    limb('dark', [(1.16, -.10, .13, -.09, .09, .03), (1.24, -.15, .18, -.14, .14, .04), (1.36, -.17, .17, -.17, .17, .05), (1.44, -.13, .13, -.13, .13, .04)]); disc('steel', (0, 1.36), .075, -.24, .24, 24)
    for s in (1, -1): cable([(-.10, s*.10, 1.44), (-.19, s*.15, 1.50), (-.20, s*.14, 1.60), (-.14, s*.12, 1.70)]); cable([(.09, s*.11, 1.43), (.16, s*.14, 1.50), (.15, s*.13, 1.62)], .009); cable([(-.02, s*.13, 1.43), (-.04, s*.19, 1.52), (-.03, s*.16, 1.64)], .008); verin((.10, s*.07, 1.42), (.13, s*.09, 1.60), .013)
with grp('Hips.n'):
    A = [(.15, .125, 1.435), (.15, -.125, 1.435), (.155, -.135, 1.33), (.13, -.075, 1.13), (.13, .075, 1.13), (.155, .135, 1.33)]; B = [(.245, .085, 1.415), (.245, -.085, 1.415), (.275, -.100, 1.325), (.205, -.052, 1.15), (.205, .052, 1.15), (.275, .100, 1.325)]
    def face(q, out): dalle('armor', [q[0], q[1], q[2], q[5]], out); dalle('paint', [q[5], q[2], q[3], q[4]], out); f_ = QF([q[5], q[2], q[3], q[4]], out, .5, .38, .001); trappe(f_, .085, .070, 'paint', 3)
    coque([A, B], 'armor', {'fin': face, 'debut': None, (0, 0): 'armor', (0, 2): 'paint', (0, 4): 'paint', (0, 3): 'paint'}, bevel=.007)
    for s in (1, -1):
        q = [(.14, s*.150, 1.425), (-.10, s*.165, 1.425), (-.10, s*.160, 1.27), (.13, s*.150, 1.27)]; dalle('paint', q, (0, s, 0), (0, .55, 1), t=.03); vis(QF([V(*p) for p in q], (0, s, 0), .5, .5), [(-.09, .055), (.09, .055), (-.09, -.055), (.09, -.055)])
        plate('paint', [(-.10, s*.150, 1.42), (-.185, s*.09, 1.42), (-.18, s*.06, 1.20), (-.10, s*.12, 1.22)], (-1, s, 0), .0, .03)
    trappe(frame((-.196, 0, 1.33), (0, -1, 0), (0, 0, 1)), .13, .15, 'paint', 4)
# ---------- torse ----------
with grp('Torso'):
    tube('dark', (0, 0, 1.53), (0, 0, 1.74), .13, .17, n=28); [tube('steel', (0, 0, 1.555+i*.034), (0, 0, 1.568+i*.034), .146+i*.007, n=28) for i in range(4)]
    # poste de pilotage
    box('inter', -.22, .40, -.30, .30, 2.10, 2.12, 0); box('inter', -.16, .10, -.13, .13, 2.12, 2.18, .025, seg=2); sidep('inter', [(-.12, 2.16), (-.20, 2.16), (-.235, 2.50), (-.19, 2.51), (-.15, 2.46)], -.13, .13, .02, False); sidep('inter', [(-.19, 2.52), (-.235, 2.52), (-.24, 2.63), (-.205, 2.635)], -.07, .07, .012, False); emblem(.06, frame((-.186, 0, 2.575), (0, 1, 0), (-.3, 0, 1)))
    for s in (1, -1):
        sidep('dark', [(-.12, 2.18), (-.17, 2.18), (-.205, 2.45), (-.14, 2.45)], s*.105, s*.140, .008, False); strip('dark', (.29, s*.20, 2.12), (.30, s*.19, 2.27), .04, .03, (0, 1, 0), both=False)
        with at(.27, s*.185, 2.33, rz=-s*28, ry=-14): box('dark', -.012, .012, -.085, .085, -.055, .055, .006); box('screen', -.0145, -.0115, -.076, .076, -.046, .046, 0); [lamp('cadran', [(-.0162, -.066, z), (-.0162, -.066+w, z)], .006, (-1, 0, 0), .0006, both=False, seat=0) for w, z in ((.05, .030), (.09, .015), (.035, -.032))]
        box('dark', -.10, .22, *sorted((s*.17, s*.26)), 2.12, 2.20, .012); [lamp('cadran', [(.02+i*.045, s*.2075, 2.2025), (.045+i*.045, s*.2075, 2.2025)], .022, (0, 0, 1), .001, both=False, seat=0) for i in range(4)]; tube('steel', (.12, s*.215, 2.20), (.13, s*.215, 2.25), .007, n=8); tube('inter', (.13, s*.215, 2.245), (.128, s*.213, 2.295), .013, n=10)
        lamp('cadran', [(.27, s*.262, 2.33), (.10, s*.250, 2.53)], .012, (-.3, -s, 0), .003, both=False)
with grp('Torso.n'):
    # carène sombre sous le buste, puis coque : proue basse, joues, flancs
    limb('dark', [(1.60, -.16, .20, -.17, .17, .05), (1.74, -.25, .36, -.27, .27, .08), (1.90, -.30, .44, -.35, .35, .10), (2.06, -.32, .40, -.37, .37, .10)])
    limb('dark', [(2.04, -.33, -.20, -.36, .36, .05), (2.30, -.35, -.20, -.34, .34, .05), (2.53, -.31, -.20, -.26, .26, .05)])
    for s in (1, -1):
        S_ = lambda *p: tuple(V(p[0], p[1]*s, p[2]))
        n0, n1, n2, n3 = S_(.635, .135, 1.985), S_(.665, .120, 1.905), S_(.555, .100, 1.705), S_(.600, .175, 2.055)       # arête du menton
        j0, j1, j2, j3 = S_(.385, .335, 2.170), S_(.470, .325, 1.930), S_(.405, .235, 1.735), S_(.545, .250, 1.965)      # joue
        f0, f1, f2 = S_(.10, .400, 2.215), S_(.12, .420, 1.985), S_(.13, .300, 1.765); g0, g1, g2 = S_(-.27, .385, 2.225), S_(-.29, .395, 1.970), S_(-.24, .265, 1.755)
        # joue haute (porte la lampe), joue basse, flanc
        plate('armor', [n3, j0, j1, j3, n0], (1, .7*s, .4), .004, .04, .0035, .009); plate('armor', [n0, j3, j1, j2, n2, n1], (1, .8*s, -.4), .010, .045, .0035, .010)
        dalle('armor', [j0, f0, f1, j1], (.3, s, .1), (0, .55, 1), (0, 1), mats=('armor', 'paint')); dalle('paint', [j1, f1, f2, j2], (.2, s, -.7), (0, .5, 1), (0, 1)); dalle('paint', [f0, g0, g1, f1], (0, s, .1), (0, .5, 1), (0, .45, 1), mats=('paint', 'armor', 'paint', 'paint')); dalle('dark', [f1, g1, g2, f2], (0, s, -.7), (0, .5, 1), t=.03)
        qf = [V(*p) for p in (j1, f1, f2, j2)]; trappe(QF(qf, (.2, s, -.7), .30, .5, .002), .10, .085, 'paint', 3); qg = [V(*p) for p in (f0, g0, g1, f1)]; trappe(QF(qg, (0, s, .1), .27, .70, .002), .10, .07, 'paint', 0)
        # rampe : ruban coudé, large vers la proue, dans un logement profond
        a, b, c = V(*S_(.468, .322, 2.105)), V(*S_(.602, .195, 1.985)), V(*S_(.622, .172, 1.915)); N_ = (b-a).cross(V(*n0)-V(*j0)); N_ = N_ if N_.x > 0 else -N_; N_.normalize(); N_ = (N_+V(.25, .10*s, .12)).normalized()
        lampv('orange', [a+N_*.030, b+N_*.028, c+N_*.030], [.040, .058, .050], N_, h=.010, seat=.016)
        w0, w1 = V(*S_(.428, .352, 2.020)), V(*S_(.476, .318, 1.975)); lampv('white', [w0+V(.012, .012*s, 0), w1+V(.012, .012*s, 0)], .017, (.6, .8*s, 0), h=.005, seat=.007)
        fj = [V(*p) for p in (n0, j3, j1, n1)]; vis(frame(S_(.500, .300, 1.880), (-.6*s, .7, 0), (0, 0, 1)), [(0, 0)]); vis(frame(S_(.455, .262, 1.790), (-.6*s, .7, 0), (0, 0, 1)), [(0, 0)]); strip('steel', S_(.612, .150, 1.880), S_(.535, .125, 1.735), .006, .01, (0, s, 0), both=False)
    # proue : visage du menton, trappe d'accès, grille
    plate('armor', [(.600, .172, 2.058), (.600, -.172, 2.058), (.636, -.132, 1.985), (.666, -.117, 1.905), (.666, .117, 1.905), (.636, .132, 1.985)], (1, 0, .3), .006, .045, .0035, .010)
    plate('armor', [(.666, .117, 1.902), (.666, -.117, 1.902), (.556, -.097, 1.702), (.556, .097, 1.702)], (1, 0, -.5), .006, .05, .0035, .010)
    Fm = frame((.618, 0, 1.812), (0, 1, 0), (.48, 0, .88)); pose('dark', Fm, .150, .125, -.004, .009, .02, .003); pose('paint', Fm, .128, .104, .002, .020, .018, .004); pose('dark', Fm @ Matrix.Translation((0, .026, 0)), .085, .026, .012, .0215, .006, 0); [pose('steel', Fm @ Matrix.Translation((0, -.016-.017*i, 0)), .080, .006, .016, .0235, 0, 0) for i in range(2)]
    Fh = frame((.632, 0, 2.005), (0, 1, 0), (-.45, 0, .89)); rainure(Fh @ Matrix.Translation((0, -.055, .010)), .16); lamp('cadran', [(.652, .014, 1.960), (.652, -.014, 1.960)], .010, (1, 0, .3), .003, both=False, seat=.004); vis(Fh, [(-.12, .02), (.12, .02)])
    # verrière : hexagone nervuré à montants doubles
    B, C_, D_, T, M = (.600, .160, 2.072), (.375, .325, 2.190), (.020, .262, 2.520), (.075, .150, 2.578), (.455, .172, 2.330); n = lambda p: (p[0], -p[1], p[2])
    glassp([B, n(B), n(M), M], False, (1, 0, .3)); glassp([M, n(M), n(T), T], False, (1, 0, 1)); glassp([B, C_, M], True, (.6, 1, .3)); glassp([C_, D_, T, M], True, (.4, 1, .6))
    def fr(p, q, w=.036, up=(0, 0, 1), m='paint', **k): strip('dark', p, q, w*1.45, .034, up, bevel=.005, **k); strip(m, p, q, w, .052, up, bevel=.008, **k)
    fr(B, C_, .046, m='armor'); fr(C_, D_, .052, (0, 1, .6)); fr(M, T, .030, (0, 1, 0)); fr(B, M, .030, (0, 1, 0)); fr(C_, M, .024, (0, 1, 1)); fr(D_, T, .05, (1, 0, 0)); fr(B, n(B), .050, both=False, m='armor'); fr(M, n(M), .024, both=False); fr(T, n(T), .06, (1, 0, 0), both=False)
    for s in (1, -1): vis(frame((.49, s*.262, 2.152), (-.6*s, .7, 0), (-.3, 0, 1)), [(0, 0)]); lamp('cadran', [(.480, s*.160, 2.318), (.120, s*.139, 2.552)], .006, (.4, 0, 1), .002, both=False, seat=0)
    # montant arrière de verrière, dos de casque
    for s in (1, -1):
        q = [(.375, s*.340, 2.190), (.020, s*.278, 2.520), (-.27, s*.300, 2.500), (-.27, s*.385, 2.225)]; dalle('paint', q, (0, s, .5), (0, 1), (0, .5, 1), t=.035, lift=.006); Q_ = [V(*p) for p in q]; trappe(QF(Q_, (0, s, .5), .55, .74, .008), .11, .09, 'paint', 3); rainure(QF(Q_, (0, s, .5), .5, .28, .008), .20); vis(QF(Q_, (0, s, .5), .5, .25, .006), [(-.10, .03), (.10, .03)])
    # toit : bloc surélevé, trappe, capteurs
    TA = [(.13, .125, 2.565), (.13, -.125, 2.565), (.03, -.245, 2.520), (-.30, -.250, 2.490), (-.38, -.13, 2.46), (-.38, .13, 2.46), (-.30, .250, 2.490), (.03, .245, 2.520)]; TB = [(.09, .105, 2.625), (.09, -.105, 2.625), (.01, -.185, 2.625), (-.24, -.185, 2.612), (-.32, -.10, 2.585), (-.32, .10, 2.585), (-.24, .185, 2.612), (.01, .185, 2.625)]
    coque([TA, TB], 'paint', {(0, 0): 'armor', (0, 1): 'armor', (0, 7): 'armor', 'debut': None}, bevel=.007); trappe(frame((-.10, 0, 2.632), (0, -1, 0), (1, 0, 0)), .22, .20, 'armor'); [strip('steel', (-.17, y, 2.655), (-.03, y, 2.655), .010, .010, both=False) for y in (-.05, .05)]
    for s in (1, -1): beam('armor', [(.060, s*.215-.034, s*.215+.034, 2.545, 2.605, .012), (-.13, s*.225-.036, s*.225+.036, 2.535, 2.610, .012)], .005, 1); lamp('orange', [(.064, s*.200, 2.578), (.064, s*.230, 2.578)], .014, (1, 0, 0), .004, both=False, seat=.004)
    tube('dark', (-.26, .15, 2.60), (-.26, .15, 2.64), .012, n=8); tube('dark', (-.26, .15, 2.64), (-.275, .15, 2.76), .004, n=6)
    # dos : générateur, ouïes, échappements
    GA, GB = [[(x, y*k, z) for y, z in ((.20, 1.86), (.25, 1.96), (.25, 2.36), (.18, 2.45), (-.18, 2.45), (-.25, 2.36), (-.25, 1.96), (-.20, 1.86))] for x, k in ((-.32, 1.), (-.475, .86))]
    def dos(q, out): dalle('paint', [q[1], q[2], q[5], q[6]], out, (0, .30, 1), (0, .22, .78, 1), mats=('paint', 'armor', 'paint', 'paint', 'paint', 'paint')); plate('armor', [tuple(q[i]) for i in (2, 3, 4, 5)], out, 0, .03); plate('dark', [tuple(q[i]) for i in (0, 1, 6, 7)], out, 0, .03)
    coque([GA, GB], 'paint', {'fin': dos, 'debut': None, (0, 1): lambda q, o: creux(q, o, (.12, .2), 6, 'paint'), (0, 5): lambda q, o: creux(q, o, (.12, .2), 6, 'paint')}); trappe(frame((-.480, 0, 2.21), (0, -1, 0), (0, 0, 1)), .20, .17, 'paint', 6); emblem(.085, frame((-.479, 0, 2.385), (0, -1, 0), (.1, 0, 1)) @ Matrix.Translation((0, 0, .012)), 'mark')
    for s in (1, -1): tube('steel', (-.37, s*.29, 2.30), (-.43, s*.315, 2.50), .042, n=18, hole=.030, bevel=.003); tube('dark', (-.35, s*.28, 2.20), (-.37, s*.29, 2.32), .054, n=18, bevel=.005); lamp('anneau', [(-.482, s*.115, 2.045), (-.482, s*.055, 2.045)], .016, (-1, 0, 0), .004, both=False, seat=.006); cable([(-.28, s*.32, 2.08), (-.38, s*.34, 1.98), (-.34, s*.30, 1.84), (-.20, s*.22, 1.74)], .013); cable([(-.30, s*.26, 1.98), (-.40, s*.26, 1.88), (-.30, s*.20, 1.76), (-.14, s*.14, 1.66)], .010); cable([(.26, s*.22, 1.76), (.22, s*.22, 1.66), (.12, s*.15, 1.60)], .010); verin((.20, s*.14, 1.76), (.12, s*.10, 1.58), .016)
    # rotules d'épaule : tambour nervuré
    for s in (1, -1):
        c = (.03, 2.14); [tube('dark', (c[0], s*y0, c[1]), (c[0], s*y1, c[1]), r_, n=32, bevel=.006) for y0, y1, r_ in ((.34, .43, .175), (.43, .47, .145), (.47, .52, .165), (.52, .60, .125))]; tube('steel', (c[0], s*.455, c[1]), (c[0], s*.462, c[1]), .152, n=32); [tube('steel', (c[0]+.150*math.cos(a), s*.515, c[1]+.150*math.sin(a)), (c[0]+.150*math.cos(a), s*.526, c[1]+.150*math.sin(a)), .009, n=6) for a in [math.radians(30*i) for i in range(12)]]; cable([(-.12, s*.36, 2.02), (-.17, s*.46, 1.99), (-.13, s*.56, 2.03)], .012); cable([(.17, s*.36, 2.03), (.215, s*.45, 2.00), (.16, s*.55, 2.02)], .010)
# ---------- bras ----------
for k in 'LR':
    with side(k):
        with grp(f'Shoulder_{k}'):
            pass
        with grp(f'Shoulder_{k}.n'):
            prof = [(.545, 2.020), (.535, 2.330), (.620, 2.440), (.800, 2.425), (.935, 2.270), (.975, 2.060), (.900, 1.930), (.680, 1.915)]; cy, cz = .765, 2.175; an = lambda x, q, dz=0.: [(x, cy+(y-cy)*q, cz+dz+(z-cz)*q) for y, z in prof]
            def avant(q, out):        # face avant : grande plaque à l'emblème + plaque basse extérieure
                plate('armor', [tuple(q[i]) for i in (0, 1, 2, 3, 6, 7)], out, .006, .035, .0035, .010); plate('armor', [tuple(q[i]) for i in (3, 4, 5, 6)], out, -.004, .03, .0035, .008); o = sum((q[i] for i in (0, 1, 2, 3, 6, 7)), Vector())/6; emblem(.185, frame((o.x+.0095, o.y-.004, o.z+.018), (0, 1, 0), (0, 0, 1))); vis(frame((o.x+.006, o.y, o.z), (0, 1, 0), (0, 0, 1)), [(-.105, -.135), (.085, -.150), (-.110, .115), (.045, .165)]); rainure(frame((o.x+.0065, o.y-.01, o.z-.120), (0, 1, 0), (0, 0, 1)), .17)
            haut = lambda q, o: (dalle('armor', q, o, (0, .5, 1), (0, 1), mats=('armor', 'armor')), trappe(QF([V(*p) for p in q], o, .5, .5, .002), .10, .10, 'paint', 3)); puits = lambda q, o: creux(q, o, (.17, .15), 5); flanc = lambda q, o: (dalle('armor', q, o, (0, 1), (0, .62, 1)), trappe(QF([V(*p) for p in q], o, .5, .30, .002), .11, .10, 'armor'), vis(QF([V(*p) for p in q], o, .5, .5), [(-.075, .12), (.075, .12), (-.075, -.12), (.075, -.12)]))
            coque([an(.285, .80, -.012), an(.205, 1.), an(-.145, 1.), an(-.235, .80)], 'armor', {'debut': avant, 'fin': 'paint', (1, 2): haut, (1, 3): puits, (1, 4): flanc, (1, 6): 'dark', (0, 6): 'dark', (2, 6): 'dark', (1, 7): 'dark', (1, 0): 'dark', (0, 0): 'paint', (2, 0): 'paint', (1, 5): 'paint'}, coeur=.94)
            lampv('orange', [(.15, .950, 1.988), (-.09, .950, 1.988)], .016, (0, .86, -.5), h=.005, seat=.007); disc('steel', (.03, 2.14), .11, .56, .66, 24)
            trappe(frame((-.243, .765, 2.165), (0, -1, 0), (0, 0, 1)), .19, .17, 'paint', 5)
        with grp(f'Shoulder_{k}'):
            verin((.07, .66, 2.02), (.03, .67, 1.80), .013); bolts([(.052, .72, 1.98), (.052, .80, 1.98), (.040, .73, 1.90)], (1, 0, 0)); limb('armor', [(1.885, -.02, .035, .665, .775, .012), (1.985, -.01, .062, .655, .785, .014)], .005)
            limb('dark', [(1.84, -.15, .01, .65, .79, .03), (2.00, -.15, .05, .62, .80, .04)]); limb('paint', [(1.86, -.17, .03, .73, .82, .02), (2.02, -.16, .06, .71, .83, .02)], .006); piston((.05, .70, 2.02), (.03, .71, 1.80)); piston((-.15, .68, 2.02), (-.16, .70, 1.80), .017); [box('dark', -.14, -.02, y0, y0+.03, 1.70, 1.86, .010) for y0 in (.635, .775)]; cable([(-.02, .63, 2.02), (.03, .60, 1.92), (.0, .62, 1.80), (-.04, .66, 1.72)], .010)
        with grp(f'Elbow_{k}'): disc('dark', (-.08, 1.76), .078, .668, .772, 24); joint((-.08, 1.76), .075, .805, .815)
with grp('Elbow_R'), side('R'):
    tube('steel', (-.02, .74, 1.20), (-.02, .74, 1.42), .042, n=20); tube('dark', (-.02, .74, 1.300), (-.02, .74, 1.390), .066, .078, n=20, bevel=.006); [tube('dark', (-.02+a, .74+b, 1.23), (-.02+a, .74+b, 1.40), .014, n=8) for a, b in ((.055, .03), (-.055, .03), (.0, -.055))]
    limb('dark', [(1.36, -.10, .05, .66, .78, .03), (1.52, -.13, .09, .65, .80, .04), (1.71, -.12, .02, .67, .78, .03)]); limb('paint', [(1.40, .070, .125, .67, .78, .018), (1.52, .085, .150, .66, .79, .02), (1.66, .080, .140, .665, .785, .02)]); limb('paint', [(1.38, -.170, -.12, .67, .78, .018), (1.66, -.18, -.12, .66, .79, .02)]); verin((.045, .655, 1.70), (.045, .665, 1.42), .013); verin((-.06, .650, 1.70), (-.06, .665, 1.42), .013); cable([(-.02, .65, 1.72), (.0, .615, 1.62), (-.01, .62, 1.50), (-.02, .67, 1.40)], .010); [box('steel', -.10, .06, .655, .665, z, z+.012, .002) for z in (1.44, 1.50, 1.56, 1.62)]
    lamp('orange', [(.153, .700, 1.585), (.153, .752, 1.585)], .020, (1, 0, 0), .005, both=False, seat=.007); trappe(frame((.142, .725, 1.485), (0, 1, 0), (0, 0, 1)), .075, .085, 'paint', 3)
with grp('Elbow_R.n'), side('R'):
    pr = [(-.165, 1.330), (.085, 1.330), (.150, 1.395), (.170, 1.690), (.105, 1.790), (-.130, 1.790), (-.205, 1.690), (-.215, 1.395)]; cx, cz = -.02, 1.56; an = lambda y, q: [(cx+(x-cx)*q*1.14, y, cz-.02+(z-cz)*q*1.24) for x, z in pr]
    def bouclier(q, out):         # face extérieure en trois plaques, rainures en H, poignée
        dalle('armor', [q[7], q[2], q[3], q[6]], out, (0, .30, .74, 1), (0, 1), mats=('armor', 'paint', 'armor')); plate('armor', [tuple(q[i]) for i in (0, 1, 2, 7)], out, .003, .03); plate('armor', [tuple(q[i]) for i in (3, 4, 5, 6)], out, .003, .03); Q_ = [V(*q[i]) for i in (7, 2, 3, 6)]
        trappe(QF(Q_, out, .52, .28, .003), .105, .10, 'armor'); trappe(QF(Q_, out, .52, .73, .003), .105, .10, 'armor', 3); vis(QF(Q_, out, .5, .5), [(-.135, .125), (.135, .125), (-.135, -.125), (.135, -.125)]); F = QF(Q_, out, .52, .505, .006); pose('steel', F, .10, .016, .0, .018, .004, .002)
    coque([an(.795, .84), an(.840, 1.), an(.905, 1.), an(.945, .86)], 'armor', {'debut': 'paint', 'fin': bouclier, (0, 0): 'paint', (0, 4): 'paint', (1, 2): lambda q, o: creux(q, o, (.20, .2), 0), (1, 6): lambda q, o: creux(q, o, (.20, .2), 0)}, bevel=.007)
    lamp('orange', [(.166, .872, 1.475), (.172, .872, 1.610)], .014, (1, 0, 0), .004, both=False, seat=.005)
with grp('Hand_R'), side('R'):
    tube('dark', (.015, .735, 1.205), (.068, .690, 1.200), .024, n=14, bevel=.004); tube('steel', (.045, .708, 1.202), (.078, .682, 1.200), .017, n=12)
    limb('dark', [(1.125, -.065, .055, .715, .775, .015), (1.20, -.075, .065, .705, .785, .02), (1.26, -.055, .04, .710, .775, .015)], .006); limb('armor', [(1.135, -.055, .045, .778, .796, .006), (1.215, -.060, .050, .786, .806, .008)], .004); tube('steel', (-.02, .74, 1.245), (-.02, .74, 1.285), .048, n=20, bevel=.004)
    for x in (-.045, -.012, .021, .052): tube('steel', (x, .722, 1.13), (x, .772, 1.13), .017, n=12, bevel=.002)
with grp('Fingers_R'), side('R'):
    for i, x in enumerate((-.045, -.012, .021, .052)):
        l = (.90, 1., .97, .86)[i]; z1, z2, z3 = 1.13-.058*l, 1.13-.108*l, 1.13-.150*l
        limb('dark', [(z1, x-.0135, x+.0135, .735, .768, .005), (1.118, x-.0145, x+.0145, .733, .770, .005)], .003, 1); tube('steel', (x-.0155, .749, z1), (x+.0155, .749, z1), .0145, n=10); limb('dark', [(z2, x-.012, x+.012, .722, .752, .005), (z1-.006, x-.0135, x+.0135, .730, .764, .005)], .003, 1); tube('steel', (x-.0140, .735, z2), (x+.0140, .735, z2), .0125, n=10); limb('dark', [(z3, x-.009, x+.009, .702, .722, .004), (z2-.004, x-.012, x+.012, .720, .749, .005)], .003, 1); box('armor', x-.010, x+.010, .766, .775, z1+.012, 1.112, .003)
with grp('Thumb_R'), side('R'): tube('steel', (.055, .68, 1.20), (.075, .70, 1.20), .020, n=12); solid('dark', [V(x, y, 1.20) for x, y in ((.05, .668), (.082, .668), (.082, .700), (.05, .700))], [V(x, y, 1.135) for x, y in ((.068, .655), (.095, .655), (.095, .682), (.068, .682))], .004); tube('steel', (.066, .668, 1.132), (.098, .668, 1.132), .0145, n=10); solid('dark', [V(x, y, 1.13) for x, y in ((.069, .656), (.094, .656), (.094, .680), (.069, .680))], [V(x, y, 1.078) for x, y in ((.072, .672), (.090, .672), (.090, .690), (.072, .690))], .004)
with grp('Elbow_L'), side('R'):
    beam('dark', [(-.10, -.80, -.67, 1.68, 1.84, .03), (.10, -.83, -.65, 1.66, 1.86, .04), (.30, -.82, -.66, 1.67, 1.85, .04)]); beam('armor', [(-.12, -.865, -.80, 1.68, 1.85, .025), (.0, -.905, -.80, 1.62, 1.91, .035), (.26, -.905, -.80, 1.63, 1.90, .035), (.34, -.875, -.80, 1.68, 1.86, .025)]); beam('armor', [(.0, -.79, -.69, 1.865, 1.905, .012), (.28, -.79, -.69, 1.865, 1.900, .012)])
    box('dark', .04, .22, -.920, -.900, 1.69, 1.84, .006); vents((.05, -.922, 1.765), (.21, -.922, 1.765), 6, (0, 0, .11), (1, 0, 0), 'steel', .008); trappe(frame((.13, -.795, 1.911), (1, 0, 0), (0, 1, 0)), .14, .07, 'paint', 3); bolts([(.01, -.905, 1.66), (.25, -.905, 1.67), (.01, -.905, 1.87), (.25, -.905, 1.86)], (0, -1, 0)); piston((-.06, -.66, 1.70), (.26, -.645, 1.72), .018); cable([(-.10, -.66, 1.84), (-.02, -.62, 1.92), (.14, -.63, 1.92), (.30, -.67, 1.84)], .013); cable([(-.08, -.70, 1.67), (.06, -.69, 1.58), (.24, -.70, 1.58), (.36, -.72, 1.66)], .012)
with grp('Cannon'), side('R'), at(0, -.74, 1.76):
    HX = lambda x, w, h0, h1, c: (x, -w, w, h0, h1, c)
    beam('dark', [HX(.24, .066, -.095, .085, .025), HX(1.06, .066, -.085, .080, .025)]); beam('paint', [HX(.33, .088, -.118, .040, .028), HX(.60, .094, -.124, .044, .030), HX(1.00, .082, -.100, .040, .026)]); beam('armor', [HX(.31, .078, .052, .118, .028), HX(.40, .090, .046, .134, .032), HX(.96, .078, .046, .112, .028), HX(1.06, .062, .050, .096, .022)]); beam('dark', [HX(.44, .034, .100, .142, .010), HX(.92, .030, .090, .122, .010)])
    for i in range(9): box('steel', .455+i*.050, .478+i*.050, -.026, .026, .118, .1455-i*.0022, .002)
    for s in (1, -1):
        lamp('orange', [(.42, s*.0915, .043), (.72, s*.0885, .042), (1.02, s*.0750, .041)], [.022, .026, .018], (0, s, .12), .006, both=False, seat=.010)
        trappe(frame((.50, s*.0945, -.040), (-s, 0, 0), (0, 0, 1)), .16, .085, 'paint', 4); trappe(frame((.78, s*.0905, -.040), (-s, 0, 0), (0, 0, 1)), .20, .070, 'paint'); vis(frame((.86, s*.0800, .085), (-s, 0, 0), (0, 0, 1)), [(0, 0), (.30*s, .008), (.15*s, .004)]); strip('steel', (.68, s*.0955, -.095), (.96, s*.088, -.085), .012, .010, both=False, bevel=.002); cable([(.30, s*.075, -.05), (.36, s*.108, -.075), (.52, s*.112, -.100), (.62, s*.085, -.112)], .009)
    # fût : manchon nervuré, canon carré, frein de bouche à évents
    beam('dark', [HX(1.04, .076, -.096, .086, .024), HX(1.13, .076, -.096, .086, .024)]); beam('paint', [HX(1.12, .066, -.084, .074, .022), HX(1.46, .060, -.074, .066, .020)]); beam('dark', [HX(1.45, .050, -.060, .054, .016), HX(1.56, .050, -.060, .054, .016)]); beam('armor', [HX(1.10, .044, .072, .100, .012), HX(1.40, .038, .062, .086, .012)])
    for s in (1, -1): vents((1.17, s*.067, -.008), (1.43, s*.063, -.008), 7, (0, 0, .070), (0, s, 0), 'dark', .010); vis(frame((1.15, s*.068, -.058), (-s, 0, 0), (0, 0, 1)), [(0, 0), (-.26*s, .004)])
    for x0, x1 in ((1.535, 1.585), (1.610, 1.640), (1.665, 1.725)): beam('paint', [HX(x0, .064, -.078, .070, .018), HX(x1, .064, -.078, .070, .018)], .005)
    beam('dark', [HX(1.54, .052, -.064, .058, .014), HX(1.715, .052, -.064, .058, .014)], caps=True); tube('steel', (1.66, 0, -.004), (1.732, 0, -.004), .042, n=24, hole=.030, bevel=.003); [box('dark', 1.70, 1.729, y-.009, y+.009, z-.009, z+.009, .002) for y in (-.046, .046) for z in (-.058, .050)]; lamp('anneau', [(1.603, .0655, -.030), (1.603, .0655, .024)], .012, (0, 1, 0), .003, seat=.004)
    # dessous : tube de gaz, poignée, bloc batterie
    tube('steel', (.58, 0, -.150), (1.30, 0, -.108), .019, n=14, bevel=.003); [box('dark', x, x+.040, -.028, .028, -.172, -.085, .005) for x in (.62, .84, 1.02)]; cable([(.70, 0, -.155), (.69, 0, -.230), (.86, 0, -.238), (.89, 0, -.150)], .013, 'dark'); beam('dark', [HX(.32, .050, -.205, -.11, .015), HX(.54, .050, -.195, -.11, .015)]); [strip('steel', (.34, s*.052, -.150), (.52, s*.052, -.150), .010, .006, both=False) for s in (1, -1)]; lamp('orange', [(.39, .0525, -.176), (.48, .0525, -.173)], .010, (0, 1, 0), .003, seat=.004)
# ---------- jambes ----------
for k in 'LR':
    with side(k):
        with grp(f'Thigh_{k}'):
            disc('dark', (0, 1.36), .135, .165, .30, 28, .008); disc('steel', (0, 1.36), .055, .15, .42, 18)
            pod = [(.00, .165), (.105, .115), (.13, -.03), (.06, -.17), (-.07, -.17), (-.14, -.03), (-.11, .115)]; coque([[(x*q, y, 1.36+z*q) for x, z in pod] for y, q in ((.335, 1.06), (.390, 1.10), (.425, .90))], 'armor', {'debut': None, 'fin': None}, bevel=.006); plate('armor', [(x*.90, .425, 1.36+z*.90) for x, z in pod], (0, 1, 0), 0, .02, .003, .006); pose('dark', frame((-.005, .425, 1.338), (-1, 0, 0), (0, 0, 1)), .125, .200, -.004, .0045, .035, .002); vents((-.005, .431, 1.255), (-.005, .431, 1.420), 5, (.085, 0, 0), (0, 1, 0), 'steel', .006); lamp('orange', [(.078, .428, 1.405), (.090, .428, 1.335), (.062, .428, 1.265)], .010, (0, 1, 0), .003, both=False, seat=.004);  
            limb('dark', [(1.00, .03, .20, .20, .36, .04), (1.20, -.07, .16, .17, .34, .05), (1.36, -.09, .10, .17, .32, .04)]); limb('armor', [(1.015, .165, .245, .185, .375, .035), (1.10, .155, .275, .165, .385, .045), (1.28, .10, .235, .165, .365, .045), (1.37, .085, .165, .185, .335, .03)]); limb('armor', [(1.04, .02, .15, .345, .395, .02), (1.20, -.03, .13, .345, .400, .02)]); limb('paint', [(1.02, -.03, .02, .20, .36, .015), (1.24, -.12, -.06, .18, .34, .02)])
            strip('dark', (.262, .205, 1.058), (.262, .345, 1.058), .066, .024, both=False, bevel=.006); lamp('orange', [(.276, .222, 1.058), (.276, .328, 1.058)], .036, (1, 0, .1), .008, both=False, seat=.010); trappe(frame((.252, .275, 1.285), (0, 1, 0), (-.30, 0, 1)), .085, .055, 'armor'); rainure(frame((.268, .275, 1.120), (0, 1, 0), (-.1, 0, 1)), .15); vis(frame((.262, .275, 1.190), (0, 1, 0), (-.22, 0, 1)), [(-.046, .022), (.046, .022), (-.050, -.040), (.050, -.040)]); trappe(frame((.10, .402, 1.130), (-1, 0, 0), (0, 0, 1)), .070, .10, 'armor', 3); verin((-.02, .175, 1.27), (.10, .185, 1.00), .013); cable([(-.08, .27, 1.30), (-.135, .28, 1.18), (-.06, .29, 1.05), (.03, .29, .97)], .011); emblem(.085, frame((.262, .27, 1.19), (0, 1, 0), (-.22, 0, 1)) @ Matrix.Translation((0, 0, .004)), 'dark'); strip('dark', (.150, .185, 1.335), (.150, .325, 1.335), .012, .04, both=False)
            piston((-.09, .22, 1.28), (.03, .23, .99), .020); piston((-.09, .31, 1.28), (.03, .31, .99), .020); [box('dark', .06, .21, y0, y0+.035, .85, 1.03, .012) for y0 in (.180, .350)]; cable([(-.05, .16, 1.30), (-.10, .15, 1.16), (.0, .16, 1.04), (.10, .17, .96)], .010)
        with grp(f'Shin_{k}'):
            disc('dark', (.14, .92), .090, .218, .347, 28, .006); disc('steel', (.14, .92), .040, .165, .40, 16)
            with at(0, .285, 0): joint((.14, .92), .072, .0, .102); 
            limb('dark', [(.33, -.13, -.02, .24, .36, .03), (.55, -.08, .06, .22, .37, .04), (.82, .02, .18, .22, .35, .04)]); limb('armor', [(.35, -.055, .035, .225, .375, .025), (.44, -.040, .075, .205, .390, .035), (.66, .045, .185, .195, .385, .04), (.80, .105, .265, .190, .375, .04), (.855, .160, .255, .205, .355, .03)]); limb('armor', [(.46, -.09, .0, .372, .412, .015), (.70, -.01, .11, .362, .410, .02)]); limb('paint', [(.40, -.165, -.12, .245, .355, .015), (.62, -.13, -.07, .235, .360, .018)])
            with at(0, .285, 0): joint((-.035, .755), .100, -.095, .100, True)
            disc('dark', (-.035, .755), .070, .165, .20, 20); vents((.055, .30, .50), (.125, .30, .64), 4, (0, .10, 0), (.4, 0, 1), 'dark', .10); trappe(frame((.236, .285, .800), (0, 1, 0), (.35, 0, 1)), .085, .060, 'paint', 2); rainure(frame((.150, .290, .610), (0, 1, 0), (.45, 0, 1)), .13); vis(frame((.200, .288, .705), (0, 1, 0), (.45, 0, 1)), [(-.065, 0), (.065, 0)]); limb('paint', [(.845, .175, .262, .215, .345, .022), (.905, .185, .285, .205, .355, .026), (.945, .180, .262, .225, .335, .020)], .006); cable([(-.09, .20, .80), (-.15, .20, .64), (-.13, .21, .45), (-.10, .22, .32)], .011); cable([(-.09, .37, .72), (-.145, .375, .58), (-.125, .365, .42)], .009); bolts([(-.07, .412, .50), (-.02, .412, .49), (.0, .412, .67), (.09, .412, .67)], (0, 1, 0)); piston((-.10, .245, .66), (-.16, .26, .33), .017); piston((-.10, .335, .66), (-.16, .34, .33), .017); [box('dark', -.155, -.045, y0, y0+.030, .19, .37, .010) for y0 in (.205, .365)]
        with grp(f'Foot_{k}'):
            disc('dark', (-.10, .24), .070, .238, .362, 24, .005); disc('steel', (-.10, .24), .030, .19, .41, 16)
            with at(0, .30, 0): joint((-.10, .24), .070, .06, .102, True)
            beam('dark', [(-.26, .225, .375, .015, .10, .03), (-.12, .205, .395, .012, .17, .04), (.08, .200, .400, .012, .15, .04), (.17, .205, .395, .012, .11, .03)]); beam('armor', [(-.03, .215, .385, .150, .245, .035), (.06, .195, .405, .110, .205, .04), (.185, .190, .410, .080, .125, .02)]); [lamp('orange', [(.040, y0, .128), (.165, y0+e*.002, .090)], .014, (0, e, .25), .004, both=False, seat=.005) for y0, e in ((.1905, -1), (.4095, 1))]; trappe(frame((.060, .30, .212), (0, 1, 0), (-1, 0, .35)), .085, .060, 'armor')
            for y0 in (.187, .305): beam('paint', [(.165, y0, y0+.108, .008, .115, .02), (.27, y0+.004, y0+.104, .006, .092, .02), (.345, y0+.014, y0+.094, .006, .048, .014)]); beam('armor', [(.180, y0+.012, y0+.096, .112, .130, .006), (.270, y0+.016, y0+.092, .090, .106, .006)], .004, 1); tube('steel', (.168, y0+.006, .062), (.168, y0+.102, .062), .036, n=14)
            for y0 in (.205, .315): beam('paint', [(-.225, y0, y0+.080, .006, .085, .015), (-.325, y0+.008, y0+.072, .006, .045, .012)]); tube('steel', (-.232, y0+.004, .055), (-.232, y0+.076, .055), .026, n=12)
            piston((-.13, .30, .13), (-.17, .30, .30), .015) if 0 else None; box('rubber', -.20, .16, .215, .385, 0, .016, .004); bolts([(.02, .245, .236), (.02, .355, .236), (.14, .235, .160), (.14, .365, .160)], (.45, 0, 1))
G_ = list(PV)[1:]; finish({'Exo_Blindage': [g+'.a' for g in (*G_, *NEUF)], 'Exo_Mecanique': [*G_, *NEUF]}, {}, {g: PV[g] for g in G_}, 2048)
rig.apply(OUTF)
bx = lambda x0, x1, y0, y1, z0, z1, k=1.: [(rig.K*x, rig.K*((y0+y1)/2+(y-(y0+y1)/2)*q), rig.K*z) for z, q in ((z0, 1), (z1, k)) for x in (x0, x1) for y in (y0, y1)]
if MODE == 'collision': collision([bx(-.42, .48, -.90, .90, 0, 1.36, .5), bx(-.55, .85, -.50, .50, 1.36, 2.55, .75), bx(-.32, .40, .56, 1.08, 1.50, 2.47, .9), bx(-.32, .40, -1.08, -.56, .95, 2.47, .9)], os.path.dirname(os.path.abspath(OUTF))+'/exosuit-mk2-collision.glb')
