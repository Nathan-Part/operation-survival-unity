"""Pièces de la map Orion Research, posées sur le kit d'Urban (city_kit.py, non modifié) : murs creux, passerelles vitrées, mobilier, véhicules."""
import bpy, math, random, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import city_kit as K
from city_kit import *
from mathutils.geometry import tessellate_polygon
r = random.Random(7); COL = {}; _bb = K.bb
MINCE = [.07]      # en dessous de cette épaisseur, pas de petit chanfrein (relevé par la carte Orion)
def bb(m, x0, y0, z0, x1, y1, z1, b=.012, **k): e = min(abs(x1-x0), abs(y1-y0), abs(z1-z0)); _bb(m, x0, y0, z0, x1, y1, z1, 0 if e < .07 or (e < MINCE[0] and b <= .021) else b, **k)      # chanfrein invisible sur les pièces fines : économisé
K.bb = bb
GLOW = {'oblue', 'owarm', 'owhite', 'ored', 'oscreen', 'osign', 'ocrystal', 'oglass', 'ocity', 'osea', 'omark', 'oholo'}
_poly = K.poly
ALIAS = dict(concrete='oconc', metal='orail', painted='ogris')     # pièces d'Urban réutilisées avec les matières d'Orion
def poly(m, pts, uv=None, tint=None, swap=False, nor=None):
    m = ALIAS.get(m, m)
    if m in COL: tint = tuple(a*b for a, b in zip(COL[m], tint)) if tint else COL[m]
    _poly(m, pts, uv, tint or (1, 1, 1), swap, nor)
K.poly = poly
class _Tiles(dict):
    def __missing__(s, k): return s[ALIAS[k]]
K.TILE = TILE = _Tiles()
def omat(name, tex=None, tile=2., color=None, rough=.6, metal=0., emit=0., alpha=None, mask=False, d='', bump=1., emtex=False, notint=False):
    if tex and not emtex: K.material(name, tex, tile, rough=rough, metal=metal, mask=mask, d=d, bump=bump); return
    m = bpy.data.materials.new(name); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = next(n for n in N if n.type == 'BSDF_PRINCIPLED'); TILE[name] = tile; m.use_backface_culling = alpha is None
    b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Emission Strength'].default_value = emit
    if tex:
        def img(k): t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{d}/{tex}_{k}.jpg', check_existing=True); return t
        L.new(img('e').outputs[0], b.inputs['Emission Color'])
        if os.path.exists(f'{d}/{tex}_c.jpg'): L.new(img('c').outputs[0], b.inputs['Base Color'])
        else: b.inputs['Base Color'].default_value = (.01, .015, .03, 1)
        return
    if emit or alpha is not None: b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Emission Color'].default_value = (*color, 1); COL[name] = (1, 1, 1)
    else: COL[name] = color; v = N.new('ShaderNodeVertexColor'); v.layer_name = 'Col'; L.new(v.outputs[0], b.inputs['Base Color'])
    if alpha is not None:
        b.inputs['Alpha'].default_value = alpha; m.surface_render_method = 'BLENDED' if hasattr(m, 'surface_render_method') else None
def tess(m, loops, z, up=True, **k):       # polygone quelconque, trous compris
    V = [Vector((*p[:2], z)) for l in loops for p in l]
    for t in tessellate_polygon([[Vector((*p[:2], 0)) for p in l] for l in loops]):
        a, b, c = (V[i] for i in t); n = (b-a).cross(c-a).z
        if abs(n) > 1e-7: poly(m, [a, b, c] if (n > 0) == up else [a, c, b], **k)
def octo(x0, y0, x1, y1, c=2.): return [(x0+c, y0), (x1-c, y0), (x1, y0+c), (x1, y1-c), (x1-c, y1), (x0+c, y1), (x0, y1-c), (x0, y0+c)]   # 0 S, 1 SE, 2 E, 3 NE, 4 N, 5 NO, 6 O, 7 SO
def band(m, P, prof, skip=(), **k):
    R = [offset(P, d) if abs(d) > 1e-6 else [p[:2] for p in P] for d, _ in prof]
    for a in range(len(prof)-1):
        for i in range(len(P)):
            if i not in skip: j = (i+1) % len(P); poly(m, [(*R[a][i], prof[a][1]), (*R[a][j], prof[a][1]), (*R[a+1][j], prof[a+1][1]), (*R[a+1][i], prof[a+1][1])], **k)
def pic(m, x, y, z, w, h, cell, S=(2048, 2048)):    # image de planche, face à -Y, centrée en x, bas en z
    a, b, c, d = cell; u0, u1, v0, v1 = a/S[0], (a+c)/S[0], 1-(b+d)/S[1], 1-b/S[1]; poly(m, [(x-w/2, y, z), (x+w/2, y, z), (x+w/2, y, z+h), (x-w/2, y, z+h)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
SIGN = dict(logo=(0, 0, 768, 768), wide=(0, 1408, 1024, 320), ban=(0, 768, 256, 640), aile=(256, 768, 256, 640), dirs=(512, 1024, 768, 384), secure=(1280, 1024, 768, 384), hazard=(1024, 1602, 1024, 124), warn=(1024, 1408, 512, 192), frieze=(0, 1728, 2048, 320), **{n: (768+(i % 2)*640, i//2*256, 640, 256) for i, n in enumerate(('A-01', 'A-02', 'A-03', 'B-01', 'B-02', 'C-01', 'C-02', 'GATE'))})
def sign(n, x, z, w, y=-.12, frame=True):
    c = SIGN[n]; h = w*c[3]/c[2]
    if frame: bb('odark', x-w/2-.06, y, z-.06, x+w/2+.06, 0, z+h+.06, .02)
    pic('osign', x, y-.006, z, w, h, c)
def screen(k, x, y, z, w, h=None, frame=True):
    h = h or w/2
    if frame: bb('orail', x-w/2-.03, y, z-.03, x+w/2+.03, y+.05, z+h+.03, 0)
    pic('oscreen', x, y-.004, z, w, h, ((k % 4)*512+6, k//4*256+6, 500, 244), (2048, 1024))
def mark(cell, x, y, w, h, a=0, z=.016):
    c, S = cell, 1024.; u0, u1, v0, v1 = c[0]/S, (c[0]+c[2])/S, 1-(c[1]+c[3])/S, 1-c[1]/S
    with at(x, y, z, a): poly('omark', [(-w/2, -h/2, 0), (w/2, -h/2, 0), (w/2, h/2, 0), (-w/2, h/2, 0)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
def line(x0, y0, x1, y1, w=.12, white=False, z=.016):
    q, L = edge((x0, y0), (x1, y1)); v = (1-416/1024, 1-352/1024) if white else (1-160/1024, 1-96/1024); e = .006
    with at(q[0], q[1], z, q[3]): poly('omark', [(0, -w/2, 0), (L, -w/2, 0), (L, w/2, 0), (0, w/2, 0)], [(0, v[0]+e), (L/4, v[0]+e), (L/4, v[1]-e), (0, v[1]-e)])
def hatch(x, y, L, w=.5, a=0, z=.016):
    n = max(1, round(L/(2*w)))
    for i in range(n): q = -L/2+(i+.5)*L/n; mark((0, 514, 512, 252), x+q*math.cos(math.radians(a)), y+q*math.sin(math.radians(a)), L/n, w, a, z)
# ---------- murs creux percés ----------
WAINS = [None]      # habillage des murs intérieurs du bâtiment en cours : (soubassement, lisse, pas des nervures)
def lining(L, h, ops, th, z0):
    mw, ms, step = WAINS[0]; X = sorted({.32, L-.32, *[v for o in ops if o[1] < 1.1 for v in (o[0]-o[2]/2, o[0]+o[2]/2)]})
    for a, b in zip(X, X[1:]):
        if b-a < .08 or any(abs((a+b)/2-o[0]) < o[2]/2 and o[1] < 1.1 for o in ops): continue
        bb(mw, a, th-.01, .02, b, th+.045, 1.0, .012, tint=(1.25, 1.25, 1.3)); bb(ms, a, th-.01, 1.02, b, th+.055, 1.08, 0); bb('orail', a, th-.01, .02, b, th+.065, .16, 0)
    n = max(1, round(L/step))
    for i in range(n+1):
        x = .4+(L-.8)*i/n
        if all(abs(x-o[0]) > o[2]/2+.14 for o in ops): bb('odark', x-.07, th-.01, .02, x+.07, th+.085, h-.3, .012); bb('orail', x-.1, th-.01, h-.62, x+.1, th+.11, h-.5, 0)
    for x, z, w, hh, kind in ops:      # seuil et bandeau lumineux au-dessus des portes
        if z < .1: bb('odark', x-w/2-.12, th-.01, z+hh, x+w/2+.12, th+.12, z+hh+.2, .02); bb('owhite', x-w/2+.15, th+.1, z+hh+.02, x+w/2-.15, th+.125, z+hh+.06, 0); bb('orail', x-w/2, -.02, .018, x+w/2, th+.04, .028, 0)
def wall(L, h, ops=(), mo='opanel', mi='ogris', th=.3, z0=0, x0=0, tint=None, fr='odark', tin=None):
    X = sorted({x0, L, *[v for o in ops for v in (o[0]-o[2]/2, o[0]+o[2]/2)]}); Z = sorted({z0, h, *[v for o in ops for v in (o[1], o[1]+o[3])]})
    for a, b in zip(X, X[1:]):
        for c, d in zip(Z, Z[1:]):
            if b-a < 1e-4 or any(abs((a+b)/2-o[0]) < o[2]/2 and o[1] < (c+d)/2 < o[1]+o[3] for o in ops): continue
            poly(mo, [(a, 0, c), (b, 0, c), (b, 0, d), (a, 0, d)], tint=tint); poly(mi, [(b, th, c), (a, th, c), (a, th, d), (b, th, d)], tint=tin)
    for x, z, w, hh, kind in ops:
        l, q, t, f = x-w/2, x+w/2, z+hh, .09; k = kind.split('*')[0]
        for s, e in ((l, l+f), (q-f, q)): bb(fr, s, -.05, z, e, th+.03, t, .015)
        bb(fr, l, -.05, t-f, q, th+.03, t, .015)
        if z > z0+.01: bb(fr, l, -.05, z, q, th+.03, z+f, .015)
        if 'blue' in kind: bb('oblue', l+.1, -.07, t+.06, q-.1, .01, t+.13, 0)
        if 'warm' in kind: bb('owarm', l+.1, -.07, t+.06, q-.1, .01, t+.13, 0); light('mur', x, -.7, t)
        with at(x, th/2, z): FIT[k](w-2*f, hh-f, kind)
def glassq(w0, w1, h0, h1, y=0): poly('oglass', [(w0, y, h0), (w1, y, h0), (w1, y, h1), (w0, y, h1)])
def fit_glass(w, h, k):
    glassq(-w/2, w/2, 0, h); n = max(1, round(w/1.5)); [cb('orail', -w/2+w*i/n, 0, 0, .06, .1, h, 0) for i in range(1, n)]
    if h > 2.6: bb('orail', -w/2, -.05, 2.35, w/2, .05, 2.43, 0)
def fit_auto(w, h, k):      # porte automatique ouverte : passage libre au centre
    g = min(w, 2.4)/2; t = min(h, 2.6)
    for s in (-1, 1):
        if w/2-g > .15: glassq(*sorted((s*g, s*w/2)), 0, t); cb('orail', s*g, 0, 0, .07, .12, t, 0)
        if w/2-g > 1.7: cb('orail', s*(g+w/2)/2, 0, 0, .06, .1, t, 0)
    if h > t+.2: bb('odark', -w/2, -.1, t, w/2, .1, t+.16, .01); glassq(-w/2, w/2, t+.16, h); bb('oblue', -.7, -.13, t+.05, .7, .13, t+.09, 0); [cb('orail', -w/2+w*i/4, 0, t, .06, .1, h-t, 0) for i in (1, 2, 3)]
def fit_open(w, h, k): pass
def fit_gar(w, h, k):
    bb('ogris', -w/2, -.25, h-.45, w/2, .3, h, .04)
    for s in (-1, 1):
        x = s*(w/2-.09)
        for i in range(int((h-.5)/.4)): cb('oyellow' if i % 2 else 'orail', x, 0, i*.4, .18, .4, .4, 0)
def fit_door(w, h, k):      # double porte blindée : vantail en creux, cadre, hublot, barre de poussée, plinthe d'acier
    for s in (-1, 1):
        bb('odark', s*.01, -.05, 0, s*w/2, .05, h, .02); a, b = sorted((s*.04, s*(w/2-.06))); c = (a+b)/2
        for e in (-1, 1):
            y = lambda u, v: sorted((e*u, e*v)); y0, y1 = y(.045, .062); [bb('ogris', a, y0, z0, b, y1, z1, 0, tint=(.55, .55, .6)) for z0, z1 in ((.3, .94), (1.16, 1.42), (h-.22, h-.08))]; bb('orail', a, y0, .04, b, y1, .24, 0, tint=(5, 5, 5.2)); bb('oyellow', a, y0, 1.0, b, y1, 1.05, 0)
            y0, y1 = y(.045, .066); bb('orail', a, y0, 1.48, b, y1, h-.28, 0); y0, y1 = y(.06, .07); bb('oblack', a+.05, y0, 1.53, b-.05, y1, h-.33, 0); y0, y1 = y(.09, .115); bb('orail', a, y0, 1.075, b, y1, 1.115, 0, tint=(8, 8, 8)); y0, y1 = y(.045, .1); [bb('orail', u-.02, y0, 1.07, u+.02, y1, 1.12, 0) for u in (a+.05, b-.05)]
FIT = dict(glass=fit_glass, auto=fit_auto, open=fit_open, gar=fit_gar, door=fit_door)
def rails(pts, z, h=1.05, closed=False):
    for a, b in zip(pts, pts[1:]+([pts[0]] if closed else [])):
        q, L = edge(a, b)
        if L < .2: continue
        with at(q[0], q[1], z, q[3]):
            n = max(1, round(L/1.8)); [cb('orail', L*i/n, 0, 0, .06, .06, h, 0) for i in range(n+1)]; bb('orail', 0, -.035, h-.06, L, .035, h, 0); [bb('orail', 0, -.018, v, L, .018, v+.035, 0) for v in (h*.36, h*.66)]
def parapet(P, H, gaps={}):
    for i in range(len(P)):
        q, L = edge(P[i], P[(i+1) % len(P)]); g = sorted(gaps.get(i, [])); X = [0]+[v for s in g for v in s]+[L]
        with at(*q):
            for a, b in zip(X[::2], X[1::2]):
                if b-a > .15: bb('oconc', a, -.3, H-.02, b, .16, H+.5, .05); rails([(a+.1, -.07), (b-.1, -.07)], H+.5, .55)
def camera(x, y, z, a=0):       # caméra de surveillance, regarde vers -Y local : platine, bras coudé, corps profilé, casquette, objectif
    with at(x, y, z, a):
        W = dict(tint=(1.05, 1.05, 1.1)); bb('orail', -.07, -.03, -.15, .07, 0, .15, .01, tint=(2, 2, 2)); tube('orail', [(0, -.02, -.06), (0, -.2, -.06), (0, -.3, .0), (0, -.32, .06)], .026, 6, tint=(2, 2, 2)); tube('orubber', [(.04, -.02, .08), (.04, -.09, .12), (.03, -.15, .12)], .012, 4, False)
        S = lambda y, p, q: [(-p, y, .12-q*.7), (-p*.7, y, .12-q), (p*.7, y, .12-q), (p, y, .12-q*.7), (p, y, .12+q), (-p, y, .12+q)]; A, B = S(-.6, .088, .08), S(-.14, .07, .065)
        for i in range(6): j = (i+1) % 6; poly('owhitep', [A[i], A[j], B[j], B[i]][::-1], **W)
        poly('owhitep', A, **W); poly('orail', B[::-1]); bb('orail', -.1, -.7, .2, .1, -.18, .216, 0, tint=(2, 2, 2)); [bb('orail', e*.1-.006, -.7, .15, e*.1+.006, -.3, .205, 0, tint=(2, 2, 2)) for e in (-1, 1)]; bb('oblack', -.066, -.612, .055, .066, -.598, .185, 0); bb('oyellow', -.09, -.36, .1, .09, -.33, .14, 0)
        M = T[-1] @ Matrix.Translation((0, -.6, .12)) @ Matrix.Rotation(math.radians(90), 4, 'X'); T.append(M); lathe('orail', 0, 0, 0, [(.056, 0), (.056, .05), (.044, .05), (.04, .02)], 12, tint=(3, 3, 3)); lathe('oblack', 0, 0, .015, [(.042, 0), (.02, .018), (0, .02)], 10); T.pop(); bb('ored', .045, -.622, .06, .06, -.61, .075, 0)
def dehors(L, H, ops):       # équipement des pans extérieurs libres : panneau en retrait, grille, coffret, chemin de câbles
    X = [.7]+[v for o in sorted(ops) for v in (o[0]-o[2]/2-.25, o[0]+o[2]/2+.25)]+[L-.7]; k = int(L*7) % 3
    for a, b in zip(X[::2], X[1::2]):
        if b-a < 1.1: continue
        c, e = (a+b)/2, min(1.1, (b-a)/2-.12); t = H-1.75; bb('odark', c-e, -.05, .5, c+e, 0, t, .02); [bb('orail', c+f*e-.04, -.075, .4, c+f*e+.04, 0, t+.1, .01) for f in (-1, 1)]
        if k % 3 == 0: bb('ogris', c-.42, -.1, 1.5, c+.42, -.04, 2.2, .015, tint=(1.3, 1.3, 1.35)); [bb('orail', c-.36, -.125, 1.55+i*.09, c+.36, -.095, 1.6+i*.09, 0) for i in range(7)]; bb('oyellow', c-.42, -.055, .62, c+.42, -.052, .7, 0)
        elif k % 3 == 1: bb('ogris', c-.26, -.2, 1.0, c+.26, -.04, 1.8, .02, tint=(1.5, 1.5, 1.55)); bb('owarm', c-.18, -.206, 1.66, c-.08, -.2, 1.7, 0); bb('oyellow', c-.2, -.206, 1.1, c+.2, -.2, 1.22, 0); [tube('orail', [(c-.15+i*.15, -.09, 1.8), (c-.15+i*.15, -.09, t+.35)], .028, 6) for i in range(3)]
        else: bb('oblue', c-.035, -.085, 1.1, c+.035, -.05, min(2.7, t-.2), 0); bb('orail', c-.09, -.07, 1.0, c+.09, -.04, min(2.8, t-.1), .01)
        k += 1
def block(P, H, faces={}, mo='opanel', mi='ogris', floor='oint', gaps={}, par=True, hole=None, fascia=True, roof=True, glow='oblue', tints={}, tin=None, wains=('odark', 'oblue', 2.6)):
    for i in range(len(P)):
        q, L = edge(P[i], P[(i+1) % len(P)])
        with at(*q):
            wall(L, H-.02, faces.get(i, ()), mo, mi, tint=tints.get(i), tin=tin); WAINS[0] = wains
            if wains: lining(L, H-.02, faces.get(i, ()), .3, 0); dedans(L, H, faces.get(i, ()), i, wains[1])
            if wains and (i % 2 == 0): dehors(L, H, faces.get(i, ()))
    I = offset(P, -.15)
    if floor: tess(floor, [I], .02)
    if roof: tess('odark', [I]+([hole] if hole else []), H-.3, False, tint=(.8, .82, .88)); tess('oroof', [offset(P, -.02)]+([hole] if hole else []), H, tint=(.9, .9, .95))
    if fascia:
        band('oconc', P, [(.02, H-1.02), (.42, H-.78), (.42, H-.12), (.3, H)]); band('odark', P, [(.03, H-1.32), (.1, H-1.3), (.1, H-1.0)])
        if glow: band(glow, P, [(.425, H-.52), (.445, H-.52), (.445, H-.46), (.425, H-.46)], skip=(1, 3, 5, 7) if len(P) == 8 else ())
    band('oconc', P, [(.12, 0), (.12, .28), (.02, .36)], skip=range(len(P))) ; 
    if par: parapet(P, H, gaps)
    for i in range(len(P)):      # contreforts d'angle
        a = P[i]
        with at(a[0], a[1], 0, edge(P[i], P[(i+1) % len(P)])[0][3]): bb('oconc', -.28, -.26, 0, .28, .2, H-(1.0 if fascia else .1), .06)
def stairs(H, w=2., land=0., solid=(True, True), run=.3):     # monte vers +x, largeur y 0..w ; bas en x = 0
    n = math.ceil(H/.2); X = n*run
    for i in range(n): z = H*(i+1)/n; bb('oconc', i*run, 0, max(0, z-.5), (i+1)*run+.02, w, z, 0, tint=(.72, .72, .74)); bb('orail', i*run-.01, .05, z-.035, i*run+.03, w-.05, z+.004, 0); [bb('oblue', i*run-.018, a, z-.045, i*run-.004, a+.34, z-.012, 0) for a in (.04, w-.38)]
    if land: bb('oconc', X, 0, H-.3, X+land, w, H, 0); bb('oconc', X+land-.3, 0, 0, X+land, w, H-.3, 0)
    for s, y in ((0, -.22), (1, w)):
        if not solid[s]: continue
        extrude('oconc', [(-.25, 0), (X, 0), (X, H+.95), (X-.35, H+.95), (-.25, .85)], y, y+.22); a, b = (y+.22, y+.25) if s == 0 else (y-.03, y)
        extrude('oblue', [(.1, .42), (X-.1, H+.36), (X-.1, H+.43), (.1, .49)], a, b)
        if land: bb('oconc', X, y, 0, X+land, y+.22, H+.95, .03)
        # face extérieure : couvertine d'acier, panneau en retrait, nervures, bandeau et plinthe
        f = lambda x: .85+(H+.1)*(x+.25)/(X-.1); o = lambda d0, d1: (y-d1, y-d0) if s == 0 else (y+.22+d0, y+.22+d1); XM = X-.35
        extrude('odark', [(-.27, f(-.25)-.12), (XM, f(XM)-.12), (XM, f(XM)+.025), (-.27, f(-.25)+.025)], y-.03, y+.25); bb('odark', XM, y-.03, H+.83, X+.0, y+.25, H+.975, 0); bb('odark', -.27, *(o(0, .03)[:1]), 0, X, o(0, .03)[1], .2, 0)
        V = [.35+(X-.6)*i/4 for i in range(5)]
        for i, (u, v) in enumerate(zip(V, V[1:])):
            u, v = u+.07, v-.07; z0 = .34; zu, zv = f(u)-.62, f(v)-.62
            if zv < z0+.3: continue
            P = [(u, z0), (v, z0), (v, zv), (u, max(zu, z0+.02))]; extrude('ogris', P, *o(0, .025), tint=(.5, .5, .54))
            if i > 0: bb('orail', u+.16, *(o(.02, .04)[:1]), z0+.18, v-.16, o(.02, .04)[1], z0+.24, 0); bb('orail', u+.16, *(o(.02, .04)[:1]), z0+.32, v-.16, o(.02, .04)[1], z0+.38, 0)
        extrude('oblue', [(.3, f(.3)-.44), (XM-.1, f(XM-.1)-.44), (XM-.1, f(XM-.1)-.385), (.3, f(.3)-.385)], *o(0, .02))
    if land: bb('oconc', X+land-.02, -.22, H-.3, X+land+.2, w+.22, H+.95, .03)
    light('bleu', X*.5, w/2, H*.5+1.6)
def bridge(a, b, z, w=2.6, h=2.5, posts=()):
    q, L = edge(a, b)
    with at(q[0], q[1], z, q[3]):
        bb('oconc', 0, -w/2-.25, -.4, L, w/2+.25, -.02, .06); bb('ogris', 0, -w/2, -.03, L, w/2, 0, 0); n = max(2, round(L/2.1))
        for s in (-1, 1):
            y = s*w/2; bb('odark', 0, y-.1, 0, L, y+.1, .22, .02); bb('odark', 0, y-.08, h-.12, L, y+.08, h+.06, .02); bb('oblue', .1, y-s*.13, .1, L-.1, y-s*.1, .15, 0); bb('oblue', .1, y+s*.1, h-.06, L-.1, y+s*.13, h, 0)
            poly('oglass', [(0, y, .22), (L, y, .22), (L, y, h-.12), (0, y, h-.12)]); [cb('orail', L*i/n, y, .2, .09, .12, h-.3, 0) for i in range(n+1)]
            # rive : panneaux d'acier entre joints creux ; dessous : longeron
            e = s*(w/2+.25); [bb('odark', L*i/n+.05, min(e, e+s*.025), -.33, L*(i+1)/n-.05, max(e, e+s*.025), -.1, 0, tint=(.9, .9, .95)) for i in range(n)]; bb('orail', 0, s*w*.3-.07, -.52, L, s*w*.3+.07, -.39, 0, tint=(1.8, 1.8, 1.9))
        poly('oglass', [(0, -w/2, h), (L, -w/2, h), (L, w/2, h), (0, w/2, h)]); [cb('orail', L*i/n, 0, h-.08, .09, w, .12, 0) for i in range(n+1)]; [bb('orail', L*(i+.5)/n-.06, -w/2-.2, -.48, L*(i+.5)/n+.06, w/2+.2, -.39, 0, tint=(1.8, 1.8, 1.9)) for i in range(n)]; bb('oblue', .3, -.03, -.425, L-.3, .03, -.4, 0)
        for p in posts: bb('oconc', p-.4, -w/2+.1, -z, p+.4, w/2-.1, -.38, .08); bb('owarm', p-.42, -.5, -1., p+.42, .5, -.92, 0)
        for i in range(1, 3): light('bleu', L*i/3, 0, 1.8)
# ---------- jardinières, arbres, luminaires ----------
def plants(P, z, n, s=.75, kinds=('ivy', 'grass', 'ivy')):
    C = (sum(p[0] for p in P)/len(P), sum(p[1] for p in P)/len(P)); Tm = T[-1]
    for _ in range(n):
        i = r.randrange(len(P)); a, b = P[i], P[(i+1) % len(P)]; u, v = r.random(), r.random()
        if u+v > 1: u, v = 1-u, 1-v
        x, y = C[0]+(a[0]-C[0])*u+(b[0]-C[0])*v, C[1]+(a[1]-C[1])*u+(b[1]-C[1])*v; m = r.choice(kinds); q = s*r.uniform(.7, 1.25)
        for _ in range(2): card(m, (x, y, z-.06), (r.gauss(0, .35), r.gauss(0, .35), 1), (r.gauss(0, 1), r.gauss(0, 1), 0), q*1.2, q*(.6 if m == 'grass' else .9), (x, y, z-.8), (.95, 1, .72))
def tree(x, y, z, s=1., n=34):
    top = Vector((x, y, z+3.1*s)); P = [(x, y, z-.1), (x+.06*s, y, z+.9*s), (x-.04*s, y+.08*s, z+1.9*s)]; tube('bark', P, [.12*s, .09*s, .07*s], 7); c = Vector(P[-1])
    for i in range(6): a = i*1.05+r.random(); e = c+Vector((math.cos(a)*.95, math.sin(a)*.95, .7+.7*r.random()))*s; tube('bark', [c-Vector((0, 0, .3*s*r.random())), e], [.05*s, .02*s], 4, False)
    for _ in range(n):
        v = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(.15, .8))).normalized(); p = top+Vector((v.x*1.15, v.y*1.15, v.z*.85))*s*r.uniform(.45, .95); card('olive', p-v*.4*s, v+Vector((0, 0, .5)), (r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, .6)), 1.5*s, 1.35*s, top-Vector((0, 0, .5)), (1.25, 1.2, .62))
def planter(P, h=.62, t=0, n=None, glow=True, s=1.):
    Q = offset(P, -.2); band('oconc', P, [(.0, 0), (.0, h-.05), (-.05, h), (-.2, h), (-.2, h-.14)]); tess('soil', [Q], h-.14); A = abs(sum(a[0]*b[1]-b[0]*a[1] for a, b in zip(P, P[1:]+P[:1])))/2; plants(Q, h-.12, n or int(6+A*2.4))
    if glow: band('owarm', P, [(.004, .07), (.03, .07), (.03, .13), (.004, .13)], skip=[i for i in range(len(P)) if i % 2]); c = (sum(p[0] for p in P)/len(P), sum(p[1] for p in P)/len(P)); light('mur', c[0], c[1]-math.dist(P[0], c)-.4, .5)
    for i in range(t): c = (sum(p[0] for p in P)/len(P), sum(p[1] for p in P)/len(P)); tree(c[0]+(i-(t-1)/2)*1.9, c[1]+r.uniform(-.4, .4), h-.1, s*r.uniform(.85, 1.15))
def pot(x, y, z=0, s=.8): planter([(x-.45*s, y-.45*s), (x+.45*s, y-.45*s), (x+.45*s, y+.45*s), (x-.45*s, y+.45*s)], .6, n=5, glow=False) if z == 0 else None
def ipot(x, y, z=.02):
    with at(x, y, z): bb('odark', -.28, -.28, 0, .28, .28, .5, .03); [card('ivy', (0, 0, .45), (r.gauss(0, .45), r.gauss(0, .45), 1), (r.gauss(0, 1), r.gauss(0, 1), 0), .8, .95, (0, 0, 0), (1, 1.05, .8)) for _ in range(7)]
def bollard(x, y, z=0):
    lathe('orail', x, y, z, [(.15, 0), (.15, .12), (.11, .14)], 10); lathe('owarm', x, y, z+.14, [(.1, 0), (.1, .5)], 10); [cb('orail', x+.105*math.cos(a), y+.105*math.sin(a), z+.12, .025, .025, .55, 0) for a in (0, 1.57, 3.14, 4.71)]; lathe('orail', x, y, z+.64, [(.13, 0), (.13, .1), (0, .12)], 10); light('mur', x, y, z+.95)
def banner(x, y, a=0, h=4.2, k='ban'):
    with at(x, y, 0, a):
        for s in (-.62, .62): cb('orail', s, 0, 0, .07, .07, h, 0); cb('orail', s, 0, 0, .3, .5, .08, .02)
        bb('orail', -.66, -.03, h-.1, .66, .03, h-.04, 0); pic('osign', 0, -.012, h-2.85, 1.1, 2.75, SIGN[k])
        with at(0, 0, 0, 180): pic('osign', 0, -.012, h-2.85, 1.1, 2.75, SIGN[k])
def mast(x, y, z, h=6.):      # pylône en treillis : montants, croisillons, trois antennes sectorielles, parabole, coffret
    C = [(x+.24*math.cos(a*2.0944), y+.24*math.sin(a*2.0944)) for a in range(3)]; G = dict(tint=(2.6, 2.6, 2.8)); lathe('orail', x, y, z, [(.42, 0), (.42, .06), (0, .06)], 8)
    [tube('orail', [(*p, z), (*p, z+h)], .032, 5, False, **G) for p in C]; k = int(h/.9)
    for i in range(k):
        z0, z1 = z+.1+i*(h-.2)/k, z+.1+(i+1)*(h-.2)/k
        for j in range(3): p, q = C[j], C[(j+1) % 3]; p, q = (p, q) if i % 2 else (q, p); tube('orail', [(*p, z0), (*q, z1)], .016, 3, False, **G)
    tube('orail', [(x, y, z+h-.5), (x, y, z+h+2)], .03, 5); cb('ored', x, y, z+h+2, .1, .1, .12, 0)
    for a in range(3):
        with at(x, y, z+h-1.5, a*120+30): bb('owhitep', -.11, -.44, 0, .11, -.36, 1.15, 0); bb('orail', -.03, -.37, .25, .03, -.1, .3, 0); bb('orail', -.03, -.37, .85, .03, -.1, .9, 0)
    with at(x, y, z, 40):
        bb('ogris', -.2, -.42, .5, .2, -.2, 1.15, 0, tint=(1.2, 1.2, 1.25)); bb('orail', -.16, -.428, .56, .16, -.42, .6, 0); bb('oblue', .1, -.43, 1.02, .15, -.42, 1.06, 0); M = T[-1] @ Matrix.Translation((0, -.3, h*.5)) @ Matrix.Rotation(math.radians(90), 4, 'X'); T.append(M); lathe('owhitep', 0, 0, 0, [(0, 0), (.16, .02), (.3, .1), (.31, .13), (.26, .1), (.14, .05), (0, .04)], 12); T.pop()
def hvac(x, y, z, a=0, s=1.):      # groupe froid : châssis, montants, batteries à ailettes, ouïes, trappe, deux ventilateurs sous grille
    with at(x, y, z, a):
        G, L_ = dict(tint=(1.05, 1.05, 1.08)), dict(tint=(1.45, 1.45, 1.45)); X, Y, H = 1.1*s, .8*s, 1.3*s
        [bb('orail', -X, e*Y*.75-.06, 0, X, e*Y*.75+.06, .16, 0) for e in (-1, 1)]; bb('ogris', -X+.05*s, -Y+.05*s, .15, X-.05*s, Y-.05*s, H-.06*s, 0, **G); bb('ogris', -X, -Y, H-.09*s, X, Y, H, .03, **L_); bb('ogris', -X, -Y, .15, X, Y, .24, 0, **L_)
        [cb('ogris', i*(X-.045*s), j*(Y-.045*s), .2, .09*s, .09*s, H-.27, 0, **L_) for i in (-1, 1) for j in (-1, 1)]; bb('ogris', -.045*s, -Y, .2, .045*s, Y, H-.05, 0, **L_)
        z0, z1 = .28, H-.13*s
        for q in (0, 180):
            with at(0, 0, 0, q):
                y0 = -Y+.05*s; bb('orubber', -X+.1*s, y0-.006, z0, -.06*s, y0, z1, 0); m = 7
                for k in range(m): v = z0+.02+k*(z1-z0-.03)/m; poly('ogris', [(-X+.1*s, y0-.045*s, v), (-.06*s, y0-.045*s, v), (-.06*s, y0-.008, v+.1*s), (-X+.1*s, y0-.008, v+.1*s)], tint=(1.2, 1.2, 1.24))
                bb('ogris', .1*s, y0-.025*s, z0+.03, X-.15*s, y0, z1-.03, 0, **L_); bb('orail', .16*s, y0-.05*s, z0+.3*s, .19*s, y0-.02*s, z0+.55*s, 0); bb('oyellow', .6*s, y0-.03*s, z1-.25*s, .82*s, y0-.02*s, z1-.1*s, 0); bb('orail', .3*s, y0-.03*s, z0+.1*s, .85*s, y0-.02*s, z0+.13*s, 0)
            with at(0, 0, 0, q+90): bb('orubber', -Y+.1*s, -X+.044*s, z0, Y-.1*s, -X+.05*s, z1, 0); [bb('ogris', u*s-.012, -X+.012*s, z0, u*s+.012, -X+.05*s, z1, 0, **G) for u in (-.5, -.25, 0, .25, .5)]
        for i in (-.52, .52):
            lathe('orail', i*s, 0, H, [(.46*s, 0), (.46*s, .09*s), (.41*s, .012)], 12, tint=(2, 2, 2)); tess('orubber', [[(i*s+.42*s*math.cos(k*.5236), .42*s*math.sin(k*.5236)) for k in range(12)]], H+.01)
            with at(i*s, 0, H+.03*s):
                for k in range(5): c, d = math.cos(k*1.2566), math.sin(k*1.2566); f = lambda u, v, w: ((u*c-v*d)*s, (u*d+v*c)*s, w*s); poly('orail', [f(.08, -.05, 0), f(.38, -.11, 0), f(.38, .09, .035), f(.08, .05, .025)], tint=(5, 5, 5.2))
                [bb('orail', *((-.44*s, -.008, .058*s, .44*s, .008, .07*s) if k else (-.008, -.44*s, .058*s, .008, .44*s, .07*s)), 0, tint=(3, 3, 3)) for k in (0, 1)]
        tube('orail', [(X-.02, .3*s, .45*s), (X+.0, .3*s, .45*s), (X+.0, .3*s, .02)], .03, 5, tint=(4, 2.6, 1.6))
def duct(x0, y0, x1, y1, z):      # gaine de toit : tronçons à brides boulonnées, pieds, trappe de visite, bouches grillagées
    q, L = edge((x0, y0), (x1, y1)); n = max(1, int(L/1.8)); g = L/n; W = dict(tint=(1.5, 1.5, 1.52))
    with at(q[0], q[1], z, q[3]):
        for i in range(n):
            bb('ogris', i*g, -.28, .27, (i+1)*g, .28, .78, .03, tint=(1.15+.12*(i % 2),)*3); [bb('ogris', i*g+.12+k*(g-.24)/3-.012, -.292, .3, i*g+.12+k*(g-.24)/3+.012, .292, .792, 0, **W) for k in (1, 2)]
            if i % 2 == 0: bb('orail', (i+.5)*g-.22, -.31, .4, (i+.5)*g+.22, -.27, .66, 0, tint=(3, 3, 3)); bb('oyellow', (i+.5)*g-.03, -.33, .5, (i+.5)*g+.03, -.3, .56, 0)
        for i in range(n+1):
            u = i*g; bb('orail', u-.03, -.33, .22, u+.03, .33, .83, 0, tint=(3.2, 3.2, 3.4)); [cb('orail', u, e*.26, 0, .06, .06, .24, 0) for e in (-1, 1)]; bb('orail', u-.12, -.33, 0, u+.12, .33, .03, 0)
        for e in (0, 1):
            u = L if e else 0; s = 1 if e else -1; bb('orubber', *sorted((u, u+s*.034))[:1], -.25, .3, sorted((u, u+s*.034))[1], .25, .75, 0); [bb('ogris', min(u+s*.03, u+s*.05), -.25, .33+k*.1, max(u+s*.03, u+s*.05), .25, .37+k*.1, 0, **W) for k in range(4)]
# ---------- caisses et mobilier ----------
def ocrate(x, y, z, a=0, sx=1.2, sy=.9, sz=.9):
    with at(x, y, z, a):
        X, Y, b = sx/2, sy/2, .05; U = [(0, 0), (1, 0), (1, 1), (0, 1)]
        for q, h in (((0, -Y, 0, 0), X), ((X, 0, 0, 90), Y), ((0, Y, 0, 180), X), ((-X, 0, 0, -90), Y)):
            with at(*q): poly('ocrate', [(-h+b, 0, .06), (h-b, 0, .06), (h-b, 0, sz-b), (-h+b, 0, sz-b)], U); poly('orail', [(-h+b, 0, sz-b), (h-b, 0, sz-b), (h-2*b, b, sz), (-h+2*b, b, sz)])
            with at(*q): poly('oyellow', [(h-b, 0, .06), (h, b, .06), (h, b, sz-b), (h-b, 0, sz-b)], tint=(.35, .35, .4))
        poly('ocrate', [(-X+b, -Y+b, sz), (X-b, -Y+b, sz), (X-b, Y-b, sz), (-X+b, Y-b, sz)], [(.12, .28), (.88, .28), (.88, .46), (.12, .46)])
        bb('orail', -X-.012, -Y-.012, sz*.72, X+.012, Y+.012, sz*.755, 0); [bb('orail', e*X*.7-.09, -Y+.04, -.0, e*X*.7+.09, Y-.04, .065, 0) for e in (-1, 1)]
        for e in (-1, 1):
            for f in (-1, 1): bb('oyellow', e*X-.09*e, f*Y-.09*f, sz-.13, e*(X+.014), f*(Y+.014), sz+.008, 0)
            bb('orail', e*sx*.14-.05, -Y-.03, sz*.66, e*sx*.14+.05, -Y, sz*.82, .008)
        for s in (-.3, .3): bb('orail', s*sx-.05, -Y-.015, .05, s*sx+.05, Y+.015, sz+.015, 0)
def stack(x, y, a=0, nx=2, ny=1, nz=2, z=0, s=1.):
    with at(x, y, z, a):
        bb('orail', -nx*.62*s, -ny*.48*s, 0, nx*.62*s, ny*.48*s, .1, 0)
        for k in range(nz):
            for i in range(nx):
                for j in range(ny):
                    if k and r.random() < .12: continue
                    ocrate((i-(nx-1)/2)*1.24*s, (j-(ny-1)/2)*.95*s, .1+k*.9*s, r.uniform(-2, 2), 1.2*s, .9*s, .9*s)
def chair(x, y, a=0, z=.02):
    with at(x, y, z, a):
        for i in range(5): t = i*1.2566+.3; tube('orail', [(0, 0, .1), (.29*math.cos(t), .29*math.sin(t), .06)], [.03, .02], 5); lathe('orubber', .29*math.cos(t), .29*math.sin(t), 0, [(.02, 0), (.032, .03), (.02, .06)], 6)
        tube('orail', [(0, 0, .08), (0, 0, .42)], .028, 7); bb('ofabric', -.25, -.25, .42, .25, .23, .5, .035)
        q = [(.21, .47), (.255, .62), (.265, .82), (.3, 1.08)]
        for (y0, z0), (y1, z1) in zip(q, q[1:]): poly('orubber', [(-.22, y0, z0), (.22, y0, z0), (.22, y1, z1), (-.22, y1, z1)]); poly('orubber', [(.22, y0+.045, z0), (-.22, y0+.045, z0), (-.22, y1+.045, z1), (.22, y1+.045, z1)])
        [tube('orail', [(e*.22, y0+.022, z0) for y0, z0 in q], .024, 5) for e in (-1, 1)]; tube('orail', [(-.22, .322, 1.08), (.22, .322, 1.08)], .024, 5)
        tube('orail', [(0, .1, .43), (0, .3, .46), (0, .3, .75)], .025, 5); [(tube('orail', [(e*.25, .02, .45), (e*.3, .02, .52), (e*.3, .02, .67)], .015, 5), bb('orubber', e*.3-.035, -.16, .67, e*.3+.035, .12, .705, .012)) for e in (-1, 1)]
def monitor(x, y, z, k, w=.62, a=0):
    with at(x, y, z, a): bb('orail', -.13, -.02, 0, .13, .16, .015, .005); bb('orail', -.03, .07, .01, .03, .1, .3, 0); h = w*.56; bb('orubber', -w/2-.018, 0, .125, w/2+.018, .035, .155+h, .008); bb('orail', -w*.3, .03, .2, w*.3, .065, .1+h, .015); screen(k, 0, -.001, .142, w, h, False)
def keyboard(x, y, z, a=0):
    with at(x, y, z, a): bb('orubber', -.22, -.07, 0, .22, .07, .022, .006); [bb('orail', -.2, -.055+i*.03, .022, .2, -.035+i*.03, .029, 0) for i in range(4)]; bb('orubber', .29, -.05, 0, .35, .05, .03, .012)
def desk(x, y, a=0, w=1.8, k=None, z=.02, seat=True):     # assis côté -Y
    with at(x, y, z, a):
        bb('owhitep', -w/2, -.4, .72, w/2, .4, .76, .012); bb('orail', -w/2+.02, -.38, .69, w/2-.02, .38, .72, 0); [bb('odark', e*(w/2-.05)-.025, -.36, 0, e*(w/2-.05)+.025, .36, .7, .008) for e in (-1, 1)]; bb('odark', -w/2+.05, .3, .15, w/2-.05, .33, .7, 0)
        bb('ogris', w/2-.52, -.34, .04, w/2-.1, .26, .6, .015, tint=(1.5, 1.5, 1.6)); [bb('orail', w/2-.42, -.352, .14+i*.18, w/2-.2, -.338, .165+i*.18, 0) for i in range(3)]
        n = 2 if w > 1.5 else 1
        for i in range(n): monitor((i-(n-1)/2)*.7, .14, .76, r.randrange(16) if k is None else k+i, .62, (i-(n-1)/2)*-14)
        keyboard(-.05, -.16, .76); lathe('owhitep', -w/2+.2, -.1, .76, [(.035, 0), (.04, .09), (.034, .09), (.03, .02)], 9); bb('owhitep', w/2-.42, -.25, .76, w/2-.2, .05, .775+r.random()*.03, 0, tint=(1.4, 1.4, 1.35))
        if seat: chair(r.uniform(-.15, .15), -.72, 180+r.uniform(-25, 25), 0)
def microscope(x, y, z, a=0):
    with at(x, y, z, a):
        W = dict(tint=(1.5, 1.5, 1.5)); bb('owhitep', -.1, -.14, 0, .1, .14, .045, .015, **W); extrude('owhitep', [(-.03, .04), (.03, .04), (.03, .34), (-.03, .34)], .06, .13, **W); bb('orail', -.09, -.12, .13, .09, .07, .155, .005); bb('owhitep', -.05, -.1, .31, .05, .13, .4, .02, **W); lathe('orail', 0, -.05, .21, [(.012, 0), (.022, .03), (.03, .1)], 8)
        for e in (-1, 1): tube('orail', [(e*.03, .0, .38), (e*.035, .13, .47)], .02, 7); lathe('orubber', e*.075, .09, .17, [(0, -.03), (.03, -.03), (.03, .03), (0, .03)], 8)
def tubes(x, y, z, a=0, m='oblue'):
    with at(x, y, z, a): bb('orail', -.17, -.035, .02, .17, .035, .035, 0); bb('orail', -.17, -.035, .09, .17, .035, .1, 0); [bb('orail', e*.17-.006, -.035, 0, e*.17+.006, .035, .1, 0) for e in (-1, 1)]; [(lathe('oglass', -.135+i*.054, 0, .03, [(.014, 0), (.017, .16)], 6), lathe(m, -.135+i*.054, 0, .032, [(.012, 0), (.013, .05+.03*(i % 3)), (0, .05+.03*(i % 3))], 6)) for i in range(6)]
def flask(x, y, z, m='oblue', s=1.): lathe('oglass', x, y, z, [(.06*s, 0), (.062*s, .02), (.022*s, .13*s), (.022*s, .19*s), (.028*s, .2*s)], 9); lathe(m, x, y, z+.004, [(.054*s, 0), (.054*s, .02), (.036*s, .075*s), (0, .075*s)], 9)
def bench_lab(x, y, a=0, w=2.4, z=.02):
    with at(x, y, z, a):
        bb('owhitep', -w/2, -.42, .86, w/2, .4, .91, .02, tint=(1.35, 1.35, 1.35)); bb('owhitep', -w/2, .36, .91, w/2, .4, 1.0, .01, tint=(1.35, 1.35, 1.35)); bb('orail', -w/2+.06, -.3, 0, w/2-.06, .34, .1, 0); n = max(2, round(w/.62)); g = w/2/n*2
        for i in range(n):
            u = -w/2+i*g
            if i == n//2: bb('odark', u, .28, .1, u+g, .34, .86, 0); continue
            bb('ogris', u+.01, -.36, .1, u+g-.01, .34, .86, .01, tint=(1.75, 1.8, 1.9)); K_ = (.12, .4, .64) if i % 2 == 0 else (.12, .64)
            for j, zz in enumerate(K_): t = (*K_, .86)[j+1]; bb('ogris', u+.03, -.375, zz, u+g-.03, -.355, t-.02, .006, tint=(1.95, 2., 2.1)); bb('owhitep', u+g/2-.1, -.4, t-.09, u+g/2+.1, -.38, t-.075, 0, tint=(1.5, 1.5, 1.5))
        monitor(-w/2+.45, .16, .91, r.choice((2, 4, 12)), .58, 8); keyboard(-w/2+.45, -.16, .91); microscope(w/2-.42, .02, .91, r.uniform(-20, 20)); tubes(-w/2+1.05, .16, .91, 4, r.choice(('oblue', 'owarm'))); tubes(w/2-.95, .2, .91, -6, r.choice(('oblue', 'ored'))); flask(w/2-.85, -.05, .91, 'oblue'); flask(w/2-.7, -.12, .91, 'owarm', .8); flask(-w/2+1.2, -.08, .91, 'oholo', 1.15)
def tank(x, y, z=.02, h=1.5, m='oholo'):       # cuve à échantillon éclairée
    lathe('orail', x, y, z, [(.5, 0), (.5, .12), (.44, .2), (.44, .62), (.48, .68)], 18, tint=(4, 4, 4.2)); lathe('oblue', x, y, z+.6, [(.445, 0), (.45, .02), (.45, .05), (.445, .06)], 18); lathe('ocrystal', x, y, z+.68, [(.38, 0), (.38, h-.7)], 16); lathe('oglass', x, y, z+.68, [(.43, 0), (.43, h-.7)], 18); lathe('orail', x, y, z+h-.03, [(.43, 0), (.49, .05), (.49, .2), (.3, .34), (.12, .38), (.12, .48), (0, .48)], 18, tint=(4, 4, 4.2))
    dna(x, y, z+.72, h-.85, .13, m)
def rack(x, y, a=0, w=2.7, levels=3, step=1.35, d=1., z=.02, fill=.85):
    with at(x, y, z, a):
        for i in (-1, 1):
            for j in (-1, 1): cb('oyellow', i*w/2, j*d/2, 0, .09, .09, levels*step+.5, 0)
            tube('oyellow', [(i*w/2, -d/2, .3), (i*w/2, d/2, step), (i*w/2, -d/2, step*2)], .025, 4)
        for k in range(levels):
            zz = .12+k*step
            for j in (-1, 1): bb('oyellow', -w/2, j*d/2-.04, zz-.12, w/2, j*d/2+.04, zz, 0)
            bb('orail', -w/2, -d/2, zz-.03, w/2, d/2, zz, 0)
            for i in (-.5, .5):
                if r.random() < fill: ocrate(i*w*.48, 0, zz, r.uniform(-3, 3), w*.42, d*.88, r.choice((.7, .9)))
def server(x, y, a=0, z=.02):      # baie : châssis, neuf tiroirs en retrait, voyants, poignées, grilles latérales
    with at(x, y, z, a):
        bb('odark', -.4, -.4, 0, .4, .45, 2.1, .02); [bb('odark', e*.37-.03, -.455, .02, e*.37+.03, -.39, 2.09, 0) for e in (-1, 1)]; bb('odark', -.35, -.455, 1.98, .35, -.39, 2.09, 0); bb('odark', -.35, -.455, .02, .35, -.39, .12, 0); bb('oblue', -.3, -.462, 2.03, .3, -.452, 2.045, 0)
        for i in range(9):
            v, q = .15+i*.203, r.uniform(-.1, .25); bb('ogris', -.33, -.432, v, .33, -.39, v+.18, 0, tint=(.34, .34, .38) if i % 3 else (.6, .6, .65)); bb('oblue' if (i*7+int(x*10)) % 3 else 'owarm', -.28, -.44, v+.12, q-.02, -.43, v+.14, 0); bb('orail', .24, -.452, v+.03, .275, -.43, v+.15, 0, tint=(6, 6, 6.4))
def sofa(x, y, a=0, w=2., z=.02):      # canapé : cadre d'acier sur pieds, assises et dossiers séparés, accoudoirs galbés
    with at(x, y, z, a):
        F, C = dict(tint=(.7, .7, .75)), dict(tint=(1.25, 1.25, 1.35)); [cb('orail', i*(w/2-.1), j*.3, 0, .05, .05, .12, 0, tint=(6, 6, 6)) for i in (-1, 1) for j in (-1, 1)]; bb('orail', -w/2+.02, -.38, .1, w/2-.02, .42, .14, 0, tint=(3, 3, 3)); bb('ofabric', -w/2, -.39, .14, w/2, .43, .28, .03, **F); n = max(2, round((w-.36)/.75)); g = (w-.38)/n
        for i in range(n):
            u = -w/2+.19+i*g; bb('ofabric', u+.006, -.41, .285, u+g-.006, .24, .44, .045, **C)
            with at(u, 0, 0, 90): extrude('ofabric', [(.2, .44), (.42, .42), (.46, .8), (.42, .86), (.34, .86), (.29, .81)], -g+.006, -.006, **C); extrude('ofabric', [(.262, .56), (.279, .56), (.299, .7), (.28, .7)], -g+.1, -.1, **F)
        for s in (-1, 1): a0, b0 = sorted((s*(w/2-.18), s*w/2)); extrude('ofabric', [(a0, .27), (b0, .27), (b0, .57), (b0-.05, .63), (a0+.05, .63), (a0, .57)], -.4, .43, **F); bb('orail', a0+.05, -.408, .3, b0-.05, -.395, .54, 0, tint=(2, 2, 2))
def table_basse(x, y, a=0, z=.02):      # table basse : plateau à angles coupés, dalle de verre noir sertie, piètement en U et tablette
    with at(x, y, z, a):
        P = octo(-.6, -.4, .6, .4, .07); band('owhitep', P, [(-.02, .315), (0, .325), (0, .355), (-.015, .37)]); tess('owhitep', [offset(P, -.015)], .37); tess('owhitep', [offset(P, -.02)], .315, False); bb('oblack', -.36, -.24, .36, .36, .24, .376, 0); bb('oblue', -.36, -.25, .36, .36, -.24, .374, 0)
        for e in (-1, 1): bb('orail', e*.46-.025, -.32, 0, e*.46+.025, .32, .03, 0, tint=(3, 3, 3)); [bb('orail', e*.46-.025, f*.3-.02, .03, e*.46+.025, f*.3+.02, .32, 0, tint=(3, 3, 3)) for f in (-1, 1)]
        bb('odark', -.44, -.28, .1, .44, .28, .13, 0); bb('owhitep', -.3, -.18, .13, -.05, .16, .15, 0, tint=(.7, .75, .9)); bb('olaq', -.28, -.14, .15, -.04, .18, .165, 0, tint=(.10, .16, .30)); lathe('owhitep', .46, .2, .37, [(.035, 0), (.04, .09), (.034, .09), (.03, .02), (0, .02)], 8)
def counter(x, y, a=0, w=3.6, z=.02):      # comptoir d'accueil : façade à panneaux en relief, enseigne en retrait, plinthe, plateau à nez d'acier
    with at(x, y, z, a):
        bb('odark', -w/2, -.31, .1, w/2, .05, 1.08, .02); bb('orubber', -w/2+.05, -.27, 0, w/2-.05, .02, .1, 0); bb('owhitep', -w/2-.05, -.42, 1.1, w/2+.05, .1, 1.14, .012); bb('orail', -w/2-.02, -.4, 1.07, w/2+.02, .08, 1.1, 0, tint=(4, 4, 4.2)); bb('oblue', -w/2+.1, -.365, .13, w/2-.1, -.31, .16, 0); n = max(1, round((w/2-1.)/.45)); g = (w/2-1.02)/n
        for s in (-1, 1): [bb('ogris', *((lambda p, q: (min(p, q), -.35, .2, max(p, q), -.31, 1.03))(s*(1.02+i*g+.015), s*(1.02+(i+1)*g-.015))), 0, tint=(.8, .8, .86)) for i in range(n)]
        bb('odark', -.97, -.355, .3, .97, -.31, .98, 0); bb('oblue', -.9, -.36, .335, .9, -.354, .35, 0); pic('osign', 0, -.362, .4, 1.7, .53, SIGN['wide']); bb('owhitep', -w/2, .05, .74, w/2, .6, .79, .01); [bb('odark', e*(w/2-.04)-.04, .05, 0, e*(w/2-.04)+.04, .56, .74, 0) for e in (-1, 1)]; [monitor(u, .4, .79, 7 if u < 0 else 13, .55, 180) for u in (-w/4, w/4)]
def lockers(x, y, a=0, n=4, z=.02):      # casiers : portes en creux à deux compartiments, ouïes, serrure à voyant, porte-étiquette
    with at(x, y, z, a):
        bb('orail', 0, -.2, 0, n*.5-.02, .24, .07, 0); bb('ogris', 0, -.22, .07, n*.5-.02, .25, 2., 0, tint=(.75, .78, .86)); bb('ogris', -.01, -.262, 1.97, n*.5-.01, .25, 2.02, 0, tint=(1.1, 1.15, 1.3))
        for i in range(n):
            u = i*.5
            for z0, z1 in ((.1, 1.0), (1.04, 1.94)):
                bb('ogris', u+.015, -.25, z0, u+.465, -.22, z1, 0, tint=(1.25, 1.32, 1.5)); bb('ogris', u+.06, -.256, z0+.07, u+.34, -.25, z1-.26, 0, tint=(1.0, 1.05, 1.2)); [bb('orail', u+.1, -.257, z1-.2+k*.045, u+.3, -.25, z1-.18+k*.045, 0) for k in range(3)]; bb('orail', u+.375, -.27, z0+.36, u+.435, -.25, z0+.54, 0); bb('oblue' if (i+int(z0)) % 3 else 'ored', u+.395, -.274, z0+.49, u+.415, -.27, z0+.51, 0)
def dna(x, y, z, h=2.6, R=.36, m='oholo'):
    n = 26; A = [[(x+R*math.cos(t*.42+p), y+R*math.sin(t*.42+p), z+h*t/n) for t in range(n+1)] for p in (0, math.pi)]
    for p in A: tube(m, p, .035, 5)
    for a, b in list(zip(*A))[::2]: tube(m, [a, b], .016, 4, False)
def lampbar(x, y, z, L=2.4, a=0, m='owhite', kind=None):
    with at(x, y, z, a): bb('orail', -L/2-.1, -.17, .04, L/2+.1, .17, .1, .02); [bb('orail', L*i/5-L/2-.008, -.1, -.035, L*i/5-L/2+.008, .1, 0, 0) for i in range(6)]; bb('orail', -L/2-.05, -.12, 0, L/2+.05, .12, .08, 0); bb(m, -L/2, -.1, -.02, L/2, .1, 0, 0)
    if kind: light(kind, x, y, z-.5)
_barrier = barrier
def barrier(x, y, r_, L=2.6, paint=None, z=0):      # glissière de béton : anneaux de levage, joint d'about, bandes et réflecteurs
    _barrier(x, y, r_, L, paint, z)
    with at(x, y, z, r_):
        [tube('orail', [(0, u-.07, .885), (0, u-.05, .95), (0, u+.05, .95), (0, u+.07, .885)], .014, 4, False, tint=(3, 3, 3)) for u in (-L*.3, L*.3)]
        for e in (-1, 1):
            [poly('oyellow' if i % 2 else 'orubber', (lambda q: q if e > 0 else q[::-1])([(e*.133, u, .56), (e*.133, u+.16, .56), (e*.112, u+.16, .76), (e*.112, u, .76)])) for i in range(6) for u in (-.48+i*.16,)]
            bb('orail', -.09, e*L/2-.012, .3, .09, e*L/2+.012, .62, 0); [bb('owarm', e*.31-.008, u-.05, .07, e*.31+.008, u+.05, .11, 0) for u in (-L*.36, L*.36)]; [bb('orubber', e*.25-.08, u-.12, -.0, e*.25+.075, u+.12, .035, 0) for u in (-L*.25, L*.25)]
def ibc(x, y, a=0, z=0):      # cuve sur palette : cage de tubes galvanisés, bidon translucide, bonde, vanne, plaque
    with at(x, y, z, a):
        G = dict(tint=(7, 7, 7.4)); [bb('orail', -.55, u-.05, 0, .55, u+.05, .1, 0) for u in (-.44, 0, .44)]; bb('orail', -.55, -.5, .1, .55, .5, .14, 0, tint=(2.4, 2.4, 2.5)); bb('owhitep', -.485, -.435, .15, .485, .435, .98, .09, tint=(.82, .92, 1.))
        [bb('orail', -.545, e*.48-.012, v, .545, e*.48+.012, v+.024, 0, **G) for e in (-1, 1) for v in (.2, .46, .72, .98)]; [bb('orail', e*.53-.012, -.49, v, e*.53+.012, .49, v+.024, 0, **G) for e in (-1, 1) for v in (.2, .46, .72, .98)]
        [cb('orail', u, e*.465, .14, .024, .024, .87, 0, **G) for e in (-1, 1) for u in (-.52, -.31, -.1, .1, .31, .52)]; [cb('orail', e*.515, u, .14, .024, .024, .87, 0, **G) for e in (-1, 1) for u in (-.24, 0, .24)]
        lathe('orubber', 0, 0, .975, [(.13, 0), (.13, .05), (.1, .065), (0, .065)], 12); [bb('orail', u-.02, -.48, .985, u+.02, .48, 1.005, 0, **G) for u in (-.27, .27)]
        tube('orubber', [(-.18, -.42, .22), (-.18, -.495, .22)], .05, 8); bb('oyellow', -.25, -.498, .27, -.11, -.48, .295, 0); bb('odark', .0, -.497, .5, .42, -.476, .78, 0); pic('osign', .21, -.499, .52, .25, .25, SIGN['logo'])
def odrum(x, y, z=0, tint=(.10, .16, .30)):      # fût : joncs, bande blanche, étiquette, couvercle serti à deux bondes
    D = tuple(.62*c for c in tint); lathe('olaq', x, y, z, [(.27, .015), (.29, 0), (.3, .012), (.288, .03), (.286, .28), (.3, .295), (.3, .31), (.286, .325), (.286, .56), (.3, .575), (.3, .59), (.286, .605), (.286, .85), (.3, .862), (.3, .876), (.28, .882), (.27, .855), (0, .855)], 16, tint=D); lathe('olaq', x, y, z+.64, [(.288, 0), (.288, .13)], 16, tint=(.75, .30, .03))
    t = math.atan2(-y, -x)      # étiquette tournée vers le centre de la carte
    for q in (0, 2.6):
        for u0, u1, v0, v1, R, c in ((-.42, .42, .35, .54, .289, (.62, .64, .68)), (-.36, .1, .49, .52, .291, (.03, .03, .04)), (-.36, .3, .44, .465, .291, (.03, .03, .04)), (-.36, .2, .39, .415, .291, (.03, .03, .04)), (.16, .36, .475, .53, .291, (.75, .30, .03))):
            m = 3 if u1-u0 > .5 else 1; A = [t+q+u0+(u1-u0)*i/m for i in range(m+1)]; [poly('olaq', [(x+R*math.cos(a), y+R*math.sin(a), z+v0), (x+R*math.cos(b), y+R*math.sin(b), z+v0), (x+R*math.cos(b), y+R*math.sin(b), z+v1), (x+R*math.cos(a), y+R*math.sin(a), z+v1)], tint=c) for a, b in zip(A, A[1:])]
    for q, R in ((t, .045), (t+2.8, .03)): lathe('orail', x+.18*math.cos(q), y+.18*math.sin(q), z+.855, [(R, 0), (R, .018), (0, .018)], 8, tint=(6, 6, 6))
# ---------- véhicules ----------
def wheel(x, y, z, R=.46, w=.32, s=1, lugs=True):
    M = T[-1] @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(90)*s, 4, 'X'); T.append(M); lathe('orubber', 0, 0, -w/2, [(R*.62, .03), (R*.7, 0), (R*.9, .01), (R*.97, .05), (R*.97, w-.05), (R*.9, w-.01), (R*.7, w), (R*.62, w-.03)], 24)
    if lugs:
        for i in range(20):
            for e in (-1, 1):
                with at(0, 0, 0, i*18+(9 if e > 0 else 0)): bb('orubber', R*.93, -.045, e*w*.26-w*.2, R*1.02, .045, e*w*.26+w*.2, 0)
    lathe('orail', 0, 0, -w/2, [(R*.64, w-.02), (R*.6, w-.01), (R*.56, w-.08), (R*.5, w-.13), (0, w-.14)], 20, tint=(1.6, 1.6, 1.6)); lathe('orail', 0, 0, w/2-.13, [(R*.2, 0), (R*.17, .1), (R*.1, .12), (0, .12)], 10, tint=(3, 3, 3))
    for i in range(8):
        with at(0, 0, 0, i*45): bb('orail', R*.12, -R*.065, w/2-.12, R*.58, R*.065, w/2-.045, .012, tint=(2.6, 2.6, 2.7))
    T.pop()
def loft(m, S, mid=.5, **k):       # sections transversales (x, demi-largeur bas, demi-largeur haut, z bas, z haut)
    R = [[(x, -a, b0), (x, -a, b0+(b1-b0)*mid), (x, -c, b1), (x, c, b1), (x, a, b0+(b1-b0)*mid), (x, a, b0)] for x, a, c, b0, b1 in S]
    for p, q in zip(R, R[1:]):
        for j in range(5): poly(m, [p[j], q[j], q[j+1], p[j+1]], **k)
    poly(m, R[0], **k); poly(m, R[-1][::-1], **k)
def hull(m, S, **k):        # sections (x, demi-profil [(y, z)…] de bas en haut), symétriques
    R = [[(x, -y, z) for y, z in p]+[(x, y, z) for y, z in p[::-1]] for x, p in S]; n = len(R[0])
    for p, q in zip(R, R[1:]):
        for j in range(n-1): poly(m, [p[j], q[j], q[j+1], p[j+1]], **k)
    poly(m, R[0], **k); poly(m, R[-1][::-1], **k)
def jeep(x, y, a=0, z=0):      # 4x4 Orion, avant vers +x : caisse sombre, pare-chocs d'acier, calandre à nid d'abeille, vitres encastrées
    with at(x, y, z, a):
        G = dict(tint=(.105, .108, .115)); K2 = dict(tint=(.03, .031, .034)); C5 = (1.7, 1.7, 1.8)
        B = lambda w, zb, zt, c=.0: [(w-.12, zb), (w-.02, zb+.08), (w, zb+.2), (w, zt-.24), (w-.035, zt-.13), (w-.06, zt-.05), (w-.14, zt), (w*.5, zt+c)]
        hull('olaq', [(-2.46, B(.86, .86, 1.24)), (-2.38, B(.93, .74, 1.3)), (-2.1, B(.95, .7, 1.33)), (1.05, B(.95, .7, 1.33)), (1.25, B(.95, .7, 1.32, .035)), (2.05, B(.935, .72, 1.27, .05)), (2.3, B(.91, .76, 1.22, .035)), (2.38, B(.87, .84, 1.14))], **G)
        # habitacle : montants, toit galbé
        C = lambda u, w, w2, zt: (u, [(w, 1.28), (w-.01, 1.38), (w2+.03, zt-.13), (w2-.02, zt-.05), (w2-.12, zt), (w2*.5, zt+.025)])
        hull('olaq', [C(-2.34, .87, .79, 1.78), C(-2.22, .885, .765, 2.02), C(-2.0, .89, .76, 2.07), C(.3, .89, .76, 2.08), C(.5, .885, .75, 2.03), C(1.2, .86, .83, 1.42)], **G)
        bb('olaq', 1.32, -.4, 1.32, 2.02, .4, 1.365, .03, tint=(.05, .051, .055)); [bb('orail', 1.42+i*.13, e*.25-.11, 1.36, 1.48+i*.13, e*.25+.11, 1.375, 0) for e in (-1, 1) for i in range(4)]; [tube('olaq', [(1.28, e*.62, 1.35), (2.25, e*.58, 1.25)], .022, 5, **G) for e in (-1, 1)]
        for s in (-1, 1):
            side = lambda q, m='oblack', **k: poly(m, q if s < 0 else q[::-1], **k); yy = lambda h: s*(.889-(h-1.38)*(.889-.79)/.57)
            for u0, u1, v0, v1 in ((-2.14, -1.42, -2.02, -1.42), (-1.28, -.42, -1.28, -.42), (-.28, .92, -.28, .46)):      # vitres : joint, cadre en saillie, verre en retrait
                o = [(u0, 1.4), (u1, 1.4), (v1, 1.93), (v0, 1.93)]; mx, mz = sum(p[0] for p in o)/4, 1.66; n = [(mx+(p[0]-mx)*(1-.09/abs(u1-u0)*1.2), mz+(p[1]-mz)*.86) for p in o]
                P3 = lambda q, e: [(p[0], yy(p[1])+s*e, p[1]) for p in q]; O, I_ = P3(o, .012), P3(n, .012); J = P3(n, .002)
                for i in range(4): j = (i+1) % 4; side([O[i], O[j], I_[j], I_[i]], 'orubber'); side([I_[i], I_[j], J[j], J[i]], 'orubber')
                side(J)
            for u in (-1.35, -.35, 1.0): bb('oblack', u-.006, s*.94, .78, u+.006, s*.957, 1.3, 0)
            bb('oblack', -1.35, s*.94, .775, 1.0, s*.957, .787, 0); [(bb('orail', u, s*.945, 1.14, u+.22, s*.985, 1.185, .012), bb('oblack', u-.02, s*.94, 1.1, u+.24, s*.958, 1.22, .01)) for u in (-1.24, -.24)]
            bb('orail', -2.3, s*.945, .98, 2.2, s*.963, 1.03, .008, tint=(.7, .7, .7))
            for u in (-1.5, 1.5):      # élargisseurs anguleux boulonnés
                A = [(u-.72, .52), (u-.6, .98), (u-.36, 1.17), (u+.36, 1.17), (u+.6, .98), (u+.72, .52)]; O = [(u-.86, .52), (u-.71, 1.06), (u-.42, 1.29), (u+.42, 1.29), (u+.71, 1.06), (u+.86, .52)]
                side([(p[0], s*.958, p[1]) for p in A[::-1]], 'oblack')
                for j in range(5):
                    a0, a1, b0, b1 = A[j], A[j+1], O[j], O[j+1]; e, f = s*1.13, s*.93
                    for q in ([(a0[0], e, a0[1]), (a1[0], e, a1[1]), (b1[0], e-.05*s, b1[1]), (b0[0], e-.05*s, b0[1])], [(b0[0], e-.05*s, b0[1]), (b1[0], e-.05*s, b1[1]), (b1[0], f, b1[1]+.03), (b0[0], f, b0[1]+.03)], [(a1[0], e, a1[1]), (a0[0], e, a0[1]), (a0[0], f, a0[1]), (a1[0], f, a1[1])]): poly('orubber', q if s > 0 else q[::-1], tint=C5)
                    cb('orail', (a0[0]+b0[0]+a1[0]+b1[0])/4, s*1.115, (a0[1]+b0[1]+a1[1]+b1[1])/4-.02, .035, .05, .04, 0, tint=(3, 3, 3))
                wheel(u, s*.95, .54, .54, .36, -s)
            tube('orail', [(-.78, s*1.03, .56), (.78, s*1.03, .56)], .06, 8); bb('orubber', -.74, s*.95, .6, .74, s*1.12, .635, .01); [tube('orail', [(u, s*.7, .65), (u, s*1.02, .56)], .03, 5) for u in (-.6, .6)]
            hull_m = [(.88, s*.9, 1.44), (1.0, s*1.2, 1.62)]; bb('orubber', .84, s*.98, 1.42, 1.02, s*1.22, 1.68, .045); bb('oblack', .832, s*1.0, 1.45, .842, s*1.2, 1.65, 0); bb('orail', .9, s*.86, 1.44, .97, s*1.0, 1.49, .01); bb('owarm', 1.018, s*1.04, 1.6, 1.026, s*1.18, 1.62, 0)
            # optiques : boîtier noir, signature lumineuse en C, projecteurs
            bb('oblack', 2.2, s*.46, .9, 2.4, s*.915, 1.16, .025); [bb('owhite', 2.39, *q, 0) for q in ((s*.5, 1.115, 2.412, s*.885, 1.14), (s*.5, .92, 2.412, s*.53, 1.13), (s*.5, .92, 2.412, s*.885, .943))]
            M = T[-1] @ Matrix.Translation((2.395, s*.68, 1.03)) @ Matrix.Rotation(math.pi/2, 4, 'Y'); T.append(M); lathe('orail', 0, 0, 0, [(.075, 0), (.075, .02), (.06, .012)], 14, tint=(5, 5, 5)); lathe('owhitep', 0, 0, 0, [(.058, .006), (.03, .02), (0, .024)], 14, tint=(1.6, 1.6, 1.7)); T.pop()
            bb('owarm', 2.2, s*.9, .98, 2.34, s*.94, 1.1, .01); bb('oblack', -2.5, s*.66, .92, -2.42, s*.9, 1.22, .015); bb('ored', -2.512, s*.7, .95, -2.49, s*.86, 1.19, 0)
            tube('orail', [(-2.1, s*.62, 2.08), (-2.0, s*.66, 2.17), (.2, s*.66, 2.17), (.34, s*.62, 2.08)], .024, 6)
            tube('olaq', [(2.74, s*.42, .66), (2.82, s*.42, .62), (2.82, s*.42, .53), (2.76, s*.42, .5)], .018, 6, tint=(.55, .03, .02))
            with at(-.82, s*.962, .8, 0 if s < 0 else 180): pic('osign', 0, -.004, 0, .46, .46, SIGN['logo'])
        # pare-brise et lunette encastrés
        poly('orubber', [(1.215, -.8, 1.42), (1.215, .8, 1.42), (.51, .715, 2.035), (.51, -.715, 2.035)]); poly('oblack', [(1.195, -.75, 1.455), (1.195, .75, 1.455), (.56, .675, 2.012), (.56, -.675, 2.012)]); poly('oblack', [(-2.352, .74, 1.4), (-2.352, -.74, 1.4), (-2.27, -.69, 1.94), (-2.27, .69, 1.94)]); [tube('orubber', [(1.23, e*.38, 1.45), (.93, e*.08, 1.72)], .009, 4) for e in (-1, 1)]
        # calandre en retrait, nid d'abeille, écusson
        bb('oblack', 2.3, -.45, .84, 2.39, .45, 1.17, .02); [bb('orail', 2.385, -.43, .865+i*.055, 2.405, .43, .88+i*.055, 0, tint=(1.6, 1.6, 1.7)) for i in range(6)]
        for i in range(9): bb('orail', 2.385, -.42+i*.1, .85, 2.402, -.4+i*.1, 1.16, 0, tint=(1.6, 1.6, 1.7))
        bb('orail', 2.4, -.1, .93, 2.42, .1, 1.09, .015); 
        with at(2.421, 0, .94, 90): pic('osign', 0, 0, 0, .15, .15, SIGN['logo'])
        # pare-chocs d'acier et arceau
        hull('orubber', [(2.26, [(.96, .56), (.99, .62), (.99, .76), (.95, .8)]), (2.58, [(.9, .5), (.93, .57), (.93, .76), (.88, .81)]), (2.76, [(.56, .5), (.6, .55), (.6, .75), (.55, .79)])], tint=C5); bb('orail', 2.72, -.33, .55, 2.82, .33, .73, .02, tint=(1.4, 1.4, 1.4)); lathe('orail', 2.77, 0, .73, [(.05, 0), (.05, .05), (0, .05)], 8, tint=(3, 3, 3))
        tube('orail', [(2.66, .56, .78), (2.62, .5, 1.08), (2.6, .42, 1.13), (2.6, -.42, 1.13), (2.62, -.5, 1.08), (2.66, -.56, .78)], .032, 7); [bb('oblack', 2.745, e*.72-.09, .6, 2.76, e*.72+.09, .7, 0) for e in ()]; [(bb('orubber', 2.6, e*.76-.1, .6, 2.68, e*.76+.1, .72, .02), bb('owhite', 2.66, e*.76-.07, .63, 2.69, e*.76+.07, .69, 0)) for e in (-1, 1)]
        hull('orubber', [(-2.72, [(.82, .56), (.86, .6), (.86, .76), (.82, .8)]), (-2.38, [(.96, .56), (.99, .6), (.99, .76), (.95, .8)])], tint=C5); bb('orail', -2.1, -.7, .5, 2.1, .7, .7, 0); [tube('orail', [(u, -.9, .54), (u, .9, .54)], .06, 6) for u in (-1.5, 1.5)]
        # galerie, rampe de phares, antenne
        [bb('orail', u, -.67, 2.12, u+.05, .67, 2.16, 0) for u in (-1.9, -1.4, -.9, -.4, .05)]; bb('orubber', .14, -.66, 2.17, .4, .66, 2.29, .03); [(bb('oblack', .39, -.63+i*.212, 2.185, .405, -.435+i*.212, 2.275, 0), bb('owarm', .404, -.61+i*.212, 2.205, .412, -.455+i*.212, 2.255, 0)) for i in range(6)]
        ocrate(-1.35, -.02, 2.17, 90, .8, 1., .3); tube('orail', [(-2.05, .7, 2.05), (-2.12, .72, 2.95)], .008, 4)
# ---------- camion ----------
def prism(m, A, C, **k):      # volume entre un contour A et le même contour décalé C ; faces tournées vers l'extérieur, dos ouvert
    A, C = [Vector(p) for p in A], [Vector(p) for p in C]; ca, cc = sum(A, Vector())/len(A), sum(C, Vector())/len(C)
    def face(q, out): n = (q[1]-q[0]).cross(q[-1]-q[0]); poly(m, q if n.dot(out) > 0 else q[::-1], **k)
    face(C, cc-ca)
    for i in range(len(A)): j = (i+1) % len(A); face([A[i], A[j], C[j], C[i]], (A[i]+A[j]+C[i]+C[j])/4-(ca+cc)/2)
CAB = ((1.06, 3.27, 1.08), (1.58, 3.31, 1.10), (1.68, 3.27, 1.10), (2.50, 2.97, 1.), (2.62, 2.88, .97), (2.72, 2.70, .86))      # cabine : (z, nez, demi-largeur) ; angles avant coupés
CUT, CBACK = .22, 1.42
def cab_at(z):
    for (z0, x0, w0), (z1, x1, w1) in zip(CAB, CAB[1:]):
        if z <= z1: break
    t = (z-z0)/(z1-z0); return x0+(x1-x0)*t, w0+(w1-w0)*t
def cab_plan(z, e=0.):       # contour horizontal décalé de e, de l'arrière droit à l'arrière gauche
    x, w = cab_at(z); g = e*math.tan(math.pi/8); return [(CBACK, -w-e, z), (x-CUT+g, -w-e, z), (x+e, -w+CUT-g, z), (x+e, w-CUT+g, z), (x-CUT+g, w+e, z), (CBACK, w+e, z)]
def cab_nose(m, s, y0, y1, z0, z1, e, e0=0., **k):       # bande posée sur la face avant puis sur l'angle coupé (y1 > 1 = tout l'angle)
    F = lambda z, y, h: (cab_at(z)[0]+h, s*y, z)
    c0 = min(cab_at(z)[1] for z in (z0, z1))-CUT; full = y1 > c0
    G = lambda z, h: (cab_plan(z, h)[3][0], s*cab_plan(z, h)[3][1], z); H = lambda z, h, t: tuple(G(z, h)[i]+((cab_plan(z, h)[4][0], s*cab_plan(z, h)[4][1], z)[i]-G(z, h)[i])*t for i in range(3))
    S = [[(lambda z, h: F(z, y0, h)), (lambda z, h: G(z, h) if full else F(z, y1, h))]]+([[G, lambda z, h: H(z, h, min(1, (y1-c0)/CUT))]] if full else [])
    for a, b in S: prism(m, [f(z, e0) for f, z in ((a, z0), (b, z0), (b, z1), (a, z1))], [f(z, e) for f, z in ((a, z0), (b, z0), (b, z1), (a, z1))], **k)
def cab_side(m, s, P, e, e0=0., **k): prism(m, [(x, s*(cab_at(z)[1]+e0), z) for x, z in P], [(x, s*(cab_at(z)[1]+e), z) for x, z in P], **k)      # relief sur le flanc
def pane(P, w=.05, e=.022):      # vitre encastrée : joint en saillie, verre en retrait ; P = 4 points vus de l'extérieur, sens antihoraire
    P = [Vector(p) for p in P]; n = (P[1]-P[0]).cross(P[-1]-P[0]).normalized(); c = sum(P, Vector())/4; I = []
    for i in range(4): a, b = (P[i-1]-P[i]).normalized(), (P[(i+1) % 4]-P[i]).normalized(); I.append(P[i]+(a+b)*(w/max(.3, a.cross(b).length)))
    for i in range(4):
        j = (i+1) % 4; poly('orubber', [P[i]+n*e, P[j]+n*e, I[j]+n*e, I[i]+n*e]); poly('orubber', [P[i], P[j], P[j]+n*e, P[i]+n*e]); poly('orubber', [I[i]+n*e, I[j]+n*e, I[j]+n*.004, I[i]+n*.004])
    poly('oblack', [p+n*.004 for p in I])
def truck(x, y, a=0, z=0):      # porteur blindé Orion, avant vers +x : cabine avancée à angles coupés, calandre, optiques fines, portes, marchepieds
    with at(x, y, z, a):
        G = dict(tint=(.108, .11, .126)); K2 = dict(tint=(.045, .046, .052)); C5 = dict(tint=(1.7, 1.7, 1.8)); ST = dict(tint=(3, 3, 3.1)); VI = dict(tint=(.30, .085, .62))
        bb('orail', -3.4, -.5, .6, 3.2, .5, .85, .02); bb('odark', -3.5, -1.15, .95, 1.2, 1.15, 3.1, .05); [bb('orail', -3.4+i*.75, s*1.15, 1., -3.34+i*.75, s*1.18, 3.05, 0) for i in range(7) for s in (-1, 1)]
        # coque
        R = [cab_plan(q[0]) for q in CAB]
        for p, q in zip(R, R[1:]): [poly('olaq', [p[j], p[(j+1) % 6], q[(j+1) % 6], q[j]], **G) for j in range(6)]
        poly('olaq', R[-1], **G); poly('olaq', R[0][::-1], **K2)
        # pare-brise en deux volets, vitres d'angle, capot d'essuie-glaces
        for s in (-1, 1):
            W = lambda q, v: (cab_at(v)[0], q, v); u0, u1 = .025, cab_at(1.74)[1]-CUT-.02; v1 = cab_at(2.45)[1]-CUT-.02
            q = [W(s*u0, 1.74), W(s*u1, 1.74), W(s*v1, 2.45), W(s*u0, 2.45)]; pane(q if s > 0 else [q[i] for i in (1, 0, 3, 2)])
            A, Z = cab_plan(1.80), cab_plan(2.43); L = lambda p, t: tuple(p[3][i]*(1-t)+p[4][i]*t for i in range(3)); q = [L(A, .16), L(A, .84), L(Z, .84), L(Z, .16)]; q = [(p[0], p[1]*s, p[2]) for p in q]; pane(q if s > 0 else [q[i] for i in (1, 0, 3, 2)], .03)
            tube('orubber', [(3.32, s*.12, 1.7), (3.285, s*.3, 1.76), (3.17, s*.66, 2.07)], .012, 5); tube('orubber', [(3.285, s*.42, 1.755), (3.13, s*.72, 2.19)], .016, 4)
        bb('orubber', 3.2, -.8, 1.655, 3.34, .8, 1.71, .018, **C5)
        # visière et feux de gabarit
        extrude('olaq', [(2.84, 2.5), (3.13, 2.455), (3.15, 2.49), (2.9, 2.6), (2.8, 2.62)], -.8, .8, tint=(.05, .051, .056)); [bb('owarm', 3.1, q-.05, 2.492, 3.14, q+.05, 2.507, 0) for q in (-.66, -.33, 0, .33, .66)]
        # calandre : fond noir, cadre d'acier, lames, écusson
        cab_nose('oblack', 1, -.5, .5, 1.13, 1.54, .012)
        for q in ((-.55, .55, 1.09, 1.135), (-.55, .55, 1.525, 1.57), (-.55, -.5, 1.135, 1.525), (.5, .55, 1.135, 1.525)): cab_nose('orail', 1, *q, .055, **ST)
        for i in range(6): v = 1.155+i*.063; k = cab_at(v)[0]; prism('orail', [(k, -.5, v), (k, .5, v), (k, .5, v+.034), (k, -.5, v+.034)], [(k+.05, -.5, v-.012), (k+.05, .5, v-.012), (k+.042, .5, v+.014), (k+.042, -.5, v+.014)], tint=(4.2, 4.2, 4.5))
        cab_nose('orail', 1, -.15, .15, 1.19, 1.49, .062, **C5)
        with at(cab_at(1.34)[0]+.07, 0, 1.215, 90): pic('osign', 0, 0, 0, .25, .25, SIGN['logo'])
        for s in (-1, 1):
            cab_nose('oblue', s, 0, 1.2, 1.605, 1.62, .012)      # filet bleu au-dessus de la calandre
            # optiques : boîtier noir, filet de jour, deux projecteurs, clignotant d'angle
            cab_nose('orubber', s, .585, 1.2, 1.1, 1.42, .03, **C5); cab_nose('oblack', s, .605, 1.08, 1.12, 1.4, .042); cab_nose('owhite', s, .62, 1.06, 1.366, 1.384, .05, .03)
            for q in (.68, .81):
                M = T[-1] @ Matrix.Translation((cab_at(1.23)[0]+.04, s*q, 1.24)) @ Matrix.Rotation(math.pi/2, 4, 'Y'); T.append(M); lathe('orail', 0, 0, 0, [(.056, 0), (.056, .022), (.044, .012)], 12, tint=(5, 5, 5)); lathe('owhitep', 0, 0, 0, [(.043, .006), (.022, .018)], 12, tint=(1.6, 1.6, 1.7)); lathe('owhite', 0, 0, 0, [(.022, .018), (0, .021)], 8); T.pop()
            cab_nose('owarm', s, .74, 1.06, 1.15, 1.17, .05, .03)
            # portière : joints creux, vitre, poignée, bande violette, écusson
            D = [(1.56, 1.13), (2.98, 1.13), (2.99, 1.69), (2.69, 2.5), (1.56, 2.5)]
            for i in range(5):
                (p0, q0), (p1, q1) = D[i], D[(i+1) % 5]; l = math.hypot(p1-p0, q1-q0); nx, nz = -(q1-q0)/l*.013, (p1-p0)/l*.013; V = [0, *sorted(t for t in ((k-q0)/(q1-q0) for k in (1.58, 1.68) if q1 != q0) if 0 < t < 1), 1]      # joint coupé aux plis de la tôle
                for a, b in zip(V, V[1:]): e = [(p0+(p1-p0)*t, q0+(q1-q0)*t) for t in (a, b)]; cab_side('oblack', s, [e[0], e[1], (e[1][0]+nx, e[1][1]+nz), (e[0][0]+nx, e[0][1]+nz)], .004)
            q = [(x_, s*cab_at(z_)[1], z_) for x_, z_ in ((1.68, 1.75), (2.86, 1.75), (2.62, 2.42), (1.68, 2.42))]; pane(q if s < 0 else [q[i] for i in (1, 0, 3, 2)], .045)
            cab_side('olaq', s, [(1.6, 1.555), (2.96, 1.555), (2.96, 1.61), (1.6, 1.61)], .006, **VI); cab_side('oblack', s, [(1.63, 1.4), (1.9, 1.4), (1.9, 1.51), (1.63, 1.51)], .006); y0, y1 = sorted((s*1.1, s*1.135)); bb('orail', 1.65, y0, 1.445, 1.88, y1, 1.475, .01, **ST)
            with at(2.42, s*1.106, 1.245, 0 if s < 0 else 180): pic('osign', 0, 0, 0, .27, .27, SIGN['logo'])
            [tube('orail', [(u, s*1.08, 1.2), (u, s*1.155, 1.24), (u, s*1.12, 2.02), (u, s*1.04, 2.06)], .015, 6, **ST) for u in (1.49,)]
            # rétroviseur : deux bras, coque, glace vers l'arrière, répétiteur
            [tube('orail', [(2.86, s*1.03, v), (2.98, s*1.27, v+.02)], .016, 6, **C5) for v in (1.95, 2.3)]; y0, y1 = sorted((s*1.2, s*1.4)); bb('orubber', 2.92, y0, 1.88, 3.06, y1, 2.4, .035, **C5); bb('oblack', 2.908, y0+.025, 1.91, 2.925, y1-.025, 2.37, 0); bb('owarm', 3.055, y0+.03, 1.95, 3.066, y1-.03, 1.965, 0)
            # passage de roue anguleux et garde-boue
            u = 2.4; A = [(u-.64, .5), (u-.56, .92), (u-.32, 1.08), (u+.32, 1.08), (u+.55, .92), (u+.6, .62)]; O = [(u-.74, .5), (u-.66, .99), (u-.37, 1.19), (u+.37, 1.19), (u+.66, .99), (u+.72, .62)]
            for j in range(5): prism('orubber', [(p[0], s*.8, p[1]) for p in (A[j], A[j+1], O[j+1], O[j])], [(p[0], s*1.17, p[1]) for p in (A[j], A[j+1], O[j+1], O[j])], **C5)
            y0, y1 = sorted((s*.52, s*.56)); bb('orubber', 1.7, y0, .55, 3.04, y1, 1.07, 0); y0, y1 = sorted((s*.8, s*1.15)); bb('orubber', 1.68, y0, .28, 1.7, y1, .55, 0)
            # marchepieds
            y0, y1 = sorted((s*.62, s*1.1)); bb('orubber', 1.24, y0, .46, 1.66, y1, 1.06, .02, **C5); y2, y3 = sorted((s*1.08, s*1.17))
            for v in (.5, .78): bb('oblack', 1.28, *sorted((s*1.095, s*1.104))[:1], v+.05, 1.62, sorted((s*1.095, s*1.104))[1], v+.22, 0); bb('orail', 1.26, y2, v, 1.64, y3, v+.045, .008, **ST)
            # réservoir cerclé, bouchon
            tube('orail', [(-.78, s*.86, .7), (-.75, s*.86, .7), (1.05, s*.86, .7), (1.08, s*.86, .7)], [.2, .235, .235, .2], 14, tint=(2.6, 2.6, 2.75)); [tube('orubber', [(q-.03, s*.86, .7), (q+.03, s*.86, .7)], .247, 14) for q in (-.4, .7)]; tube('orail', [(.15, s*1.02, .84), (.15, s*1.08, .9)], .045, 8, **ST)
            # pare-chocs : crochets et antibrouillards
            y0, y1 = sorted((s*.62, s*.9)); bb('oblack', 3.36, y0, .66, 3.405, y1, .8, .01); bb('owhite', 3.4, y0+.03, .722, 3.412, y1-.03, .738, 0)
            tube('olaq', [(3.36, s*.42, .75), (3.425, s*.42, .72), (3.425, s*.42, .6), (3.36, s*.42, .57)], .022, 6, tint=(.55, .03, .02)); bb('orail', 3.36, s*.42-.06, .53, 3.4, s*.42+.06, .79, .008, **ST)
            # jonction : échappement vertical et flexibles
            tube('orail', [(1.31, s*.92, 1.06), (1.31, s*.92, 2.78), (1.31, s*.97, 2.9)], .05, 8, **ST); tube('orubber', [(1.31, s*.92, 1.3), (1.31, s*.92, 2.3)], .07, 8, **C5)
        [tube('olaq', [(1.42, q, 1.75), (1.33, q, 1.5), (1.29, q*1.3, 1.35), (1.2, q*1.2, 1.55)], .018, 5, tint=c) for q, c in ((-.2, (.5, .03, .02)), (0, (.03, .1, .45)), (.2, (.02, .02, .02)))]
        # pare-chocs d'acier, sabot, nez bas
        hull('orubber', [(3.03, [(1.05, .5), (1.12, .58), (1.12, .84), (1.08, .92)]), (3.2, [(1.02, .46), (1.1, .56), (1.1, .86), (1.05, .94)]), (3.38, [(.84, .46), (.9, .54), (.9, .86), (.86, .93)])], **C5)
        A = [(2.95, -1.04), (3.02, -1.04), (3.24, -.84), (3.24, .84), (3.02, 1.04), (2.95, 1.04)]; prism('orubber', [(*p, .88) for p in A], [(*p, 1.075) for p in A]); bb('orail', 3.36, -.32, .55, 3.41, .32, .84, .015, tint=(2.2, 2.2, 2.3)); [bb('oblack', 3.405, -.26, .6+i*.07, 3.414, .26, .635+i*.07, 0) for i in range(3)]
        prism('orail', [(3.0, -.8, .46), (3.0, .8, .46), (3.38, .8, .46), (3.38, -.8, .46)], [(3.0, -.7, .36), (3.0, .7, .36), (3.26, .7, .36), (3.26, -.7, .36)], **ST)
        # déflecteur de toit et rampe
        prism('olaq', [(1.45, -.84, 2.71), (2.5, -.8, 2.71), (2.5, .8, 2.71), (1.45, .84, 2.71)], [(1.3, -.78, 3.06), (1.62, -.7, 3.04), (1.62, .7, 3.04), (1.3, .78, 3.06)], **G)
        for s in (-1, 1): tube('orail', [(2.3, s*.7, 2.72), (2.3, s*.7, 2.8)], .02, 5)
        bb('oblack', 2.27, -.74, 2.79, 2.37, .74, 2.86, .012); [bb('owhite', 2.366, q-.13, 2.818, 2.374, q+.13, 2.832, 0) for q in (-.5, 0, .5)]
        for s in (-1, 1):
            for u in (-2.6, -1.5, 2.4): wheel(u, s*.95, .5, .5, .34, -s)
            with at(-1.15, s*1.19, 0, 0 if s < 0 else 180): pic('osign', 0, 0, 1.5, 3.2, 1., SIGN['wide'])
_truck = truck
def truck(x, y, a=0, z=0):      # le camion garde ses chanfreins fins
    e = MINCE[0]; MINCE[0] = .07; _truck(x, y, a, z); MINCE[0] = e
def forklift(x, y, a=0, z=.02, load=True):
    with at(x, y, z, a):
        O = 'oyellow'; hull(O, [(-1.12, [(.44, .4), (.5, .48), (.5, .98), (.44, 1.06)]), (-.95, [(.52, .32), (.57, .4), (.57, 1.04), (.5, 1.12)]), (-.38, [(.52, .3), (.57, .38), (.57, 1.02), (.5, 1.1)])]); hull(O, [(-.4, [(.52, .3), (.56, .36), (.56, .58), (.52, .62)]), (.5, [(.52, .3), (.56, .36), (.56, .58), (.52, .62)]), (.62, [(.5, .36), (.52, .4), (.52, .84), (.48, .9)])])
        bb('orubber', -1.18, -.42, .48, -1.08, .42, .9, .04); [bb('orail', -1.0+i*.12, -.3, 1.1, -.95+i*.12, .3, 1.125, 0) for i in range(4)]; bb('orubber', -.36, -.24, .62, .14, .24, .76, .05); bb('orubber', -.44, -.24, .76, -.32, .24, 1.28, .05); tube('orail', [(.52, 0, .85), (.34, 0, 1.12)], .02, 6)
        M = T[-1] @ Matrix.Translation((.33, 0, 1.13)) @ Matrix.Rotation(-.5, 4, 'Y'); T.append(M); lathe('orubber', 0, 0, 0, [(.13, 0), (.16, .015), (.13, .03), (.13, 0)], 14); T.pop()
        for e in (-1, 1): tube('orail', [(-.92, e*.48, 1.05), (-.72, e*.48, 2.1), (.36, e*.48, 2.1), (.58, e*.48, .88)], .035, 6); [cb('orail', .74, e*.34, .06, .1, .1, 2.35, .01), bb('orail', .86, e*.26-.06, .1, 1.95, e*.26+.06, .14, 0)]; tube('orail', [(.8, e*.12, .3), (.8, e*.12, 2.1)], .025, 6); bb('owhite', .55, e*.42-.06, 1.98, .62, e*.42+.06, 2.08, .01)
        [bb('orail', -.7+i*.2, -.48, 2.1, -.64+i*.2, .48, 2.13, 0) for i in range(6)]; [bb('orail', .72, -.38, v, .8, .38, v+.09, .01) for v in (.3, 1.2, 2.3)]; bb('orail', .8, -.45, .1, .86, .45, .2, 0); bb('orail', .8, -.45, .55, .86, .45, .64, 0); [bb('orail', .8, u-.02, .1, .85, u+.02, 1.2, 0) for u in (-.4, -.2, 0, .2, .4)]
        [wheel(u, e*.48, R, R, .22, -e, False) for u, R in ((-.78, .26), (.4, .32)) for e in (-1, 1)]; cb('owarm', -.6, 0, 2.13, .1, .1, .1, .02)
        for e in (-1, 1):      # joints de capot, ouïes, marchepied, garde-boue
            [bb('orubber', u-.006, e*.572-.004, .42, u+.006, e*.572+.004, 1.0, 0) for u in (-.42, -.94)]; [bb('orubber', -.9+i*.07, e*.572-.005, .84, -.86+i*.07, e*.572+.005, .98, 0) for i in range(6)]; bb('orubber', -.34, e*.5-.09, .24, .06, e*.5+.09, .28, 0); bb('orubber', -.4, e*.562-.005, .36, .48, e*.562+.005, .4, 0); bb('ored', -1.14, e*.46-.04, .94, -1.1, e*.46+.04, 1.0, 0)
        [bb('orail', -.95, u-.02, 1.106, -.45, u+.02, 1.118, 0) for u in (-.36, .36)]; bb('orubber', .5, -.36, .62, .66, .36, .66, 0); bb('orail', .1, -.42, .86, .16, -.36, 1.04, 0)
        with at(-.68, -.575, .5): pic('osign', 0, 0, 0, .55, .17, SIGN['wide'])
        if load: ocrate(1.44, 0, .15, 90, 1.1, .9, .9)
def wrapped(x, y, a=0, z=.02, h=1.1):       # palette filmée : planches, cartons visibles sous le film, cornières, sangles et étiquette
    with at(x, y, z, a):
        B, J = dict(tint=(.5, .55, .75)), random.Random(int(abs(x*31+y*17))); [bb('oyellow', -.55, e*.42-.05, 0, .55, e*.42+.05, .1, 0, **B) for e in (-1, 0, 1)]; [bb('oyellow', -.6+i*.2, -.5, .1, -.43+i*.2, .5, .13, 0, **B) for i in range(6)]
        n = 3; g = (h-.15)/n
        for k in range(n):
            for i in range(2):
                for j in range(2): e = J.uniform(0, .025); c = J.uniform(.82, 1.05); bb('owhitep', -.53+i*.532+e, -.43+j*.432+e, .132+k*g, -.002+i*.532-e, -.002+j*.432-e, .128+(k+1)*g, 0, tint=(.86*c, .66*c, .45*c))
        for i in (-1, 1):
            for j in (-1, 1): bb('owhitep', *((lambda p, q, s, t: (min(p, q), min(s, t), .13, max(p, q), max(s, t), h))(i*.48, i*.545, j*.435, j*.45)), 0, tint=(1.5, 1.55, 1.6)); bb('owhitep', *((lambda p, q, s, t: (min(p, q), min(s, t), .13, max(p, q), max(s, t), h))(i*.533, i*.545, j*.38, j*.45)), 0, tint=(1.5, 1.55, 1.6))
        [bb('owhitep', -.548, -.452, v, .548, .452, v+.05, 0, tint=(1.35, 1.42, 1.5)) for v in (.24, .56, .88) if v < h-.1]; bb('owhitep', -.55, -.45, h-.03, .55, .45, h, 0, tint=(1.2, 1.26, 1.34)); [bb('orail', u-.02, -.456, .12, u+.02, .456, h+.006, 0) for u in (-.26, .26)]
        for e in (-1, 1): bb('owhitep', *((-.02, -.46, .62, .2, -.45, .8) if e < 0 else (-.2, .45, .62, .02, .46, .8)), 0, tint=(1.8, 1.8, 1.8)); [bb('orubber', *((.0, -.463, .65+k*.045, .14+.03*(k % 2), -.46, .67+k*.045) if e < 0 else (-.17, .46, .65+k*.045, -.03, .463, .67+k*.045)), 0) for k in range(3)]
def servante(x, y, a=0, z=.02):     # servante d'atelier
    with at(x, y, z, a):
        bb('oyellow', -.45, -.25, .12, .45, .25, .92, .025); bb('orubber', -.47, -.27, .92, .47, .27, .96, .01); [bb('orail', -.42, -.262, .16+i*.125, .42, -.25, .27+i*.125, .004) for i in range(6)]; [bb('owhitep', -.3, -.275, .23+i*.125, .3, -.262, .245+i*.125, 0) for i in range(6)]; [lathe('orubber', u, v, 0, [(.04, 0), (.06, .03), (.06, .09), (.04, .12)], 8) for u in (-.36, .36) for v in (-.17, .17)]; tube('orail', [(.47, -.2, .82), (.55, -.2, .85), (.55, .2, .85), (.47, .2, .82)], .015, 5)
        bb('olaq', -.3, -.1, .96, -.02, .1, 1.1, .02, tint=(.42, .03, .02)); tube('orail', [(.1, -.1, .975), (.35, .08, .975)], .012, 5); lathe('orail', .25, -.12, .96, [(.03, 0), (.03, .12), (.015, .14), (0, .14)], 8)
def tyres(x, y, n=4, z=.02):      # pile de pneus à crampons
    for i in range(n):
        u, v = x+r.uniform(-.03, .03), y+r.uniform(-.03, .03); lathe('orubber', u, v, z+i*.3, [(.28, .02), (.36, 0), (.44, .03), (.455, .08), (.455, .22), (.44, .27), (.36, .3), (.28, .28), (.28, .02)], 18)
        for k in range(18):
            with at(u, v, z+i*.3, k*20+i*7): bb('orubber', .44, -.045, .05 if k % 2 else .155, .475, .045, .145 if k % 2 else .25, 0, tint=(1.5, 1.5, 1.5))
def shelf(x, y, a=0, w=1.8, z=.02, h=2.1):      # étagère de classeurs, dos au mur (+Y)
    with at(x, y, z, a):
        [bb('odark', e*w/2-.02, -.32, 0, e*w/2+.02, 0, h, .005) for e in (-1, 1)]; bb('odark', -w/2, -.02, 0, w/2, 0, h, 0); C_ = ((.12, .2, .42), (.5, .5, .52), (.35, .18, .03), (.06, .07, .08))
        for k in range(5):
            zz = .06+k*(h-.1)/4.6; bb('orail', -w/2, -.32, zz, w/2, 0, zz+.025, 0); u = -w/2+.05
            while u < w/2-.12:
                e = r.uniform(.045, .08)
                if r.random() < .82: bb('olaq', u, -.28, zz+.025, u+e, -.04, zz+r.uniform(.24, .32), 0, tint=C_[r.randrange(4)])
                u += e+.006
def carpet(x0, y0, x1, y1, z=.028): bb('ofabric', x0, y0, .02, x1, y1, z+.012, .008, tint=(1.1, 1.1, 1.15)); [bb('ofabric', x0+.12, v, z+.012, x1-.12, v+.05, z+.015, 0, tint=(2.2, 2.4, 3.2)) for v in (y0+.12, y1-.17)]
def portique(x, y, a=0, z=.02):     # portique de détection : montants à panneaux, semelles, bandeau d'état, écran
    with at(x, y, z, a):
        D = dict(tint=(1.3, 1.3, 1.4)); bb('odark', -1.12, -.3, 2.1, 1.12, .3, 2.35, .04, **D); bb('orail', -.88, -.312, 2.16, -.3, -.298, 2.3, 0); bb('orail', .3, -.312, 2.16, .88, -.298, 2.3, 0); [bb('oblue', e*.6-.24, -.318, 2.22, e*.6+.24, -.31, 2.24, 0) for e in (-1, 1)]; screen(5, .0, -.31, 2.14, .34, .16, False)
        for e in (-1, 1):
            bb('odark', e*1.02-.1, -.3, 0, e*1.02+.1, .3, 2.25, .04, **D); bb('orail', e*1.02-.115, -.315, 0, e*1.02+.115, .315, .1, 0, tint=(2.6, 2.6, 2.8)); [bb('oblue', e*.98-.035, f*.31-.012, .3, e*.98+.035, f*.31+.012, 2., 0) for f in (-1, 1)]; i, o = e*.92, e*1.12
            [bb('ogris', min(i, i-e*.012), -.22, v, max(i, i-e*.012), .22, v+.5, 0, tint=(.7, .7, .76)) for v in (.2, .76, 1.32)]; [bb('ogris', min(o, o+e*.012), -.22, v, max(o, o+e*.012), .22, v+.5, 0, tint=(.7, .7, .76)) for v in (.2, .76, 1.32)]; bb('oyellow', e*1.02-.103, -.303, .12, e*1.02+.103, .303, .18, 0)
def holotable(x, y, a=0, z=.02, w=2.6, d=1.5):
    with at(x, y, z, a):
        hull('odark', [(-w/2, [(d*.36, 0), (d*.36, .2), (d/2, .72), (d/2, .86)]), (w/2, [(d*.36, 0), (d*.36, .2), (d/2, .72), (d/2, .86)])]); bb('orail', -w/2-.04, -d/2-.04, .86, w/2+.04, d/2+.04, .91, .012); poly('oscreen', [(-w/2+.1, -d/2+.1, .915), (w/2-.1, -d/2+.1, .915), (w/2-.1, d/2-.1, .915), (-w/2+.1, d/2-.1, .915)], [(3*.25+.004, 1-.25+.006), (1-.004, 1-.25+.006), (1-.004, 1-.006), (3*.25+.004, 1-.006)])
        [bb('oblue', -w/2+.1, e*(d/2+.005)-.006, .76, w/2-.1, e*(d/2+.005)+.006, .79, 0) for e in (-1, 1)]; [(bb('ocrystal', u, v, .93, u+s_*.8, v+s_*.64, .93+q, 0), [tube('oholo', [(u+i*s_*.8, v+j*s_*.64, .93), (u+i*s_*.8, v+j*s_*.64, .93+q)], .005, 3, False) for i in (0, 1) for j in (0, 1)]) for u, v, s_, q in ((-.7, -.2, .3, .2), (-.2, .1, .25, .12), (.3, -.3, .35, .25), (.75, .1, .2, .3), (-.3, -.42, .2, .1))]
def drone(x, y, z, a=0, s=1.):      # hexacoptère : coque, bras lumineux, hélices, nacelle caméra
    with at(x, y, z, a):
        hull('odark', [(-.34*s, [(.05*s, .03*s), (.07*s, .08*s), (.04*s, .12*s)]), (-.16*s, [(.13*s, 0), (.17*s, .07*s), (.1*s, .16*s)]), (.14*s, [(.12*s, 0), (.16*s, .07*s), (.1*s, .15*s)]), (.36*s, [(.06*s, .02*s), (.09*s, .06*s), (.05*s, .09*s)])], tint=(.8, .8, .85)); bb('oblue', .33*s, -.07*s, .045*s, .375*s, .07*s, .07*s, 0)
        lathe('orail', .16*s, 0, -.07*s, [(.045*s, 0), (.045*s, .07*s)], 8); lathe('orubber', .16*s, 0, -.17*s, [(0, 0), (.05*s, .02*s), (.065*s, .06*s), (.05*s, .1*s), (0, .12*s)], 10); tube('orail', [(.16*s, 0, -.11*s), (.27*s, 0, -.11*s)], .04*s, 10); tube('oblack', [(.27*s, 0, -.11*s), (.276*s, 0, -.11*s)], .032*s, 10)
        for k in range(6):
            t = math.radians(30+k*60); c, q = math.cos(t), math.sin(t); tube('odark', [(c*.12*s, q*.1*s, .08*s), (c*.62*s, q*.62*s, .13*s)], .028*s, 6); tube('oblue', [(c*.3*s, q*.3*s, .127*s), (c*.5*s, q*.5*s, .147*s)], .008*s, 4); lathe('orail', c*.62*s, q*.62*s, .09*s, [(.045*s, 0), (.05*s, .03*s), (.045*s, .1*s), (.012*s, .11*s), (.012*s, .14*s), (0, .14*s)], 8, tint=(1.6, 1.6, 1.7))
            with at(c*.62*s, q*.62*s, .215*s, k*47): [poly('orubber', [(e*.02*s, -e*.018*s, 0), (e*.3*s, -e*.03*s, .012*s), (e*.31*s, e*.006*s, .004*s), (e*.02*s, e*.018*s, 0)][::f]) for e in (-1, 1) for f in (-1, 1)]
        [tube('orail', [(i*.12*s, j*.1*s, 0), (i*.17*s, j*.2*s, -.2*s), (i*.24*s, j*.2*s, -.21*s)], .012*s, 4) for i in (-1, 1) for j in (-1, 1)]
def laptop(x, y, z, a=0):      # portable durci ouvert, écran côté -Y
    with at(x, y, z, a): bb('orubber', -.24, -.2, 0, .24, .14, .05, .015); bb('orail', -.2, -.15, .05, .2, .06, .056, 0, tint=(2, 2, 2)); T.append(T[-1] @ Matrix.Translation((0, .14, .05)) @ Matrix.Rotation(math.radians(-14), 4, 'X')); bb('orubber', -.25, 0, 0, .25, .035, .34, .015); screen(9, 0, -.003, .035, .43, .25, False); T.pop()
# ---------- habillage intérieur ----------
def dress(P, z, glow, hole=None, tuyaux=('ogris', 'oyellow', 'orail')):       # poutres et tuyaux sous plafond, colonne lumineuse dans chaque angle, plinthe
    I = offset(P, -.3); Y0, Y1 = min(p[1] for p in I), max(p[1] for p in I); n = max(2, round((Y1-Y0)/3.2))
    def span(y, Q): X = sorted(a[0]+(b[0]-a[0])*(y-a[1])/(b[1]-a[1]) for a, b in zip(Q, Q[1:]+Q[:1]) if (a[1] > y) != (b[1] > y)); return (X[0], X[-1]) if X else None
    for i in range(1, n):
        y = Y0+(Y1-Y0)*i/n+.4; e = span(y, I); h = hole and span(y, hole)
        for a, b in ([(e[0], h[0]), (h[1], e[1])] if h else [e]):
            if b-a > .5: bb('odark', a, y-.11, z-.3, b, y+.11, z+.02, 0); bb('orail', a, y-.17, z-.32, b, y+.17, z-.28, 0)
    for k, d in enumerate((.55, .8, .98)):
        Q = offset(P, -.3-d); R_ = (.11, .06, .035)[k]
        for i in (0, 1, 2) if hole is None else (2,): tube(tuyaux[k], [(*Q[i], z-.5), (*Q[i+1], z-.5)], R_, 6, tint=(1.3, 1.3, 1.3) if k == 0 else None)
    for i in range(len(P)):
        a, b = I[i], I[(i+1) % len(I)]; q, L = edge(a, b)
        with at(*q): bb('odark', -.13, -.02, .02, .13, .2, z, .02); bb(glow, -.035, .2, .5, .035, .215, z-.7, 0)
def panneau(x, y, a, k):      # tableau technique mural : -Y local vers la pièce après rotation de a+180
    with at(x, y, 0, a):
        bb('ogris', -.55, -.22, .7, .15, 0, 1.9, .03, tint=(1.4, 1.45, 1.5)); bb('oyellow', -.5, -.225, 1.76, .1, -.215, 1.82, 0); bb('oblue' if k else 'owarm', -.42, -.23, 1.45, -.3, -.215, 1.5, 0); [bb('orail', -.48, -.226, .8+i*.06, .08, -.215, .83+i*.06, 0) for i in range(5)]
        [tube('orail', [(-.4+i*.12, -.06, 1.9), (-.4+i*.12, -.06, 3.6)], .025, 5) for i in range(4)]
        bb('odark', .4, -.12, 1.1, .95, 0, 1.85, .02); screen(8+k, .675, -.125, 1.35, .46)
def extincteur(x, y, z=.02):      # extincteur sur socle : bague, étiquette, tête, manomètre, poignée, flexible et diffuseur
    lathe('orubber', x, y, z, [(.13, 0), (.13, .025), (.1, .035)], 10); lathe('olaq', x, y, z+.02, [(.088, 0), (.097, .02), (.097, .42), (.085, .47), (.045, .5), (.032, .51)], 12, tint=(.42, .018, .014)); lathe('olaq', x, y, z+.2, [(.0985, 0), (.0985, .15)], 12, tint=(.7, .7, .7)); lathe('olaq', x, y, z+.29, [(.0995, 0), (.0995, .035)], 12, tint=(.03, .03, .035)); lathe('orail', x, y, z+.52, [(.034, 0), (.034, .05), (.022, .06), (0, .06)], 8, tint=(8, 8, 8))
    with at(x, y, z, math.degrees(math.atan2(y, x))+90): bb('orubber', -.012, -.12, .57, .012, .03, .585, 0); bb('orubber', -.012, -.13, .6, .012, .03, .618, 0); bb('orubber', -.012, .015, .56, .012, .035, .61, 0); tube('orubber', [(.03, 0, .55), (.1, 0, .54), (.125, 0, .44), (.115, 0, .2)], .012, 5, False); lathe('orubber', .115, 0, .1, [(.028, 0), (.016, .1), (.012, .12)], 7)
def dedans(L, H, ops, i, led):       # murs techniques : panneaux sombres, gaines, grilles, écrans et néons verticaux dans les travées libres ; chemin de câbles en haut
    if H < 3.5: return
    top = max([o[1]+o[3] for o in ops]+[0]); z1 = H-.95
    if top < z1-.35 and L > 3.5:
        bb('orail', .35, .37, z1, L-.35, .62, z1+.03, 0); bb('orail', .35, .6, z1, L-.35, .62, z1+.09, 0); [tube(m, [(.35, .42+k*.055, z1+.055), (L-.35, .42+k*.055, z1+.055)], .024, 5, tint=t) for k, (m, t) in enumerate((('orubber', (2, 2, 2)), ('olaq', (.05, .1, .3)), ('orubber', (1, 1, 1))))]; [bb('orail', x-.02, .29, z1-.1, x+.02, .6, z1, 0) for x in [.6+k*1.9 for k in range(int((L-.8)/1.9)+1)]]
    X = [.5]+[v for o in sorted(ops) if o[1] < 3.2 for v in (o[0]-o[2]/2-.2, o[0]+o[2]/2+.2)]+[L-.5]; k = i
    for a, b in zip(X[::2], X[1::2]):
        n = int((b-a)/1.35)
        for q in range(n):
            c = a+(b-a)*(q+.5)/n; e = min(.56, (b-a)/n/2-.08); k += 1; t = min(z1-.2, 3.1)
            with at(c, .3, 0, 180):
                bb('odark', -e, -.035, 1.16, e, .01, t, .012, tint=(1.1, 1.12, 1.2)); [bb('orail', f*e*.94-.018, -.05, 1.2, f*e*.94+.018, -.03, t-.04, 0, tint=(2, 2, 2)) for f in (-1, 1)]
                if k % 5 == 0: bb('orail', -.075, -.06, 1.3, .075, -.03, t-.14, .01); bb(led if led in GLOW else 'owarm', -.03, -.072, 1.36, .03, -.055, t-.2, 0)
                elif k % 5 == 1: bb('ogris', -e*.75, -.07, 1.9, e*.75, -.03, t-.2, .01); [bb('orubber', -e*.68, -.085, 1.96+j*.1, e*.68, -.068, 2.02+j*.1, 0) for j in range(int((t-2.24)/.1))]; bb('oyellow', -e*.75, -.04, 1.3, e*.75, -.034, 1.36, 0)
                elif k % 5 == 2: bb('orubber', -e*.9, -.08, 1.55, e*.9, -.03, 1.55+e*1.02, .012); screen((k*3) % 16, 0, -.082, 1.58, e*1.7, e*.95, False); [bb(m, -.3+j*.1, -.045, 1.36, -.25+j*.1, -.034, 1.4, 0) for j, m in enumerate(('oblue', 'oblue', 'owarm'))]
                elif k % 5 == 3: [tube(m, [(-.3+j*.16, -.1, 1.16), (-.3+j*.16, -.1, t+.1)], ra, 6) for j, (m, ra) in enumerate((('ogris', .055), ('oyellow', .03), ('orail', .04), ('ogris', .045)))]; [bb('orail', -.42, -.12, h, .32, -.03, h+.05, 0, tint=(2, 2, 2)) for h in (1.4, 2.1, t-.25)]; lathe('olaq', -.14, -.17, 1.72, [(.0, 0), (.07, .01), (.07, .03), (0, .04)], 10, tint=(.5, .03, .02))
                else: bb('ogris', -e*.7, -.15, 1.35, e*.7, -.03, 2.15, .02, tint=(1.2, 1.2, 1.3)); bb('orail', e*.45, -.165, 1.65, e*.55, -.145, 1.85, 0, tint=(3, 3, 3)); bb('oyellow', -e*.5, -.156, 1.95, e*.1, -.148, 2.05, 0); bb('oblue', -e*.5, -.156, 1.85, -e*.3, -.148, 1.88, 0); [tube('orail', [(f*.12, -.08, 2.15), (f*.12, -.08, t+.1)], .022, 5) for f in (-1, 0, 1)]
def plafond(P, z, hole=None, duct_=.3, tray=.74):      # pannes croisées, gaine de ventilation à brides et bouches, chemin de câbles suspendu
    I = offset(P, -.32); X0, X1, Y0, Y1 = min(p[0] for p in I), max(p[0] for p in I), min(p[1] for p in I), max(p[1] for p in I)
    def cut(c, ax, Q):
        V = sorted(a[ax]+(b[ax]-a[ax])*(c-a[1-ax])/(b[1-ax]-a[1-ax]) for a, b in zip(Q, Q[1:]+Q[:1]) if (a[1-ax] > c) != (b[1-ax] > c)); return (V[0], V[-1]) if V else None
    def runs(c, ax): e = cut(c, ax, I); h = hole and cut(c, ax, hole); return [q for q in ([(e[0], h[0]), (h[1], e[1])] if h else [e]) if q[1]-q[0] > .8]
    n = int((X1-X0)/1.9)
    for i in range(1, n):
        x = X0+(X1-X0)*i/n
        for a, b in runs(x, 1): bb('orail', x-.035, a, z-.16, x+.035, b, z, 0, tint=(1.6, 1.6, 1.7)); bb('orail', x-.07, a, z-.18, x+.07, b, z-.16, 0, tint=(1.6, 1.6, 1.7))
    y = Y0+(Y1-Y0)*duct_
    for a, b in runs(y, 0):
        bb('ogris', a+.2, y-.32, z-.62, b-.2, y+.32, z-.2, .03, tint=(.75, .77, .82)); m = max(1, int((b-a)/1.5))
        for i in range(m+1): u = a+.25+(b-a-.5)*i/m; bb('orail', u-.03, y-.36, z-.66, u+.03, y+.36, z-.16, 0, tint=(2, 2, 2))
        for i in range(m): u = a+.25+(b-a-.5)*(i+.5)/m; bb('odark', u-.28, y-.2, z-.69, u+.28, y+.2, z-.62, .01) if i % 2 else None; [bb('orubber', u-.24, y-.17+j*.075, z-.7, u+.24, y-.13+j*.075, z-.685, 0) for j in range(5)] if i % 2 else None
    y = Y0+(Y1-Y0)*tray
    for a, b in runs(y, 0):
        [bb('orail', a+.2, y+f*.22-.012, z-.5, b-.2, y+f*.22+.012, z-.4, 0, tint=(2, 2, 2)) for f in (-1, 1)]; m = int((b-a)/.7); [bb('orail', a+.3+i*.7, y-.22, z-.5, a+.34+i*.7, y+.22, z-.48, 0, tint=(2, 2, 2)) for i in range(m)]; [tube('orubber' if j % 3 else 'olaq', [(a+.2, y-.15+j*.075, z-.455), (b-.2, y-.15+j*.075, z-.455)], .026, 5, tint=(2.5, 2.5, 2.5) if j % 3 else (.05, .12, .35)) for j in range(5)]
        [tube('orail', [(u, y+f*.22, z-.45), (u, y+f*.22, z)], .01, 4) for u in [a+.6+i*2.2 for i in range(int((b-a-.8)/2.2)+1)] for f in (-1, 1)]
def anneau(x, y, z, R=1.6, m='owhite', kind='int'):      # couronne lumineuse suspendue
    lathe('orail', x, y, z, [(R, 0), (R+.04, .04), (R+.04, .2), (R-.34, .2), (R-.34, .04), (R-.3, 0)], 40); lathe(m, x, y, z-.012, [(R-.28, .02), (R-.15, 0), (R-.02, .02)], 40); [tube('orail', [(x+(R-.15)*math.cos(t), y+(R-.15)*math.sin(t), z+.2), (x+(R-.15)*math.cos(t), y+(R-.15)*math.sin(t), z+.9)], .012, 4) for t in (0, 2.1, 4.2)]; light(kind, x, y, z-.4) if kind else None
def lisere(P, d=1.25, w=.1): Q = offset(P, -d); [line(*a, *b, w, z=.03) for a, b in zip(Q, Q[1:]+Q[:1])]       # bande jaune de sécurité le long des murs
def pilier(x, y, H, led='oblue'):      # poteau d'acier : semelle, ailes, néon et bande de chantier
    cb('odark', x, y, .02, .3, .3, H, .02); [bb('orail', x+e*.17-.02, y-.2, .02, x+e*.17+.02, y+.2, H, 0) for e in (-1, 1)]; cb('orail', x, y, .02, .52, .52, .05, .01); cb('oyellow', x, y, .1, .43, .43, .5, .01); [bb('orubber', x-.22, y-.22, .2+j*.16, x+.22, y+.22, .27+j*.16, 0) for j in range(3)]; [bb(led, x-.03, y+f*.155-.01, 1.2, x+.03, y+f*.155+.01, 2.6, 0) for f in (-1, 1)]
# ---------- allègement : faces jamais visibles ----------
def elague(loin='loin', creux=()):      # retire les faces noyées dans un volume plein ou posées à moins de 3 cm d'un sol ; creux = matières qui ne cachent rien
    from mathutils.bvhtree import BVHTree
    V, F = [], []
    for m, P in B.items():
        if m in K.VEGETAL or m in creux: continue
        for q, *_ in P: F.append(range(len(V), len(V)+len(q))); V += q
    arbre, n0, n1 = BVHTree.FromPolygons(V, F), 0, 0
    def noye(o, n, t):      # dans un volume : trois rayons écartés rencontrent chacun un envers de face
        for d in (n, (n+t*.6).normalized(), (n-t*.45+n.cross(t)*.5).normalized()):
            h = arbre.ray_cast(o, d, 40.)
            if h[0] is None or h[1].dot(d) <= .02: return False
        return True
    for m, P in B.items():
        if m in K.VEGETAL or m in ('oglass', 'oglassv', 'ocrystal', 'orayon', 'otache', 'osea', 'ocity', 'omark'): continue
        G = []
        for f in P:
            q = f[0]; n0 += len(q)-2; n = (q[1]-q[0]).cross(q[-1]-q[0]); c = sum(q, Vector())/len(q)
            if n.length < 1e-9 or K.region(c) == loin: G.append(f); continue
            n.normalize(); t = (q[1]-q[0]).normalized(); S = [c]+[p.lerp(c, .04) for p in q]+[((a+b)/2).lerp(c, .04) for a, b in zip(q, q[1:]+q[:1])]
            sol = n.z < -.99 and all((h := arbre.ray_cast(p+n*.0008, n, .03))[0] is not None and h[1].z > .9 for p in S)
            if sol or all(noye(p+n*.0015, n, t) for p in S): n1 += len(q)-2
            else: G.append(f)
        P[:] = G
    print('CITY faces cachées retirées :', n1, 'triangles sur', n0)
