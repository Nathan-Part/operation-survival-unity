"""Map Utopia refaite sur le plan d'origine (mêmes emprises, escaliers et niveaux). Bâtiments, jardins et arbres sont des modules partagés : une seule géométrie, plusieurs poses.
blender -b --factory-startup --python tools/utopia_map.py -- dossier_textures sortie.blend"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from orion_kit import *
from orion_kit import r as _r
D_, OUT = sys.argv[sys.argv.index('--')+1:][:2]; D = os.path.abspath(D_); bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(12)
K.VEGETAL += ('uplantes',); K.shade = lambda m, p: 1; 
for n, t in (('upierre', 4.), ('udalle', 4.), ('ubois', 1.6), ('utissu', 1.), ('ueau', 5.), ('ulivres', 1.), ('uherbe', 5.), ('utour', 26.)): K.material(n, n, t, d=D)
K.material('uplantes', 'uplantes', 1., mask=True, d=D); bpy.data.materials['uplantes'].use_backface_culling = True; omat('uecran', 'uecran', emit=1.6, emtex=True, d=D); omat('uban', 'uban', emit=.6, emtex=True, d=D)
for n, c, ro, me in (('ublanc', (.80, .79, .77), .28, 0), ('umetal', (.62, .63, .65), .28, .9), ('usombre', (.035, .045, .07), .22, .3), ('uterre', (.05, .032, .02), .95, 0), ('ubassin', (.05, .20, .26), .5, 0), ('uplafond', (.78, .77, .75), .7, 0)): omat(n, color=c, rough=ro, metal=me)
for n, c, e in (('ucyan', (.25, .85, 1.), 5.), ('uviolet', (.62, .38, 1.), 4.), ('uled', (1., .86, .68), 7.), ('userre', (.95, .55, 1.), 3.)): omat(n, color=c, emit=e)
omat('uholo', color=(.30, .75, 1.), alpha=.14, emit=.8, rough=.4); omat('ucrete', color=(1, 1, 1), rough=.95); omat('uverre', color=(.75, .88, .92), rough=.03, alpha=.24); omat('uchute', color=(.90, .97, 1.), rough=.25, alpha=.55, emit=.12)
_m = bpy.data.materials['uchute']; _t = _m.node_tree.nodes.new('ShaderNodeTexImage'); _t.image = bpy.data.images.load(D+'/uchute_c.png'); _m.node_tree.links.new(_t.outputs[1], next(n for n in _m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Alpha'])
for n, c, ro in (('odark', (.80, .80, .80), .3), ('orail', (.5, .52, .55), .3), ('orubber', (.05, .055, .07), .5), ('oblack', (.02, .02, .025), .1)): omat(n, color=c, rough=ro)      # drone blanc
omat('oblue', color=(.25, .85, 1.), emit=5.)
NAMES = ('tulipe', 'lavande', 'jaune', 'orange', 'rose', 'bleu', 'blanc', 'feuillage', 'lierre', 'buis', 'rouge', 'herbe', 'palme', 'violet')
# ---------- outils ----------
def rr(x0, y0, x1, y1, c, n=8):        # rectangle arrondi antihoraire ; c = rayon ou 4 rayons (SO, SE, NE, NO)
    c = c if hasattr(c, '__len__') else [c]*4; P = []
    for (x, y, a0), q in zip(((x0, y0, 180), (x1, y0, 270), (x1, y1, 0), (x0, y1, 90)), c):
        cx, cy = x+(q if x == x0 else -q), y+(q if y == y0 else -q)
        if q < .02: P.append((x, y)); continue
        for i in range(n+1): a = math.radians(a0+90*i/n); P.append((cx+q*math.cos(a), cy+q*math.sin(a)))
    return P
def ring(cx, cy, rad, n=48): return [(cx+rad*math.cos(2*math.pi*i/n), cy+rad*math.sin(2*math.pi*i/n)) for i in range(n)]
def arc(m, x, y, z, prof, a0=0, a1=360, n=None, cap=True, **k):      # profil fermé (rayon, z) balayé ; antihoraire dans le plan (r, z)
    n = n or max(3, int(abs(a1-a0)/9)); A = [math.radians(a0+(a1-a0)*i/n) for i in range(n+1)]; P = lambda q, a: (x+q[0]*math.cos(a), y+q[0]*math.sin(a), z+q[1]); t = TILE[m]; l = 0
    for p, q in zip(prof, prof[1:]+prof[:1]):
        e = math.dist(p, q)
        for a, b in zip(A, A[1:]): poly(m, [P(p, a), P(p, b), P(q, b), P(q, a)], [(p[0]*a/t, l/t), (p[0]*b/t, l/t), (p[0]*b/t, (l+e)/t), (p[0]*a/t, (l+e)/t)], **k)
        l += e
    if cap and a1-a0 < 359: poly(m, [P(q, A[0]) for q in prof], **k); poly(m, [P(q, A[-1]) for q in prof[::-1]], **k)
def box(r0, z0, r1, z1, b=.0): return [(r0+b, z0), (r1-b, z0), (r1, z0+b), (r1, z1-b), (r1-b, z1), (r0+b, z1), (r0, z1-b), (r0, z0+b)] if b else [(r0, z0), (r1, z0), (r1, z1), (r0, z1)]
def plant(k, x, y, z, s=1., tint=(1, 1, 1), center=None, w=None, n=2):      # touffe : cartes croisées
    i = NAMES.index(k); a0 = R.random()*3.14; e = .004; u0, v0 = i % 4*.25+e, 1-(i//4+1)*.25+e; j = R.uniform(.82, 1.08)
    for q in range(n):
        a = a0+q*math.pi/n+R.gauss(0, .15); d = Vector((math.cos(a), math.sin(a), 0)); up = Vector((R.gauss(0, .1), R.gauss(0, .1), 1)).normalized(); c = Vector((x, y, z)); W = s*(w or 1.); fl = R.random() < .5
        p = [c-d*W/2, c+d*W/2, c+d*W/2+up*s, c-d*W/2+up*s]; U = [(u0, v0), (u0+.25-2*e, v0), (u0+.25-2*e, v0+.25-2*e), (u0, v0+.25-2*e)]; U = [U[1], U[0], U[3], U[2]] if fl else U; o = Vector(center) if center else c-Vector((0, 0, .6*s))
        N = [((v-o).normalized()+Vector((0, 0, 1.3))).normalized() for v in p]; t_ = tuple(j*t for t in tint)      # deux faces, même éclairage : pas de dos sombre
        poly('uplantes', p, U, tint=t_, nor=N); poly('uplantes', p[::-1], U[::-1], tint=t_, nor=N[::-1])
def inside(P, x, y): return all((b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]) > 0 for a, b in zip(P, P[1:]+P[:1]))
def bed(P, z, dens=9., s=.62, mix=None, tall=True, wild=1.):       # massif par taches d'une même fleur, hautes au centre
    x0, x1, y0, y1 = min(p[0] for p in P), max(p[0] for p in P), min(p[1] for p in P), max(p[1] for p in P); mix = mix or ('tulipe', 'lavande', 'jaune', 'rose', 'bleu', 'orange', 'blanc', 'violet', 'feuillage', 'rouge')
    S = [(R.uniform(x0, x1), R.uniform(y0, y1), R.choice(mix)) for _ in range(max(5, int((x1-x0)*(y1-y0)*.95)))]; h = 1/math.sqrt(dens); n = 0; x = x0
    while x < x1:
        y = y0
        while y < y1:
            px, py = x+R.uniform(0, h), y+R.uniform(0, h); y += h
            if inside(P, px, py): k = min(S, key=lambda q: (q[0]-px)**2+(q[1]-py)**2+R.uniform(0, .25))[2]; plant(k, px, py, z-.05, s*R.uniform(.8, 1.25)*(1.15 if k in ('tulipe', 'lavande', 'blanc', 'rouge') else 1)); n += 1
        x += h
    return n
def trough(P, z0, h, soil=.12, th=.16, glow=None, m='upierre'):      # bac aux lèvres arrondies
    band(m, P, [(0, z0), (.02, z0+h-.06), (-.02, z0+h), (-th, z0+h), (-th-.01, z0+h-soil)]); tess('uterre', [offset(P, -th)], z0+h-soil)
    if glow: band(glow, P, [(.004, z0+.05), (.018, z0+.05), (.018, z0+.085), (.004, z0+.085)])
def topiary(x, y, z, h=2.6, spiral=True):
    if spiral:
        T0 = 2.6; pts = [(x+.40*(1-i/60)**.8*math.cos(T0*6.283*i/60), y+.40*(1-i/60)**.8*math.sin(T0*6.283*i/60), z+.25+h*i/60*.92) for i in range(61)]
        for i, p in enumerate(pts): q = .46*(1-i/61)**.6+.15; [plant('buis', p[0]+R.gauss(0, .04), p[1]+R.gauss(0, .04), p[2]-q*.4, q, (1.2, 1.2, .72), (x, y, p[2]-.1), n=2) for _ in range(2)]
        tube('uterre', [(x, y, z-.1), (x, y, z+h*.9)], .04, 6)
    else:
        for i in range(26):
            t = i/26; rad = .52*(1-t)**.85+.03
            for j in range(max(3, int(9*(1-t)+2))): a = j*6.283/max(3, int(9*(1-t)+2))+i; plant('buis', x+rad*.7*math.cos(a), y+rad*.7*math.sin(a), z+h*t*.92-.1, .5*(1-t)+.22, (1.1, 1.15, .7), (x, y, z+h*t-.2), n=2)
def pot2(x, y, z, k='palme', s=1.1, rad=.3, h=.5, m='ublanc'): lathe(m, x, y, z, [(0, 0), (rad*.72, 0), (rad*.95, h*.45), (rad, h), (rad-.04, h), (rad-.05, h-.07), (0, h-.07)], 20); [plant(k, x, y, z+h-.12, s, n=3) for _ in range(2)]
# ---------- bâtiment ----------
X0, Y0, X1, Y1 = -6.7, -8.7, 6.7, 8.7; SLAB = rr(X0, Y0, X1, Y1, [1.4, 2.6, 2.6, 1.4], 10); GL = rr(-6.2, -7.5, 5.5, 7.5, [1., 1.9, 1.9, 1.], 8); HOLES = {1: rr(-4.5, 5.92, -.9, 7.17, .0), 2: rr(-3.6, 4.62, .02, 5.88, .0), 3: rr(-4.45, 5.92, -.3, 7.17, .0)}
def slab(z, lv):       # dalle : nez galbé, bac à fleurs filant côté place, liseré cyan
    front = lv < 3; top = z+(.62 if front else .02); prof = [(-.35, z-.62), (-.1, z-.58), (.0, z-.44), (.03, z-.2), (.05, z-.04), *([(.08, z+.12), (.06, top-.05), (.0, top), (-.14, top), (-.17, top-.05), (-.17, z)] if front else [(.05, z), (-.17, z)])]
    band('upierre', SLAB, prof); band('ucyan', SLAB, [(.06, z-.02), (.085, z-.02), (.085, z+.03), (.075, z+.03)]); H = HOLES[lv]
    tess('udalle' if lv == 3 else 'ubois', [offset(SLAB, -.16), H[::-1]], z); tess('uplafond', [offset(SLAB, -.34), H[::-1]], z-.62, up=False)
    for a, b in zip(H, H[1:]+H[:1]): poly('upierre', [(*b, z-.62), (*a, z-.62), (*a, z), (*b, z)][::-1])
def curtain(z0, z1, opens=()):       # mur-rideau courbe ; opens = [(côté, début, fin)] en coordonnées locales
    P = GL; n = len(P)
    for i in range(n):
        a, b = P[i], P[(i+1) % n]; L = math.dist(a, b); k = max(1, round(L/1.45)); d = ((b[0]-a[0])/L, (b[1]-a[1])/L)
        cuts = sorted({0, L, *[L*j/k for j in range(1, k)]}); side = 'E' if a[0] > 5.4 and b[0] > 5.4 else 'N' if a[1] > 7.4 and b[1] > 7.4 else ''
        S = [(u0, u1) for s, u0, u1 in opens if s == side]; f = lambda t: (a[1]+d[1]*t) if side == 'E' else (a[0]+d[0]*t)
        if S: cuts = sorted({*cuts, *[abs((v-(a[1] if side == 'E' else a[0]))) for o in S for v in o if min(f(0), f(L)) < v < max(f(0), f(L))]}); c2 = [cuts[0]]; [c2.append(c) for c in cuts[1:] if c-c2[-1] > .3 or c == L or any(abs(f(c)-v) < .01 for o in S for v in o)]; cuts = c2
        was = False
        for t0, t1 in zip(cuts, cuts[1:]):
            m = f((t0+t1)/2); free = any(o[0] < m < o[1] for o in S); p, q = [(a[0]+d[0]*t, a[1]+d[1]*t) for t in (t0, t1)]; zz = z0+2.75 if free else z0+.07
            if zz < z1-.1: poly('uverre', [(*p, zz), (*q, zz), (*q, z1), (*p, z1)])
            if free: tube('umetal', [(*p, z0+2.75), (*q, z0+2.75)], .035, 6)
            if (L > .6 or i % 3 == 0) and not (free and was): tube('umetal', [(*p, z0), (*p, z1)], .028, 6, False)      # pas de montant au milieu d'une porte
            was = free
        if not S: poly('umetal', [(*a, z0), (*b, z0), (*b, z0+.09), (*a, z0+.09)])
def stair(x0, x1, y0, y1, z0, z1):
    n = 24 if z1-z0 > 4.3 else 20; dx = (x1-x0)/n; dz = (z1-z0)/n
    for i in range(n): z = z0+dz*(i+1); a, b = x0+dx*i, x0+dx*(i+1); bb('ubois', min(a, b)-.03, y0+.06, z-.07, max(a, b)+.03, y1-.06, z, .012); bb('uled', a+(.004 if dx > 0 else -.02), y0+.2, z-.1, a+(.02 if dx > 0 else -.004), y1-.2, z-.08, 0)
    for y in (y0, y1-.06): poly('ublanc', [(x0, y, z0), (x1, y, z1-.05), (x1, y, z1-.36), (x0+dx, y, z0)]); poly('ublanc', [(x0, y+.06, z0), (x1, y+.06, z1-.05), (x1, y+.06, z1-.36), (x0+dx, y+.06, z0)][::-1]); poly('uverre', [(x0, y+.03, z0+.05), (x1, y+.03, z1), (x1, y+.03, z1+.95), (x0, y+.03, z0+1.)]); tube('umetal', [(x0, y+.03, z0+1.), (x1, y+.03, z1+.95)], .025, 6)
def rail2(P, z): [(poly('uverre', [(*a, z+.03), (*b, z+.03), (*b, z+1.), (*a, z+1.)]), tube('umetal', [(*a, z+1.), (*b, z+1.)], .025, 6)) for a, b in zip(P, P[1:])]
def ceiling(z):       # anneaux lumineux et lames de bois
    for x, y, q in ((1.9, -4.2, 2.1), (1.9, 2.4, 1.8)): arc('uled', x, y, z, box(q-.05, -.03, q+.05, .0)); arc('ubois', x, y, z, box(q-.62, -.09, q-.12, .0, .02)); light('int', x, y, z-.5)
    for y in np.arange(-6.6, 3.6, .3): bb('ubois', -5., y, z-.12, -2.9, y+.07, z, 0)
    light('int', -3.9, -4.4, z-.5)
def core():
    band('ublanc', rr(-4.6, -1.6, -2.25, 1.6, .5, 6), [(0, .1), (0, 12.1)])
    for i in range(19):
        a = -1.05+i*.117
        for z in (.1, 4.1, 8.1): bb('ubois', -2.26, a-.03, z+.1, -2.19, a+.03, z+3.2, .01)
def sofa2(x, y, q, a0, a1, z, tint=(1, 1, 1)):       # canapé en arc
    arc('utissu', x, y, z, box(q, .12, q+.82, .42, .05), a0, a1, tint=tint); arc('utissu', x, y, z, box(q+.60, .40, q+.86, .82, .08), a0, a1, tint=tint); arc('ubois', x, y, z, box(q+.06, .0, q+.76, .12), a0, a1)
    for i in range(3): a = math.radians(a0+(a1-a0)*(.2+.3*i)); lathe('utissu', x+(q+.5)*math.cos(a), y+(q+.5)*math.sin(a), z+.42, [(0, 0), (.10, .005), (.16, .03), (.195, .08), (.2, .13), (.19, .18), (.15, .235), (.09, .262), (0, .27)], 20, tint=R.choice(((.42, .62, .58), (.72, .55, .82), (.85, .62, .42))))
def table2(x, y, z, q=.5, h=.4, m='ubois'): lathe(m, x, y, z+h-.05, [(0, 0), (q-.03, 0), (q, .025), (q-.02, .05), (0, .05)], 28); lathe('ublanc', x, y, z, [(q*.55, 0), (q*.5, .03), (.07, .1), (.06, h-.05)], 18)
def seat(x, y, z, a=0, tint=(.9, .88, .84), h=.46):       # fauteuil coque
    with at(x, y, z, a): arc('ublanc', 0, 0, 0, [(.24, h-.06), (.3, h), (.34, h+.4), (.31, h+.4), (.27, h+.02), (.22, h-.02)], 60, 300, 14); lathe('utissu', 0, 0, h-.06, [(0, 0), (.24, 0), (.27, .05), (.22, .1), (0, .11)], 16, tint=tint); lathe('umetal', 0, 0, 0, [(.24, 0), (.22, .025), (.035, .05), (.03, h-.05)], 14)
def shelf2(x, y, q, a0, a1, z, h=2.3, plants_=True):      # bibliothèque courbe : livres sur la face intérieure
    arc('ublanc', x, y, z, box(q+.36, 0, q+.4, h), a0, a1); n = 5
    for i in range(n+1): zz = i*(h-.05)/n; arc('ubois', x, y, z, box(q, zz, q+.38, zz+.05), a0, a1)
    A = [math.radians(a0+(a1-a0)*i/24) for i in range(25)]
    for i in range(n):
        o = R.random(); zz = z+i*(h-.05)/n+.05
        for j, (a, b) in enumerate(zip(A, A[1:])):
            if R.random() < .16: 
                if R.random() < .6: c = (a+b)/2; plant('feuillage', x+(q+.17)*math.cos(c), y+(q+.17)*math.sin(c), zz, .3)
                continue
            u = o+j*q*(b-a)/1.3; du = q*(b-a)/1.3; p = lambda t, w: (x+(q+.09)*math.cos(t), y+(q+.09)*math.sin(t), w); poly('ulivres', [p(b, zz), p(a, zz), p(a, zz+.34), p(b, zz+.34)], [(u+du, 0), (u, 0), (u, 1), (u+du, 1)])
    for a in (a0, a1): c = math.radians(a); tube('ubois', [(x+(q+.2)*math.cos(c), y+(q+.2)*math.sin(c), z), (x+(q+.2)*math.cos(c), y+(q+.2)*math.sin(c), z+h)], .05, 8)
def scr(x, y, z, w, h, cell, a): 
    with at(x, y, z, a): bb('ublanc', -w/2-.04, .0, -.04, w/2+.04, .06, h+.04, .02); pic('uecran', 0, -.006, 0, w, h, cell, (1024, 1024))
SC = dict(acc=(0, 0, 768, 480), serre=(0, 512, 768, 512), ban=(768, 0, 256, 1024))
def tube_plant(x, y, z, k): lathe('ublanc', x, y, z, [(.36, 0), (.38, .5), (.34, .55), (0, .55)], 24); lathe('uverre', x, y, z+.55, [(.31, 0), (.31, 1.55)], 24); lathe('ublanc', x, y, z+2.1, [(0, 0), (.34, 0), (.36, .16), (0, .2)], 24); lathe('ucyan', x, y, z+.55, [(.34, 0), (.34, .03)], 24); lathe('uled', x, y, z+2.09, [(.24, 0), (0, .004)][::-1], 20); [plant(k, x, y, z+.5, 1.15, w=.55, n=3) for _ in range(2)]
def growrack(x, y, z, a, L=2.6):
    with at(x, y, z, a):
        for i in range(3):
            zz = .3+i*.68; bb('ublanc', 0, 0, zz, L, .55, zz+.16, .03); bb('userre', .1, .2, zz+.60, L-.1, .28, zz+.62, 0); [plant(R.choice(('feuillage', 'herbe', 'violet', 'feuillage', 'jaune')), .2+j*(L-.4)/6, .27, zz+.1, .46) for j in range(7)]
        for u in (0, L): bb('umetal', u-.03, .02, 0, u+.03, .08, 2.35, .01); bb('umetal', u-.03, .47, 0, u+.03, .53, 2.35, .01)
        light('serre', L/2, -.5, 1.4)
def building_(roof=True):
    tess('ubois', [offset(GL, -.0)], .12); band('upierre', SLAB, [(-.02, 0), (-.02, .06), (-.06, .1), (-1.6, .1)])
    for lv in (1, 2, 3): slab({1: 4.12, 2: 8.12, 3: 12.9}[lv], lv)
    band('upierre', offset(SLAB, -.1), [(-.7, 11.42), (-.2, 11.46), (-.05, 11.65), (0, 12.2), (.0, 12.35)])       # bandeau haut
    band('uplafond', offset(SLAB, -.14), [(.0, 12.3), (.0, 12.2), (-.05, 11.69), (-.2, 11.5), (-.7, 11.46)])       # sa face intérieure
    curtain(.12, 3.5, [('E', -7., -4.1), ('E', 4.2, 7.), ('N', -1.1, 1.3)]); curtain(4.12, 7.5, [('E', -5.4, -2.2), ('E', 2.2, 5.4)]); curtain(8.12, 11.6, [('E', -5.4, -2.2), ('E', 2.2, 5.4)])
    stair(.5, -4.55, 5.98, 7.12, .12, 4.12); stair(-5., .05, 4.67, 5.83, 4.12, 8.12); stair(1.1, -4.5, 5.98, 7.12, 8.12, 12.9)
    for y, z, P in ((0, 4.12, [(-.88, 7.2), (-.88, 5.9), (-4.4, 5.9)]), (0, 8.12, [(-3.62, 4.6), (.0, 4.6)]), (0, 8.12, [(-3.62, 4.6), (-3.62, 5.9)]), (0, 12.9, [(-.28, 7.2), (-.28, 5.9), (-3.9, 5.9)])): rail2(P, z)
    # grande pile galbée au centre de la façade, colonnes, cadre latéral
    for y, w in ((0, .85),): P = rr(5.35, y-w, 7.25, y+w, .42, 6); band('upierre', P, [(.35, 0), (.12, .5), (.0, 1.4), (0, 11.4), (.10, 12.0), (.25, 12.6)]); bb('ucyan', 7.25, y-.03, .6, 7.275, y+.03, 12., 0); bb('uviolet', 7.25, y+.12, 2., 7.27, y+.14, 11., 0)
    for y in (-7.3, 7.3): lathe('upierre', 5.6, y, .1, [(.52, 0), (.52, .12), (.36, .3), (.32, .5), (.31, 2.7), (.36, 3.1), (.62, 3.42)], 26); lathe('ucyan', 5.6, y, 3.02, [(.365, 0), (.375, .0), (.375, .04), (.365, .04)], 26)
    for y0, y1 in ((-8.75, -7.95), (7.95, 8.75)): band('upierre', rr(-6.75, y0, -4.4, y1, .3, 5), [(0, 0), (0, 12.4)])
    core(); [ceiling(z) for z in (3.48, 7.48, 11.6 if roof else 11.6)]
def cascade(x, y0, y1, z0, z1, a=0):
    n = 14; P = [(x+.55*(1-(1-i/n)**2)*.9, z1-(z1-z0)*(i/n)**1.7) for i in range(n+1)]
    for lay, o in ((0, 0), (.05, .37), (.10, .71), (.15, .19), (.2, .55)):
        for i in range(n): w = .05*lay; poly('uchute', [(P[i][0]+lay, y0+lay, P[i][1]), (P[i+1][0]+lay, y0+lay, P[i+1][1]), (P[i+1][0]+lay, y1-lay, P[i+1][1]), (P[i][0]+lay, y1-lay, P[i][1])], [(o, i/n), (o, (i+1)/n), (o+.8, (i+1)/n), (o+.8, i/n)])
    bb('upierre', x-.5, y0-.14, z1-.28, x+.06, y1+.14, z1-.05, .04); bb('ucyan', x+.05, y0, z1-.2, x+.07, y1, z1-.17, 0)
TON = [(1, 1, 1), (.62, .74, .70), (.72, .80, .76)]      # tissus du bâtiment en cours : canapé, second canapé, tapis
def ground_floor(z=.12):        # accueil et salon
    arc('ublanc', -1.2, 0, z, [(2.5, 0), (2.62, 0), (2.78, .5), (2.74, 1.02), (2.5, 1.02)], -38, 38); arc('ubois', -1.2, 0, z, box(2.34, 1.02, 2.86, 1.08, .015), -39, 39); arc('ucyan', -1.2, 0, z, box(2.765, .3, 2.785, .33), -36, 36); arc('ubois', -1.2, 0, z, box(2.2, .7, 2.5, .74), -34, 34)
    for y in (-.8, .7): seat(.45, y, z, 180); scr(1.05, y, z+.86, .62, .38, SC['acc'], 270)
    scr(-2.1, 0, z+1.25, 1.9, 1.19, SC['acc'], 90); arc('utissu', 1.4, -4.4, z, box(0, 0, 2.3, .02), tint=TON[2]); sofa2(1.4, -4.4, 1.25, 150, 262, z, TON[0]); sofa2(1.4, -4.4, 1.25, 20, 78, z, TON[1]); table2(1.4, -4.4, z, .55, .36); table2(.75, -3.95, z, .32, .5, 'ublanc'); plant('blanc', 1.4, -4.4, z+.36, .4)
    pot2(-2.2, -6.3, z, 'palme', 1.5, .36, .6); pot2(4.6, -3.4, z, 'palme', 1.2); pot2(-4.6, -6., z, 'palme', 1.5, .36, .6); pot2(-1.7, 2.4, z, 'palme', 1.3, .34)
    P = rr(-6.05, -4.9, -5.15, 4.2, .4, 5); trough(P, z, .55, m='ublanc', glow='uled'); [plant(R.choice(('feuillage', 'palme', 'feuillage', 'violet', 'herbe', 'blanc')), R.uniform(-5.85, -5.35), y, z+.42, R.uniform(.7, 1.15)) for y in np.arange(-4.6, 4., .28)]
    table2(2.6, 3., z, .42, .74); [seat(2.6+.85*math.cos(a), 3.+.85*math.sin(a), z, math.degrees(a)+0, (.52, .68, .64)) for a in (.6, 2.7, 4.7)]; [suspension(.9, y, 3.4, 1.05) for y in (-1., 0, 1.)]
def suspension(x, y, z, d): tube('umetal', [(x, y, z), (x, y, z-d)], .008, 4); lathe('uled', x, y, z-d-.24, [(.13*math.sin(math.pi*i/10), .12-.12*math.cos(math.pi*i/10)) for i in range(11)], 18)
def first_floor(z=4.12):       # bibliothèque et café
    shelf2(-1.6, -3.7, 3.1, 150, 262, z); shelf2(-3.3, 1.7, 1.35, 100, 190, z, 1.5); arc('utissu', .9, -4.3, z, box(0, 0, 1.9, .02), tint=(.86, .74, .62)); [seat(.9+1.25*math.cos(a), -4.3+1.25*math.sin(a), z, math.degrees(a), (.80, .52, .36), .42) for a in (.4, 1.9, 3.4, 4.9)]; table2(.9, -4.3, z, .5, .42)
    bb('ubois', .3, -1.25, z+.70, 3.4, -.25, z+.76, .02); [arc('ublanc', x, -.75, z, box(.0, 0, .3, .70), n=20) for x in (.9, 2.8)]; [seat(x, y, z, a, (.55, .68, .66)) for x in (.95, 1.85, 2.75) for y, a in ((-1.65, 270), (.15, 90))]; [suspension(x, -.75, z+3.3, 1.35) for x in (1., 1.85, 2.7)]
    for x in (1.3, 2.4): plant('feuillage', x, -.75, z+.76, .28)
    arc('ublanc', 1.4, 3.6, z, box(1.3, 0, 1.75, 1.02, .05), -70, 62); arc('ubois', 1.4, 3.6, z, box(1.2, 1.02, 1.86, 1.07, .015), -72, 64); arc('uled', 1.4, 3.6, z, box(1.755, .12, 1.77, .15), -66, 58); [seat(1.4+2.25*math.cos(a), 3.6+2.25*math.sin(a), z, math.degrees(a), (.82, .62, .44), .72) for a in (-.75, -.1, .55)]
    bb('ubois', -.55, 2.9, z, -.1, 4.3, z+.95, .03); bb('umetal', -.5, 3.1, z+.95, -.12, 3.65, z+1.35, .04); lathe('ublanc', -.3, 4., z+.95, [(0, 0), (.09, 0), (.1, .2), (0, .22)], 14); scr(-2.1, 0, z+1.2, 1.7, 1.13, SC['acc'], 90)
    [pot2(x, y, z, 'palme', s) for x, y, s in ((4.6, 6.4, 1.3), (4.6, -6.3, 1.2), (3.9, 1.7, 1.))]
def second_floor(z=8.12):       # laboratoire végétal
    growrack(-5., -6.7, z, 0, 2.7); growrack(-5.1, -2.2, z, 270, 2.7) if False else growrack(-5.5, -5.3, z, 90, 2.9); growrack(-.9, -6.7, z, 0, 2.7)
    for x, y in ((.2, -3.7), (.2, .3)):
        bb('ublanc', x-.1, y-.45, z, x+2.9, y+.45, z+.84, .05); bb('ubois', x-.2, y-.55, z+.84, x+3., y+.55, z+.9, .02); bb('ucyan', x, y-.462, z+.12, x+2.8, y-.45, z+.15, 0); scr(x+.6, y+.1, z+1.0, .8, .53, SC['serre'], 180); K_ = z+.9
        for i in range(4): lathe('uverre', x+1.35+i*.2, y+.2, K_, [(.05, 0), (.055, .02), (.02, .13), (.02, .19)], 10); lathe(R.choice(('ucyan', 'uviolet')), x+1.35+i*.2, y+.2, K_+.005, [(.046, 0), (.046, .04), (0, .042)], 10)
        plant('feuillage', x+2.55, y, K_, .45); plant('violet', x+.15, y-.2, K_, .3); seat(x+.8, y-.95, z, 270, (.5, .66, .62), .6); seat(x+2., y-.95, z, 270, (.5, .66, .62), .6)
    for x, y, k in ((-.6, 3.2, 'palme'), (1., 3.2, 'lavande'), (2.6, 3.2, 'tulipe')): tube_plant(x, y, z, k)
    scr(-2.1, 0, z+1.15, 1.8, 1.2, SC['serre'], 90); [pot2(x, y, z, 'palme', 1.25) for x, y in ((4.6, 6.4), (4.5, -6.3))]
# ---------- place ----------
def canal(x0, y0, x1, y1):
    Q = rr(x0, y0, x1, y1, 0); tess('ueau', [Q], -.13); [poly('ubassin', [(*a, 0), (*b, 0), (*b, -.6), (*a, -.6)]) for a, b in zip(Q, Q[1:]+Q[:1])]; band('upierre', Q, [(.28, 0), (.28, .06), (.25, .08), (0, .08), (0, -.05)]); band('ucyan', Q, [(.10, .083), (.05, .083)])
CAN = [(-14.2, 7.4, -9.5, 9.6), (-8.1, 11.2, -5.5, 23.5)]
def plaza():
    C = CAN
    for c in C:
        for sx in (1, -1):
            for sy in (1, -1): canal(sx*c[0] if sx > 0 else -c[2], sy*c[1] if sy > 0 else -c[3], sx*c[2] if sx > 0 else -c[0], sy*c[3] if sy > 0 else -c[1])
    rs = [11.6, 11.0, 10.4, 9.8, 9.2]; zs = [0, -.6, -1.2, -1.8, -2.4]
    for i in range(4): band('upierre', ring(0, 0, rs[i], 72)[::-1], [(0, zs[i+1]), (0, zs[i])]); band('udalle', ring(0, 0, rs[i], 72), [(0, zs[i+1]), (rs[i+1]-rs[i], zs[i+1])]) if i < 3 else None
    tess('udalle', [ring(0, 0, 11.6, 72)], -2.4)
    for a in range(4):
        with at(0, 0, 0, a*90): [bb('upierre', 8.6+i*.25, -1.7, -2.4, 11.62, 1.7, -2.396+.2*(i+1), .01) for i in range(12)]; [bb('uled', 8.59+i*.25, -1.6, -2.4+.2*(i+1)-.05, 8.6+i*.25, 1.6, -2.4+.2*(i+1)-.03, 0) for i in range(12)]
    arc('uviolet', 0, 0, .006, box(12.0, 0, 12.09, .01), n=96); arc('ucyan', 0, 0, .006, box(11.76, 0, 11.86, .01), n=96)
    lathe('usombre', 0, 0, -2.4, [(4.3, 0), (4.3, .1), (3.5, .12), (3.4, .22), (0, .24)], 64); [arc('ucyan' if i % 2 else 'uviolet', 0, 0, -2.4+z, box(q-.04, 0, q+.04, .01), n=64) for i, (q, z) in enumerate(((3.1, .235), (2.4, .235), (1.4, .24), (6., .01), (8.2, .01)))]
    for s in (1, -1):
        for x0, x1 in ((-36.7, -12.6), (12.6, 36.7)): bb('ucyan', x0, s*2.8-.05, 0, x1, s*2.8+.05, .012, 0)
        for y0, y1 in ((12.6, 41), (-41, -12.6)): bb('ucyan', s*2.8-.05, y0, 0, s*2.8+.05, y1, .012, 0)

# ---------- façade fleurie, toit, variantes d'intérieur ----------
def run(m, P, prof, **k):      # profil fermé (dehors, z) antihoraire, balayé le long d'une ligne ouverte
    n = len(P); D_ = [Vector((P[i+1][0]-P[i][0], P[i+1][1]-P[i][1], 0)).normalized() for i in range(n-1)]; R_ = []
    for i in range(n):
        a, b = D_[max(0, i-1)], D_[min(n-2, i)]; o = Vector((a.y+b.y, -a.x-b.x, 0)).normalized(); c = max(.4, o.dot(Vector((a.y, -a.x, 0)))); R_.append([(P[i][0]+o.x*d/c, P[i][1]+o.y*d/c, z) for d, z in prof])
    for a, b in zip(R_, R_[1:]):
        for j in range(len(prof)): e = (j+1) % len(prof); poly(m, [a[j], b[j], b[e], a[e]], **k)
    poly(m, R_[0], **k); poly(m, R_[-1][::-1], **k)
def cut(P, a, b):      # tronçon du contour P entre deux points posés sur ses côtés droits
    def at_(p): return min(range(len(P)), key=lambda i: (lambda u, v: abs(math.dist(u, p)+math.dist(p, v)-math.dist(u, v)))(P[i], P[(i+1) % len(P)]))
    i, j = at_(a), at_(b); o = [a]; k = i
    while k != j: k = (k+1) % len(P); o.append(P[k])
    return o+[b]
PARTS = [((1.45, Y0), (X1, -1.3)), ((X1, 1.3), (1.45, Y1)), ((-1.05, Y1), (-1.05, Y0))]      # garde-corps du toit : passages nord, sud et place
def roof():
    for a, b in PARTS: P = cut(SLAB, a, b); run('upierre', P, [(.05, 12.9), (.08, 13.05), (.06, 13.72), (0, 13.78), (-.13, 13.78), (-.17, 13.72), (-.17, 13.5), (-.5, 13.5), (-.5, 13.72), (-.6, 13.72), (-.62, 12.9)]); run('uterre', P, [(-.17, 13.5), (-.17, 13.58), (-.5, 13.58), (-.5, 13.5)])
    for x, y, a in ((3.4, -4.6, 0), (3.4, 4.2, 0)): sofa2(x, y, 1.1, 200, 330, 12.9, (.92, .9, .86)); table2(x, y, 12.9, .5, .38)
MIXES = (('rose', 'jaune', 'lavande', 'feuillage', 'violet', 'rouge', 'bleu'), ('violet', 'blanc', 'bleu', 'lavande', 'feuillage', 'rose', 'violet'), ('orange', 'rouge', 'jaune', 'rose', 'feuillage', 'orange', 'blanc'))
def flowers(v):
    M = MIXES[v]
    for z in (4.12, 8.12, 13.03):
        Q = offset(SLAB, -.38) if z < 13 else offset(SLAB, -.33); E_ = list(zip(Q, Q[1:]+Q[:1]))
        for a, b in E_:
            if min(a[0], b[0]) < (1. if z < 13 else 1.5): continue
            L = math.dist(a, b); nx, ny = (b[1]-a[1])/L, -(b[0]-a[0])/L
            for j in range(max(1, round(L/(.15 if z < 13 else .26)))):
                t = (j+R.random())/max(1, round(L/(.15 if z < 13 else .26))); x, y = a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t
                if abs(y) < (1.1 if z < 13 else 1.5) and x > 5: continue
                k = M[int((y+9+z)*.62+R.gauss(0, .3)) % 7]; plant(k, x+R.gauss(0, .1), y+R.gauss(0, .04), z+.50, R.uniform(.62, .98))
                if R.random() < .42: plant('lierre', x+nx*.42, y+ny*.42, z+.62-(q := R.uniform(.6, 1.25)), q, (.92, 1., .58), (x-nx, y-ny, z), n=2)
    [topiary(5.4, y, 12.9, 1.5, False) for y in (-6.6, 6.6)]
def banner_(v):
    c = (v*256, 0, 256, 1024)
    with at(7.3, 1.5, 0, 90): bb('umetal', -.62, -.35, 11.2, .62, -.31, 11.24, 0); bb('umetal', -.02, -.34, 11.2, .02, .4, 11.24, 0); pic('uban', 0, -.33, 7.55, .92, 3.65, c, (1024, 1024))
    with at(7.3, 1.5, 0, 270): pic('uban', 0, .335, 7.55, .92, 3.65, c, (1024, 1024))
def cafe_floor(z=.12):         # rez : café sous les plantes
    arc('ublanc', -1.2, 0, z, box(2.45, 0, 2.95, 1.02, .05), -44, 44); arc('ubois', -1.2, 0, z, box(2.34, 1.02, 3.05, 1.08, .015), -46, 46); arc('uled', -1.2, 0, z, box(2.955, .14, 2.97, .17), -42, 42); [seat(-1.2+3.5*math.cos(a), 3.5*math.sin(a), z, math.degrees(a), TON[1], .72) for a in (-.55, -.18, .18, .55)]
    bb('ubois', -1.95, -1.3, z, -1.4, 1.3, z+.95, .03); [bb('umetal', -1.9, y, z+.95, -1.5, y+.6, z+1.38, .04) for y in (-1., .3)]; scr(-2.1, 0, z+1.6, 1.7, 1.06, SC['acc'], 90); [suspension(1.75, y, z+3.3, 1.1) for y in (-1.3, -.45, .45, 1.3)]
    for x, y in ((.2, -5.6), (3., -5.4), (1.5, -3.3), (2.9, 3.6)): table2(x, y, z, .45, .74); [seat(x+.85*math.cos(a), y+.85*math.sin(a), z, math.degrees(a), R.choice(TON[:2])) for a in (.5, 2.6, 4.7)]; plant(R.choice(('blanc', 'rose', 'jaune')), x, y, z+.74, .3)
    P = rr(-6.05, -4.9, -5.15, 4.2, .4, 5); trough(P, z, .55, m='ublanc', glow='uled'); [plant(R.choice(('feuillage', 'palme', 'herbe', 'palme', 'jaune', 'blanc')), R.uniform(-5.85, -5.35), y, z+.42, R.uniform(.7, 1.2)) for y in np.arange(-4.6, 4., .28)]
    [pot2(x, y, z, 'palme', q, .34) for x, y, q in ((-2.2, -6.4, 1.5), (-4.6, -6.2, 1.5), (4.6, -3.4, 1.1), (-1.7, 2.6, 1.3))]
def office_floor(z=8.12):      # ateliers : grande table de réunion et postes de travail
    bb('ublanc', .5, -4.75, z, 2.7, -4.15, z+.70, .08); T_ = rr(-.6, -5.3, 3.8, -3.6, .8, 6); band('ubois', T_, [(-.03, z+.70), (0, z+.72), (0, z+.75), (-.03, z+.77)]); tess('ubois', [offset(T_, -.03)], z+.77); tess('ubois', [offset(T_, -.03)], z+.70, up=False)
    for x in (.2, 1.6, 3.): [seat(x, y, z, a, TON[1]) for y, a in ((-5.75, 270), (-3.15, 90))]
    scr(-2.1, 0, z+1.15, 1.8, 1.2, SC['serre'], 90); [suspension(x, -4.45, z+3.3, 1.2) for x in (.3, 1.6, 2.9)]
    for x, y in ((-5.4, -4.2), (-5.4, -1.2), (2.2, 1.2)):
        with at(x, y, z, 90 if x < 0 else 0):
            for u in (0, 1.75): bb('ubois', u-.8, -.38, .72, u+.8, .38, .76, .015); [bb('umetal', u+q-.02, -.34, 0, u+q+.02, .34, .72, 0) for q in (-.74, .74)]; scr(u, .2, .86, .74, .46, SC['serre'], 0); plant('feuillage', u+.6, .1, .76, .26); seat(u, -.85, 0, 270, TON[0])
    shelf2(-3.3, 1.7, 1.35, 100, 190, z, 1.5); [pot2(x, y, z, 'palme', q) for x, y, q in ((4.6, 6.4, 1.25), (4.6, -6.3, 1.2), (-4.9, -6.4, 1.4))]
INSIDE = ((((1, 1, 1), (.62, .74, .70), (.72, .80, .76)), (ground_floor, first_floor, second_floor)), (((.80, .62, .46), (.52, .60, .72), (.82, .76, .68)), (cafe_floor, office_floor, first_floor)), (((.62, .56, .76), (.90, .86, .80), (.70, .66, .78)), (ground_floor, second_floor, office_floor)))
def inside_(v): TON[:] = INSIDE[v][0]; [f(z) for f, z in zip(INSIDE[v][1], (.12, 4.12, 8.12))]
# ---------- jardins ----------
def yy(m, a, b): return (a, b) if m > 0 else (-b, -a)
def garden(m):       # repère du bâtiment ; m = -1 : jardin en miroir (le canal passe de l'autre côté)
    y0, y1 = yy(m, -2.9, 3.9); A = rr(6.4, y0, 11.4, y1, [.6, 1.6, 2.2, .6] if m > 0 else [.6, 2.2, 1.6, .6], 8); y0, y1 = yy(m, -1.8, 2.6); Q = rr(7.6, y0, 9.8, y1, 1.05, 8)
    trough(A, 0, .5, glow='ucyan'); trough(Q, .38, .5); bed(offset(A, -.18), .38, 14, .66); bed(offset(Q, -.2), .76, 15, .74, ('rose', 'bleu', 'violet', 'jaune', 'feuillage', 'tulipe'))
    topiary(8.4, .4*m, .8, 2.7); topiary(7.2, 3.2*m, .4, 1.6, False); topiary(10.6, -1.8*m, .4, 1.3, False)
    y0, y1 = yy(m, 7.8, 10.4); C_ = rr(7.6, y0, 11.6, y1, 1.1, 8); trough(C_, 0, .5, glow='ucyan'); bed(offset(C_, -.2), .38, 14, .66); topiary(9.6, 9.1*m, .4, 1.9, False)
    y0, y1 = yy(m, -10.1, -8.); E = rr(1.2, y0, 8., y1, .9, 8); trough(E, 0, .5, glow='ucyan'); bed(offset(E, -.2), .38, 14, .64); topiary(4.6, -9.1*m, .4, 2.5)
def garden2(fall):    # bâtiments des extrémités : massif de façade, petit bassin sous la cascade
    A = rr(6.5, -3., 8.25, 3.9, .8, 8); trough(A, 0, .5, glow='ucyan'); bed(offset(A, -.18), .38, 15, .7); topiary(7.4, 2.9, .4, 2.3); topiary(7.4, -2., .4, 1.5, False)
    if fall: P = rr(6.45, -5.5, 8.1, -3.4, .5, 8); trough(P, 0, .5, .12, m='upierre'); tess('ueau', [offset(P, -.16)], .41)
def cascade2(y, base):  # nappe d'eau et filets, depuis le premier balcon
    cascade(6.65, y-.6, y+.6, base, 3.95)
    for i in range(9): q = y+R.uniform(-.62, .62); x = 7.2+R.uniform(-.1, .1); poly('uchute', [(x, q-.05, base), (x, q+.05, base), (x-.25, q+.04, 3.3), (x-.25, q-.04, 3.3)], [(.3, 0), (.36, 0), (.36, 1), (.3, 1)])
    lathe('uchute', 7.35, y, base+.01, [(.85, 0), (.55, .05), (.25, .10), (0, .12)], 18)
def parterre(): P = rr(-3.7, -2.5, 3.7, 2.5, 1.2, 8); trough(P, 0, .55, glow='ucyan'); bed(offset(P, -.2), .42, 8, .8); topiary(0, 0, .45, 2.6); [topiary(x, 0, .45, 1.5, False) for x in (-2.4, 2.4)]
def massif(): P = rr(-3.2, -1.8, 3.2, 1.8, .9, 8); trough(P, 0, .55, glow='ucyan'); bed(offset(P, -.2), .42, 11, .72); topiary(-1.8, 0, .45, 2.2); topiary(1.8, 0, .45, 1.6, False)
def pot3(): lathe('upierre', 0, 0, 0, [(.6, 0), (.86, .45), (.88, .6), (.76, .6), (.74, .5), (0, .5)], 24); [plant(R.choice(('rose', 'jaune', 'violet', 'bleu')), .45*math.cos(a), .45*math.sin(a), .45, .6) for a in np.arange(0, 6.2, .6)]; topiary(0, 0, .5, 1.7, False)
def tree(v):
    h = (5.6, 6.8)[v]; tube('uterre', [(0, 0, -.2), (.08, .05, h*.3), (-.05, .1, h*.55), (.05, 0, h*.8)], [.22, .16, .12, .05], 9, tint=(3., 2.6, 2.2)); C = [(0, 0, h*.78, 1.7)]
    for i in range(6): a = i*1.05+v; q = R.uniform(1.1, 1.7); z = h*R.uniform(.55, .85); tube('uterre', [(0, .05, h*.42), (q*.6*math.cos(a), q*.6*math.sin(a), z-.3), (q*math.cos(a), q*math.sin(a), z)], [.09, .06, .03], 6, tint=(3., 2.6, 2.2)); C.append((q*math.cos(a), q*math.sin(a), z, R.uniform(1., 1.4)))
    for x, y, z, q in C:
        for i in range(12):
            d = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, .8))).normalized(); p = Vector((x, y, z))+d*q*.62; g_ = R.uniform(.95, 1.35); plant('buis', p.x, p.y, p.z-.6, 1.25, (g_*.85, g_, g_*.62), (x, y, z-.3), n=2)
# ---------- extérieur ----------
riv = lambda y: 55+5.95*math.sin(math.radians(16.6+1.72*y))
PONDS = ((-70, -62), (76, 45))
def land():
    N_ = 72; Y_ = [-116+232*i/N_ for i in range(N_+1)]; Lb = [(riv(y)-4.05, y) for y in Y_]; Rb = [(riv(y)+4.05, y) for y in Y_]
    H = [ring(0, 0, 11.6, 72)[::-1]]
    for c in CAN: H += [rr(sx*c[0] if sx > 0 else -c[2], sy*c[1] if sy > 0 else -c[3], sx*c[2] if sx > 0 else -c[0], sy*c[3] if sy > 0 else -c[1], 0)[::-1] for sx in (1, -1) for sy in (1, -1)]
    O = [(-12.1, -42, -9.9, -30.6), (9.9, -42, 12.1, -30.6), (-57.2, 22.5, -54.8, 37.5), (-57.2, -37.5, -54.8, -22.5)]; H += [rr(*o, 0)[::-1] for o in O]; [canal(*o) for o in O]
    H.append(ring(*PONDS[0], 7.6, 40)[::-1]); tess('udalle', [[(-96, -116)]+Lb+[(-96, 116)], *H], 0); tess('udalle', [Rb[::-1]+[(96, -116), (96, 116)], ring(*PONDS[1], 7.6, 40)[::-1]], 0)
    for a, b in ((0, 1),):
        for i in range(N_):
            l0, l1, r0, r1 = Lb[i], Lb[i+1], Rb[i], Rb[i+1]; poly('ueau', [(*l0, -.4), (*r0, -.4), (*r1, -.4), (*l1, -.4)], [(l0[0]/5, l0[1]/5), (r0[0]/5, r0[1]/5), (r1[0]/5, r1[1]/5), (l1[0]/5, l1[1]/5)])
            poly('upierre', [(*l0, -1), (*l1, -1), (*l1, 0), (*l0, 0)]); poly('upierre', [(*r1, -1), (*r0, -1), (*r0, 0), (*r1, 0)])
    for P, s in ((Lb, 1), (Rb[::-1], 1)): run('upierre', P[1:-1], [(.02, -.05), (.02, .07), (-.3, .07), (-.3, .0)]); run('ucyan', P[1:-1], [(-.08, .071), (-.08, .078), (-.13, .078), (-.13, .071)])
    for y, w in ((0, 2.3), (62, 1.6), (-62, 1.6)):
        c = riv(y); n = 18; f = lambda x: 1.05*math.cos((x-c)/6.5*math.pi/2)**.9 if abs(x-c) < 6.5 else 0; X_ = [c-6.5+13*i/n for i in range(n+1)]; F_ = [(x, max(.0, f(x))+.01) for x in X_]
        for (a, z), (b, q) in zip(F_, F_[1:]):
            poly('udalle', [(a, y-w, z), (b, y-w, q), (b, y+w, q), (a, y+w, z)]); poly('upierre', [(a, y-w, z-.3), (a, y+w, z-.3), (b, y+w, q-.3), (b, y-w, q-.3)])
            for s in (-1, 1): e = y+s*w; g_ = [(a, e, z-.3), (b, e, q-.3), (b, e, q), (a, e, z)]; poly('upierre', g_ if s < 0 else g_[::-1]); h_ = [(a, e, z), (b, e, q), (b, e, q+.95), (a, e, z+.95)]; poly('uverre', h_)
        for s in (-1, 1): tube('umetal', [(a, y+s*w, z+.96) for a, z in F_], .035, 6); tube('ucyan', [(a, y+s*(w+.02), z-.1) for a, z in F_], .02, 5)
    for x, y, h in ((36, 87, 6.4), (-40, 87, 5.1), (30, -87, 5.6), (-40, -87, 9.1)):      # collines herbeuses
        A = 40; R_ = [0, 2.5, 5, 7.5, 10, 12, 13.6, 14.8]; z = lambda q, a: h*(.5+.5*math.cos(math.pi*q/14.8))*(1+.16*K.mn.noise(Vector((q*.2*math.cos(a)+x, q*.2*math.sin(a), 3)))); P = lambda q, a: (x+q*math.cos(a), y+q*math.sin(a), max(.0, z(q, a))+.02)
        for q0, q1 in zip(R_, R_[1:]):
            for i in range(A): a, b = 2*math.pi*i/A, 2*math.pi*(i+1)/A; poly('uherbe', [P(q0, a), P(q1, a), P(q1, b), P(q0, b)] if q0 else [P(0, 0), P(q1, a), P(q1, b)])
        band('upierre', ring(x, y, 15.1, 48), [(0, 0), (0, .12), (-.3, .12), (-.3, 0)])
        for i in range(150): a, q = R.random()*6.28, 13.5*math.sqrt(R.random()); p = P(q, a); plant(R.choice(('herbe', 'herbe', 'herbe', 'jaune', 'blanc', 'feuillage')), p[0], p[1], p[2]-.05, R.uniform(.45, .8))
    # tour-repère à l'ouest
    lathe('upierre', -72, 0, 0, [(9.2, 0), (9.2, .6), (7.6, 1.6), (7., 4.), (6.6, 10), (6.9, 10.6), (7.4, 11), (6.2, 11.4), (5.6, 20), (6.1, 20.8), (5., 21.4), (4.4, 32), (4.9, 32.8), (3.8, 33.4), (2.6, 42), (1., 45), (0, 45.2)], 40)
    for z, q in ((3., 7.32), (10.8, 7.2), (20.6, 6.02), (32.6, 4.8), (38., 3.22)): arc('ucyan', -72, 0, z, box(q-.05, 0, q+.09, .1), n=40)
    for i in range(10): a = i*math.pi/5; [tube('uled', [(-72+(q0+.03)*math.cos(a), (q0+.03)*math.sin(a), z0), (-72+(q1+.03)*math.cos(a), (q1+.03)*math.sin(a), z1)], .05, 4) for z0, q0, z1, q1 in ((4.2, 6.98, 9.8, 6.62), (12, 6.16, 19.6, 5.62), (22, 4.97, 31.6, 4.42))]
def decor():         # passerelles, bassins, barrières, bornes, médaillon
    def walk(x0, y0, x1, y1):
        a = x1-x0 > y1-y0; bb('upierre', x0, y0, 12.55, x1, y1, 12.88, .05)
        for s in (0, 1):
            p, q = ((x0, (y0, y1)[s]), (x1, (y0, y1)[s])) if a else (((x0, x1)[s], y0), ((x0, x1)[s], y1)); poly('uverre', [(*p, 12.88), (*q, 12.88), (*q, 13.85), (*p, 13.85)]); tube('umetal', [(*p, 13.86), (*q, 13.86)], .035, 6); tube('ucyan', [(*p, 12.7), (*q, 12.7)], .03, 5)
    for s in (-1, 1): [walk(s*20.8-1.2, y-4.45, s*20.8+1.2, y+4.45) for y in (-26, 0, 26)]; walk(-14.35, s*13-1.2, 14.35, s*13+1.2); lathe('upierre', 0, s*13, 0, [(1.1, 0), (1.1, .5), (.55, 1.), (.42, 3), (.42, 9), (.8, 11.6), (1.5, 12.55)], 24); arc('ucyan', 0, s*13, 2.4, box(.42, 0, .47, .06))
    for s in (-1, 1):
        bb('upierre', -20, s*56.5-.12, 0, 20, s*56.5+.12, .45, .04); poly('uverre', [(-20, s*56.5, .45), (20, s*56.5, .45), (20, s*56.5, 1.05), (-20, s*56.5, 1.05)]); tube('umetal', [(-20, s*56.5, 1.07), (20, s*56.5, 1.07)], .04, 6); bb('ucyan', -20, s*56.5-.14, .3, 20, s*56.5-.12, .33, 0)
        for x in (-4.3, 4.3): lathe('upierre', x, s*17., 0, [(.55, 0), (.75, .5), (.76, .6), (.64, .6), (.62, .5), (0, .5)], 24); topiary(x, s*17., .5, 2.6)
    for x, y, a in ((-12.3, -5.5, 60), (12.5, 4.8, 240), (-12.6, 23.9, 90), (66, -12, 90), (-66, 12, 270), (6, 66, 0), (-6, 108, 0), (-10, -84, 180), (10, -90, 180)): lathe('ublanc', x, y, 0, [(.3, 0), (.26, .06), (.2, .9), (.24, 1.02), (0, 1.04)], 18); scr(x, y, 1.05, .6, .4, SC['acc'], a)
    drone(4.5, 25, 14, 30, 1.8); drone(-26, -30, 17, 120, 1.5)
def holo():
    lathe('uholo', 0, 0, -1.55, [(.95*math.sin(math.pi*i/12), .95-.95*math.cos(math.pi*i/12)) for i in range(13)], 28)
    for t in (-.5, 0, .5): arc('ucyan', 0, 0, -.6+t, box(math.sqrt(.93-t*t)-.0, 0, math.sqrt(.93-t*t)+.02, .015), n=40)
    lathe('uholo', 0, 0, -2.15, [(.7, 0), (.28, .5)], 24)
def far():           # lointain : eau, crêtes en relief, chutes, tours
    N_ = 64; q = [(96*max(-1, min(1, 1.5*math.cos(a))), 116*max(-1, min(1, 1.5*math.sin(a)))) for a in (2*math.pi*i/N_ for i in range(N_))]
    for k0, k1 in ((1, 1.5), (1.5, 2.6), (2.6, 7.)):
        for i in range(N_): a, b = q[i], q[(i+1) % N_]; P = [(a[0]*k0, a[1]*k0, -1.4), (a[0]*k1, a[1]*k1, -1.4), (b[0]*k1, b[1]*k1, -1.4), (b[0]*k0, b[1]*k0, -1.4)]; poly('ueau', P, [(p[0]/70, p[1]/70) for p in P])
    [poly('upierre', [(*a, -6), (*b, -6), (*b, 0), (*a, 0)]) for a, b in zip([(-96, -116), (96, -116), (96, 116), (-96, 116)], [(96, -116), (96, 116), (-96, 116), (-96, -116)])]
    hz = Vector((.72, .82, .92)); A = 210
    for k, (rad, w, h) in enumerate(((205, 60, 34), (300, 90, 78), (440, 130, 150))):
        J = 14; G_ = []
        for j in range(J+1):
            t = j/J; row = []
            for i in range(A):
                a = 2*math.pi*i/A; c, s = math.cos(a), math.sin(a); e = math.sin(math.pi*min(1, t*1.12))**.8 if t < .89 else 0; n = max(0, sum((1-abs(2*K.mn.noise(Vector((c*f+k*9, s*f, t*f*.32))))) / g_ for f, g_ in ((3.2, 1), (7, 2), (15, 4), (31, 8))))/1.88; m_ = .35+.65*max(0, min(1, .5+1.1*K.mn.noise(Vector((c*1.7, s*1.7, k*5.)))))
                row.append(Vector(((rad+w*t)*c, (rad+w*t)*s, -2+h*e*m_*n**1.7*1.25)))
            G_.append(row)
        nr = lambda j, i: (G_[min(J, j+1)][i % A]-G_[max(0, j-1)][i % A]).cross(G_[j][(i+1) % A]-G_[j][(i-1) % A]).normalized()      # relief lissé
        for j in range(J):
            for i in range(A):
                P = [G_[j][i], G_[j+1][i], G_[j+1][(i+1) % A], G_[j][(i+1) % A]]; n = (P[1]-P[0]).cross(P[3]-P[0]).normalized(); z = sum(p.z for p in P)/4; sl = max(0, min(1, (abs(n.z)-.45)/.35)); c = Vector((.30, .27, .25)).lerp(Vector((.12, .22, .09)), sl*max(0, 1-z/(h*.75))); c = c.lerp(Vector((.80, .84, .90)), max(0, min(1, (z/h-.62)*4))*sl*(k > 0)); c = c.lerp(hz, (.10, .30, .52)[k]); poly('ucrete', P, tint=tuple(c), nor=[nr(j, i), nr(j+1, i), nr(j+1, i+1), nr(j, i+1)])
    for a in (72, 84, 97, 108, 255, 268, 283, 160, 200): a = math.radians(a); d = Vector((math.cos(a), math.sin(a), 0)); u = Vector((-d.y, d.x, 0)); w = R.uniform(2.5, 5.); h = R.uniform(14, 26); p = d*203; poly('uchute', [p-u*w-d*4+Vector((0, 0, -1.3)), p+u*w-d*4+Vector((0, 0, -1.3)), p+u*w*.8+d*14+Vector((0, 0, h)), p-u*w*.8+d*14+Vector((0, 0, h))][::-1], [(1, 0), (0, 0), (0, 1), (1, 1)][::-1])
    for i in range(26):
        a = math.radians(R.choice((90, 90, 78, 104, 270, 262, 282, 60, 120))+R.gauss(0, 6)); d = R.uniform(255, 400); s = R.uniform(6, 11); h = R.uniform(55, 150); e = R.uniform(.35, .7); m_ = .55+.25*(d-255)/145; t = tuple(Vector((.95, .95, .97)).lerp(hz, m_-.35))
        lathe('utour', d*math.cos(a), d*math.sin(a), -2, [(s*1.25, 0), (s, h*.12), (s*.92, h*.55), (s*.98, h*.56), (s*e, h*.86), (s*e*1.1, h*.87), (s*.12, h), (.0, h*1.12)], 14, tint=t)
# ---------- assemblage ----------
TOT = [0, 0]
def emit(name, fn, ctx=None):       # construit un module ; ctx ne sert qu'aux ombres des recoins
    B.clear(); LIGHTS.clear(); R.seed(name)
    if ctx: ctx()
    n0 = {m: len(F) for m, F in B.items()}; LIGHTS.clear(); fn(); K.region = lambda p: name; ao = K_occ()
    for m, n in n0.items(): del B[m][:n]
    for m in [m for m in B if not B[m]]: del B[m]
    K.occlusion = lambda: ao; L = list(LIGHTS); LIGHTS.clear(); old = set(bpy.data.objects); finish(OUT); O = [o for o in bpy.data.objects if o not in old]; print('MODULE', name, sum(len(o.data.polygons) for o in O)); return O, [(k, p-T[-1].translation) for k, p in L]
def put(mod, poses):        # une géométrie, plusieurs poses
    O, L = mod
    for i, (x, y, a, *z) in enumerate(poses):
        M = Matrix.Translation((x, y, z[0] if z else 0)) @ Matrix.Rotation(math.radians(a), 4, 'Z')
        for o in O:
            c = o if i == 0 else o.copy(); c.matrix_world = M
            if i: c.name = f'{o.name}.{i}'; bpy.context.collection.objects.link(c)
            TOT[0] += len(o.data.polygons)
        for k, p in L: e = bpy.data.objects.new(f'LIGHT_{k}_{TOT[1]}', None); TOT[1] += 1; e.location = M @ Vector(p); bpy.context.collection.objects.link(e)
K_occ = K.occlusion
BAT = [(-21, y, 0) for y in (-39, -13, 13, 39)]+[(21, y, 180) for y in (-39, -13, 13, 39)]; VAR = (0, 1, 0, 2, 2, 0, 1, 1); FLO = (1, 0, 2, 0, 2, 1, 0, 1); BANN = (0, 1, 2, 3, 2, 0, 3, 1)
def shell(): building_(); roof()
put(emit('bat', shell), BAT)
for v in range(3): put(emit(f'int{v}_in', lambda: inside_(v), lambda: building_()), [b for b, q in zip(BAT, VAR) if q == v])
for v in range(3): put(emit(f'fleurs{v}', lambda: flowers(v)), [b for b, q in zip(BAT, FLO) if q == v])
for v in range(4): put(emit(f'ban{v}', lambda: banner_(v)), [b for b, q in zip(BAT, BANN) if q == v])
put(emit('jardinA', lambda: (garden(1), cascade2(-4.6, -.12))), [BAT[2], BAT[5]]); put(emit('jardinB', lambda: (garden(-1), cascade2(4.6, -.12))), [BAT[1], BAT[6]])
put(emit('jardinC', lambda: (garden2(True), cascade2(-4.45, .42))), [BAT[3], BAT[4]]); put(emit('jardinD', lambda: garden2(False)), [BAT[0], BAT[7]])
# ---------- quartiers, toits habités et vie ----------
def ds(m, P, **k): poly(m, P, **k); poly(m, P[::-1], **k)
def ball(m, x, y, z, q, n=10): lathe(m, x, y, z-q, [(q*math.sin(math.pi*i/6), q-q*math.cos(math.pi*i/6)) for i in range(7)], n)
def heart():         # l'arbre-monde, au milieu de la place ronde
    g = -2.4; lathe('upierre', 0, 0, g, [(3.3, 0), (3.35, .42), (3.25, .5), (3., .5), (2.95, .3)], 56); tess('ueau', [ring(0, 0, 2.98, 48)], g+.4); arc('ucyan', 0, 0, g+.2, box(3.33, 0, 3.38, .05), n=56); lathe('upierre', 0, 0, g+.3, [(2.1, 0), (2.05, .5), (1.9, .52), (1.85, .42)], 40); tess('uterre', [ring(0, 0, 1.9, 32)], g+.74)
    for i in range(60): a = R.random()*6.28; q = R.uniform(1.15, 1.8); plant(R.choice(('bleu', 'violet', 'blanc', 'feuillage', 'rose')), q*math.cos(a), q*math.sin(a), g+.7, R.uniform(.5, .8))
    tips = []
    for i in range(9):
        a0 = i*2*math.pi/9; P, Q = [], []
        for t in np.linspace(0, 1, 13): a = a0+2.3*t; q = 1.15*(1-t)**2+.42+5.4*max(0, t-.42)**1.45*1.55; z = g+.6+10.6*t**.86; P.append((q*math.cos(a), q*math.sin(a), z)); Q.append(((q+.30-.2*t)*math.cos(a+.1), (q+.30-.2*t)*math.sin(a+.1), z))
        tube('ubois', P, [.40-.30*t for t in np.linspace(0, 1, 13)], 8, tint=(.95, .82, .70)); tube('ucyan', Q[:9], .028, 4); tips += [Vector(P[-1]), Vector(P[-3])]
        for e in (-.5, .5): b = Vector(P[9]); a = a0+2.3*.75+e; c = b+Vector((2.6*math.cos(a), 2.6*math.sin(a), 1.5)); tube('ubois', [b, (b+c)/2+Vector((0, 0, .3)), c], [.15, .1, .04], 6, tint=(.95, .82, .70)); tips.append(c)
    for c in tips:
        for i in range(11):
            d = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, .7))).normalized(); p = c+d*R.uniform(.5, 1.5); k = R.random(); plant('buis' if k < .62 else 'rose' if k < .84 else 'violet', p.x, p.y, p.z-.7, R.uniform(1.2, 1.75), (1.25, 1.3, .75) if k < .62 else (1.1, 1., 1.05), (0, 0, 7.4), n=2)
    for i in range(30): c = R.choice(tips); x, y = c.x*R.uniform(.6, 1.05), c.y*R.uniform(.6, 1.05); L = R.uniform(1., 3.); tube('umetal', [(x, y, c.z), (x, y, c.z-L)], .008, 3, False); ball('uled', x, y, c.z-L, .10, 8)
    [light('int', 3.5*math.cos(a), 3.5*math.sin(a), 5.) for a in (0, 2.1, 4.2)]
def ring_(q, tilt, m, e=.07):        # anneau incliné, tourne autour de l'arbre
    c = math.cos(tilt); d = math.sin(tilt); P = [(q*math.cos(a), q*math.sin(a)*c, q*math.sin(a)*d) for a in np.linspace(0, 2*math.pi, 61)]; tube(m, P, e, 6, False)
def arbre_ring1(): T.append(T[-1] @ Matrix.Translation((0, 0, 4.2))); ring_(4.7, .22, 'ublanc', .10); ring_(4.55, .22, 'ucyan', .04); T.pop()
def arbre_ring2(): T.append(T[-1] @ Matrix.Translation((0, 0, 2.6))); ring_(3.6, -.30, 'ublanc', .08); ring_(3.72, -.30, 'uviolet', .035); T.pop()
CLOTH = ((.86, .30, .24), (.24, .52, .50), (.92, .68, .26))
def stall(v):        # étal de marché
    c = CLOTH[v]; bb('ubois', -1.6, -.95, 0, 1.6, -.35, .92, .03); bb('ublanc', -1.7, -1.02, .92, 1.7, -.28, .99, .02); [bb('umetal', x-.04, y-.04, 0, x+.04, y+.04, 2.35+(.35 if y > 0 else 0), 0) for x in (-1.6, 1.6) for y in (-1.05, .95)]
    for i in range(8): x0 = -1.8+i*.45; k = c if i % 2 else (.95, .93, .88); ds('utissu', [(x0, -1.65, 2.22), (x0+.45, -1.65, 2.22), (x0+.45, 1.15, 2.78), (x0, 1.15, 2.78)], tint=k); ds('utissu', [(x0, -1.65, 1.98), (x0+.45, -1.65, 1.98), (x0+.45, -1.65, 2.22), (x0, -1.65, 2.22)], tint=k)
    bb('ubois', -1.6, .75, 0, 1.6, 1.0, 1.7, .02)
    for i in range(4): x = -1.2+i*.8; bb('ubois', x-.34, -.93, .99, x+.34, -.42, 1.14, .01); [ball('utissu', x+R.uniform(-.24, .24), R.uniform(-.84, -.5), 1.18, .075, 6) for _ in range(9)] if i % 2 else [plant(('rouge', 'jaune', 'orange', 'rose')[(i+v) % 4], x+q, -.68, 1.08, .42) for q in (-.18, .1)]
    for z in (.62, 1.18): bb('ubois', -1.55, .42, z, 1.55, .75, z+.04, .01); [lathe('utissu', x, .6, z+.04, [(.07, 0), (.09, .1), (.08, .2), (.04, .24), (0, .24)], 8, tint=R.choice(CLOTH)) for x in np.arange(-1.4, 1.45, .28)]
    with at(0, 0, 0, 180): pic('uban', 0, -1.02, .3, .5, 1.35, (v*256, 0, 256, 1024), (1024, 1024)); bb('ubois', -1.5, -1.5, 0, -.45, -1.02, .5, .02); bb('ubois', .5, -1.5, 0, 1.55, -1.02, .5, .02)
    for x in np.arange(-1.45, 1.5, .24): abs(x) > .4 and plant(R.choice(('lavande', 'tulipe', 'jaune', 'rose', 'blanc')), x, 1.26, .44, R.uniform(.5, .75))
    [plant('lierre', x, 1.06, .75, 1., (.95, 1.05, .6), n=2) for x in np.arange(-1.5, 1.55, .3) if abs(x) > .35]
    ball('uled', 0, -.6, 2.05, .13); bb('ubois', -2.5, -1., 0, -1.9, -.4, .55, .02); plant('feuillage', -2.2, -.7, .5, .6); plant('jaune', -2.2, -.7, .5, .5)
def terrace(v):      # table de café sous parasol
    c = CLOTH[v]; table2(0, 0, 0, .55, .74); [seat(1.05*math.cos(a), 1.05*math.sin(a), 0, math.degrees(a), TON[1] if v else TON[0]) for a in (.4, 2.5, 4.6)]; tube('umetal', [(0, 0, .7), (0, 0, 2.75)], .03, 6); n = 10; P = [(1.65*math.cos(2*math.pi*i/n), 1.65*math.sin(2*math.pi*i/n), 2.25) for i in range(n)]
    for i in range(n): ds('utissu', [P[i], P[(i+1) % n], (0, 0, 2.8)], tint=c if i % 2 else (.95, .93, .88))
    plant('rose', 0.1, 0.1, .74, .3)
def strip(): P = rr(-2.6, -1.1, 2.6, 1.1, .7, 6); trough(P, 0, .5, glow='ucyan'); bed(offset(P, -.18), .38, 13, .7)
def pergola():
    for y in (-2.4, 0, 2.4): [bb('ubois', x-.08, y-.08, 0, x+.08, y+.08, 2.7, .015) for x in (-1.7, 1.7)]; bb('ubois', -2.1, y-.07, 2.7, 2.1, y+.07, 2.9, .015)
    [bb('ubois', x-.06, -2.9, 2.9, x+.06, 2.9, 3.02, .01) for x in np.arange(-1.9, 2., .42)]
    for i in range(34): x, y = R.uniform(-1.9, 1.9), R.uniform(-2.8, 2.8); plant(R.choice(('buis', 'feuillage', 'rose', 'violet')), x, y, 2.85, R.uniform(.55, .9), (1.15, 1.2, .8))
    for i in range(26): s_ = R.choice((-1, 1)); q = R.uniform(.6, 1.5); plant('lierre', s_*R.uniform(1.75, 2.), R.uniform(-2.8, 2.8), 3.-q, q, (.95, 1.05, .6), n=2)
    for s_ in (-1, 1): bb('upierre', s_*1.35-.25, -1.9, .3, s_*1.35+.25, 1.9, .46, .03); [bb('upierre', s_*1.35-.2, y-.15, 0, s_*1.35+.2, y+.15, .3, .02) for y in (-1.5, 1.5)]
    [ball('uled', 0, y, 2.4, .12) for y in (-1.2, 1.2)]
def lamp(): lathe('upierre', 0, 0, 0, [(.24, 0), (.2, .25), (.09, .35)], 14); tube('ublanc', [(0, 0, .3), (0, 0, 2.6), (.12, 0, 3.4), (.5, 0, 3.95), (1., 0, 4.1)], [.08, .065, .055, .05, .04], 8); lathe('ublanc', 1., 0, 3.86, [(.30, 0), (.34, .08), (.12, .2), (0, .22)], 10); lathe('uled', 1., 0, 3.84, [(0, 0), (.26, .0), (.29, .03)], 10)
def fountain():
    for q, z, h in ((2.5, 0, .55), (1.25, .5, .75), (.6, 1.2, .7)): lathe('upierre', 0, 0, z, [(q*.55 if z else q, 0), (q*.6 if z else q*1.02, h*.6), (q, h*.86), (q, h), (q-.12, h), (q-.16, h-.14)], 36); tess('ueau', [ring(0, 0, q-.13, 30)], z+h-.09)
    arc('ucyan', 0, 0, .2, box(2.52, 0, 2.56, .04), n=40)
    for a in np.arange(0, 6.28, .42): c, d = math.cos(a), math.sin(a); u = Vector((-d, c, 0))*.12; [poly('uchute', [Vector((c*q0, d*q0, z0))-u, Vector((c*q0, d*q0, z0))+u, Vector((c*q1, d*q1, z1))+u, Vector((c*q1, d*q1, z1))-u], [(.1, 0), (.5, 0), (.5, .4), (.1, .4)]) for q0, z0, q1, z1 in ((1.55, .48, 1.2, 1.22), (.85, 1.18, .58, 1.86), (.42, 1.9, .2, 2.7), (.2, 2.7, .02, 2.9))]
def portal():        # grande arche annulaire au-dessus de l'avenue
    C = lambda q, y=0: [(q*math.cos(a), y, 3.5+q*math.sin(a)) for a in np.linspace(-.86, math.pi+.86, 49)]
    tube('upierre', C(4.7), .34, 10); tube('ucyan', C(4.34), .05, 5, False); tube('uviolet', C(4.7, -.35), .03, 4, False); tube('uviolet', C(4.7, .35), .03, 4, False)
    for s_ in (-1, 1): P = rr(s_*3.2-.85, -.95, s_*3.2+.85, .95, .4, 5); trough(P, 0, .7, glow='ucyan'); bed(offset(P, -.18), .56, 14, .6); [plant('lierre', s_*4.7*math.cos(a)+R.gauss(0, .15), R.gauss(0, .2), 3.4+4.7*math.sin(a)-.8, 1.1, (.95, 1.05, .6), n=2) for a in np.arange(.5, 1.5, .09)]
def screenwall(): arc('upierre', -3., 0, 0, box(2.85, 0, 3.15, 1.35, .05), -28, 28, n=12); arc('ucyan', -3., 0, .25, box(3.15, 0, 3.17, .05), -27, 27, n=12); [plant(R.choice(('feuillage', 'lavande', 'herbe', 'rose')), -3.+3.*math.cos(a), 3.*math.sin(a), 1.28, .5) for a in np.arange(-.46, .47, .07)]; [plant('lierre', -3.+3.2*math.cos(a), 3.2*math.sin(a), .55, .8, (.95, 1.05, .6), n=2) for a in np.arange(-.44, .45, .11)]
def hedge(): bb('upierre', -2.1, -.45, 0, 2.1, .45, .22, .03); bb('uherbe', -1.95, -.3, .2, 1.95, .3, 1.22, .05, tint=(.55, .62, .45)); [plant('buis', x, R.uniform(-.25, .25), z, .55, (1.15, 1.2, .72), (x, 0, .7), n=2) for x in np.arange(-1.85, 1.9, .3) for z in (.3, .7, .98)]; [plant('buis', x+R.gauss(0, .05), y, z, .6, (1.15, 1.2, .72), (x, 0, z), n=2) for x in np.arange(-1.9, 1.95, .38) for y in (-.33, .33) for z in (.16, .55)]; [plant(R.choice(('blanc', 'rose')), x, R.uniform(-.3, .3), 1.1, .36) for x in np.arange(-1.7, 1.8, .55)]
def dome():          # serre en dôme, traversante d'est en ouest
    n, k, Q = 24, 7, 6.4; P = lambda i, j: (Q*math.cos(math.pi/2*j/k)*math.cos(2*math.pi*(i+.5)/n), Q*math.cos(math.pi/2*j/k)*math.sin(2*math.pi*(i+.5)/n), .3+6.1*math.sin(math.pi/2*j/k)); door = lambda i, j: j < 2 and i in (n-1, 0, n//2-1, n//2)
    for j in range(k):
        for i in range(n):
            if door(i-1, j): continue
            q = [P(i-1, j), P(i, j), P(i, j+1), P(i-1, j+1)]; q = q[:3] if j == k-1 else q; ds('uverre', q); tube('ublanc', [q[1], q[2]], .05, 5, False); tube('ublanc', [q[0], q[1]], .035, 5, False)
    for a0, a1 in ((24, 156), (204, 336)): arc('upierre', 0, 0, 0, box(6.2, 0, 6.6, .32, .03), a0, a1); arc('upierre', 0, 0, 0, box(3.6, 0, 5.4, .5, .05), a0+6, a1-6); [plant(R.choice(('palme', 'feuillage', 'tulipe', 'herbe', 'orange', 'violet', 'jaune', 'bleu')), q*math.cos(a), q*math.sin(a), .42, R.uniform(.7, 1.5)) for a in np.arange(math.radians(a0+10), math.radians(a1-10), .10) for q in (4., 5.)]
    lathe('ubois', 0, 0, 0, [(6.2, .0), (6.2, .03), (0, .03)], 40); lathe('upierre', 0, 0, 0, [(1.35, 0), (1.45, .5), (1.2, .5), (1.15, .4), (0, .4)], 28); tree(0)
    for i in range(6): a = i*1.05; tube('uled', [(2.9*math.cos(a), 2.9*math.sin(a), 4.1), (2.9*math.cos(a+.5), 2.9*math.sin(a+.5), 4.1)], .05, 5)
    light('int', 2.5, 2.5, 3.8); light('int', -2.5, -2.5, 3.8)
def pond():          # bassin aux nénuphars et son petit pont
    W_ = ring(0, 0, 7.6, 40); band('upierre', W_[::-1], [(0, -1), (0, 0)]); tess('ubassin', [W_], -.95); tess('ueau', [W_], -.33); band('upierre', W_, [(.32, 0), (.3, .12), (-.05, .12), (-.08, 0)]) if False else [arc('upierre', 0, 0, 0, box(7.5, 0, 7.95, .13, .03), a0, a1, n=20) for a0, a1 in ((13, 167), (193, 347))]; [arc('ucyan', 0, 0, .13, box(7.68, 0, 7.76, .008), a0, a1, n=20) for a0, a1 in ((14, 166), (194, 346))]
    for i in range(34):
        a, q = R.random()*6.28, R.uniform(1.6, 6.6); x, y = q*math.cos(a), q*math.sin(a)
        if abs(y) < 1.7: continue
        e = R.uniform(.25, .5); lathe('uherbe', x, y, -.32, [(e, 0), (e*.98, .02), (0, .015)], 9, tint=(.75, .9, .6)); R.random() < .4 and plant(R.choice(('rose', 'blanc')), x, y, -.31, .34)
    for i in range(34): a = R.choice((1.57, 4.71))+R.gauss(0, .5); plant('herbe', 7.*math.cos(a), 7.*math.sin(a), -.4, R.uniform(.9, 1.5))
    n = 18; F_ = [(-8.6+17.2*i/n, 1.0*max(0, math.cos((-8.6+17.2*i/n)/8.6*math.pi/2))**.9+.01) for i in range(n+1)]
    for (a, z), (b, q) in zip(F_, F_[1:]):
        poly('ubois', [(a, -1.2, z), (b, -1.2, q), (b, 1.2, q), (a, 1.2, z)]); poly('ubois', [(a, 1.2, z-.16), (b, 1.2, q-.16), (b, -1.2, q-.16), (a, -1.2, z-.16)])
        for y in (-1.2, 1.2): ds('ubois', [(a, y, z-.16), (b, y, q-.16), (b, y, q), (a, y, z)]); ds('uverre', [(a, y, z), (b, y, q), (b, y, q+.9), (a, y, z+.9)])
    [tube('umetal', [(a, y, z+.91) for a, z in F_], .035, 6) for y in (-1.2, 1.2)]
def station():       # quai surélevé de la navette : abri et point haut
    bb('upierre', -44.6, -10, 4.85, -39.4, 10, 5.2, .06); bb('ucyan', -44.62, -9.9, 5.02, -44.6, 9.9, 5.07, 0); bb('uled', -44.3, -9.8, 5.2, -44.2, 9.8, 5.207, 0)
    for y in (-7.5, 0, 7.5): lathe('upierre', -42, y, 0, [(.8, 0), (.75, .4), (.42, 1.2), (.42, 3.4), (1.1, 4.86)], 20); [tube('ublanc', [(-39.7, y, 5.2), (-39.8, y, 7.2), (-40.8, y, 8.4), (-42.6, y, 8.75), (-44.8, y, 8.5)], .09, 7)]
    O = [(-39.2, 7.4), (-39.7, 8.05), (-40.8, 8.5), (-42.6, 8.86), (-44.9, 8.62)]
    for a, b in zip(O, O[1:]): ds('ublanc', [(a[0], -10, a[1]), (b[0], -10, b[1]), (b[0], 10, b[1]), (a[0], 10, a[1])])
    bb('uled', -42.7, -9.5, 8.70, -42.5, 9.5, 8.74, 0); [ds('uverre', [(-39.45, a, 5.2), (-39.45, b, 5.2), (-39.45, b, 6.3), (-39.45, a, 6.3)]) for a, b in ((-10, 0), (0, 10))]; tube('umetal', [(-39.45, -10, 6.32), (-39.45, 10, 6.32)], .035, 6)
    for s_ in (-1, 1):
        for x0, x1 in ((-44.6, -43.1), (-40.9, -39.45)): ds('uverre', [(x0, s_*9.95, 5.2), (x1, s_*9.95, 5.2), (x1, s_*9.95, 6.3), (x0, s_*9.95, 6.3)])
        with at(0, 0, 0, 90): stair(s_*17.4, s_*9.98, 40.98, 43.02, 0, 5.2)
        with at(-41.2, s_*5, 5.2, 90): bb('upierre', -1.6, -.25, .3, 1.6, .25, .46, .03); [bb('upierre', x-.12, -.2, 0, x+.12, .2, .3, .02) for x in (-1.2, 1.2)]
    scr(-40.2, 0, 6.2, 1.8, 1.1, SC['acc'], 90); light('int', -42, -5, 8.2); light('int', -42, 5, 8.2)
    bb('ublanc', -46.5, -72, 4.4, -45.5, 72, 4.9, .08); bb('ucyan', -45.5, -72, 4.62, -45.48, 72, 4.67, 0)
    for y in range(-66, 67, 22): lathe('upierre', -46, y, 0, [(.75, 0), (.7, .4), (.38, 1.2), (.38, 3.2), (.8, 4.42)], 18)
    for s_ in (-1, 1):
        A_ = [(-46+3.*math.cos(a), 4.9+3.6*math.sin(a)) for a in np.linspace(0, math.pi, 13)]
        for a, b in zip(A_, A_[1:]): ds('ublanc', [(a[0], s_*64, a[1]), (b[0], s_*64, b[1]), (b[0], s_*73, b[1]), (a[0], s_*73, a[1])])
        bb('upierre', -49, min(s_*64, s_*73), 0, -48.6, max(s_*64, s_*73), 4.9, .05); bb('upierre', -43.4, min(s_*64, s_*73), 0, -43, max(s_*64, s_*73), 4.9, .05); tube('ucyan', [(x, s_*63.95, z) for x, z in A_], .06, 5)
def shuttle():       # navette, face au quai ; circule le long du rail
    P = rr(-1.25, -5, 1.25, 5, 1.1, 7); band('ublanc', P, [(-.6, 4.95), (-.12, 5.05), (0, 5.5), (0, 5.95)]); band('usombre', P, [(0, 5.95), (-.06, 6.95)]); band('ublanc', P, [(-.06, 6.95), (-.25, 7.4), (-.7, 7.62)]); tess('ublanc', [offset(P, -.7)], 7.62); band('ucyan', P, [(.01, 5.6), (.02, 5.6), (.02, 5.66), (.01, 5.66)]); [bb('uled', x-.25, y-.03, 5.4, x+.25, y+.03, 5.48, 0) for x in (-.5, .5) for y in (-5., 5.)]
def rglass():        # toit : petite serre
    F_ = lambda y: [(-1.7, y, 0), (-1.7, y, 2.), (0, y, 2.8), (1.7, y, 2.), (1.7, y, 0)]; Y_ = (-2.3, -.77, .77, 2.3)
    for y in Y_: tube('ublanc', F_(y), .05, 6)
    for y0, y1 in zip(Y_, Y_[1:]): [ds('uverre', [a, b, c, d]) for a, b, c, d in zip(F_(y0), F_(y0)[1:], F_(y1)[1:], F_(y1))]
    f = F_(-2.3); ds('uverre', f); [tube('ublanc', [(x, -2.3, z), (x, 2.3, z)], .04, 5) for x, z in ((-1.7, 2.), (0, 2.8), (1.7, 2.))]
    for x in (-1.15, 1.15): P = rr(x-.4, -2.1, x+.4, 1.9, .1, 3); trough(P, 0, .7, m='ublanc', glow='userre'); [plant(R.choice(('feuillage', 'rouge', 'orange', 'tulipe', 'herbe', 'palme')), x+R.gauss(0, .15), y, .55, R.uniform(.5, .95)) for y in np.arange(-1.9, 1.8, .17)]
def rsolar():        # toit : panneaux solaires
    for y in (-2.2, 0, 2.2):
        q = [(-1.8, y-.75, .3), (1.8, y-.75, .3), (1.8, y+.75, 1.2), (-1.8, y+.75, 1.2)]; ds('usombre', q); tube('umetal', q+q[:1], .035, 5); [tube('umetal', [(x, y-.74, .312), (x, y+.74, 1.212)], .012, 3, False) for x in (-1.2, -.6, 0, .6, 1.2)]; tube('umetal', [(-1.8, y, .762), (1.8, y, .762)], .012, 3, False); [bb('umetal', x-.04, y+.6, 0, x+.04, y+.68, 1.1, 0) for x in (-1.5, 1.5)]
def rpad(): lathe('usombre', 0, 0, 0, [(2.3, 0), (2.25, .12), (0, .12)], 40); [arc(m, 0, 0, .122, box(q-.05, 0, q+.05, .006), n=36) for q, m in ((2.05, 'ucyan'), (1.2, 'uled'))]; drone(0, 0, .48, 25, 2.2)
def flagpole(): lathe('upierre', 0, 0, 0, [(.42, 0), (.38, .35), (.1, .5)], 16); tube('ublanc', [(0, 0, .4), (0, 0, 7.4)], [.07, .04], 8); ball('uled', 0, 0, 7.45, .1)
def flag(v):
    c = (v*256, 0, 256, 1024)
    with at(.72, 0, 0): pic('uban', 0, -.004, 3., 1.15, 4.2, c, (1024, 1024))
    with at(.72, 0, 0, 180): pic('uban', 0, -.004, 3., 1.15, 4.2, c, (1024, 1024))
    tube('umetal', [(0, 0, 7.2), (1.35, 0, 7.2)], .025, 5)
def lanterns():      # guirlande, 9 m entre deux mâts
    f = lambda t: 3.9-.9*math.sin(math.pi*t); [tube('umetal', [(x, 0, 0), (x, 0, 4)], .045, 6) for x in (-4.5, 4.5)]; tube('umetal', [(-4.5+9*t, 0, f(t)) for t in np.linspace(0, 1, 13)], .01, 3, False); [ball(('uled', 'ucyan', 'uled', 'uviolet')[i % 4], -4.5+9*t, 0, f(t)-.16, .13, 8) for i, t in enumerate(np.linspace(.08, .92, 9))]
def sculpture():     # trois arcs entrelacés
    lathe('upierre', 0, 0, 0, [(2., 0), (2., .3), (1.7, .4), (0, .42)], 40)
    for i in range(3): a = i*2.094; P = [((1.4*math.cos(t))*math.cos(a+t*.5), (1.4*math.cos(t))*math.sin(a+t*.5), .3+4.6*math.sin(t)) for t in np.linspace(0, math.pi, 25)]; tube('ublanc', P, .16, 8); tube('ucyan', [(x*.93, y*.93, z-.02) for x, y, z in P], .05, 4)
    ball('uholo', 0, 0, 2.2, .8, 18); ball('ucyan', 0, 0, 2.2, .22, 12)
def birds(): [[ds('ublanc', [(x, y, z), (x+s_*.28, y-.12, z+.10), (x+s_*.62, y-.02, z+.02), (x+s_*.26, y+.10, z+.10)]) for s_ in (-1, 1)] for x, y, z in [(26+R.gauss(0, 3), R.gauss(0, 4), R.gauss(0, 1.5)) for _ in range(14)]]
def patrol(): drone(17, 0, 0, 90, 1.6); drone(-19, 3, 1.5, 270, 1.6); drone(4, -21, -1.2, 0, 1.3)
def ships():
    for a, q, z in ((0, 150, 0), (1.9, 175, 14), (4., 160, 6)):
        with at(q*math.cos(a), q*math.sin(a), z, math.degrees(a)): hull('ublanc', [(-1.6, [(.3, 0), (.5, .4), (.2, .8)]), (-.5, [(1.2, -.1), (1.5, .5), (.6, 1.1)]), (.5, [(1.2, -.1), (1.5, .5), (.6, 1.1)]), (1.6, [(.3, 0), (.5, .4), (.2, .8)])]) if False else lathe('ublanc', 0, 0, 0, [(0, 0), (2.4, .5), (3., .9), (1.6, 1.5), (0, 1.8)], 16); lathe('ucyan', 0, 0, .82, [(3.02, 0), (3.02, .12)], 16)

# placement : chaque module réserve son cercle ; ce qui gênerait un passage est écarté
OCC = []; SKIP = []; hyp = math.hypot
RECT = [(-14.4, y-9, 14.4, y+9) for y in ()]+[(x-9.2, y-10.2, x+9.2, y+10.2) for x in (-21, 21) for y in (-39, -13, 13, 39)]+[(sx*a if sx > 0 else -c, min(sy*b, sy*d), sx*c if sx > 0 else -a, max(sy*b, sy*d)) for a, b, c, d in CAN for sx in (1, -1) for sy in (1, -1)]+[(-12.1, -42, -9.9, -30), (9.9, -42, 12.1, -30), (-58, 22, -54, 38), (-58, -38, -54, -22), (-20, 56, 20, 57), (-20, -57, 20, -56), (-47, -73, -39, 73), (28, -2, 68, 2), (-60, -1.6, -28, 1.6)]
CIR = [(0, 0, 13), (-72, 0, 10.5), (36, 87, 15.5), (-40, 87, 15.5), (30, -87, 15.5), (-40, -87, 15.5), (0, 13, 1.6), (0, -13, 1.6), *[(x, y, 1.2) for x in (-4.3, 4.3) for y in (-17, 17)], *[(x, y, 1.) for x, y in ((-12.3, -5.5), (12.5, 4.8), (-12.6, 23.9), (66, -12), (-66, 12), (6, 66), (-6, 108), (-10, -84), (10, -90))]]
def free(x, y, q, gap=1.5):
    if abs(x)+q > 93.5 or abs(y)+q > 113.5 or abs(x-riv(y)) < 4.6+q+gap*.6 or any(hyp(x-a, y-b) < q+c+gap for a, b, c in OCC): return False
    if any(hyp(max(a-x, 0, x-c), max(b-y, 0, y-d)) < q+.9 for a, b, c, d in RECT) or any(hyp(x-a, y-b) < q+c+.6 for a, b, c in CIR): return False
    return not any(abs(y-b) < q+2.6 and abs(x-riv(b)) < 11+q for b in (0, 62, -62))
def lay(n, q, poses, force=False, gap=1.5):
    o = []
    for x, y, a in poses:
        if force or free(x, y, q, gap): OCC.append((x, y, q)); o.append((x, y, a))
        else: SKIP.append((n, x, y))
    return o
roofs = lambda L: [(b[0]+(1 if b[2] == 0 else -1)*x, b[1]+(1 if b[2] == 0 else -1)*y, b[2]+a, 12.9) for b, v in L for x, y, a in v]
both = lambda L: [(s_*x, y, a) for x, y, a in L for s_ in (1, -1)]
G_ = {}
def want(n, q, poses, **k): G_.setdefault(n, []).extend(lay(n, q, poses, **k))
want('pond', 8.6, [(*p, 0) for p in PONDS], force=True); want('dome', 7., [(42, 0, 0)], force=True); want('dome', 7., [(78, -45, 0), (-68, 62, 0)])
# ---------- abords : parc à l'ouest, village à l'est, plage au nord, port au sud ----------
omat('usable', color=(.86, .72, .52), rough=.95); TILE['usable'] = 4.
LAWN = [(-77, 30, 17.6, 18.6), (-77, -31, 17.6, 20), (-76, 92, 18.6, 19.4), (-76, -92, 18.6, 20), (-88.6, 61, 5.8, 9.6), (-88.4, -62, 6., 9), (80.5, 82, 14.2, 23), (80.7, 21.3, 13.8, 15.2), (78.4, -19.5, 16.4, 16), (76.5, -83.5, 18.3, 29.5),
        (-56.4, 62, 4.1, 9.5), (-56.4, -62, 4.1, 9.5), (42.5, 34, 9., 21), (40, -33, 7.6, 21), (-11.5, 82, 7.6, 17), (11.5, 82, 7.6, 17), (-13, -89, 8.4, 9.5), (7.5, -88, 5.6, 8)]
STREAM = [(-79, 86), (-81, 79), (-79.5, 73), (-80.5, 66), (-79.5, 59), (-82, 51), (-79, 43), (-75, 36), (-77.5, 28), (-82, 22), (-79.5, 16.5)]
def smooth(P, k=5):      # courbe passant par les points
    o = []
    for i in range(len(P)-1):
        a, b, c, d = (Vector(P[max(0, min(len(P)-1, i+j))]) for j in (-1, 0, 1, 2)); o += [tuple(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)) for t in (j/k for j in range(k))]
    return o+[tuple(P[-1])]
BROOK = smooth(STREAM)
def lawn_r(l, a):       # bord irrégulier, presque rectangulaire : les vides entre pelouses deviennent des allées courbes
    x, y, p, q = LAWN[l]; c, s = abs(math.cos(a)), abs(math.sin(a)); return ((c/p)**2.8+(s/q)**2.8)**(-1/2.8)*(.955+.03*math.sin(3*a+l)+.022*math.sin(5*a+2.3*l))
PATHS = [(3.4, [(-58.5, 101), (-60, 85), (-64, 73), (-58, 58), (-62, 44), (-60.5, 30), (-63, 14), (-59, 0), (-63, -14), (-60.5, -30), (-62, -44), (-58, -56), (-60, -72), (-62, -88), (-58, -102)]), (2.8, [(-64, 73), (-78, 73.5), (-90, 66), (-90, 50), (-87, 40), (-91, 28), (-88, 12), (-86, 0), (-89, -14), (-90, -30), (-86, -46), (-81, -48), (-62, -44)]), (2.8, [(-62, 44), (-75, 47), (-90, 50)]), (2.6, [(-60, -72), (-74, -77), (-88, -75), (-88, -62), (-86, -46)]), (2.4, [(-88, -75), (-90, -92), (-76, -99), (-61, -94)]),
         (3., [(66, 62), (74, 60), (81, 59), (92, 59)]), (2.8, [(81, 59), (81, 70), (81, 82), (80.5, 91), (81, 103)]), (3., [(61, 0), (72, 0), (82, 3), (94, 2)]), (2.8, [(72, 0), (74, 9), (81, 17), (81, 30), (84, 38)]), (2.8, [(72, 0), (68.5, -10), (68.5, -26), (69, -40), (69, -58), (68, -66), (69, -82), (78.5, -92), (80.5, -101), (79, -114)]), (2.8, [(55, -62), (68, -62)]),
         (2.6, [(-34, 70), (-20, 73), (0, 73), (20, 72), (34, 69)]), (2.4, [(-22, 101), (-20, 92), (0, 90), (18, 92), (17, 101)]), (2.6, [(-24, -80), (0, -84), (14, -80)]), (6.6, [(0, 60), (0, 102)]), (6., [(0, -76), (0, -102)])]
PATHS = [(w, smooth(P, 6)) for w, P in PATHS]
def seg(x, y, a, b): u, v = b[0]-a[0], b[1]-a[1]; t = max(0, min(1, ((x-a[0])*u+(y-a[1])*v)/(u*u+v*v+1e-9))); return hyp(x-a[0]-t*u, y-a[1]-t*v)
_SEG = [(w/2, a, b) for w, P in PATHS for a, b in zip(P, P[1:])]
def field(x, y):      # distance au bord de l'herbe, positive dedans : quatre zones moins les allées, l'eau et les lieux pavés
    box_ = lambda a, b, c, d: min(x-a, c-x, y-b, d-y); e = riv(y); z = max(box_(-95.8, -101.5, -51.6, 101.2), min(x-e-7.4, 95.8-x, y+113.5, 101.2-y), min(box_(-36.5, 61.5, 60, 101.2), e-7.4-x), min(box_(-36.5, -101.5, 60, -78.5), e-7.4-x), min(x-32.4, e-7.4-x, 53-abs(y), abs(y)-3.2))
    if z <= -1.5: return z
    z = min([z]+[hyp(x-a, y-b)-q for a, b, q in ((-72, 0, 11.2), (*PONDS[0], 9.6), (*PONDS[1], 9.6), (42, 0, 8.6), (78, -45, 8.4), (-68, 62, 8.2), (0, 98, 5.), (0, -98, 5.), (78, 12, 4.4), (36, 87, 17), (-40, 87, 17), (30, -87, 17), (-40, -87, 17))])
    for a, b, c, d in ((-58.4, 21.4, -53.6, 38.6), (-58.4, -38.6, -53.6, -21.4)): u, v = max(a-x, x-c), max(b-y, y-d); z = min(z, hyp(max(u, 0), max(v, 0))+min(0, max(u, v)))
    return min([z]+[seg(x, y, a, b)-w for w, a, b in _SEG if abs(x-a[0]) < 9 and abs(y-a[1]) < 9])+.18*math.sin(x*.7)*math.sin(y*.6)
sstep = lambda t: max(0, min(1, t))**2*(3-2*max(0, min(1, t)))
def lawn_z(x, y):       # relief doux, plat sous ce qui est posé et au bord ; None hors pelouse
    e = field(x, y)
    if e < 0: return None
    g = min([hyp(x-u, y-v)-w for u, v, w in OCC if abs(x-u) < 12 and abs(y-v) < 12]+[hyp(x-u, y-v)-1.3 for u, v in BROOK]+[9]); return .05+1.25*(.45+.55*K.mn.noise(Vector((x*.13, y*.13, 7))))*sstep((e-.6)/4)*sstep((g-.5)/4.5)
def lawns():
    S_ = 1.6; NX, NY = int(192/S_)+1, int(232/S_)+1; X = lambda i: -96+i*S_; Y = lambda j: -116+j*S_; F_ = [[field(X(i), Y(j)) for j in range(NY)] for i in range(NX)]; Z_ = {}
    def P_(i, j):
        if (i, j) not in Z_: Z_[i, j] = (X(i), Y(j), lawn_z(X(i), Y(j)) or .05)
        return Z_[i, j]
    uv = lambda P: [((p[0]*.8+p[1]*.6)/3.1, (p[1]*.8-p[0]*.6)/3.1) for p in P]; grass = lambda P: poly('uherbe', P, uv(P), tint=(lambda k: (1+k*.5, 1+k*.25, 1-k*.2))(K.mn.noise(Vector((P[0][0]*.09, P[0][1]*.09, 3)))))
    for i in range(NX-1):
        for j in range(NY-1):
            C_ = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]; v = [F_[a][b] for a, b in C_]
            if max(v) <= 0: continue
            if min(v) > 0: grass([P_(*c) for c in C_]); continue
            o, cr = [], []
            for k in range(4):
                a, b = v[k], v[(k+1) % 4]; p, q = P_(*C_[k]), P_(*C_[(k+1) % 4])
                if a > 0: o.append(p)
                if (a > 0) != (b > 0): t = a/(a-b); m = (p[0]+(q[0]-p[0])*t, p[1]+(q[1]-p[1])*t, .05); o.append(m); cr.append((m, a > 0))
            if len(o) >= 3: grass(o)
            if len(cr) == 2:      # bordure de pierre : on sort de l'herbe au premier point
                a, b = (cr[0][0], cr[1][0]) if cr[0][1] else (cr[1][0], cr[0][0]); d = Vector((b[0]-a[0], b[1]-a[1], 0))
                if d.length < .02: continue
                d.normalize(); n = Vector((d.y, -d.x, 0)); c = Vector((sum(p[0] for p in o)/len(o), sum(p[1] for p in o)/len(o), 0)); n = -n if n.dot(c-Vector((a[0], a[1], 0))) > 0 else n
                if d.cross(n).z > 0: a, b = b, a
                A_, B_ = Vector((a[0], a[1], 0))-(d if False else d*0), Vector((b[0], b[1], 0)); u = n*.2; h = Vector((0, 0, .09)); poly('upierre', [A_+h*.5, A_+u+h, B_+u+h, B_+h*.5][::-1] if (u.cross(B_-A_)).z < 0 else [A_+h*.5, A_+u+h, B_+u+h, B_+h*.5]); f_ = [A_+u, B_+u, B_+u+h, A_+u+h]; poly('upierre', f_ if (f_[1]-f_[0]).cross(f_[3]-f_[0]).dot(n) > 0 else f_[::-1])
    # allées pavées : bandes de pierre de deux tons, joints d'herbe
    PAVE = ((.80, .70, .60), (.62, .60, .58), (.92, .84, .74))
    for w, P in PATHS:
        D_ = [0]
        for a, b in zip(P, P[1:]): D_.append(D_[-1]+math.dist(a, b))
        at_ = lambda t: next(((a[0]+(b[0]-a[0])*(t-u)/(v-u), a[1]+(b[1]-a[1])*(t-u)/(v-u)) for a, b, u, v in zip(P, P[1:], D_, D_[1:]) if u <= t <= v and v > u), P[-1]); q = w/2-.42; k = 0; t = .1
        while t+1.3 < D_[-1]:
            a, b = Vector((*at_(t), .02)), Vector((*at_(t+1.18), .02)); d = (b-a).normalized(); n = Vector((-d.y, d.x, 0))*q; t += 1.3; k += 1
            if abs(((a+b)/2).x-riv(a.y)) < 7. or any(hyp(a.x-u, a.y-v) < w_ for u, v, w_ in ((0, 98, 3.4), (0, -98, 3.4), (78, 12, 3.2), (-72, 0, 10))): continue
            poly('upierre', [a-n, b-n, b+n, a+n], tint=PAVE[k % 2 if k % 5 else 2])
    def paving(x0, y0, x1, y1, a=1.5, b=.95):      # pavés en quinconce sur un quai
        j, y = 0, y0
        while y+b <= y1+.01:
            x = x0-(a/2 if j % 2 else 0)
            while x < x1:
                u, v = max(x0, x)+.04, min(x1, x+a)-.04
                if v-u > .2 and abs((u+v)/2-riv(y)) > 5.4: poly('upierre', [(u, y+.04, .02), (v, y+.04, .02), (v, y+b-.04, .02), (u, y+b-.04, .02)], tint=PAVE[R.choice((0, 0, 1, 2))])
                x += a
            y += b; j += 1
    paving(-52, 101.5, 62, 103.1, 2.6, .8); paving(-52, -103.1, 62, -101.6, 2.6, .75); paving(-52, -115.6, 62, -109.9, 3.4, 1.9)
    for y in np.arange(-112, 100, 1.5):      # quai de la rivière
        if min(abs(y+.7-c) for c in (0, 62, -62)) > 3.2: poly('upierre', [(riv(y)+5.2, y, .02), (riv(y)+6.9, y, .02), (riv(y+1.4)+6.9, y+1.4, .02), (riv(y+1.4)+5.2, y+1.4, .02)], tint=PAVE[int(y/1.5) % 3])
    # rives : l'herbe descend dans l'eau, rochers et roseaux
    def shore(p0, p1, n_):
        L_ = math.dist(p0, p1); m = int(L_/2.6); d = ((p1[0]-p0[0])/L_, (p1[1]-p0[1])/L_); T_ = (0, .16, .42, .72, 1.); rows = []
        for i in range(m+1):
            t = L_*i/m; x, y = p0[0]+d[0]*t, p0[1]+d[1]*t; w = 6.5+3.4*K.mn.noise(Vector((x*.07, y*.07, 5)))+2.4*K.mn.noise(Vector((x*.21, y*.21, 9))); rows.append([(x+n_[0]*w*e, y+n_[1]*w*e, .04-2.*e**1.35+(.22*K.mn.noise(Vector((x*.4, y*.4, e*3))) if 0 < e < 1 else 0)) for e in T_])
            if R.random() < .62: e = R.uniform(.25, .95); boulder(x+n_[0]*w*e, y+n_[1]*w*e, .1-2.*e**1.35, R.uniform(.45, 1.25), 7, 4)
            for _ in range(3): e = R.uniform(.05, .8); plant(R.choice(('herbe', 'herbe', 'herbe', 'lavande', 'blanc')), x+n_[0]*w*e+R.gauss(0, .5), y+n_[1]*w*e+R.gauss(0, .5), -.1-2.*e**1.35, R.uniform(.7, 1.5))
        for a, b in zip(rows, rows[1:]):
            for k in range(4): q_ = [a[k], a[k+1], b[k+1], b[k]]; c = (Vector(q_[1])-Vector(q_[0])).cross(Vector(q_[3])-Vector(q_[0])); q_ = q_ if c.z > 0 else q_[::-1]; (grass(q_) if k < 3 else poly('usable', q_, tint=(.8, .78, .7)))
    shore((95.9, -116), (95.9, 116), (1, 0)); shore((-95.9, -116), (-95.9, 116), (-1, 0)); shore((-96, 115.9), (-57, 115.9), (0, 1)); shore((65, 115.9), (96, 115.9), (0, 1)); shore((-96, -115.9), (-56, -115.9), (0, -1)); shore((62, -115.9), (96, -115.9), (0, -1))
    L, Q = [], []
    for i, p in enumerate(BROOK): a, b = Vector(BROOK[max(0, i-1)]), Vector(BROOK[min(len(BROOK)-1, i+1)]); d = (b-a).normalized(); w = .8+.12*math.sin(i*.9); L.append((p[0]-d.y*w, p[1]+d.x*w)); Q.append((p[0]+d.y*w, p[1]-d.x*w))
    for i in range(len(L)-1): poly('ueau', [(*L[i], .085), (*Q[i], .085), (*Q[i+1], .085), (*L[i+1], .085)][::1], [(0, i*.2), (.3, i*.2), (.3, i*.2+.2), (0, i*.2+.2)])
    for S_ in (L, Q):
        for i in range(0, len(S_)-1): R.random() < .8 and boulder(*S_[i], .0, R.uniform(.16, .34), 6, 3)
        for i in range(0, len(S_), 2): plant(R.choice(('herbe', 'herbe', 'bleu', 'blanc', 'lavande')), S_[i][0]+R.gauss(0, .25), S_[i][1]+R.gauss(0, .25), .03, R.uniform(.45, .8))
    lathe('upierre', *BROOK[-1], 0, [(2.5, 0), (2.45, .2), (2.1, .2), (2.05, .02)], 32); tess('ueau', [ring(*BROOK[-1], 2.1, 28)], .1)
    # plage : promenade en bois, sable, pente jusqu'à l'eau
    for s, m in ((1, 'ubois'), (-1, 'ubois')): bb(m, -52, min(s*103.2, s*106.6), 0, 62, max(s*103.2, s*106.6), .07, .0); bb('ucyan', -52, s*103.12-.03, .0, 62, s*103.12+.09, .05, 0)
    X_ = np.linspace(-58, 66, 63); Y_ = (106.55, 109, 111, 113, 115, 116.2, 119, 123, 128, 134); e = lambda x: 6*math.sin(x*.07)+3*math.sin(x*.19+1); taper = lambda x: sstep(min(x+58, 66-x)/14)
    z = lambda x, y: (.05+.10*K.mn.noise(Vector((x*.3, y*.3, 1))) if y < 116 else .05-(y-116.2)*.115*(1.6-.6*taper(x)))
    H = [[(x, y+(e(x)*(y-116.2)/18*.5 if y > 116.2 else 0)+(1.2*math.sin(x*.12) if y == 107.2 else 0)*0, max(.02, z(x, y)) if y < 116 else z(x, y)) for y in Y_] for x in X_]
    for a, b in zip(H, H[1:]):
        for j in range(len(Y_)-1): k = (z(a[j][0], a[j][1])-.05)*3; poly('usable', [a[j], b[j], b[j+1], a[j+1]], tint=((1+k*.4,)*3 if Y_[j] < 123 else (.72, .70, .68)))
    for i in range(70): x = R.uniform(-54, 62); plant('herbe', x, R.choice((107.2, 107.6, 115.4)), .03, R.uniform(.5, 1.))
def boulder(x, y, z, q, n=9, k=5, m='upierre', tint=(.62, .60, .56)):      # rocher
    s = R.random()*99; f = lambda i, j: (lambda d: Vector((x, y, z))+d*q*(1+.45*K.mn.noise(d*1.7+Vector((s, 0, 0))))*1.)(Vector((math.cos(-math.pi/2+math.pi*j/k)*math.cos(2*math.pi*i/n)*1.15, math.cos(-math.pi/2+math.pi*j/k)*math.sin(2*math.pi*i/n), .8*math.sin(-math.pi/2+math.pi*j/k))))
    for j in range(k):
        for i in range(n): q_ = [f(i % n, j), f((i+1) % n, j), f((i+1) % n, j+1), f(i % n, j+1)]; poly(m, q_[:3] if j == k-1 else q_[1:] if j == 0 else q_, tint=tint)
def rocks(): boulder(0, 0, .35, .95); boulder(1.1, .5, .2, .55, 7, 4); boulder(-.7, .8, .15, .42, 7, 4); [plant(R.choice(('herbe', 'lavande', 'feuillage')), 1.3*math.cos(a), 1.2*math.sin(a), -.02, R.uniform(.45, .7)) for a in np.arange(0, 6.2, .5)]
def crag():       # rocher et sa cascade, source du ruisseau
    for q, z, r_, n in ((3.6, .5, 1.7, 9), (2.7, 2., 1.7, 7), (1.6, 3.5, 1.6, 5)): [boulder(q*math.cos(a), q*math.sin(a)+1.2, z, r_*R.uniform(.85, 1.15), 9, 5, tint=(.56, .54, .50)) for a in np.linspace(-.6, math.pi+.6, n)]
    boulder(0, 1.2, 1.2, 3., 12, 6, tint=(.56, .54, .50)); boulder(0, 1.4, 3.6, 1.9, 10, 5, tint=(.56, .54, .50))
    for w, y0, y1, z0, z1 in ((.8, -.75, -.95, 5.2, 3.1), (1.1, -1.6, -1.95, 3.2, .1)): ds('uchute', [(-w, y1, z1), (w, y1, z1), (w*.8, y0, z0), (-w*.8, y0, z0)]) if False else [poly('uchute', P_, U_) for P_, U_ in (([(-w, y1, z1), (w, y1, z1), (w*.8, y0, z0), (-w*.8, y0, z0)], [(0, 0), (.7, 0), (.7, .6), (0, .6)]), ([(-w*.8, y0+.05, z0), (w*.8, y0+.05, z0), (w, y1+.05, z1), (-w, y1+.05, z1)], [(0, .6), (.7, .6), (.7, 0), (0, 0)]))]
    tess('ueau', [ring(0, -3.2, 2.3, 28)], .1); [boulder(2.45*math.cos(a), -3.2+2.45*math.sin(a), .05, R.uniform(.3, .5), 7, 4) for a in np.arange(-1.1, 4.2, .42)]
    for i in range(60): a, q = R.uniform(-.5, 3.6), R.uniform(1.6, 4.6); plant(R.choice(('lierre', 'feuillage', 'herbe', 'rose', 'blanc')), q*math.cos(a), 1.2+q*math.sin(a), max(0, 4.9-q*.95), R.uniform(.5, 1.))
def meadow():
    S = [(R.uniform(-2, 2), R.uniform(-2, 2), k) for k in ('lavande', 'jaune', 'blanc', 'rose', 'rouge', 'bleu', 'violet')]
    for i in range(46): a, q = R.random()*6.28, 2.5*math.sqrt(R.random()); x, y = q*math.cos(a), q*math.sin(a); k = min(S, key=lambda s: (s[0]-x)**2+(s[1]-y)**2)[2]; plant(k if R.random() < .75 else 'herbe', x, y, -.04, R.uniform(.5, .85))
WALLS = ((-17+34, 50), (130, 163), (197, 230), (310, 343))
def house(v):      # pavillon rond, traversant, toit de prairie
    lathe('ubois', 0, 0, 0, [(3.2, 0), (3.2, .09), (0, .09)], 32); lathe('upierre', 0, 0, 0, [(4.3, 0), (4.3, .07), (3.2, .07)], 32)
    for a, b in WALLS: arc('upierre', 0, 0, 0, box(3.1, 0, 3.4, 2.4, .03), a, b, n=6)
    for a, b in ((50, 130), (230, 310)): arc('ubois', 0, 0, 0, box(3.14, 0, 3.36, .8, .02), a, b, n=12); arc('uverre', 0, 0, .8, box(3.24, 0, 3.27, 1.6), a, b, n=12); [tube('ublanc', [(3.25*math.cos(math.radians(c)), 3.25*math.sin(math.radians(c)), z) for z in (.8, 2.4)], .035, 5, False) for c in (a+26, a+53)]
    arc('ublanc', 0, 0, 2.4, box(3.02, 0, 3.5, .34, .04), n=32); arc('ucyan', 0, 0, 2.55, box(3.5, 0, 3.53, .05), n=32)
    lathe('ubois', 0, 0, 2.74, [(0, 0), (4., 0), (4.05, .12)], 32); lathe('uherbe', 0, 0, 2.86, [(4.05, 0), (3.7, .35), (2.5, .85), (1.1, 1.12), (0, 1.16)], 28)
    for i in range(64): a, q = R.random()*6.28, 3.9*math.sqrt(R.random()); plant(R.choice((('jaune', 'blanc'), ('lavande', 'rose'), ('orange', 'rouge'))[v]+('herbe', 'herbe', 'feuillage')), q*math.cos(a), q*math.sin(a), 2.84+1.12*math.cos(q/4.05*1.45), R.uniform(.4, .75))
    for a in (math.radians(27), math.radians(-27), math.radians(153), math.radians(207)): x, y = 3.95*math.cos(a), 3.95*math.sin(a); lathe('upierre', x, y, .07, [(.26, 0), (.34, .5), (.27, .5), (.26, .42), (0, .42)], 14); plant(R.choice(('rose', 'tulipe', 'lavande')), x, y, .45, .75, n=3)
    c = ((.62, .74, .70), (.80, .62, .46), (.62, .56, .76))[v]; sofa2(0, .6, 1.7, 60, 120, .09, c); table2(0, .9, .09, .45, .38); table2(0, -1.7, .09, .55, .72); seat(-.95, -1.7, .09, 90, c); seat(.95, -1.7, .09, 270, c); ball('uled', 0, 0, 2.2, .16); tube('umetal', [(0, 0, 2.3), (0, 0, 2.74)], .012, 4); light('int', 0, 0, 1.9)
def allotment():       # potager : bacs de bois et treille
    for y in (-1.7, 0, 1.7):
        for a, b, c, d in ((-2.4, y-.6, 2.4, y-.52), (-2.4, y+.52, 2.4, y+.6), (-2.4, y-.52, -2.32, y+.52), (2.32, y-.52, 2.4, y+.52)): bb('ubois', a, b, 0, c, d, .45, .01)
        poly('uterre', [(-2.32, y-.52, .38), (2.32, y-.52, .38), (2.32, y+.52, .38), (-2.32, y+.52, .38)]); k = ('feuillage', 'herbe', 'orange')[round(y/1.7)+1]; [plant(k if i % 4 else 'rouge', x, y+t, .34, R.uniform(.35, .6)) for i, (x, t) in enumerate((x, t) for x in np.arange(-2.1, 2.2, .42) for t in (-.25, .25))]
    for x in (-2.3, 2.3): bb('ubois', x-.05, 2.35, 0, x+.05, 2.45, 1.8, .01)
    for z in (.6, 1.2, 1.75): bb('ubois', -2.3, 2.37, z-.03, 2.3, 2.43, z+.03, 0)
    [plant('lierre', x, 2.4, z, .75, (.95, 1.05, .6), n=2) for x in np.arange(-2.2, 2.3, .4) for z in (.1, .9)]
def court():       # terrain de basket
    bb('upierre', -8.3, -4.9, 0, 8.3, 4.9, .09, .02); poly('utissu', [(-8, -4.6, .094), (8, -4.6, .094), (8, 4.6, .094), (-8, 4.6, .094)], tint=(.20, .50, .52)); z = .098
    for s in (-1, 1): poly('utissu', [(s*8 if s < 0 else 4.4, -1.8, .096), (-4.4 if s < 0 else 8, -1.8, .096), (-4.4 if s < 0 else 8, 1.8, .096), (s*8 if s < 0 else 4.4, 1.8, .096)], tint=(.86, .42, .26))
    W_ = lambda a, b, c, d: poly('ublanc', [(a, b, z), (c, b, z), (c, d, z), (a, d, z)]); W_(-7.7, -4.35, 7.7, -4.27); W_(-7.7, 4.27, 7.7, 4.35); W_(-7.7, -4.27, -7.62, 4.27); W_(7.62, -4.27, 7.7, 4.27); W_(-.04, -4.27, .04, 4.27); arc('ublanc', 0, 0, z, box(1.4, 0, 1.48, .004), n=32)
    for s in (-1, 1):
        with at(s*7.9, 0, .09, 0 if s > 0 else 180): tube('ublanc', [(.2, 0, 0), (.2, 0, 2.6), (-.5, 0, 3.2)], .08, 8); bb('uverre', -.55, -.9, 2.85, -.5, .9, 3.95, 0); [bb('ucyan', -.57, a, c, -.48, b, d, 0) for a, b, c, d in ((-.92, .92, 2.83, 2.88), (-.92, .92, 3.92, 3.97), (-.92, -.87, 2.83, 3.97), (.87, .92, 2.83, 3.97))]; arc('uled', -.8, 0, 3.05, box(.21, 0, .25, .03), n=16)
def amphi():       # théâtre de verdure, ouvert vers le ruisseau de lumière
    for i, q in enumerate((4.2, 5.2, 6.2, 7.2)): arc('upierre', 0, 0, 0, box(q, 0, q+1., .4*(i+1), .03), -75, 75, n=20); arc('ubois', 0, 0, .4*(i+1), box(q+.12, 0, q+.55, .04), -73, 73, n=20); arc('ucyan', 0, 0, .4*i+.3, box(q-.02, 0, q, .03), -74, 74, n=20)
    lathe('ubois', -1.2, 0, 0, [(2.7, 0), (2.7, .3), (0, .3)], 32); tube('ublanc', [(-2.8, 3.2*math.cos(a), .1+3.6*math.sin(a)) for a in np.linspace(0, math.pi, 19)], .14, 8); tube('uviolet', [(-2.62, 3.1*math.cos(a), .1+3.45*math.sin(a)) for a in np.linspace(0, math.pi, 19)], .04, 5, False)
    [plant(R.choice(('lavande', 'rose', 'feuillage', 'blanc')), 8.5*math.cos(a), 8.5*math.sin(a), .02, .9) for a in np.arange(-1.3, 1.31, .09)]
def sunshade(v):       # parasol et deux transats
    tube('ublanc', [(0, 0, 0), (0, 0, 2.4)], .035, 6); n = 10; c = CLOTH[v]
    for i in range(n): a, b = 2*math.pi*i/n, 2*math.pi*(i+1)/n; ds('utissu', [(1.6*math.cos(a), 1.6*math.sin(a), 2.1), (1.6*math.cos(b), 1.6*math.sin(b), 2.1), (0, 0, 2.6)], tint=c if i % 2 else (.95, .93, .88))
    for y in (-.85, .85): bb('ubois', -1., y-.32, .22, .5, y+.32, .30, .01); bb('utissu', -.98, y-.3, .30, .48, y+.3, .37, .02, tint=c); ds('utissu', [(.48, y-.3, .34), (1.05, y-.3, .85), (1.05, y+.3, .85), (.48, y+.3, .34)], tint=c); [bb('ubois', x-.04, y-.28, 0, x+.04, y+.28, .22, 0) for x in (-.85, .4)]
def pontoon():      # ponton, du quai vers le large
    bb('ubois', -1.2, 0, -.18, 1.2, 26, .0, 0); bb('ubois', -4.6, 22, -.18, 4.6, 24.4, .0, 0)
    for y in range(2, 27, 6): [lathe('ubois', x, y, -3, [(.13, 0), (.13, 3.7), (0, 3.75)], 8) for x in (-1.25, 1.25)]; ball('uled', 1.25, y, .82, .09); ball('uled', -1.25, y, .82, .09)
def boat(v):       # voilier
    S = [(-3.4, .75, .75), (-2, 1.05, .72), (0, 1.15, .75), (2, .8, .85), (3.9, .04, 1.05)]; sec = lambda x, w, h: [(x, -w, h), (x, -w*.75, .1), (x, 0, -.35), (x, w*.75, .1), (x, w, h)]
    for a, b in zip(S, S[1:]):
        p, q = sec(*a), sec(*b); [poly('ublanc' if i in (1, 2) else 'utissu', [p[i], q[i], q[i+1], p[i+1]][::-1], tint=CLOTH[v] if i in (0, 3) else (1, 1, 1)) for i in range(4)]; poly('ubois', [p[0], q[0], q[4], p[4]])
    poly('ublanc', sec(*S[0])); bb('ublanc', -1.6, -.6, .7, .7, .6, 1.25, .08); tube('ublanc', [(.9, 0, .7), (.9, 0, 9.2)], .06, 6); tube('ublanc', [(.9, 0, 1.75), (-3., 0, 1.7)], .045, 6)
    ds('utissu', [(-2.9, 0, 1.8), (.82, 0, 1.85), (.82, 0, 9.)], tint=(.96, .95, .92)); ds('utissu', [(1., 0, 1.6), (3.7, 0, 1.2), (1., 0, 8.4)], tint=CLOTH[v])
def lighthouse():
    [boulder(6*math.cos(a), 6*math.sin(a), -1.2, R.uniform(2., 3.), 9, 5, tint=(.55, .53, .50)) for a in np.arange(0, 6.2, .7)]; lathe('upierre', 0, 0, -1.4, [(7, 0), (6.4, 1.6), (0, 1.9)], 24, tint=(.8, .78, .74))
    for i in range(6): lathe('ublanc' if i % 2 == 0 else 'utissu', 0, 0, .4+i*2.8, [(2.6-i*.22, 0), (2.38-i*.22, 2.8)], 24, tint=(1, 1, 1) if i % 2 == 0 else CLOTH[0])
    lathe('upierre', 0, 0, 17.2, [(1.3, 0), (2.1, .3), (2.1, .5), (0, .5)], 24); arc('ucyan', 0, 0, 17.35, box(2.1, 0, 2.14, .08), n=24); lathe('uled', 0, 0, 17.7, [(.7, 0), (.7, 1.6), (0, 1.6)], 16); lathe('uverre', 0, 0, 17.7, [(1.25, 0), (1.25, 1.9)], 20); lathe('utissu', 0, 0, 19.6, [(0, 0), (1.6, 0), (.8, .9), (0, 1.5)], 20, tint=CLOTH[0])
def places():      # réservations, avant le remplissage
    RECT.extend([(-54, 102.6, 64, 116), (-54, -107, 64, -102.8), (71.3, -78.9, 88.7, -68.1)]); CIR.extend((*p, 1.3) for p in BROOK[::2]); CIR.append((*BROOK[-1], 3.2)); CIR.extend((*p, w/2) for w, P in PATHS for p in P); G_['court'] = [(80, -73.5, 0)]; OCC.extend((x, y, 2.6) for x in (73, 76.5, 80, 83.5, 87) for y in (-76.5, -73.5, -70.5))
    G_['bande'] = [(x, -108.6, 0) for x in range(-48, 61, 12)]; G_['etal0'] = [(-36, -113, 180), (36, -113, 180)]; G_['terrasse0'] = [(x, -112, x) for x in (-42, -6, 30)]; G_['terrasse2'] = [(x, -112, x) for x in (-24, 12, 48)]; G_['lampadaire'] = [(x, -114.6, 270) for x in range(-48, 61, 18)]+[(x, 102.2, 90) for x in range(-50, 61, 20)]
    G_['banc'] = [(x, s*100.3, 90-s*90) for x in (-46, -28, 24, 44) for s in (1, -1)]; G_['bande'] += [(x, 100.2, 0) for x in (-37, -14, 12, 34, 54)]+[(x, -100.2, 0) for x in (-37, -14, 12, 34)]; OCC.extend((x, y, 2.4) for n in ('banc', 'bande') for x, y, _ in G_[n])
    G_['parasol0'], G_['parasol1'], G_['parasol2'] = ([(x+R.uniform(-.8, .8), R.uniform(109.5, 113.2), 90+R.uniform(-15, 15)) for x in range(-46+v*6, 58, 18)] for v in range(3))
    want('rocher_source', 5.6, [(-79, 90.6, 0)], force=True); want('theatre', 8.8, [(80.5, -18, 0)], force=True)
    for v, L in enumerate(([(73.2, 73, 200), (72.6, -101, 160), (88.4, 27, 250)], [(88.4, 82, 100), (86.8, -92, 100)], [(73, 92, 20), (73.2, 28, 300), (88.6, 68, 60)])): want(f'maison{v}', 4.4, L, gap=.5)
    want('potager', 3.1, [(72.5, 82.5, 0), (88.6, 95.5, 0), (88.6, -102, 0), (70., -90.5, 90), (88.6, 16, 0)], gap=.3)
    for w, P in PATHS:
        k = 0; D_ = 5
        for a, b in zip(P, P[1:]):
            D_ += math.dist(a, b)
            if D_ > 11: s_ = 1 if k % 2 else -1; d = Vector((b[0]-a[0], b[1]-a[1])).normalized(); n = (-d.y*s_, d.x*s_); q = w/2+1.; want(*(('lampadaire', .5) if k % 3 < 2 else ('banc', 1.6)), [(b[0]+n[0]*(q if k % 3 < 2 else q+1.6), b[1]+n[1]*(q if k % 3 < 2 else q+1.6), math.degrees(math.atan2(-n[1], -n[0]))+(0 if k % 3 < 2 else 90))], gap=.4); D_ = 0; k += 1
    for l, (x, y, p, q) in enumerate(LAWN):       # prés, bosquets et rochers au cœur des pelouses
        R.seed(f'pelouse{l}'); west_ = x < 0
        for k, q_, m, g in (('bosquet', 2.6, 0 if p < 12 else 4 if west_ else 2, .4), ('pre', 2.5, 4 if p < 12 else 15 if west_ else 11, .0), ('rocher', 1.6, 1 if p < 12 else 4 if west_ else 2, .4)):
            for _ in range(260):
                if m <= 0: break
                a = R.random()*6.28; t = math.sqrt(R.random())*(lawn_r(l, a)-q_-.6); s = (x+t*math.cos(a), y+t*math.sin(a))
                if t > 0 and field(*s) > q_*.6 and free(*s, q_, g): want(k, q_, [(*s, R.uniform(0, 360))], gap=g); m -= 1
    G_['arbre'] = G_.get('arbre', [])+[(x+1.5*math.cos(a+t), y+1.5*math.sin(a+t), 0) for x, y, a in G_.pop('bosquet', []) for t in (0, 2.1, 4.2)]
SIDES = dict(court=court, rocher_source=crag, theatre=amphi, potager=allotment, pre=meadow, rocher=rocks, **{f'maison{v}': (lambda v=v: house(v)) for v in range(3)}, **{f'parasol{v}': (lambda v=v: sunshade(v)) for v in range(3)})
R.seed('abords'); places()
want('portal', 4.6, [(0, 29, 0), (0, -47, 0)], gap=.5); want('fontaine', 2.8, [(0, 39.5, 0), (0, -36, 0), (0, 98, 0), (0, -98, 0), (78, 12, 0)], force=True)
want('pergola', 3.1, [(0, y, 0) for y in (66, 73, 80, 87)]+[(41, 26, 0), (41, -26, 0), (-34, 26, 0), (-34, -26, 0), (75, -14, 90), (-84, 26, 0), (-84, -26, 0)], gap=.3)
for v in range(3): want(f'etal{v}', 2.4, [(x, -61, 0) for x in (-17+v*6, 4+v*6)]+[(x, -73, 180) for x in (-14+v*6, 7+v*6)], gap=.8)
want('guirlande', 0, [(x, -67, 90) for x in (-14.6, -5, 5, 14.6)], force=True)
for v in range(3): want(f'terrasse{v}', 1.75, [(x, -67+(1.7 if (v+i) % 2 else -1.7), 0) for i, x in enumerate((-18+v*6.4, 3+v*6.4))]+both([(6.2, 34.5+v*4.6, v*40)])+both([(6.2, -31.5-v*4.6, v*70)])+[(70, 18+v*5, 0), (83, 20+v*5, 0), (33, -52+v*4.2, 0)], gap=.8)
want('sculpture', 2.2, [(73, 0, 0), (-60, 46, 0), (-62, -44, 0), (34, 60, 0)])
want('parterre', 4., [(x, y, 90) for x in (35, -33.5) for y in (-39, -13, 13, 39)]+[(x, y, 0) for x, y in ((-71, 45), (-71, -45), (-15, 108), (-15, -108), (-71.5, 25), (-71.5, -25), (-15.5, 66), (16.7, 108), (16.7, -108), (72, 25.5), (72, -24.5), (16, 66.5), (70, 90.5), (70, -89.5), (-70, 90.5), (-70, -89.5))], gap=1.)
want('massif', 0, [(13.2, -28.4, 0), (-13.2, -28.4, 0)], force=True); want('massif', 3.5, [(42, 66, 0), (42, 108, 0), (-42, 108, 0), (37.5, -66, 0), (22, 76, 90), (-22, 76, 90), (-62, -78, 0), (64, 66, 0)])
want('mat', .5, both([(9, 27, 0), (9, 47, 0), (9, -46, 0), (24, 60, 0), (24, -60, 0)])); want('pot', 1., [(66, 6, 0), (66, -6, 0), (80, 0, 0), (-58.5, 4, 0), (-85.5, 0, 0), (-72, 13.5, 0), (-72, -13.5, 0), *[(q, 112, 0) for q in range(-36, 37, 12)], (5, -96, 0), (-5, -96, 0), (5, -79, 0), (-5, -79, 0)])
TREES = [(28, 89), (28, 82), (32, 79), (44, 92), (-30, 86), (-37, 92), (-49, 91), (21, -87), (40, -87), (28, -81), (31, -94), (-31, -90), (-36, -92), (-32, -82), (-46, -84)]; want('arbre', 1.3, [(x, y, 0) for x, y in ((34, -20), (34, 20), (34, 46), (34, -46), (-34, 46), (-34, -46), (22, 58), (-22, 58), (22, -58), (-22, -58), (45, 34), (45, -34), (45, 14), (45, -14), (-52, 14), (-52, -14), (-52, 46), (-52, -46), (78, 74), (-78, 74), (78, -74), (-78, -74), (90, 58), (-90, 58), (90, -58), (-90, -58), (45, -100), (62, -80), (90, 10), (90, -20), (-90, 14), (-90, -14), (12, 80), (-12, 80), (12, 92), (-12, 92))])
for sx in (1, -1):          # rues latérales, entre les bâtiments et le quai ou la rivière
    want('haie', 2.2, [(sx*34.4, y, 90) for y in (-44, -20, 20, 44)], gap=.6); want('ecran', 1.8, [(sx*34.4, y, 90+90*sx) for y in (-32, -8, 8, 32)], gap=.6); want('arbre', 1.3, [(sx*33.6, y, 0) for y in (-38, -14, 14, 38)], gap=.5); want('banc', 2.2, [(sx*34, y, 90) for y in (-26, 26, -49)], gap=.5)
want('bande', 0, [(-42, y, 90) for y in (-3.75, 3.75)]+[(-50, y, 90) for y in (-24, -16, 16, 24)]+[(-42.5, y, 90) for y in (-54, -44, -33, -22, 22, 33, 44, 54)]+[(-37, y, 90) for y in (-6, 6)], force=True); want('bande', 2.6, [(-50.5, y, 90) for y in (-8, 8)]+[(x, y, 0) for x in (-23, 23) for y in (-61, -73)]+[(0, -61, 0), (-9, -79, 0), (15, -79, 0)], gap=.4)
R.seed('quartiers')          # comble les vides restants, un peu de tout, 2,5 m de passage entre deux éléments
FILL = (('haie', 2.2, .30), ('ecran', 1.8, .10), ('banc', 2.2, .14), ('lampadaire', .5, .16), ('arbre', 1.3, .16), ('pot', 1., .03), ('pergola', 3.1, .06))
for _ in range(7000):
    k = R.random(); x, y = R.uniform(-92, 92), R.uniform(-112, 112)
    for n, q, w in FILL:
        k -= w
        if k < 0:
            if -58 < x < 60 and abs(y) < 101 and free(x, y, q, 2.0+(.8 if abs(x) > 60 or abs(y) > 80 else 0)): want(n, q, [(x, y, R.choice((0, 90, 45, 180, 270, 135)))])
            break
MOD = dict(bande=strip, pond=pond, dome=dome, portal=portal, fontaine=fountain, pergola=pergola, guirlande=lanterns, sculpture=sculpture, parterre=parterre, massif=massif, pot=pot3, mat=flagpole, haie=hedge, ecran=screenwall, **SIDES, lampadaire=lamp, banc=lambda: (sofa2(0, 0, 1.3, 200, 340, 0, (.92, .9, .86)), table2(0, 0, 0, .5, .38)))
for v in range(3): MOD[f'etal{v}'] = lambda v=v: stall(v); MOD[f'terrasse{v}'] = lambda v=v: terrace(v)
E_ = lambda v: [b for i, b in enumerate(BAT) if i % 3 == v]; west = (-3.7, -4.3)
G_['pot'] += roofs([(b, [(-4.9, 1.6, 0), (2.6, 7., 0)]) for b in BAT]); G_['terrasse1'] += roofs([(b, [(3., 0, 20)]) for b in BAT]); G_['haie'] += roofs([(b, [(3.4, -7.1, 0), (-3.4, 3.6, 0)]) for b in BAT]); G_['pergola'] += roofs([(b, [(-3.4, -4.4, 0)]) for b in E_(2)])
for n, f in MOD.items():
    if G_.get(n): put(emit('q_'+n, f), G_[n])
put(emit('q_serre', rglass), roofs([(b, [(*west, 180)]) for b in E_(0)])); put(emit('q_solaire', rsolar), roofs([(b, [(*west, 0)]) for b in E_(1)])); put(emit('q_piste', rpad), roofs([(b, [(-3.6, .2, 0)]) for b in E_(1)]))
for v in range(4): L = [p for i, p in enumerate(G_['mat']) if i % 4 == v]; L and put(emit(f'anim_flag{v}', lambda: flag(v)), L)
FAR[0] = True; put(emit('anim_ring1', arbre_ring1), [(0, 0, 0)]); put(emit('anim_ring2', arbre_ring2), [(0, 0, 0)]); put(emit('anim_shuttle', shuttle), [(-46, 0, 0)])
put(emit('anim_birds', birds), [(8, 20, 0, 24), (-30, -40, 120, 30), (40, 60, 40, 27)]); put(emit('anim_patrol', patrol), [(0, 0, 0, 19), (0, 70, 60, 13), (62, -10, 30, 14)]); put(emit('anim_ships', ships), [(0, 0, 0, 62)]); FAR[0] = False
put(emit('coeur', heart), [(0, 0, 0)]); put(emit('gare', station), [(0, 0, 0)])
print('PLACE', {k: len(v) for k, v in G_.items()}, 'écartés', SKIP)
TREES += [(x, y) for x, y, _ in G_['arbre']]
def hill(x, y):
    for a, b, h in ((36, 87, 6.4), (-40, 87, 5.1), (30, -87, 5.6), (-40, -87, 9.1)):
        q = math.hypot(x-a, y-b)
        if q < 14.8: return h*(.5+.5*math.cos(math.pi*q/14.8))*.9-.1
    return lawn_z(x, y) or 0
for v in range(2):
    O, _ = emit(f'arbre{v}', lambda: tree(v)); first = True
    for i, (x, y) in enumerate(TREES):
        if i % 2 != v: continue
        M = Matrix.Translation((x, y, hill(x, y))) @ Matrix.Rotation(i*1.7, 4, 'Z') @ Matrix.Scale(.9+.25*((i*7) % 5)/5, 4)
        for o in O:
            c = o if first else o.copy(); c.matrix_world = M; TOT[0] += len(o.data.polygons)
            if not first: c.name = f'{o.name}.{i}'; bpy.context.collection.objects.link(c)
        first = False
put(emit('bords_place', lawns), [(0, 0, 0)]); FAR[0] = True
put(emit('ponton_loin', pontoon), [(x, 115.9, 0) for x in (74, 86)]+[(x, -115.9, 180) for x in (-30, -12, 6, 24, 42)]); put(emit('phare_loin', lighthouse), [(-74, 131, 0)])
for v, L in enumerate(([(70.6, 131, 90), (-26.8, -128, 95), (9.4, -135, 88), (-60, 165, 20), (45, -128, 92), (120, -40, 70)], [(89.6, 134, 88), (-15.3, -131, 90), (20.6, -126, 86), (15, 172, 200), (-118, 30, 100), (38.6, -133, 90)], [(82.4, 127, 92), (-8.6, -124, 88), (27.3, -133, 91), (-20, -170, 160), (50, 155, 340), (-33.5, -134, 92)])): put(emit(f'anim_boat{v}', lambda: boat(v)), [(*b, -1.35) for b in L])
FAR[0] = False
put(emit('place', lambda: (plaza(), land(), decor())), [(0, 0, 0)])
FAR[0] = True; K.occlusion = None; K_occ = lambda: (lambda p, n: 1); put(emit('loin', far), [(0, 0, 0)])
missing = {o.data.materials[0].name for o in bpy.data.objects if o.type == 'MESH'}-set(TILE); print('CITY manquantes', missing)
print('TOTAL', TOT, 'uniques', sum(len(m.polygons) for m in bpy.data.meshes), 'objets', len(bpy.data.objects))
bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT))
