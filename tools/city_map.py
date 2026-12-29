"""Map Urban (mètres, Z en haut, nord = +Y) : cour fortifiée au coucher du soleil, d'après les 3 images de référence de Nathan.
blender -b --factory-startup --python tools/city_map.py -- dossier_textures sortie.glb dossier_polyhaven dossier_textures_jeu [apercu.jpg [vues]]"""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); A = sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.read_factory_settings(use_empty=True)
from city_kit import *; import city_kit as K; sys.stdout.reconfigure(encoding='utf-8')
D = os.path.abspath(A[0]).replace('\\', '/'); M = lambda n, t, **k: material(n, k.pop('tex', n), t, d=D, **k)
M('plaster', 3.4); M('plaster2', 3.4); M('concrete', 2.4); M('roof', 4.); M('sidewalk', 2.6); M('asphalt', 4., bump=.6); M('paint', 2., mask=True); M('wood', 1.1); M('shutter', 1.3); M('corrugated', 1.5); M('container', 1.6); M('fabric', 1.8); M('metal', 1.); M('bark', .9); M('soil', 2.); [M(v, 1., mask=True) for v in ('olive', 'ivy', 'bougain', 'grass', 'palm')]
M('linen', 1.2, tex='plaster2', bump=.2); M('painted', 1.5, tex='concrete', bump=.25)
material('glass', color=(.035, .045, .055), rough=.08); material('glass-lit', color=(1, .36, .1), emit=.75); material('bulb', color=(1, .6, .25), emit=9); material('water', color=(.02, .018, .02), rough=.03)
r = K.rnd
# ---------- sol ----------
K.SCANS[0] = True
for i in range(-68, 68, 2):
    for j in range(-50, 52, 2):
        k = 1 if -34 <= i < 34 and -20 <= j < 28 else 2
        for a in range(0, 2, k):
            for b in range(0, 2, k): x, y = i+a, j+b; poly('asphalt', [(x, y, 0), (x+k, y, 0), (x+k, y+k, 0), (x, y+k, 0)])
def block(P, w=1.9, h=.16):
    Q = offset(P, w); poly('sidewalk', [(*p, h) for p in Q])
    for i in range(len(Q)):
        q, L = edge(Q[i], Q[(i+1) % len(Q)]); n = round(L/1.)
        with at(*q):
            for k in range(n): c = (.62, .16, .13) if k % 2 else (.98, .94, .88); bb('concrete', L*k/n+.006, -.17, -.05, L*(k+1)/n-.006, .02, h+.012, .03, tint=c)
def crosswalk(x, y, a, n=8, L=2.8):
    with at(x, y, .012, a): [poly('paint', [(i*.95-n*.475, -L/2, 0), (i*.95-n*.475+.55, -L/2, 0), (i*.95-n*.475+.55, L/2, 0), (i*.95-n*.475, L/2, 0)]) for i in range(n)]
crosswalk(0, -11.2, 0); crosswalk(-10.3, .4, -42, 6); crosswalk(9., .8, 42, 6); crosswalk(-1., 9.8, 0, 6)
for x, y, s in ((3.6, -6.4, 1.5), (-4.6, -5.6, 1.), (6.8, -2.6, 1.1), (-7.3, -2.2, .8), (1.2, 7.4, 1.)):    # flaques
    poly('water', [(x+s*(1.5+.5*math.sin(3*t+x))*math.cos(t), y+s*(.62+.2*math.sin(2*t+y))*math.sin(t), .006) for t in [2*math.pi*i/30 for i in range(30)]])
prop('egout', 3.9, -13.4, -.045, 20); prop('egout', -14.5, -.2, -.045, 50); prop('egout', 16, 2.4, -.045)
# ---------- immeuble aux balcons ----------
P = [(-21.1, 12.6), (-13, 4), (-5.25, 12.9), (-5.4, 22.9), (-21.1, 22.5)]; H = 9.9; block(P)
w = lambda x, f, k='window', l=1.25, h=1.35: (x, 3.5+3.2*f+.95, l, h, k); L0 = edge(P[0], P[1])[1]; L1 = edge(P[1], P[2])[1]
faces = {0: [(2.2, .16, 2.6, 2.6, 'shutter'), (5.2, .16, 1., 2.2, 'door'), (8.6, 1.5, .9, .7, 'window*bars'), w(2, 0), w(4.8, 0, 'window*lit*bars'), w(2, 1, 'window*bars'), w(4.8, 1), (9.4, 3.55, 1.9, 2.3, 'french*lit'), (9.4, 6.75, 1.9, 2.3, 'french')],
         1: [(1.5, 1.2, .8, .9, 'window*bars'), (4.6, .16, 2.7, 2.55, 'shutter'), (8.2, .16, 2.7, 2.55, 'shutter*b'), (1.5, 3.55, 1.5, 2.3, 'french*lit'), (1.5, 6.75, 1.5, 2.3, 'french'), w(5.2, 0, 'window*bars', 1.5), w(9.2, 0, 'window*lit*bars'), w(5.2, 1, 'window', 1.5), w(9.2, 1, 'window*lit')],
         2: [w(2, 0), w(6, 0, 'window*lit'), w(2, 1), w(6, 1, 'window*bars')]}
building(P, H, faces, bands=(3.42, 6.62), par=.95)
u0, u1 = (Vector((*P[0], 0))-Vector((*P[1], 0))).normalized(), (Vector((*P[2], 0))-Vector((*P[1], 0))).normalized(); O = offset(P, 1.35); c0 = Vector((*P[1], 0)); cO = Vector((*O[1], 0))
for f in (3.42, 6.62):      # balcons enveloppant l'angle
    a, b = c0+u0*4.4, c0+u1*3.2; na, nb = Vector((-u0.y, u0.x, 0))*1.35, Vector((u1.y, -u1.x, 0))*1.35; ring = [a, a+na, cO, b+nb, b]
    Z = [Vector((0, 0, z)) for z in (f-.12, f+.1)]; poly('concrete', [p+Z[1] for p in ring]); poly('concrete', [p+Z[0] for p in ring[::-1]])
    for p, q in zip(ring, ring[1:]): poly('concrete', [p+Z[0], q+Z[0], q+Z[1], p+Z[1]], tint=(1, .96, .9))
    I = [a, a+na*.95, c0+(cO-c0)*.95, b+nb*.95, b]; rail([tuple(p[:2]) for p in I], f+.1)
    for k, t in ((.25, 'ivy'), (.8, 'ivy')): p = c0+(cO-c0)*.7+u0*k*3; lathe('concrete', p.x, p.y, f+.1, [(.0, 0), (.16, 0), (.24, .38), (.2, .38), (0, .34)], 12, tint=(.75, .5, .38)); [card('ivy', (p.x, p.y, f+.4), (r.gauss(0, .5), r.gauss(0, .5), 1), (r.gauss(0, 1), r.gauss(0, 1), 0), .8, .8, (p.x, p.y, f)) for _ in range(6)]
with on(P, 0):
    with at(L0, -1.33, 0): vines('ivy', -4.2, -.2, 7.75, 1.7, 9)
    pipe(.35, .16, H); walllamp(6.9, 2.75); ac(6.6, 7.6); bin_(7.6, -.7, .16, 5)
with on(P, 1):
    with at(0, -1.33, 0): vines('ivy', .2, 2.9, 7.75, 1.3, 5)
    awning(2.9, 9.9, 3.15); walllamp(2.6, 2.6); walllamp(6.4, 2.5); ac(7.2, 4.4); ac(7.2, 7.8); pipe(11.3, .16, H); crate(6.4, -.75, .16, .9, .7, .8, 4); crate(6.35, -.72, .96, .6, .5, .45, 20); crate(2.5, -.6, .16, .6, .6, .95, 0); bin_(10.6, -.6, .16); bin_(.6, -.6, .16, 10); crate(10., -.8, .16, .7, .7, .7, 30)
    tube('metal', [(0, -.03, 3.2), (4, -.04, 3.24), (11.5, -.03, 3.22)], .014, 4)
# toit : pergola, cuve, panneaux
with at(-13, 9.6, H, 43):
    for x in (-2, 2):
        for y in (-1.6, 1.6): bb('wood', x-.07, y-.07, 0, x+.07, y+.07, 2.5, .012, swap=True)
    for y in (-1.6, 1.6): bb('wood', -2.4, y-.05, 2.5, 2.4, y+.05, 2.66)
    for i in range(17): bb('wood', -2.35+i*.29, -2.1, 2.66, -2.27+i*.29, 2.1, 2.76, .008, swap=True)
    for i in range(14): card('ivy', (r.uniform(-2.2, -.6), r.uniform(-1.8, 1.8), 2.75), (r.gauss(0, .6), r.gauss(0, .6), .35), (r.gauss(0, 1), r.gauss(0, 1), 0), 1., 1., (-1.4, 0, 1.8))
    bb('wood', -1.2, -.5, .1, 1.2, .4, .5, .03); bb('linen', -1.2, -.5, .5, 1.2, .4, .66, .05, tint=(1, 1, 1)); wire((-2, -1.6, 2.45), (2, -1.6, 2.45), .25); [lathe('bulb', -2+4*i/8, -1.6, 2.36-.25*4*(i/8)*(1-i/8), [(0, 0), (.035, .03), (.02, .07), (0, .07)], 6) for i in range(1, 8)]; light('mur', 0, -1., 2.1)
tank(-11, 18, H); antenna(-15, 19, H, 3); antenna(-8.6, 14, H, 2.6); dish(-18.6, 11.8, H, 200)
# ---------- immeuble à l'escalier ----------
Q = [(3.5, 15), (13.6, 5.6), (19.2, 13.5), (19.2, 22.5), (8.2, 22.9), (3.5, 17.7)]; h2 = 6.6; block(Q, 2.2); LQ = edge(Q[0], Q[1])[1]
building(Q, h2, {0: [(3.4, 1.3, 1.1, .9, 'window*bars'), (9.6, 4.2, 1.2, 1.3, 'window*lit*bars'), (12.5, 1.4, .8, .8, 'window')], 1: [(2.2, .16, 1., 2.2, 'door'), (5.2, 1.2, 1.3, 1.2, 'window*lit*bars'), (2.4, 4.3, 1.2, 1.3, 'window*bars'), (6.6, 4.3, 1.2, 1.3, 'window')]}, 'plaster2', (3.4,), .5, {0: (.3, 1.8)})
def stairs(H, x0=1.5, st=.33):      # longe la façade : bas à droite, arrivée à gauche dans l'ouverture (.3, 1.8) du parapet
    n = math.ceil((H-.16)/.2); x1 = x0+n*st
    for i in range(n): x = x1-(i+1)*st; z = .16+(H-.16)*(i+1)/n; bb('concrete', x, -1.6, z-.24, x+st+.02, 0, z, .012)
    bb('concrete', .2, -1.6, H-.3, x0+.02, 0, H, .015); c = [(x1+.1, 0), (x1+.1, .7), (x0, H+.55), (.2, H+.55), (.2, 0)]; o = lambda y: [(x, y, z) for x, z in c]; poly('plaster2', o(-1.82)[::-1]); poly('plaster2', o(-1.6)); [poly('plaster2', [(a, -1.6, b), (a, -1.82, b), (d, -1.82, e), (d, -1.6, e)][::-1]) for (a, b), (d, e) in zip(c, c[1:])]
    poly('plaster2', [(.2, -1.82, 0), (.2, 0, 0), (.2, 0, H+.55), (.2, -1.82, H+.55)][::-1]); bb('plaster2', .2, -1.6, H, .4, 0, H+.55)
    [poly('concrete', [(a, -1.9, b+.07), (d, -1.9, e+.07), (d, -1.54, e+.07), (a, -1.54, b+.07)][::-1]) or poly('concrete', [(a, -1.9, b-.05), (d, -1.9, e-.05), (d, -1.9, e+.07), (a, -1.9, b+.07)][::-1]) for (a, b), (d, e) in zip(c[1:3], c[2:4])]
    tube('metal', [(x1, -1.7, 1.25), (x0, -1.7, H+1.1), (.25, -1.7, H+1.1)], .025, 6); [tube('metal', [(x1-(x1-x0)*k/6, -1.7, .7+(H-.15)*k/6), (x1-(x1-x0)*k/6, -1.7, 1.25+(H-.15)*k/6)], .018, 6) for k in range(7)]
with on(Q, 0):
    stairs(h2)
    walllamp(8.2, 5.95); ac(11.6, 4.4); bb('painted', 4.9, -2.05, .9, 5.7, -1.82, 2.0, .02, tint=(.7, .66, .6)); crate(3.4, -2.3, .16, 1.1, .7, .8, 3); crate(4.4, -2.35, .16, .7, .7, .6, 15)
rail([(5.12, 13.66), (13.5, 6.05), (18.8, 13.6), (18.8, 22.1)], h2+.6, .75)
with at(13.6, 14.6, h2, 45): building([(-2, -1.6), (2, -1.6), (2, 1.6), (-2, 1.6)], 2.7, {0: [(0, .02, 1., 2.1, 'door')], 1: [(1.6, 1, .7, .7, 'window')]}, 'plaster2', (), .15); tube('metal', [(1, .8, 2.7), (1, .8, 3.9)], .12, 10)
with on(Q, 1): walllamp(3.4, 2.8); bin_(1.1, -.7, .16); crate(7.4, -.8, .16, .9, .9, .8, 8); pipe(8.9, .16, h2)
tank(9.6, 19, h2, .7, 1.3); antenna(16.8, 20, h2, 2.4)
# ---------- rond-point de l'olivier ----------
n = 8; Rr = 3.0
poly('soil', [(Rr*math.cos(2*math.pi*(i+.5)/n), .2+Rr*math.sin(2*math.pi*(i+.5)/n), .55) for i in range(n)])
for i in range(36): a, b = 2*math.pi*i/36, 2*math.pi*(i+1)/36; c = (.62, .16, .13) if i % 2 else (.98, .94, .88); G = lambda R, t, z: (R*math.cos(t), .2+R*math.sin(t), z); [poly('concrete', q, tint=c) for q in ([G(3.95, a, 0), G(3.95, b, 0), G(3.93, b, .13), G(3.93, a, .13)], [G(3.93, a, .13), G(3.93, b, .13), G(3.89, b, .16), G(3.89, a, .16)], [G(3.89, a, .16), G(3.89, b, .16), G(3.65, b, .16), G(3.65, a, .16)])]
poly('sidewalk', [(3.66*math.cos(2*math.pi*i/36), .2+3.66*math.sin(2*math.pi*i/36), .15) for i in range(36)])
for i in range(n): a = 360*i/n; barrier(2.98*math.cos(math.radians(a)), .2+2.98*math.sin(math.radians(a)), a, 2.05, z=.15); q = math.radians(a+22.5); crate(3.2*math.cos(q), .2+3.2*math.sin(q), .15, .42, .42, .92, a+22.5) if i % 2 else bb
for i in range(34): a, R = r.random()*6.28, 2.5*math.sqrt(r.random()); card('grass', (R*math.cos(a), .2+R*math.sin(a), .53), (0, 0, 1), (r.gauss(0, 1), r.gauss(0, 1), 0), .7, .45, (0, .2, -2), (1, .9, .7))
olive(0, .2, .55, 1.12)
# ---------- maison à la terrasse (sud-ouest) ----------
R = [(-25.9, -12.5), (-22.4, -15), (-12.5, -15), (-9.4, -8), (-16.2, -1.5), (-25.9, -1.5)]; h3 = 3.9; block(R, 1.7)
building(R, h3, {1: [(2.4, 1.2, 1.3, 1.2, 'window*bars'), (6.4, .16, 1., 2.2, 'door')], 2: [(1.6, 1.1, 1.5, 1.3, 'window*lit*bars'), (4.2, .16, 1., 2.2, 'door'), (6.4, 1.2, .9, 1., 'window')], 3: [(2., 1.1, 1.4, 1.3, 'window*bars'), (5., .16, 2.6, 2.5, 'shutter'), (8., 1.2, 1., 1.1, 'window*lit')], 5: [(3., 1.2, 1.2, 1.2, 'window'), (7., 1.2, 1.2, 1.2, 'window*lit*bars')]}, 'plaster', (), .95, {4: (.3, 1.8)})
with on(R, 4): stairs(h3); walllamp(8.9, 2.7)
with on(R, 2): walllamp(3.2, 2.7); crate(6.6, -.8, .16, .9, .9, .75, 12); bin_(.7, -.6, .16); vines('bougain', 0, 1.2, h3+.9, 2., 4)
with on(R, 1): vines('bougain', 3., 9.6, h3+1., 2.6, 26); vines('ivy', .2, 4, h3+1., 2.8, 12)
with on(R, 3): walllamp(3.4, 2.75); ac(6.9, 2.9); pipe(9.1, .16, h3); awning(3.5, 6.5, 3.2, 1.1, .4); crate(1., -.7, .16, .7, .7, .7, 20)
def pergola(x, y, z, a, w=2.4, d=2.1):
    with at(x, y, z, a):
        for sx in (-w+.4, w-.4):
            for sy in (-d+.5, d-.5): bb('wood', sx-.07, sy-.07, 0, sx+.07, sy+.07, 2.5, .012, swap=True)
        for sy in (-d+.5, d-.5): bb('wood', -w, sy-.05, 2.5, w, sy+.05, 2.66)
        for i in range(int(2*w/.29)): bb('wood', -w+.05+i*.29, -d, 2.66, -w+.13+i*.29, d, 2.76, .008, swap=True)
        for s in (-1, 1): bb('wood', -1.2, s*1.25-.45, .1, 1.2, s*1.25+.45, .45, .03); bb('linen', -1.2, s*1.25-.45, .45, 1.2, s*1.25+.45, .62, .05, tint=(1, 1, 1)); bb('linen', -1.2, s*1.62-.1, .6, 1.2, s*1.62+.1, 1.05, .05, tint=(1, 1, 1))
        bb('wood', -.6, -.35, .35, .6, .35, .42); light('mur', 0, 0, 2.2)
        for sy in (-d+.5, d-.5): wire((-w+.4, sy, 2.45), (w-.4, sy, 2.45), .25); [lathe('bulb', -w+.4+(2*w-.8)*i/8, sy, 2.36-(i/8)*(1-i/8), [(0, 0), (.035, .03), (.02, .07), (0, .07)], 6) for i in range(1, 8)]
pergola(-17.4, -9.6, h3, 0, 2.9, 2.5)
def pot(x, y, z, m='ivy', s=.8, n=6): lathe('concrete', x, y, z, [(0, 0), (.18, 0), (.27, .42), (.22, .42), (0, .38)], 12, tint=(.8, .52, .4)); [card(m, (x, y, z+.4), (r.gauss(0, .5), r.gauss(0, .5), 1), (r.gauss(0, 1), r.gauss(0, 1), 0), s, s, (x, y, z)) for _ in range(n)]
for x, y in ((-13.4, -14.2), (-11.4, -9.8), (-13, -5.6), (-24.8, -2.6), (-24.8, -11.4), (-20.6, -14.2)): pot(x, y, h3, r.choice(('ivy', 'grass', 'olive')))
for x, y in ((-24.2, -9.6), (-24.2, -8.2)): bb('painted', x-.5, y-.45, h3+.05, x+.5, y+.45, h3+.8, .03)
# ---------- maison à la citerne (sud-est) ----------
S = [(10.4, -12.2), (26.2, -12.2), (26.2, -1.5), (16.2, -1.5), (10.4, -8)]; h4 = 4.3; block(S, 1.7)
building(S, h4, {0: [(3.2, .9, 2.4, 1.6, 'window*lit'), (6.2, .16, 1., 2.2, 'door'), (9.5, 1.2, 1.2, 1.2, 'window*bars'), (13., 1.2, 1.2, 1.2, 'window')], 1: [(3, 1.2, 1.2, 1.2, 'window'), (7.5, 1.2, 1.2, 1.2, 'window*bars')], 2: [(2.4, 1.2, 1.2, 1.2, 'window*lit*bars'), (6.4, .16, 2.7, 2.6, 'shutter')], 3: [(1.8, 1.2, 1.2, 1.2, 'window*bars'), (4.8, .16, 1., 2.2, 'door'), (7., 1.2, 1., 1.1, 'window*lit')], 4: [(2.1, 1.1, 1.2, 1.3, 'window*lit')]}, 'plaster2', (), .85, {2: (.3, 1.8)} if False else {})
with on(S, 0): awning(1.4, 7.4, 3.1, 1.5); walllamp(8, 2.7); crate(10.6, -.8, .16, .9, .9, .8, 5); crate(11.7, -.8, .16, .8, .8, .6, 30); bin_(14.6, -.6, .16); pipe(15.4, .16, h4)
with on(S, 3): walllamp(3.6, 2.7); ac(6.9, 2.9); crate(.6, -.8, .16, .8, .8, .7, 18); crate(.6, -.8, .86, .6, .6, .5, 40)
with on(S, 2): walllamp(4.2, 2.8); awning(4.7, 8.1, 3.25, 1.1, .4); bin_(9.4, -.6, .16)
tank(18.2, -8.8, h4, 1., 1.8)
for x, y in ((12.6, -9.8), (23.8, -3.2), (24.9, -3.2), (23.2, -8)): bb('painted', x-.5, y-.45, h4+.05, x+.5, y+.45, h4+.85, .03); lathe('metal', x, y, h4+.85, [(.32, 0), (.32, .03), (0, .03)], 18, tint=(.35, .35, .35))
antenna(25, -10.8, h4, 2.4); dish(12.2, -11.2, h4, 150); pot(17, -2.6, h4); crate(20.6, -4., h4, 1.1, 1.1, .9, 10)
# ---------- rue ----------
RED, YEL = (.6, .14, .12), (.8, .5, .08)
for b in ((-5.6, -8.6, 62, 2.6, RED), (6.2, -7.6, -55, 2.6, RED), (-18.6, 2.4, -38, 3., YEL), (20.6, 5.2, 72, 3., YEL), (26.4, 1.6, 100, 3., YEL), (-1.6, 14.6, 84, 2.2, RED), (.6, -16., 88, 2.4, RED), (-28.6, 8.2, 8, 2.6, YEL)): barrier(*b)
for p in ((-6.9, -12.6), (-7.6, -12.9), (30.6, 12.4), (-31.4, 1.2), (3.2, 24.8)): drum(*p)
lamp(-8.6, 6.0, .16, -48); lamp(11.9, 4.4, .16, 215); lamp(-8.6, -6.6, .16, 20); lamp(9.2, -5.8, .16, 160); lamp(-31.6, 12, 0, 0); lamp(31.6, 8, 0, 180)
for a, b, g in (((-8.6, 6, 6.2), (11.9, 4.4, 6.2), .8), ((-8.6, 6, 6.1), (-13.2, 6, 9.8), .3), ((-8.6, 6, 6.2), (-8.6, -6.6, 6.2), .7), ((11.9, 4.4, 6.2), (9.2, -5.8, 6.2), .6), ((-8.6, -6.6, 6.1), (-13, -6, 4.8), .2), ((9.2, -5.8, 6.1), (14, -5, 5.1), .2), ((-6, 13, 9.6), (4, 16.5, 6.9), .6), ((-6, 13.3, 9.3), (4, 17, 6.8), .9), ((-5.4, 19, 9.6), (4, 20, 6.8), .8), ((-31.6, 12, 6.2), (-21, 13, 9.8), .7), ((31.6, 8, 6.2), (19.2, 13, 7), .8)): wire(a, b, g, 12)
# parking : marquage, auvent, conteneur
for i in range(5): poly('paint', [(21.+i*2.9, 7.4, .012), (21.12+i*2.9, 7.4, .012), (21.12+i*2.9, 12., .012), (21.+i*2.9, 12., .012)])
with at(27, 21.6, 0):
    for x in (-4.5, 0, 4.5):
        for y in (-3, 3): cb('metal', x, y, 0, .14, .14, 2.9, tint=(.95, .7, .25)); bb('painted', x-.12, y-.12, 0, x+.12, y+.12, 1., .02, tint=(1, .72, .15))
    for y in (-3, 3): bb('metal', -5, y-.05, 2.75, 5, y+.05, 2.9)
    for i in range(10): y = -3.6+i*.72; poly('corrugated', [(-5, y, 3.-.04*i), (5, y, 3.-.04*i), (5, y+.72, 2.96-.04*i), (-5, y+.72, 2.96-.04*i)], swap=True); poly('corrugated', [(-5, y, 2.98-.04*i), (5, y, 2.98-.04*i), (5, y+.72, 2.94-.04*i), (-5, y+.72, 2.94-.04*i)][::-1], swap=True, tint=(.6, .6, .6))
    light('mur', 0, 0, 2.6)
def container(x, y, a, tint=(1, 1, 1)):
    with at(x, y, 0, a):
        w, l, h = 1.22, 3., 2.6
        for q, L in (((-l, -w, 0, 0), 2*l), ((l, w, 0, 180), 2*l), ((l, -w, 0, 90), 2*w), ((-l, w, 0, -90), 2*w)):
            with at(*q): poly('container', [(0, 0, .12), (L, 0, .12), (L, 0, h-.1), (0, 0, h-.1)], tint=tint, swap=True); bb('painted', 0, -.03, .05, L, .05, .2, tint=(.24, .36, .5)); bb('painted', 0, -.03, h-.14, L, .05, h, tint=(.24, .36, .5)); bb('painted', -.02, -.04, .05, .12, .08, h, tint=(.24, .36, .5))
        poly('container', [(-l, -w, h-.03), (l, -w, h-.03), (l, w, h-.03), (-l, w, h-.03)], tint=(.8, .8, .8))
        with at(l, -w, 0, 90): [tube('metal', [(s, -.06, .2), (s, -.06, h-.15)], .022, 6) for s in (.5, .95, 1.5, 1.95)]
container(29, 3.4, 172); crate(26.6, .0, 0, 1.1, 1.1, .9, 12); crate(27.9, -.1, 0, 1.1, 1.1, .9, -6); crate(27.2, 0, .9, .9, .9, .8, 25)
crate(-30.6, 15.4, 0, 1.2, 1.2, 1., 8); crate(-30.4, 14., 0, 1., 1., .8, 30); crate(-30.6, 15.2, 1., .8, .8, .7, 40); crate(2.2, 21.4, 0, 1.1, 1.1, 1., 5); crate(-3.4, 24.6, 0, 1.2, .9, .9, 10); crate(30.8, -4.6, 0, 1.1, 1.1, 1., 12)
# ---------- enceinte ----------
WALLH = 4.2
def rampart(a, b, h=WALLH, plants=None):
    q, L = edge(a, b); STREAK.extend([(a[0]+(b[0]-a[0])*k/12, a[1]+(b[1]-a[1])*k/12, h, .7, 2.2) for k in range(13)])
    with at(*q):
        skin('plaster', L, 0, h); bb('concrete', 0, -.08, h, L, .45, h+.14, .02); poly('plaster', [(L, .4, 0), (0, .4, 0), (0, .4, h), (L, .4, h)]); n = max(1, round(L/6))
        for i in range(n+1): bb('concrete', i*L/n-.32, -.14, 0, i*L/n+.32, .54, h+.45, .03, tint=(1, .97, .92))
        rail([(0, .18), (L, .18)], h+.14, .8)
        for m, x0, x1, k in plants or (): vines(m, x0, x1, h+.2, 2.8, k)
def gate(a, b, h=3.9):
    q, L = edge(a, b)
    with at(*q):
        for x in (-.1, L+.1): bb('concrete', x-.6, -.25, 0, x+.6, .85, h+1., .04); bb('concrete', x-.7, -.35, h+1., x+.7, .95, h+1.18, .03)
        for z in (.12, 1.3, h-.35): bb('metal', .5, -.04, z, L-.5, .04, z+.12)
        n = int((L-1)/.16); [cb('metal', .5+(L-1)*i/n, 0, .1, .035, .035, h+(.25 if i % 2 else .1), .006) for i in range(n+1)]; bb('metal', .5, .03, .15, L-.5, .06, 1.3, tint=(.8, .8, .8)); cb('metal', L/2, 0, .05, .14, .12, h+.2); cb('painted', L/2, -.1, 1.3, .4, .08, .3, tint=(.5, .4, .3))
        walllamp(-.1, 3.) if False else None
        for x in (-.1, L+.1):
            with at(x, -.25): walllamp(0, 2.9)
rampart((-33, 23), (-29.5, 27)); rampart((-29.5, 27), (-4, 27), plants=[('ivy', 2, 8, 12)]); gate((-4, 27), (3, 27)); rampart((3, 27), (29.5, 27), plants=[('ivy', 14, 20, 12)]); rampart((29.5, 27), (33, 23)); rampart((33, 23), (33, -7), plants=[('ivy', 21, 27, 14)]); rampart((33, -7), (23, -18.5)); rampart((23, -18.5), (3.6, -18.5), plants=[('ivy', 2, 6, 8)]); gate((3.6, -18.5), (-3.6, -18.5)); rampart((-3.6, -18.5), (-22, -18.5), plants=[('bougain', 4, 15, 34), ('ivy', 9, 18, 14)]); rampart((-22, -18.5), (-33, -7), plants=[('ivy', 1, 14, 26)]); rampart((-33, -7), (-33, 23), plants=[('ivy', 1, 7, 12)])
# jardins : terre, herbes, arbustes
def bed(P, n, h=.12):
    poly('soil', [(*p, h) for p in P]); [bb('concrete', 0, -.12, 0, edge(p, q)[1], .06, h+.08) for p, q in zip(P, P[1:]+P[:1]) for _ in [T.append(T[-1] @ Matrix.Translation((*p, 0)) @ Matrix.Rotation(math.atan2(q[1]-p[1], q[0]-p[0]), 4, 'Z'))] if True] if False else None
    for p, q in zip(P, P[1:]+P[:1]):
        e, L = edge(p, q)
        with at(*e): bb('concrete', 0, -.14, 0, L, .06, h+.07)
    X, Y = [p[0] for p in P], [p[1] for p in P]; c = (sum(X)/len(P), sum(Y)/len(P))
    for _ in range(n): p = P[r.randrange(len(P))]; t = r.random()**.6*.9; x, y = c[0]+(p[0]-c[0])*t, c[1]+(p[1]-c[1])*t; m = r.choice(('grass', 'grass', 'ivy', 'olive')); s = r.uniform(.6, 1.1); [card(m, (x, y, h-.03), (r.gauss(0, .3), r.gauss(0, .3), 1), (r.gauss(0, 1), r.gauss(0, 1), 0), s, s*(.6 if m == 'grass' else 1), (x, y, -1)) for _ in range(3)]
bed([(28.4, -10.6), (32.2, -6.4), (32.2, -1.4), (28.4, -1.4)], 26); bed([(-32.2, -6.4), (-28.2, -10.6), (-28.2, -1.4), (-32.2, -1.4)], 26); bed([(-32.4, 17.6), (-30.8, 17.6), (-30.8, 22), (-32.4, 22)], 14); bed([(20.6, 15.8), (21.8, 15.8), (21.8, 26), (20.6, 26)], 16); olive(30.2, -4.2, .1, .8); olive(-30.2, -4.6, .1, .8)
# ---------- extérieur : rue, palmiers, ville ----------
for x, y, h in ((-31, 30, 8), (-7, 30, 7.5), (6.4, 30, 7), (31, 30, 8), (37, 14, 7.5), (37, -12, 7.), (-37, 6, 8), (-30, -20, 7), (28, -20, 7.4), (-37, 21, 7)): palm(x, y, 0, h)
def house(x, y, a, W, hh):
    with at(x, y, 0, a):
        building([(0, 0), (W, 0), (W, 7), (0, 7)], hh, {0: [(1.4+2.2*k, z, 1., 1.2, 'window*lit' if r.random() < .3 else 'window') for k in range(int((W-1.2)/2.2)) for z in range(1, int(hh)-1, 3)]}, r.choice(WALLS), (), .5)
        if r.random() < .6: tank(W/2, 4, hh, .7, 1.3)
        if r.random() < .6: antenna(W/3, 2, hh, 2.4)
K.FAR[0] = True
for i in range(11): house(-50+i*9.2, 40+r.uniform(0, 9), 0, r.uniform(7, 9), r.uniform(6, 11))
for i in range(8): house(47+r.uniform(0, 6), 34-i*9, -90, r.uniform(7, 8.6), r.uniform(5, 9)); house(-47-r.uniform(0, 6), -36+i*9, 90, r.uniform(7, 8.6), r.uniform(5, 9))
for i in range(11): house(46-i*9.2, -34-r.uniform(0, 5), 180, r.uniform(7, 9), r.uniform(5, 9))
# objets scannés
for x, y, a in ((-8.2, -13.5, 0), (-7.7, -14.1, 70), (9.6, -14, 20), (30.9, 14.2, 0), (-22.4, -.4, 30), (1.9, 22.4, 10), (2.3, 23, 80)): prop('sac', x, y, .0 if abs(x) < 8.1 or abs(x) > 27 else .16, a)
for x, y, z, a in ((30.7, 11.2, .0, 0), (30.7, 11.2, .16, 40), (30.75, 11.2, .32, 80), (31.2, 10.2, 0, 10), (-31.2, 3.1, 0, 0), (-31.2, 3.1, .16, 30)):
    with at(x, y, z): prop('pneu', 0, 0, 0, a)
for x, y, a in ((9.7, -11, 10), (-7.9, -9.9, 0), (21.4, 13.2, 40), (-27., -3., 0), (2.2, 19, 0)): prop('poubelle', x, y, 0 if abs(x) > 26 or x == 2.2 else .16, a)
for x, y, z, a in ((-27.4, 21, 0, 10), (-27.3, 21, .46, 4), (14.6, -13.2, .16, 88), (24.6, 15.4, 0, 0), (22.4, -.6, .16, 90)): prop('caisse', x, y, z, a)
for x, y, a in ((-4.4, 1.6, 80), (4.9, -2.2, 60), (-24.4, 6.4, 20), (23.6, 5.6, 85), (1.4, 12.2, 5)): prop('muret', x, y, 0, a, 1.)
for x, y in ((-12.2, -12.4), (-11, -8.8), (-15.4, -3.2), (-19.5, -3), (13.4, -11.2), (-17.4, -9.6)): prop('plante', x, y, h3+(.42 if x == -17.4 else 0) if x < 0 else h4, x*50, 3. if x != -17.4 else 1.3)
for _ in range(34): sx = r.choice((-1, 1)); prop('arbuste', sx*r.uniform(28.9, 31.8), r.uniform(-6, -2), .1, r.uniform(0, 360), r.uniform(1.6, 3))
PHD = os.path.abspath(A[2]).replace('\\', '/'); TR = 'metal_trash_can_rust'
finish(None, (PHD, dict(clim=('exterior_aircon_unit', ['exterior_aircon_unit'], .3), baril=('Barrel_01', ['Barrel_01'], .5), poubelle=('metal_trash_can', [TR], .35), caisse=('wooden_crate_02', ['wooden_crate_02_crate', 'wooden_crate_02_lid'], .4), muret=('concrete_road_barrier_02', ['concrete_road_barrier_02'], .06), plante=('potted_plant_04', ['potted_plant_04_'+k for k in ('ground', 'plant', 'pot')], .5), arbuste=('shrub_03', ['shrub_03_a'], .5), sac=('trashbag', ['trashbag'], .3), pneu=('old_tyre', ['old_tyre'], .4), egout=('water_manhole_cover', ['water_manhole_cover_frame', 'water_manhole_cover'], .3))))
def SKY(w, bg):    # coucher de soleil : dégradé + nuages
    nt = w.node_tree; N, L = nt.nodes, nt.links; g = N.new('ShaderNodeTexCoord'); s = N.new('ShaderNodeSeparateXYZ'); L.new(g.outputs['Generated'], s.inputs[0]); r = N.new('ShaderNodeValToRGB'); e = r.color_ramp.elements; e[0].position, e[0].color = 0, (1., .38, .12, 1); e[1].position, e[1].color = .7, (.17, .17, .34, 1)
    for p, c in ((.1, (.95, .40, .22, 1)), (.28, (.52, .32, .40, 1))): e.new(p).color = c
    L.new(s.outputs[2], r.inputs[0]); m = N.new('ShaderNodeMapping'); m.inputs['Scale'].default_value = (2, 2, 9); L.new(g.outputs['Generated'], m.inputs[0]); n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 1.6; n.inputs['Detail'].default_value = 9; L.new(m.outputs[0], n.inputs[0]); k = N.new('ShaderNodeValToRGB'); k.color_ramp.elements[0].position = .5; k.color_ramp.elements[1].position = .72; L.new(n.outputs[0], k.inputs[0])
    x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; L.new(k.outputs[0], x.inputs[0]); L.new(r.outputs[0], x.inputs[6]); x.inputs[7].default_value = (1., .47, .36, 1); L.new(x.outputs[2], bg.inputs[0]); bg.inputs[1].default_value = 1.05
if len(A) > 4:
    sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); SKY(w, bg)
    s = bpy.data.lights.new('s', 'SUN'); s.energy = 6; s.angle = .02; s.color = (1, .58, .32); so = bpy.data.objects.new('s', s); so.rotation_euler = Vector((.85, .42, .3)).to_track_quat('Z', 'Y').to_euler(); bpy.context.collection.objects.link(so)
    for k, p in LIGHTS: l = bpy.data.lights.new('l', 'POINT'); l.energy = 260 if k == 'rue' else 60; l.color = (1, .62, .3); lo = bpy.data.objects.new('l', l); lo.location = p; bpy.context.collection.objects.link(lo)
    for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
        try: sc.render.engine = e; break
        except TypeError: pass
    
    try: sc.eevee.use_raytracing = True; sc.eevee.use_shadows = True
    except AttributeError: pass
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except TypeError: pass
    sc.render.resolution_x, sc.render.resolution_y = 1672, 941; sc.render.image_settings.file_format = 'JPEG'; c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(co); sc.camera = co; c.clip_end = 300; c.lens = 24; ONLY = A[5].split(',') if len(A) > 5 else None
    for n, (p, t) in dict(rue=((-1.2, -15.4, 1.75), (-.6, 2, 3.4)), haut=((0, -37, 25), (0, 1, 0)), parking=((13.5, 1.8, 1.7), (27, 12, 1.6)), terrasse=((-24.4, -4.4, 5.6), (-8, -7.5, 4.2)), plan=((0, 3.5, 78), (0, 3.6, 0))).items():
        if ONLY and n not in ONLY: continue
        co.location = p; co.rotation_euler = (Vector(t)-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.abspath(A[4]).replace('.jpg', f'-{n}.jpg'); bpy.ops.render.render(write_still=True)

export(os.path.abspath(A[1]), os.path.abspath(A[3]))
