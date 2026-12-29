"""blender -b --factory-startup --python blender_weapon.py -- nom sortie.glb : armes modélisées à la main (aucune image requise).
Cotes en cm : x = vers le canon, z = haut, y = épaisseur ; l'origine est au creux de la main. GLB : canon +Z, Y haut."""
import bpy, bmesh, sys, math, os
from mathutils import Vector
name, out = sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; PARTS = []; MATS = {}; SIGHT = {}   # SIGHT : points de visée (x, z) exportés comme nœuds, lus par ViewmodelController

def add(bm, mat, bevel=0., seg=1, smooth=40, orient=True):
    me = bpy.data.meshes.new('p'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces if orient else []); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('p', me); S.collection.objects.link(o); me.materials.append(MATS[mat])
    if bevel:
        m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(35)
    PARTS.append((o, smooth)); return o
def prism(mat, pts, w, bevel=.25, y=0., seg=1):
    """Profil latéral (x, z) extrudé sur l'épaisseur w."""
    bm = bmesh.new(); L, R = [[bm.verts.new((x, y+s*w/2, z)) for x, z in pts] for s in (-1, 1)]; n = len(pts)
    bm.faces.new(L); bm.faces.new(R[::-1])
    for i in range(n): bm.faces.new((L[i], R[i], R[(i+1) % n], L[(i+1) % n]))
    return add(bm, mat, bevel, seg)
def box(mat, x0, x1, z0, z1, w, bevel=.15, y=0.): return prism(mat, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], w, bevel, y)
def sideprism(mat, pts, w, t=.25, bevel=0.):
    """Même détail plaqué sur les deux flancs d'une pièce d'épaisseur w."""
    for s in (-1, 1): prism(mat, pts, t*2, bevel, s*w/2)
def sides(mat, x0, x1, z0, z1, w, t=.25, bevel=0.): sideprism(mat, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], w, t, bevel)
def cyl(mat, x0, x1, z, r, r2=None, y=0., n=18, bevel=0., hole=0.):
    bm = bmesh.new(); r2 = r if r2 is None else r2; ring = lambda x, q: [bm.verts.new((x, y+q*math.cos(2*math.pi*i/n), z+q*math.sin(2*math.pi*i/n))) for i in range(n)]
    A, B = ring(x0, r), ring(x1, r2); bm.faces.new(A)
    for i in range(n): bm.faces.new((A[i], B[i], B[(i+1) % n], A[(i+1) % n]))
    if hole:                                     # bouche creuse
        C, D = ring(x1, hole), ring(x1-math.copysign(min(3, abs(x1-x0)*.8), x1-x0), hole)
        for P, Q in ((B, C), (C, D)):
            for i in range(n): bm.faces.new((P[i], Q[i], Q[(i+1) % n], P[(i+1) % n]))
        bm.faces.new(D)
    else: bm.faces.new(B)
    return add(bm, mat, bevel)
def pin(mat, x, z, r, w, n=12, bevel=.06, seg=1):
    bm = bmesh.new(); A, B = [[bm.verts.new((x+r*math.cos(2*math.pi*i/n), s*w/2, z+r*math.sin(2*math.pi*i/n))) for i in range(n)] for s in (-1, 1)]
    bm.faces.new(A); bm.faces.new(B)
    for i in range(n): bm.faces.new((A[i], B[i], B[(i+1) % n], A[(i+1) % n]))
    return add(bm, mat, bevel, seg)
def rail(mat, x0, x1, z, w=2.1, step=1.6):
    box(mat, x0, x1, z, z+.45, w*.8, 0); x = x0+.2
    while x+.8 < x1: box(mat, x, x+.85, z+.4, z+.95, w, 0); x += step
def grip(mat, dark, w=3.1, z=4., h=8.2, lean=3.2):
    prism(mat, [(2.3, z), (-2.8, z), (-3.2, 1.6), (-2.4-lean*.55, -h*.55), (-2.2-lean, -h), (1.8-lean, -h-.5), (2.0-lean*.45, -h*.45), (1.7, .6)], w, .55, seg=2)
    for i in range(5): k = -1.2-i*1.15; c = -.35+k*lean/h; sides(dark, c-1.5, c+1.3, k-.28, k+.28, w, .1)
def guard(mat, x1=8.2, z=3.6, low=-.6):
    prism(mat, [(1.2, low+.1), (x1-1, low), (x1, low+1), (x1, z), (x1-.6, z), (x1-.6, low+1.2), (x1-1.3, low+.6), (1.2, low+.7)], 1.3, .1)
    prism(mat, [(3.9, z), (4.6, z), (4.5, 1.6), (5., .5), (4.4, .4), (3.7, 1.7)], .8, .1)
def mag(mat, dark, x, w, z, length, t=2.3, curve=0., ribs=5, n=6):
    F, B = [], []
    def frame(k): a = math.atan(2*curve*k/length); u = (math.cos(a), math.sin(a)); return lambda p, r: (x+curve*k*k+u[0]*p-u[1]*r, z-length*k+u[1]*p+u[0]*r)
    for i in range(n+1): q = frame(i/n); F.append(q(w/2, 0)); B.append(q(-w/2, 0))
    prism(mat, F+B[::-1], t, .25)
    for i in range(ribs): q = frame((i+1.2)/(ribs+1)); sideprism(dark, [q(-w*.36, -.22), q(w*.36, -.22), q(w*.36, .22), q(-w*.36, .22)], t, .09)
    q = frame(1); prism(dark, [q(-w/2-.3, -.7), q(w/2+.3, -.7), q(w/2+.3, .3), q(-w/2-.3, .3)], t+.5, .2)
def reddot(x, z):
    """Viseur point rouge ouvert : on voit la cible à travers la fenêtre (le point lumineux est ajouté par le jeu)."""
    box('steel', x-2.4, x+2.4, z, z+.9, 2.6, .15); box('poly', x-1.9, x+2.2, z+.7, z+1.2, 4.1, .12)
    for s in (-1, 1): prism('poly', [(x-1.9, z+1), (x+2.2, z+1), (x+2.2, z+4.2), (x+1.6, z+4.7), (x-1.2, z+4.7), (x-1.9, z+4)], .4, .1, y=s*1.85)
    box('poly', x-1.2, x+1.6, z+4.35, z+4.75, 4.1, .12); box('glow', x+1.2, x+1.6, z+1.15, z+1.3, .8, 0); SIGHT['SightLens'] = (x-1.9, z+2.75)
def irons(rear, front, zr, zf, top, gap=.5, post=.3):
    """Hausse à cran + guidon à point lumineux, leurs sommets à la même hauteur `top`."""
    box('steel', rear-.9, rear+.9, zr, top-1., 2.6, .1)
    for s in (-1, 1): box('steel', rear-.7, rear+.7, top-1.1, top, .75, .06, s*(gap+.375)); box('glow', rear-.76, rear-.68, top-.55, top-.25, .3, 0, s*(gap+.375))
    prism('steel', [(front-.9, zf), (front+.9, zf), (front+.4, top), (front-.4, top)], post*2, .04); box('glow', front-.75, front-.4, top-.42, top-.02, post*1.5, 0)
    SIGHT['SightRear'] = (rear, top-.12); SIGHT['SightFront'] = (front, top-.12)
def scope(x0, x1, z, r, bell, zr):
    SIGHT['SightLens'] = (x0, z); L = x1-x0; cyl('poly', x0+L*.18, x1-L*.3, z, r, bevel=.05); cyl('poly', x1-L*.32, x1-L*.2, z, r, bell); cyl('poly', x1-L*.2, x1, z, bell, hole=bell*.84)
    cyl('poly', x0+L*.2, x0+L*.12, z, r, r*1.3); cyl('poly', x0+L*.12, x0, z, r*1.3, hole=r*1.05); m = x0+L*.42
    cyl('glow', x1-2.6, x1-2.3, z, bell*.84); cyl('glow', x0+2.2, x0+2.5, z, r*1.04); cyl('accent', x1-1.6, x1-.9, z, bell+.12, hole=bell*.84); cyl('steel', m-1.7, m+1.7, z, r+.35, bevel=.15)
    prism('steel', [(m-1, z), (m+1, z), (m+1, z+r+1.6), (m-1, z+r+1.6)], 2., .3); box('steel', m-1, m+1, z-1, z+1, 2*r+3., .3)
    for c in (x0+L*.27, x0+L*.6): prism('steel', [(c-1.2, zr), (c+1.2, zr), (c+1., z+.6), (c-1., z+.6)], 2.4, .2); cyl('steel', c-.9, c+.9, z, r+.4, bevel=.1)

# ---------- Les armes ----------
def loft(mat, secs, bevel=.15, seg=2):
    """Sections (x, [(y, z)…]) reliées : pièces à pans coupés."""
    bm = bmesh.new(); R = [[bm.verts.new((x, y, z)) for y, z in q] for x, q in secs]; n = len(R[0]); bm.faces.new(R[0]); bm.faces.new(R[-1])
    for a, b in zip(R, R[1:]):
        for i in range(n): bm.faces.new((a[i], b[i], b[(i+1) % n], a[(i+1) % n]))
    return add(bm, mat, bevel, seg)
def octo(w, z0, z1, c=1.): h = w/2; return [(-h+c, z0), (h-c, z0), (h, z0+c), (h, z1-c), (h-c, z1), (-h+c, z1), (-h, z1-c), (-h, z0+c)]
def cut(o, *tools):
    """Évide une pièce (avant son chanfrein) ; les outils disparaissent."""
    for t in tools:
        PARTS[:] = [q for q in PARTS if q[0] is not t]; t.modifiers.clear(); CUTTERS.append(t)
        m = o.modifiers.new('c', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.solver = 'EXACT'; m.object = t; o.modifiers.move(len(o.modifiers)-1, 0)
CUTTERS = []; REF = {}
def screw(x, z, r, w): pin('steel', x, z, r, w, 16, .07, 2); pin('dark', x, z, r*.5, w+.03, 6, 0)
def text(mat, body, x, z, size, y, right):
    """Marquage peint ; right : flanc droit de l'arme (y < 0)."""
    c = bpy.data.curves.new('t', 'FONT'); c.body = body; c.size = size; c.extrude = .02; c.resolution_u = 2; c.space_character = 1.1; t = bpy.data.objects.new('t', c); S.collection.objects.link(t); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t); k = 1 if right else -1; bm = bmesh.new(); bm.from_mesh(me)
    for v in bm.verts: a, b, d = v.co; v.co = (x+k*a, -k*(y+d), z+b)
    add(bm, mat, smooth=20, orient=False)               # la police sort déjà orientée ; recalculer retournait des lettres
def pistolgrip(mat):
    prism(mat, [(2.4, 4.2), (-3., 4.2), (-3.6, 2.2), (-2.7, .4), (-4.3, -5.), (-5.5, -8.), (-1.4, -8.7), (-.4, -5.4), (.7, -2.2), (.5, -1.2), (1.7, .8)], 3.1, .85, seg=3)
    sideprism('rubber', [(.1, -.6), (-2.2, -.2), (-3.9, -5.), (-4.7, -7.4), (-1.9, -7.9), (-1.1, -5.3), (0, -2.2)], 3.1, .12, .1); prism('rubber', [(-2.65, .2), (-3.05, .1), (-5.75, -7.8), (-5.2, -7.8)], 1.9, .15); prism(mat, [(-5.8, -8.), (-1.1, -8.8), (-1.2, -9.4), (-6., -8.6)], 3.2, .2, seg=2)
def toprail(mat, x0, x1):
    loft(mat, [(x0, octo(1.7, 12.4, 13., .1)), (x1, octo(1.7, 12.4, 13., .1))], 0); tooth = [(-.75, 12.9), (.75, 12.9), (1.06, 13.15), (.8, 13.45), (-.8, 13.45), (-1.06, 13.15)]
    for i in range(int(x1-x0)): loft(mat, [(x0+.1+i, tooth), (x0+.63+i, tooth)], .03, 1)
def ar15():
    # boîtier inférieur, puits de chargeur, renfort arrière
    prism('shell', [(-5.6, 5.8), (-5.6, 7.05), (15, 7.05), (15, 3.6), (7.4, 3.6), (4.6, 4.), (-3, 4.), (-4.4, 4.7)], 3.3, .3, seg=2)
    prism('shell', [(7.7, 5.9), (15.1, 5.9), (15.2, 1.9), (14.6, 1.4), (8.4, 1.7), (7.6, 2.4)], 3.9, .4, seg=2); prism('shell', [(8.1, 1.5), (15.1, 1.2), (15.2, 1.9), (8., 2.3)], 4.2, .15, seg=2)
    prism('shell', [(-8.6, 6.8), (-9.2, 9.), (-8.8, 11.5), (-6, 11.7), (-5, 7.05), (-5.2, 5.4), (-6.4, 5.6)], 3.3, .45, seg=2)
    text('mark', 'AR-15', 14.4, 4.0, 1.35, 1.96, False); text('mark', 'CAL 5.56 MM', 14.3, 3.25, .55, 1.96, False); text('mark', 'AR-15', 8.6, 3.7, 1.35, 1.96, True)
    # boîtier supérieur : éjection à droite, arrêtoirs, poussoir
    up = loft('shell', [(-6.2, octo(3.2, 7.2, 12.4, .8)), (-5.4, octo(3.6, 7.05, 12.55, .9)), (17, octo(3.6, 7.05, 12.55, .9))], .16)
    cut(up, box('dark', 3.4, 11.4, 8.7, 10.9, 1.3, 0, -1.9), box('dark', 1.6, 13.8, 8.5, 11.1, .2, 0, 1.8))
    cyl('steel', 3.2, 11.6, 9.8, .98, y=-.75, n=24); cyl('dark', 6.4, 6.9, 9.8, 1.03, y=-.75, n=24); box('brass', 8., 10.4, 9.5, 10.1, .4, .12, -1.6)
    prism('shell', [(3.2, 8.6), (11.6, 8.6), (11.6, 7.7), (3.2, 7.7)], .26, .06, y=-1.92); cyl('steel', 3, 11.8, 8.65, .18, y=-1.95, n=10); prism('shell', [(.6, 8.6), (3., 9.), (3., 10.8), (1.8, 11.)], 1., .25, y=-1.9, seg=2)
    cyl('steel', -4.6, -.6, 10., .75, y=-2., n=20, bevel=.1); cyl('steel', -5.3, -4.5, 10., .95, y=-2., n=20, bevel=.12)
    prism('shell', [(2.2, 8.8), (13.2, 8.8), (13.2, 9.1), (2.2, 9.1)], .16, .03, y=1.76); text('mark', 'CARABINE TACTIQUE', 13., 9.75, .75, 1.71, False)
    box('steel', -8.6, -5, 11.6, 12.3, 1.9, .15); loft('steel', [(-9.1, octo(5.6, 11.45, 12.45, .3)), (-7.7, octo(5.6, 11.45, 12.45, .3))], .08)
    for s in (-1, 1):
        for i in range(4): box('dark', -8.9+i*.32, -8.76+i*.32, 11.55, 12.35, .1, 0, s*2.8)
    pin('steel', -1.8, 5.5, .7, 3.95, 20, .1, 2); sideprism('steel', [(-1.8, 5.1), (1., 5.25), (1., 5.7), (-1.8, 5.95)], 3.5, .3, .08); text('mark', 'SUR', 2.2, 6.2, .42, 1.67, False); text('mark', 'FEU', 2.4, 5.2, .42, 1.67, False)
    prism('steel', [(4.6, 5.3), (6., 5.), (6.4, 6.9), (4.7, 6.9)], .5, .12, y=1.8, seg=2); pin('steel', 6.4, 4.7, .55, 3.7, 18, .1, 2)
    for x, z in ((-3.9, 6.2), (13.9, 6.4), (2.9, 4.9)): screw(x, z, .42, 3.6)
    # garde-main : fentes longues, canon visible
    hg = loft('accent', [(17.4, octo(5., 6.4, 12.7, 1.4)), (45.6, octo(5., 6.4, 12.7, 1.4))], .16)
    cut(hg, cyl('dark', 18.6, 47, 9.6, 2., n=28), *[prism('dark', [(x, 9.), (x+.5, 8.5), (x+3.9, 8.5), (x+4.4, 9.), (x+4.4, 10.), (x+3.9, 10.5), (x+.5, 10.5), (x, 10.)], 9, 0) for x in (19.6, 25.6, 31.6, 37.6)], *[box('dark', 43.2, 44.4, 7.8, 11.2, 9, 0)])
    loft('shell', [(16.6, octo(4.6, 6.6, 12.5, 1.3)), (18.4, octo(5.4, 6.1, 12.8, 1.5))], .14)
    for i in range(7): box('dark', 16.9+i*.0, 17.1, 7+i*.75, 7.4+i*.75, 5.0, 0)
    for x, z in ((24.8, 7.6), (36.8, 7.6), (18.9, 11.5)): screw(x, z, .3, 5.1)
    # canon, emprunt de gaz, cache-flamme
    cyl('steel', 16, 57, 9.6, .95, n=28); cyl('steel', 17, 44, 11.2, .28, n=12); cyl('steel', 46.4, 49.4, 9.6, 1.45, n=28, bevel=.12); box('steel', 46.8, 49, 10.4, 11.7, 1.4, .25)
    mz = cyl('shell', 56, 62.8, 9.6, 1.5, n=32, bevel=.14); cut(mz, cyl('dark', 57.4, 64, 9.6, .85, n=24), *[box('dark', 57.8+i*1.5, 58.6+i*1.5, 8.9, 10.3, 6, 0) for i in range(3)], *[box('dark', 57.8+i*1.5, 58.6+i*1.5, 10, 13, .8, 0) for i in range(3)])
    cyl('steel', 55.6, 56.4, 9.6, 1.3, n=6, bevel=.08); cyl('steel', 62, 62.3, 9.6, 1.58, n=32, hole=1.1); cyl('steel', 56.7, 57.1, 9.6, 1.6, n=32)
    # poignée avant inclinée
    fg = prism('poly', [(25.4, 6.5), (41.6, 6.5), (41.6, 5.7), (39.6, 5.1), (30.6, .4), (28.6, -.3), (27.2, .5), (26.4, 3.4)], 2.8, .5, seg=3); cut(fg, prism('dark', [(29.2, 4.9), (36.4, 4.9), (30.6, 1.9), (29.5, 2.4)], 6, 0)); sideprism('rubber', [(30.4, .95), (38.6, 5.2), (39.5, 5.45), (31., 1.55)], 2.8, .06)
    for x in (27.4, 40.): screw(x, 5.75, .32, 2.95)
    # lampe sur le flanc gauche
    y = 3.75; cyl('shell', 30.6, 42, 11., 1.2, y=y, n=28); cyl('shell', 41.6, 46.8, 11., 1.45, 1.75, y=y, n=32, bevel=.1, hole=1.45); cyl('glow', 45.6, 45.8, 11., 1.42, y=y, n=28); cyl('rubber', 29.6, 30.8, 11., 1.05, y=y, n=24, bevel=.15)
    for i in range(6): cyl('steel', 42.3+i*.55, 42.55+i*.55, 11., 1.58+i*.03, y=y, n=28)
    for x in (32.6, 38.4): box('poly', x, x+1.5, 9.7, 12.3, 1.9, .2, 2.75); cyl('poly', x, x+1.5, 11., 1.42, y=y, n=28, bevel=.1)
    # chargeur, poignée, pontet
    mag('poly', 'shell', 11.6, 5.7, 4.6, 16.6, 2.5, 3., 6, 12); pistolgrip('accent'); guard('shell', 8., 4.2)
    # crosse triangulaire ajourée
    cyl('steel', -20, -8.6, 9.8, 1.4, n=28); cyl('steel', -9.9, -8.7, 9.8, 1.85, n=16, bevel=.12)
    st = prism('accent', [(-12.4, 12.), (-25.4, 12.5), (-27, 11.7), (-27, -1.2), (-24.8, -1.7), (-22.8, 1.4), (-12.4, 7.2)], 3.7, .6, seg=3); cut(st, prism('dark', [(-17.2, 7.3), (-24.2, 7.6), (-24.2, 3.1), (-23.4, 2.9)], 6, 0))
    sideprism('dark', [(-14, 8.6), (-24.4, 8.8), (-24.8, 9.2), (-24.4, 9.6), (-14, 9.4)], 3.7, .04); prism('poly', [(-13.4, 7.1), (-17, 5.2), (-17.4, 5.8), (-13.6, 7.9)], 2.4, .2, seg=2); pin('steel', -25.7, 4.6, .6, 3.85, 18, .08, 2); pin('dark', -25.7, 4.6, .38, 3.9, 18, 0); screw(-14.3, 11., .32, 3.8)
    prism('rubber', [(-26.8, -1.2), (-26.8, 11.8), (-27.9, 11.5), (-28.4, 5.4), (-28., -1.)], 3.5, .35, seg=2)
    for i in range(10): box('rubber', -28.5, -27.7, -.2+i*1.1, .35+i*1.1, 3.1, .12)
    # rail, viseur holographique, hausse et guidon rabattus
    toprail('shell', -5.4, 45.2); box('steel', 7.6, 18.2, 13.4, 14.3, 2.9, .15); loft('poly', [(7.8, octo(3.9, 14., 16.2, .5)), (18., octo(3.9, 14., 16.2, .5))], .2, 2)
    hood = loft('poly', [(9.8, octo(4.9, 15.2, 20.2, .9)), (16.2, octo(4.9, 15.2, 20.2, .9)), (17., octo(4.7, 15.2, 19.6, .9))], .16); cut(hood, box('dark', 5, 22, 16.35, 19.5, 3.9, 0))
    b = cyl('poly', 16.4, 19.6, 15., 1.15, y=0, n=24, bevel=.15); SIGHT['SightLens'] = (9.8, 17.92); screw(9.4, 14.9, .34, 4.); screw(16.6, 14.9, .34, 4.); pin('steel', 13, 13.9, .5, 3.6, 18, .08, 2)
    for i in range(2): pin('rubber', 10.9+i*1.7, 15.3, .42, 4.15, 16, .08, 2)
    text('mark', 'HOLO', 15.7, 17.5, .85, 2.45, False)
    for a in (41, -5): box('poly', a, a+3.2, 13.35, 13.95, 1.9, .12); pin('steel', a+.5, 13.75, .28, 2.3)
def raptor():
    # boîtier inférieur, puits de chargeur évasé
    lo = REF['lo'] = prism('poly', [(-6.4, 3.5), (14.4, 3.5), (14.9, 7.05), (-8.2, 7.05), (-7.6, 5)], 4., .32, seg=2); cut(lo, box('dark', -5, 5.4, 4.5, 6.4, .7, 0, 2.05), box('dark', -5, 5.4, 4.5, 6.4, .7, 0, -2.05))
    prism('poly', [(6.2, 1.7), (15.1, 1.2), (15., 4.8), (6.3, 4.8)], 4.3, .35, seg=2); prism('steel', [(6., 1.5), (15.3, 1.), (15.3, 1.7), (6., 2.2)], 4.6, .15, seg=2)
    for i in range(5): sides('dark', 7.4+i*1.4, 7.95+i*1.4, 2.6, 4.3, 4.3, .05)
    # boîtier supérieur : fenêtre d'éjection à droite, plaque gravée à gauche
    up = REF['up'] = loft('shell', [(-9.6, octo(3.7, 7.7, 11.7, .8)), (-7.6, octo(4.6, 7.05, 12.55, .95)), (20.4, octo(4.6, 7.05, 12.55, .95)), (21.6, octo(4.3, 7.3, 12.4, .95))], .16)
    cut(up, box('dark', 4.6, 12.6, 8.8, 11.1, 1.6, 0, -2.4), box('dark', 3.2, 14.6, 8.7, 11.2, .24, 0, 2.3), *[prism('dark', [(-6.6+i*.9, 8.4), (-6.2+i*.9, 8.4), (-5.6+i*.9, 11.2), (-6.0+i*.9, 11.2)], .36, 0, s*2.3) for i in range(5) for s in (-1, 1)])
    cyl('steel', 4.4, 12.8, 9.9, 1., y=-1.25, n=24); cyl('dark', 7.6, 8.1, 9.9, 1.05, y=-1.25, n=24); box('brass', 9.2, 11.6, 9.55, 10.25, .5, .15, -2.05)
    prism('steel', [(4.4, 8.75), (12.8, 8.75), (12.8, 7.9), (4.4, 7.9)], .28, .06, y=-2.4); cyl('steel', 4.2, 13, 8.8, .2, y=-2.45, n=10)
    prism('steel', [(12.9, 8.9), (14.8, 9.4), (14.8, 10.4), (12.9, 11.)], .9, .18, y=-2.3, seg=2)
    text('mark', 'RAPTOR X5', 14.1, 9.62, 1.45, 2.19, False); text('mark', 'CAL 5.56  NO 0457', 14.0, 8.98, .5, 2.19, False); text('mark', 'X5', -.6, 9.3, 1.7, 2.3, True)
    # levier d'armement, sélecteur, arrêtoirs, axes
    box('steel', -11.4, -6., 11.5, 12.3, 2.2, .15); loft('steel', [(-11.8, octo(5.4, 11.35, 12.45, .3)), (-10.3, octo(5.4, 11.35, 12.45, .3))], .08)
    for s in (-1, 1):
        for i in range(4): box('dark', -11.6+i*.35, -11.45+i*.35, 11.5, 12.3, .1, 0, s*2.7)
    pin('steel', -2.8, 5.5, .75, 4.7, 20, .1, 2); sideprism('steel', [(-2.8, 5.1), (.1, 5.25), (.1, 5.7), (-2.8, 5.95)], 4.2, .32, .08); sideprism('accent', [(-.5, 5.35), (0, 5.35), (0, 5.6), (-.5, 5.6)], 4.2, .36)
    prism('steel', [(5.7, 4.9), (7.4, 4.9), (7.6, 6.7), (5.4, 6.7)], .5, .12, y=2.15, seg=2); pin('steel', 6.7, 5.5, .62, 4.55, 18, .1, 2)
    for x, z in ((-6.3, 5.8), (13.4, 6.1)): screw(x, z, .52, 4.35)
    sides('glow', -5.4, 2.6, 7.45, 7.7, 4.6, .05)
    # garde-main à pans, évidé : le canon se voit dans les fentes
    hg = REF['hg'] = loft('accent', [(21.2, octo(5.2, 6., 12.7, 1.45)), (38.6, octo(4.9, 6.7, 12.7, 1.4)), (42.6, octo(4., 7.7, 12.2, 1.1))], .16)
    cut(hg, cyl('dark', 22.4, 44, 9.75, 1.95, n=28), *[prism('dark', [(x, 8.35), (x+2.7, 8.35), (x+3.6, 10.9), (x+.9, 10.9)], 9, 0) for x in (23.6, 27.7, 31.8, 35.9)], *[box('dark', x, x+2.8, 4, 8.4, 1.05, 0) for x in (23.8, 28.6, 33.4)])
    loft('shell', [(20.6, octo(5., 6.2, 12.5, 1.3)), (22.3, octo(5.5, 5.8, 12.9, 1.5))], .14)
    for x, z in ((23.05, 7.6), (23.05, 11.6), (40.4, 9.7)): screw(x, z, .36, 5.3 if x < 30 else 4.62)
    sideprism('glow', [(24, 7.62), (37.6, 7.95), (37.6, 8.12), (24, 7.8)], 5.02, .05)
    # canon, emprunt de gaz, frein de bouche percé
    cyl('steel', 20, 50.4, 9.9, .98, n=28); cyl('steel', 20, 43.6, 11.35, .3, n=12); cyl('steel', 42.4, 44.8, 9.9, 1.75, 1.55, n=28, bevel=.12); box('steel', 42.7, 44.6, 10.6, 12.1, 1.5, .25)
    for i in range(3): cyl('steel', 45.6+i*1., 46+i*1., 9.9, 1.12, n=28)
    mz = cyl('poly', 48.6, 56, 9.9, 1.72, n=32, bevel=.14); cut(mz, cyl('dark', 50, 57, 9.9, .95, n=24), *[box('dark', 50.6+i*1.75, 51.5+i*1.75, 9.2, 10.6, 6, 0) for i in range(3)], *[box('dark', 50.6+i*1.75, 51.5+i*1.75, 10.6, 13, .9, 0) for i in range(3)])
    cyl('steel', 48.2, 49., 9.9, 1.45, n=6, bevel=.08); cyl('accent', 55.05, 55.35, 9.9, 1.76, n=32, hole=1.2)
    # chargeur courbe
    mag('poly', 'steel', 10.6, 5.5, 5, 17, 2.7, 5.5, 6, 12)
    # poignée : quadrillage caoutchouc, pontet, détente
    (rgrip if RICH else pistolgrip)('poly')
    guard('steel', 7.4)
    # crosse télescopique ajourée
    cyl('steel', -21, -9, 9.8, 1.42, n=28); cyl('steel', -10.6, -9.2, 9.8, 1.95, n=20, bevel=.12)
    for i in range(4): box('dark', -12.6-i*.01+i*.45, -12.4+i*.45, 8.2, 8.5, .8, 0)
    st = REF['st'] = prism('shell', [(-13.2, 12.1), (-26.2, 12.7), (-28.5, 11.8), (-28.5, .9), (-26.4, .2), (-20.6, 4.9), (-13.2, 7.2)], 3.7, .55, seg=3); cut(st, prism('dark', [(-20.4, 6.7), (-26.5, 7.3), (-26.5, 3.), (-25.7, 2.5)], 6, 0), *[box('dark', -16.6-i*1.3, -16-i*1.3, 11.1, 14, 6, 0) for i in range(3)])
    sideprism('accent', [(-15, 8.2), (-25.8, 8.6), (-26.6, 9.6), (-25.8, 10.6), (-15, 10.4)], 3.7, .14, .1); screw(-14.3, 9.5, .4, 3.95); screw(-24.6, 9.6, .4, 4.02); pin('dark', -27.3, 4.4, .55, 3.74, 18, 0); pin('steel', -16.4, 6.95, .5, 3.9, 16, .08, 2)
    prism('rubber', [(-28.3, .9), (-28.3, 11.9), (-29.4, 11.6), (-29.9, 6.4), (-29.5, 1.1)], 3.5, .35, seg=2)
    for i in range(8): box('rubber', -30., -29.2, 2.2+i*1.15, 2.75+i*1.15, 3.1, .12)
    # rail continu, viseur, organes de visée rabattus
    toprail('shell', -7.4, 40.6)
    reddot(3, 13.4); cyl('poly', 3.4, 4.8, 15., .5, y=-2.2, n=16, bevel=.08); screw(1.2, 13.85, .38, 3.3); screw(4.8, 13.85, .38, 3.3)
    for a in (37, -6.6): box('poly', a, a+3.2, 13.35, 13.95, 1.9, .12); pin('steel', a+.5, 13.75, .28, 2.3)
def hornet():
    prism('accent', [(-11, 5), (-11.5, 9.5), (-9, 12), (20, 12), (23.5, 9.8), (23.5, 7.2), (21, 4.2), (-6, 3.6)], 4.8, .7, seg=2); prism('poly', [(-8, 7.6), (24.2, 7.6), (24.2, 9.3), (-8, 9.3)], 5.1, .2)
    cyl('steel', 23, 28, 8.6, 1.); cyl('poly', 25, 31, 8.6, 1.9, bevel=.2, hole=.85)
    for i in range(2): sides('dark', 26.3+i*2, 27.3+i*2, 7.9, 9.3, 3.6, .15)
    grip('poly', 'dark', 3.2); guard('poly', 8.4); mag('poly', 'dark', 10.6, 4.4, 5, 16, 2.6, 1.2, 6); prism('poly', [(8, 2.4), (13.4, 2.4), (13.8, 5), (7.8, 5)], 3.9, .3)
    prism('poly', [(16.4, 4.6), (20.4, 4.6), (20, -2.4), (18.6, -3.4), (17, -2.6)], 2.9, .5, seg=2)
    for s in (-1, 1): box('steel', -20, -8, 9.9, 10.7, .8, .1, s*1.7)
    prism('poly', [(-20, 11.6), (-22, 11.6), (-22.6, 10.6), (-22.6, 1.8), (-21.6, 1), (-20, 1.8)], 4.2, .4); box('dark', -23.2, -22.4, 1.8, 11, 3.8, .2)
    for i in range(4): x = -8.5+i*2.6; sideprism('dark', [(x, 4.7), (x+1.3, 4.7), (x+2.3, 7.1), (x+1, 7.1)], 4.8, .1)
    for i in range(3): x = 13+i*2.6; sideprism('dark', [(x, 5.4), (x+1.2, 5.4), (x+1.8, 7), (x+.6, 7)], 4.8, .1)
    rail('steel', -6, 19, 11.9); reddot(2, 12.8); sides('steel', 4.5, 10, 9.9, 11, 4.8, .15); sides('glow', -6, 3, 8.25, 8.65, 5.1, .1); sides('glow', 12, 22, 8.25, 8.65, 5.1, .1)
    for x, z in ((-5, 10.6), (15, 10.6)): pin('steel', x, z, .5, 5.05)
def storm():
    prism('shell', [(-10, 7), (-10.6, 11), (-8, 13), (26, 13), (30, 11.4), (30, 8), (27, 6.4), (16, 6.4), (14, 4), (-6, 4)], 4.8, .6, seg=2)
    prism('accent', [(12, 9.4), (31, 9.4), (32.4, 10.6), (30, 13.4), (14, 13.4)], 5.3, .5, seg=2); prism('accent', [(-10.9, 9), (-2, 9), (0, 11), (-1.6, 13.3), (-8.4, 13.3), (-11, 11.4)], 5.2, .4)
    cyl('steel', 30, 36, 9.6, 1.1); cyl('poly', 32, 46, 9.6, 2.1, bevel=.25, hole=.9)
    for i in range(4): cyl('steel', 34+i*3, 34.7+i*3, 9.6, 2.25)
    grip('poly', 'dark'); guard('poly', 7.4); mag('steel', 'dark', 10.8, 6.6, 5.4, 21, 3.3, 2.4, 7); prism('poly', [(6.6, 2.2), (15.4, 2.2), (16, 6), (6.4, 6)], 4.6, .4)
    prism('poly', [(20, 6.6), (25, 6.6), (24, .2), (22.6, -.6), (21, .2)], 3., .5, seg=2)
    prism('steel', [(-10, 11.4), (-24, 11.4), (-24, 10), (-10, 10)], 1.8, .2); prism('poly', [(-18, 12.4), (-25, 12.6), (-26.6, 11.4), (-26.6, 2), (-24.6, 1.2), (-23, 7), (-18, 9.4)], 3.4, .5, seg=2); box('dark', -27.4, -26.4, 2, 11.8, 3.2, .25)
    rail('steel', -7, 13, 12.9); reddot(3, 13.8); sides('dark', 1.5, 9.5, 8.6, 10.8, 4.8, .1); sides('steel', 2.4, 9, 9.1, 10.3, 4.8, .2)
    sideprism('glow', [(14.5, 10.9), (28.5, 10.9), (28.9, 11.4), (14.9, 11.4)], 5.3, .12); sides('glow', -8.6, -2.6, 10.8, 11.2, 5.2, .12)
    for i in range(3): sideprism('dark', [(17+i*3.6, 7.2), (19+i*3.6, 7.2), (20+i*3.6, 8.8), (18+i*3.6, 8.8)], 4.8, .1)
    for x, z in ((-4, 6), (13.4, 7.2)): pin('steel', x, z, .5, 5.)
def phantom():
    prism('shell', [(-12, 4.4), (22, 4.4), (40, 6.2), (42, 7.6), (40, 9.2), (-12, 9.2)], 5., .7, seg=2); prism('steel', [(-10, 9), (22, 9), (23, 10), (22, 12), (-9, 12), (-10.6, 11)], 4., .4)
    prism('shell', [(-11, 4.4), (-11, 9.2), (-20, 11.6), (-39, 11.8), (-41, 10.8), (-41, -1), (-38, -2), (-32, .4), (-24, 1.2), (-17, 2.8)], 4., .7, seg=2); box('dark', -42.6, -40.9, -1, 11, 4., .4)
    prism('dark', [(-19, 5), (-33, 3.6), (-35, 5.6), (-33, 7.4), (-20, 7.6)], 4.15, .15); prism('accent', [(-22, 11.4), (-36, 11.6), (-36, 13.2), (-34.6, 13.8), (-23.6, 13.6)], 3.2, .4)
    cyl('steel', 22, 78, 10.4, 1.5, 1.2, n=20); cyl('steel', 22, 34, 10.4, 1.9, 1.7, n=20)
    for i in range(6): a = i*math.pi/3; cyl('dark', 40, 65, 10.4+1.05*math.sin(a), .55, .5, y=1.05*math.cos(a), n=6)
    cyl('poly', 73, 84, 10.4, 2.1, bevel=.25, hole=.9)
    for i in range(3): sides('dark', 75+i*2.8, 76.7+i*2.8, 9.5, 11.3, 4., .2)
    grip('poly', 'dark', 3.3); guard('steel', 8.2, 4.4); mag('poly', 'dark', 12.6, 8, 5, 7.6, 3., 0, 2)
    rail('steel', -9, 22, 11.9); scope(-13, 25, 17.2, 1.75, 3.1, 12.6)
    box('steel', 0, .9, 9.6, 10.8, 7., .2); cyl('steel', -.4, 1.4, 9.6, .9, y=-3.9, bevel=.3)
    for s in (-1, 1): prism('steel', [(40, 5.4), (39, 4.4), (17.4, 2.6), (17, 3.4), (38, 6.4)], .9, .15, y=s*2.2); box('dark', 15.6, 17.8, 2.2, 4., 1.4, .2, y=s*2.2)
    box('steel', 37, 40.6, 4.6, 7, 5.2, .3); sideprism('glow', [(2, 6.7), (36, 7.6), (36, 8.), (2, 7.2)], 5., .12); sideprism('accent', [(-9, 5.4), (0, 5.4), (1.4, 8.2), (-8, 8.2)], 5., .15); sideprism('glow', [(-22, 9.6), (-37, 9.9), (-37, 10.3), (-22, 10.)], 4., .12)
    for i in range(5): sideprism('dark', [(18+i*3.6, 5.6), (19.6+i*3.6, 5.6), (20.2+i*3.6, 6.5), (18.6+i*3.6, 6.5)], 5., .1)
    sides('dark', 6, 15, 10, 11.4, 4., .1); cyl('glow', 81.6, 82.1, 10.4, 2.16, hole=.9)
def specter():
    prism('shell', [(-4.4, 4.2), (-5.2, 6.4), (-4.2, 7.9), (15.6, 7.9), (16.4, 7), (16.4, 4.2)], 2.9, .35, seg=2); prism('poly', [(-4.8, 4.3), (15.8, 4.3), (15.8, 2.6), (8, 2.4), (6.6, 1.8), (-3, 1.8), (-5.4, 3.4)], 2.7, .3, seg=2)
    prism('poly', [(2.4, 2.6), (-3, 2.6), (-3.4, .6), (-5.6, -7.4), (-5.2, -8.2), (-.2, -8.6), (.3, -7.6), (1.4, -1.4)], 3., .5, seg=2); prism('steel', [(.2, -8.3), (-5.6, -7.9), (-6, -8.9), (.2, -9.5)], 2.8, .25)
    for i in range(6): k = -.4-i*1.1; c = -1.2+k*.27; sides('dark', c-1.5, c+1.4, k-.26, k+.26, 3., .1)
    guard('poly', 7.4, 2.6, -1.1); cyl('steel', 15.6, 17.4, 6.1, .85, hole=.5); cyl('dark', 15.6, 16.6, 3.5, .45)
    for i in range(6): sideprism('dark', [(-3.8+i*.75, 4.9), (-3.45+i*.75, 4.9), (-3.05+i*.75, 7.1), (-3.4+i*.75, 7.1)], 2.9, .08)
    for i in range(3): sideprism('dark', [(11.6+i*.9, 4.9), (12+i*.9, 4.9), (12.4+i*.9, 7.1), (12+i*.9, 7.1)], 2.9, .08)
    sides('steel', 2.6, 7.2, 6.2, 7.6, 2.9, .1); box('steel', 2.6, 7.2, 7.5, 7.98, 2., .05); irons(-3, 14.6, 7.7, 7.7, 9.3, .36, .2)
    sides('glow', 8.4, 14.8, 3.35, 3.6, 2.7, .08); sides('steel', -2.2, 1.8, 3.4, 3.9, 2.7, .2); pin('steel', 5.4, 3.3, .35, 2.95); pin('steel', -2.4, 2.9, .3, 2.95); prism('steel', [(-4.8, 5.6), (-6, 7.2), (-5.4, 7.5), (-4.4, 6.6)], .9, .1)
def thunderer():
    prism('shell', [(-13, 4), (-14, 8), (-12, 13), (24, 13), (26, 11), (26, 5.6), (18, 3.8)], 6., .6, seg=2); prism('steel', [(-10, 12.6), (18, 12.6), (18, 14), (15, 15.2), (-7, 15.2), (-10, 14)], 5.4, .4)
    prism('accent', [(26, 5), (47, 5.8), (49, 7.6), (47, 9.2), (26, 9.2)], 6., .7, seg=2); cyl('steel', 24, 76, 11, 1.8, 1.6, n=20); cyl('poly', 27, 58, 11, 2.7, n=12)
    for i in range(6):
        for a in (0, math.pi/2, math.pi): cyl('dark', 29.4+i*4.8, 32.2+i*4.8, 11+2.35*math.sin(a), .75, y=2.35*math.cos(a), n=8)
    cyl('accent', 57.4, 59.6, 11, 3., bevel=.2); cyl('poly', 72, 83, 11, 2.5, 2.9, bevel=.2, hole=1.2)
    for i in range(3): sides('dark', 74+i*2.8, 75.6+i*2.8, 9.9, 12.1, 4.7, .3)
    grip('poly', 'dark', 3.5, 4.6); guard('steel', 6.4, 4.4)
    pin('poly', 14, -2.6, 7.4, 7.4, 28, .6, 2); pin('steel', 14, -2.6, 5.6, 8., 24); pin('dark', 14, -2.6, 4.6, 8.3, 24); pin('accent', 14, -2.6, 2.4, 8.7, 20); pin('steel', 14, -2.6, 1., 9.1); box('poly', 9.6, 18.4, 2.6, 5.4, 5.2, .3)
    for i in range(6): a = i*math.pi/3+.5; pin('glow', 14+3.5*math.cos(a), -2.6+3.5*math.sin(a), .42, 8.55, 8, 0)
    prism('shell', [(-13, 5), (-13, 12), (-22, 12.6), (-35, 12.6), (-37, 11.4), (-37, -.6), (-34, -1.8), (-30, 1.6), (-20, 4.4)], 4.4, .7, seg=2); box('dark', -38.6, -36.9, -.6, 11.6, 4.4, .4); sideprism('dark', [(-18, 6.4), (-31, 4), (-33, 6), (-31, 9.6), (-18, 9.6)], 4.4, .12)
    prism('steel', [(18.6, 13), (20, 13), (21, 15.2), (31, 15.2), (31, 16.4), (20.2, 16.4)], 1.6, .3); rail('steel', -8, 15, 15.1); reddot(1, 16)
    for s in (-1, 1): prism('steel', [(56, 8), (55, 6.6), (33, 3.2), (32.6, 4.2), (54, 8.4)], 1., .15, y=s*2.4); box('dark', 30.6, 33.6, 2.6, 4.8, 1.7, .2, y=s*2.4)
    box('steel', 53.6, 57, 6.8, 9.4, 5.6, .3); prism('steel', [(66, 12.4), (68.4, 12.4), (67.6, 16.6), (66.8, 16.6)], .9, .1)
    sides('dark', 4, 15, 9, 11.6, 6., .12); sides('steel', 5, 14, 9.5, 11, 6., .25); sides('glow', -10.5, 2, 7.2, 7.7, 6., .12); sideprism('glow', [(28, 7), (45, 7.3), (45, 7.75), (28, 7.45)], 6., .12); sideprism('accent', [(-11.6, 8.8), (-1, 8.8), (1.4, 11.6), (-10.6, 11.6)], 6., .2, .1)
    for x, z in ((-8, 5.6), (22, 6), (22, 11.4)): pin('steel', x, z, .65, 6.3)
def lame():
    # lame : dos épais, gouttière, tranchant fin
    N = 14; bm = bmesh.new(); rows = []
    for i in range(N+1):
        k = i/N; x = 6.4+17.6*k; top = 1.55-max(0, (k-.62)/.38)**1.5*1.75; bot = -1.6+max(0, (k-.55)/.45)**2.2*1.4; mid = top-(top-bot)*.55; t = .26*(1-.55*max(0, (k-.6)/.4))
        rows.append([bm.verts.new(p) for p in ((x, t, top), (x, t, mid), (x, 0, bot), (x, -t, mid), (x, -t, top))])
    for a, b in zip(rows, rows[1:]):
        for j in range(5): bm.faces.new((a[j], a[(j+1) % 5], b[(j+1) % 5], b[j]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); add(bm, 'blade', 0, smooth=18)
    sideprism('dark', [(8, .55), (17.4, .55), (18.2, .85), (17.4, 1.15), (8, 1.15)], .52, .035)
    for i in range(6): prism('blade', [(7.2+i*.95, 1.3), (8.2+i*.95, 1.3), (8.05+i*.95, 1.55), (7.35+i*.95, 1.95)], .5, 0)
    prism('steel', [(5.4, -2.9), (6.6, -2.6), (6.7, 2.4), (5.6, 2.7)], 1.9, .25, seg=2)
    prism('poly', [(5.5, 1.45), (1, 1.75), (-3.4, 1.4), (-6, 1.6), (-6, -1.5), (-4.6, -1.9), (-2.4, -1.3), (0, -1.75), (2.4, -1.3), (4.4, -1.8), (5.5, -1.5)], 2.2, .55, seg=2)
    for i in range(7): x = -4.6+i*1.4; sideprism('dark', [(x, -1.), (x+.55, -1.), (x+.95, 1.1), (x+.4, 1.1)], 2.2, .06)
    prism('steel', [(-5.9, 1.7), (-7.6, 1.2), (-8, 0), (-7.6, -1.4), (-5.9, -1.7)], 2., .35, seg=2); pin('dark', -6.9, 0, .5, 2.1); sides('accent', 4.5, 5.2, -1.4, 1.4, 2.2, .1); pin('steel', 3.4, 0, .4, 2.35); pin('steel', -5.2, 0, .3, 2.35)

def ring(mat, x, z, r0, r1, w, n=28, bevel=.12, y=0.):
    """Anneau percé (axe = épaisseur de l'arme)."""
    bm = bmesh.new(); V = [[[bm.verts.new((x+r*math.cos(2*math.pi*i/n), y+s*w/2, z+r*math.sin(2*math.pi*i/n))) for i in range(n)] for r in (r0, r1)] for s in (-1, 1)]
    for i in range(n):
        j = (i+1) % n
        for a, b in ((V[0][0], V[0][1]), (V[0][1], V[1][1]), (V[1][1], V[1][0]), (V[1][0], V[0][0])): bm.faces.new((a[i], a[j], b[j], b[i]))
    return add(bm, mat, bevel)
def cyclone():
    prism('poly', [(-8, 3.6), (16, 3.6), (17, 7), (-10, 7)], 4.2, .3); prism('shell', [(-12, 6.6), (18, 6.6), (24, 8), (24, 12), (20, 13.2), (-8, 13.2), (-12.6, 11)], 5., .6, seg=2)
    prism('accent', [(22, 6.4), (40, 7.4), (45, 9.6), (43, 13), (24, 13.4)], 5.2, .7, seg=2); prism('dark', [(26, 8), (40, 8.8), (41.6, 10), (40, 11.6), (26, 11.8)], 5.35, .1)
    for i in range(4): pin('glow', 28.6+i*3.4, 10, 1.1, 5.6, 14)
    cyl('steel', 43, 58, 10.4, 1.15); cyl('steel', 44, 47, 10.4, 1.9, 1.4); cyl('poly', 53, 62, 10.4, 1.9, bevel=.2, hole=.95); cyl('glow', 56, 56.5, 10.4, 1.96, hole=.95); cyl('glow', 58.6, 59.1, 10.4, 1.96, hole=.95)
    # chargeur rotatif à bobines : rappel de la roue de l'image
    x, z, w = 12.4, -2.2, 4.6; pin('dark', x, z, 5.4, w-.5, 30); ring('shell', x, z, 5.2, 6.9, w, 32, .3); pin('steel', x, z, 1.9, w+.5, 18); pin('glow', x, z, 1.25, w+.8, 16)
    for i in range(6):
        a = i*math.pi/3+math.pi/6; u = (math.cos(a), math.sin(a)); q = lambda p, r: (x+u[0]*p-u[1]*r, z+u[1]*p+u[0]*r); sideprism('steel', [q(2.1, -.75), q(5, -.75), q(5, .75), q(2.1, .75)], w-.5, .18); sideprism('glow', [q(2.6, -.42), q(4.6, -.42), q(4.6, .42), q(2.6, .42)], w-.5, .26)
    prism('poly', [(7.6, 2.4), (17, 2.4), (17, 5), (7.6, 5)], 4.4, .3); grip('poly', 'dark', 3.2); guard('steel', 6.4)
    cyl('steel', -20, -11, 10.2, 1.4); prism('shell', [(-15, 12.6), (-27, 13), (-29.6, 11.6), (-29.6, 1), (-27, .2), (-24, 5.8), (-15, 7.6)], 3.8, .6, seg=2); box('dark', -30.6, -29.4, .8, 12, 3.6, .3); sideprism('glow', [(-17, 9.6), (-27, 9.9), (-27, 10.35), (-17, 10.05)], 3.8, .12)
    rail('steel', -8, 22, 13.1); reddot(2, 14); sides('dark', 5, 13, 9.4, 11.6, 5., .1); sides('steel', 6, 12.4, 9.9, 11.1, 5., .22); sideprism('glow', [(-9.6, 8), (3, 8), (3.6, 8.5), (-9.6, 8.5)], 5., .12); sideprism('steel', [(-9, 9.6), (0, 9.6), (1.6, 11.8), (-8, 11.8)], 5., .14, .08)
    for a, b in ((-6, 5.4), (4, 5.2), (19, 8.4)): pin('steel', a, b, .5, 5.2)
def breacher():
    prism('shell', [(-9, 3.8), (16, 3.8), (18, 6), (18, 12.4), (-6, 12.4), (-10.6, 9.6)], 5., .6, seg=2); prism('accent', [(-7.6, 8.8), (12, 8.8), (14, 10.4), (14, 12.9), (-5, 12.9), (-8.6, 10.8)], 5.4, .4, seg=2)
    cyl('steel', 17, 50, 10.8, 1.75, n=20); cyl('poly', 45, 53, 10.8, 2.5, bevel=.25, hole=1.45); cyl('steel', 17, 46, 6.6, 1.5, n=18); cyl('poly', 44, 47.4, 6.6, 1.8, bevel=.2)
    for i in range(3): cyl('glow', 47+i*1.9, 47.6+i*1.9, 10.8, 2.56, hole=1.45)
    prism('accent', [(23, 4), (37, 4), (39, 5.6), (39, 8.2), (36, 9.2), (24, 9.2), (22, 8)], 5., .7, seg=2)
    for i in range(6): sides('dark', 24.4+i*2.1, 25.4+i*2.1, 4.2, 8.6, 5., .12)
    prism('steel', [(45, 8), (47, 8), (47, 9.6), (45, 9.6)], 1.6, .1)
    for i in range(5): x = 18.6+i*5; sides('dark', x, x+3, 12.1, 12.8, 1., .3); box('steel', x-.5, x+4, 12.3, 13.1, 1.7, .15)
    grip('poly', 'dark', 3.4); guard('steel', 8.6)
    prism('shell', [(-8, 10.6), (-20, 11.4), (-22, 10.4), (-22, .4), (-19.6, -.4), (-16.4, 4.6), (-8, 6)], 4., .7, seg=2); box('dark', -23.4, -21.9, .4, 10.4, 3.9, .4); sideprism('accent', [(-11, 8), (-19.6, 8.4), (-20, 9.8), (-11, 9.2)], 4., .15, .08)
    prism('dark', [(-4, 5), (12.6, 5), (13.6, 6.4), (12.6, 7.9), (-4, 7.9), (-5, 6.4)], 5.15, .1)
    for i in range(4): cyl('glow', -3+i*4, -.2+i*4, 6.5, 1., y=2.1, n=10); cyl('glow', -3+i*4, -.2+i*4, 6.5, 1., y=-2.1, n=10); sides('steel', -.2+i*4, .8+i*4, 5.2, 7.7, 5.15, .5)
    sides('steel', 2.6, 9.4, 9.6, 11.8, 5.4, .15, .06); rail('steel', -5, 14, 12.8, step=1.6); irons(-2.6, 49.6, 13.6, 13, 15.8, .5, .45)
    for a, b in ((-7, 6), (15.6, 5.4)): pin('steel', a, b, .55, 5.3)
def jackal():
    prism('shell', [(-6, 4.2), (-7, 6.6), (-5.6, 9), (17, 9), (19.4, 8), (19.4, 4.6)], 3.6, .5, seg=2); prism('poly', [(-6.4, 4.4), (17.6, 4.4), (17.6, 2.4), (9, 2.2), (7.4, 1.4), (-4, 1.4), (-7, 3.2)], 3.3, .35, seg=2)
    prism('accent', [(-6.2, 6.8), (-5.3, 9.2), (17.2, 9.2), (18.6, 8.5), (18, 7.9), (2, 7.6), (0, 6.8)], 3.9, .2); prism('accent', [(8, 2), (17.8, 2.2), (20.4, 3.4), (20.4, 4.6), (9.4, 4.4)], 3.5, .3)
    cyl('steel', 19, 24, 6.8, 1.35, hole=.8); prism('steel', [(19, 4.4), (25, 5), (25.6, 6.6), (25, 8.4), (19, 9)], 1.2, .2, y=1.7); prism('steel', [(19, 4.4), (25, 5), (25.6, 6.6), (25, 8.4), (19, 9)], 1.2, .2, y=-1.7); cyl('glow', 19.6, 23.2, 6.8, 1.42, .95, n=6)
    prism('poly', [(2.8, 2.6), (-3.8, 2.6), (-4.2, .4), (-7, -9), (-6.4, -9.8), (-.4, -10.2), (.2, -9), (1.8, -1.6)], 3.5, .6, seg=2); prism('accent', [(.2, -9.8), (-6.8, -9.4), (-7.4, -10.6), (.4, -11.2)], 3.4, .3)
    for i in range(6): k = -.8-i*1.3; c = -1.6+k*.29; sides('dark', c-1.8, c+1.6, k-.3, k+.3, 3.5, .1)
    guard('accent', 8.8, 2.4, -1.4)
    for i in range(6): sideprism('dark', [(-5+i*.95, 5), (-4.5+i*.95, 5), (-4.1+i*.95, 6.6), (-4.6+i*.95, 6.6)], 3.6, .1)
    sides('dark', 8.6, 16.8, 5.2, 7, 3.6, .1); 
    for i in range(4): sideprism('glow', [(9.2+i*1.9, 5.5), (10.2+i*1.9, 5.5), (10.9+i*1.9, 6.7), (9.9+i*1.9, 6.7)], 3.6, .16)
    sides('steel', 2, 7.4, 5.2, 6.8, 3.6, .12); irons(-3.8, 16.2, 8.9, 8.9, 10.8, .48, .27)
    prism('steel', [(-6.2, 6.6), (-7.8, 8.4), (-7, 8.9), (-5.6, 7.8)], 1.1, .12); sideprism('glow', [(10, 3), (18.4, 3.1), (18.4, 3.45), (10, 3.35)], 3.5, .12); pin('steel', 6, 3.4, .5, 3.6); pin('steel', -3, 3, .4, 3.6)
def devastator():
    prism('shell', [(-12, 4), (18, 4), (22, 6), (22, 13.4), (-8, 13.4), (-13, 10)], 6.4, .8, seg=2); prism('accent', [(-9, 9.6), (15, 9.6), (18, 11.6), (17, 14), (-7, 14), (-10.4, 11.4)], 6.9, .5, seg=2)
    for s in (-1, 1): cyl('steel', 21, 56, 11, 1.8, y=s*1.95, n=18); cyl('poly', 50, 58, 11, 2.2, y=s*1.95, n=18, bevel=.2, hole=1.4); cyl('glow2', 53.4, 54, 11, 2.27, y=s*1.95, n=18, hole=1.4)
    for x in (27, 38, 48): box('steel', x, x+1.8, 8.8, 13.3, 8.2, .4)
    cyl('steel', 21, 48, 6.2, 1.7); cyl('poly', 46.4, 50, 6.2, 2., bevel=.2); prism('shell', [(27, 3.2), (43, 3.2), (45.4, 5), (45.4, 7.6), (42, 8.6), (28, 8.6), (26, 7)], 6., .8, seg=2)
    for i in range(5): sideprism('dark', [(28.6+i*2.9, 4), (30+i*2.9, 4), (31+i*2.9, 7.8), (29.6+i*2.9, 7.8)], 6., .12)
    # réacteur bleu et ailettes rouges de l'image
    pin('dark', 14.4, 7, 2.9, 6.8, 6); pin('steel', 14.4, 7, 2.5, 7.1, 6); pin('glow', 14.4, 7, 1.9, 7.4, 6); pin('steel', 14.4, 7, .7, 7.8, 10)
    for i in range(7): box('accent2', -6.4+i*2., -5.3+i*2., 13.6, 17., 4.6-.25*abs(i-3), .15)
    box('steel', -7.4, 8, 14, 14.8, 3.6, .2); prism('steel', [(9.8, 13.6), (11.6, 13.6), (13, 18), (24, 18), (25.6, 13), (27.2, 13), (25.4, 19.6), (12, 19.6)], 1.8, .4); box('poly', 14, 23, 17.7, 19.9, 2.5, .4)
    grip('poly', 'dark', 3.6, 4.6); guard('steel', 8.8, 4.4)
    prism('shell', [(-11, 5), (-11, 12), (-20, 12.6), (-30, 12.4), (-31.6, 11), (-31.6, -.4), (-29, -1.4), (-25, 3), (-18, 4.6)], 4.8, .8, seg=2); box('dark', -33.2, -31.4, -.4, 11.2, 4.7, .4)
    for i in range(4): sideprism('accent2', [(-19-i*2.3, 6), (-17.8-i*2.3, 6), (-17.8-i*2.3, 10.4), (-19-i*2.3, 10.4)], 4.8, .3, .1)
    sides('glow2', -10, 2, 6.2, 6.7, 6.4, .12); sides('glow2', -9, 1, 11.5, 12, 6.9, .12); sides('steel', 3, 10.6, 10.2, 12.4, 6.9, .18, .08); sideprism('glow2', [(29.6, 3.5), (42.4, 3.5), (42.4, 3.9), (29.6, 3.9)], 6., .1); reddot(18.5, 19.8)
    for a, b in ((-9.6, 7.8), (6, 5.4), (19.6, 11)): pin('steel', a, b, .65, 6.7)
def eclipse():
    prism('shell', [(-14, 5), (10, 4.2), (34, 6.4), (37, 8), (34, 9.6), (-14, 9.6)], 4.6, .7, seg=2); prism('steel', [(-12, 9.2), (30, 9.2), (31.4, 10.4), (30, 12), (-12, 12), (-13, 10.8)], 3.6, .4)
    # crosse ajourée : l'éclipse de l'image (anneau + croissant lumineux)
    x, z = -25.4, 6.2; ring('shell', x, z, 5.2, 7.4, 3.6, 32, .5); ring('accent', x, z, 4.9, 5.4, 3., 32, .1); ring('glow', x, z, 4.55, 4.95, 1.6, 32, 0)
    A = [(x+4.1*math.cos(t), z+4.1*math.sin(t)) for t in [math.radians(50+i*26) for i in range(11)]]; B = [(x+1.5+3.35*math.cos(t), z+.4+3.35*math.sin(t)) for t in [math.radians(296-i*24) for i in range(10)]]; prism('glow', A+B, 1.4, 0)
    prism('shell', [(-13, 5), (-19, 3.6), (-19.6, 8), (-19, 11), (-13, 11.4)], 4., .5); prism('shell', [(-31, 12.4), (-36.6, 12.8), (-38, 11.6), (-38, -2.4), (-36.4, -3.2), (-32.4, 0), (-32.8, 6)], 3.6, .6, seg=2); box('dark', -39.4, -37.9, -2.4, 11.8, 3.5, .35); prism('accent', [(-14, 11), (-24, 13), (-33, 12.6), (-33, 14), (-24, 14.6), (-14, 13)], 2.8, .4, seg=2)
    cyl('steel', 30, 80, 10.6, 1.35, 1.05, n=18)
    for i in range(5): cyl('accent', 36+i*8, 37.6+i*8, 10.6, 1.9, bevel=.15); cyl('glow', 37.7+i*8, 38.1+i*8, 10.6, 1.55)
    cyl('poly', 75, 86, 10.6, 1.8, 2.3, bevel=.2, hole=1.); cyl('glow', 83.4, 83.9, 10.6, 2.3, hole=1.)
    grip('poly', 'dark', 3.2); guard('accent', 8.2, 4.6); mag('poly', 'dark', 12.6, 7, 5, 6.6, 2.8, 0, 2); rail('steel', -11, 28, 11.9); scope(-10, 26, 16.6, 1.6, 2.7, 12.6)
    sideprism('glow', [(-10, 7), (32, 7.9), (32, 8.3), (-10, 7.45)], 4.6, .12); sideprism('accent', [(-12, 5.8), (-3, 5.6), (-1.4, 6.6), (-12, 6.7)], 4.6, .14, .06); sideprism('accent', [(20, 8.6), (33, 8.9), (33.8, 9.4), (20, 9.5)], 4.6, .14)
    for s in (-1, 1): prism('steel', [(34, 5.6), (33, 4.6), (18.6, 2.6), (18.2, 3.4), (32, 6.6)], .9, .15, y=s*2.)
    box('steel', 31.4, 34.6, 4.8, 7, 4.8, .3); box('steel', 1, 1.9, 9.8, 11, 6.4, .2); cyl('steel', .6, 2.4, 9.8, .85, y=-3.6, bevel=.3); sides('dark', 6, 15, 10, 11.4, 3.6, .1)

W = {
 'ar-15-hd': (ar15, (.045, .046, .05), (.36, .37, .39), (.36, .265, .165), (.115, .12, .13), (.75, .88, 1.), {'rubber': (.012, .012, .013), 'mark': (.5, .5, .48), 'brass': (.62, .36, .10)}),  # nom: (fonction, poly, steel, accent, shell, glow) en couleurs linéaires, puis matières en plus
 'raptor-x5': (raptor, (.075, .078, .086), (.46, .47, .50), (.66, .15, .02), (.27, .28, .31), (1., .30, .03), {'rubber': (.012, .012, .013), 'mark': (.5, .5, .48), 'brass': (.62, .36, .10)}),
 'hornet-pdw': (hornet, (.022, .022, .025), (.15, .15, .16), (.80, .46, .02), (.05, .05, .05), (1., .75, .10)),
 'storm-9': (storm, (.03, .034, .045), (.20, .22, .26), (.02, .13, .55), (.17, .20, .25), (.05, .55, 1.)),
 'phantom-l115': (phantom, (.02, .018, .028), (.13, .125, .16), (.20, .035, .50), (.030, .024, .045), (.55, .12, 1.)),
 'specter-p': (specter, (.022, .023, .026), (.20, .21, .22), (.1, .1, .1), (.085, .09, .10), (.35, .85, 1.)),
 'thunderer-lmg': (thunderer, (.03, .029, .027), (.17, .165, .155), (.58, .33, .05), (.075, .085, .06), (1., .42, .04)),
 'lame-franche': (lame, (.02, .02, .022), (.17, .175, .18), (.45, .03, .02), (.1, .1, .1), (1, 0, 0)),
 'cyclone-mk3': (cyclone, (.018, .022, .034), (.19, .21, .25), (.035, .075, .19), (.05, .075, .14), (.03, .85, 1.)),
 'breacher-mk2': (breacher, (.022, .021, .02), (.15, .15, .15), (.72, .27, .015), (.07, .07, .072), (1., .42, .03)),
 'jackal-45': (jackal, (.012, .045, .048), (.20, .17, .15), (.50, .19, .09), (.015, .115, .115), (.04, .95, .78)),
 'devastator-870': (devastator, (.022, .018, .03), (.15, .145, .17), (.17, .065, .36), (.05, .038, .085), (.10, .32, 1.), {'accent2': (.52, .015, .02), 'glow2': (1., .50, .06)}),
 'eclipse-sr': (eclipse, (.022, .014, .038), (.15, .125, .19), (.36, .10, .66), (.085, .03, .17), (.62, .22, 1.))}
HDS = {'raptor-x5': 2048, 'ar-15-hd': 2048}; RICH = False
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'weapon_hd.py'), encoding='utf-8').read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'weapon_hd2.py'), encoding='utf-8').read())
fn, poly, steel, accent, shell, glow = W[name][:6]
COL = {'poly': poly, 'steel': steel, 'accent': accent, 'shell': shell, 'glow': glow, 'dark': (.008, .008, .01), 'blade': (.42, .44, .47), **(W[name][6] if len(W[name]) > 6 else {})}
HD = HDS.get(name)
# matières réalistes : (métal, rugosité, grain par cm, force du grain, couleur des arêtes usées, métal des arêtes)
KIND = {'poly': (0, .58, 11, .5, (.19, .19, .20), 0), 'rubber': (0, .82, 6, 1.6, (.05, .05, .05), 0), 'steel': (1, .30, 16, .10, (.75, .76, .78), 1), 'shell': (.45, .42, 20, .12, (.62, .63, .65), 1), 'accent': (0, .40, 14, .14, (.40, .41, .43), 1), 'dark': (0, .8, 8, .1, (.01, .01, .01), 0), 'mark': (0, .6, 8, .1, (.3, .3, .3), 0), 'brass': (1, .28, 16, .05, (.8, .55, .2), 1), 'blade': (1, .22, 16, .05, (.7, .7, .7), 1),
 'trim': (1, .34, 14, .12, (.80, .78, .72), 1), 'copper': (1, .30, 14, .14, (.95, .60, .32), 1), 'label': (0, .55, 9, .12, (.35, .33, .30), 0), 'lens': (.6, .06, 6, .0, (.2, .2, .2), 0)}
KIND.update(KIND2)
if RICH: KIND['accent'] = (.45, .42, 16, .16, (.55, .56, .60), 1)
if name == 'raptor-x5-hd': KIND['accent'] = (0, .42, 14, .2, (.40, .41, .43), 1)
OUT = {}
def pbr(k, c):
    m = MATS[k] = bpy.data.materials.new(k); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new; o = N('ShaderNodeOutputMaterial'); OUT[k] = (t, o.inputs[0], {}); P = OUT[k][2]
    def M(op, a, b, clamp=False):
        q = N('ShaderNodeMath'); q.operation = op; q.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): q.inputs[i].default_value = v
            else: L(v, q.inputs[i])
        return q.outputs[0]
    def emit(v): e = N('ShaderNodeEmission'); L(v, e.inputs[0]) if not isinstance(v, tuple) else setattr(e.inputs[0], 'default_value', (*v, 1)); return e.outputs[0]
    def mix(f, a, b):
        q = N('ShaderNodeMix'); q.data_type = 'RGBA'; L(f, q.inputs[0])
        for i, v in ((6, a), (7, b)): L(v, q.inputs[i]) if not isinstance(v, tuple) else setattr(q.inputs[i], 'default_value', (*v, 1))
        return q.outputs[2]
    def rgb(a, b, d):
        q = N('ShaderNodeCombineColor')
        for i, v in enumerate((a, b, d)): L(v, q.inputs[i]) if not isinstance(v, (int, float)) else setattr(q.inputs[i], 'default_value', v)
        return q.outputs[0]
    b = N('ShaderNodeBsdfPrincipled'); P['normal'] = b.outputs[0]
    if k.startswith('glow'): P.update(base=emit(tuple(q*.3 for q in c)), glow=emit(c), rm=emit((1, .4, 0))); return
    pos = N('ShaderNodeTexCoord').outputs['Object']
    def noise(scale, detail=6, stretch=None):
        q = N('ShaderNodeTexNoise'); q.inputs['Scale'].default_value = scale; q.inputs['Detail'].default_value = detail; v = pos
        if stretch: g = N('ShaderNodeMapping'); g.inputs['Scale'].default_value = stretch; L(pos, g.inputs[0]); v = g.outputs[0]
        L(v, q.inputs['Vector']); return q.outputs[0]
    if k in ('orb', 'tube', 'ember'):                  # énergie : filaments clairs sur fond coloré
        def vein(sc, w, st=None, det=5): return M('POWER', M('SUBTRACT', 1., M('MULTIPLY', M('ABSOLUTE', M('SUBTRACT', noise(sc, det, st), .5), 0.), w), True), 3.)
        if k == 'orb': f = M('ADD', M('MULTIPLY', vein(.19, 19., None, 4), .95), M('ADD', M('MULTIPLY', vein(.5, 13., None, 5), .5), M('MULTIPLY', M('SUBTRACT', noise(.11, 4), .47), 3.6, True)), True); a, z = (.03, .19, .72), (.86, .97, 1.)
        elif k == 'tube': f = M('ADD', M('MULTIPLY', vein(.33, 7., (.3, 1.3, 1.3), 1), .55), M('MULTIPLY', M('SUBTRACT', noise(.3, 1, (.3, 1.2, 1.2)), .46), 2.2, True), True); a, z = (.012, .13, .72), (.40, .78, 1.)
        else: f = vein(.8, 7.); a, z = (.22, .004, .003), (1., .035, .012)
        g = mix(f, a, z); d = N('ShaderNodeVectorMath'); d.operation = 'SCALE'; d.inputs['Scale'].default_value = .12; L(g, d.inputs[0]); P.update(base=emit(d.outputs[0]), glow=emit(g), rm=emit((1, .15, 0))); return
    metal, rough, freq, force, chip, chipm = KIND[k]
    big, mid, streak = noise(.35), noise(2.2, 8), noise(1.6, 8, (.12, 3, 3)); ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = 1.6
    bv = N('ShaderNodeBevel'); bv.samples = 6; bv.inputs['Radius'].default_value = .09 if RICH else .13; geo = N('ShaderNodeNewGeometry'); dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; L(bv.outputs[0], dot.inputs[0]); L(geo.outputs['Normal'], dot.inputs[1])
    edge = M('MULTIPLY', M('SUBTRACT', 1., dot.outputs['Value']), 11., True); wear = M('MULTIPLY', edge, M('MULTIPLY', M('SUBTRACT', M('ADD', M('MULTIPLY', mid, .6), M('MULTIPLY', big, .4)), .37 if RICH else .47), 9., True), True)
    if k in ('accent', 'shell'): wear = M('MAXIMUM', wear, M('MULTIPLY', M('SUBTRACT', streak, .69), 14., True))          # rayures le long de l'arme
    if RICH and k not in ('rubber', 'mark', 'lens', 'dark'):  # rayures fines croisées, éclats de peinture
        for sc, st, lim in ((1.1, (.35, 2.6, 5.), .70), (1.3, (5., 2.2, .4), .725)): wear = M('MAXIMUM', wear, M('MULTIPLY', M('SUBTRACT', noise(sc, 9, st), lim), 11., True))
        wear = M('MAXIMUM', wear, M('MULTIPLY', M('SUBTRACT', noise(1.5, 10), .715), 22., True))
    dirt = M('MULTIPLY', M('SUBTRACT', 1., M('POWER', ao.outputs['AO'], 1.5)), .85, True); f = M('ADD', .82, M('MULTIPLY', big, .36))
    if RICH and k in ('poly', 'shell', 'accent', 'steel'):    # crasse claire et mate, déposée par plaques
        dust = M('MULTIPLY', M('SUBTRACT', M('ADD', M('MULTIPLY', noise(.5, 9), .7), M('MULTIPLY', noise(3.5, 6), .3)), .53), 2.2, True)
    else: dust = None
    if RICH: f = M('MULTIPLY', f, M('ADD', .66, M('MULTIPLY', noise(1.1, 10), .68)))
    v = N('ShaderNodeVectorMath'); v.operation = 'SCALE'; v.inputs[0].default_value = c; L(f, v.inputs['Scale'])
    col = v.outputs[0]; shine = (0, 0, 0)
    if name == 'ember-6' and k == 'accent':            # arabesques irisées dans la laque
        w = N('ShaderNodeTexNoise'); w.inputs['Scale'].default_value = .13; w.inputs['Detail'].default_value = .6; w.inputs['Distortion'].default_value = .9; st = N('ShaderNodeVectorMath'); st.operation = 'MULTIPLY'; st.inputs[1].default_value = (.30, 1., 1.); L(pos, st.inputs[0]); L(st.outputs[0], w.inputs['Vector']); q = M('MULTIPLY', w.outputs[0], 13.); q = M('ABSOLUTE', M('SUBTRACT', M('FRACT', q, 0.), .5), 0.)
        line = M('MULTIPLY', M('SUBTRACT', 1., M('MULTIPLY', q, 15.), True), M('MULTIPLY', M('SUBTRACT', noise(.11, 1, (.5, 1., 1.)), .36), 9., True), True); tint = mix(M('MULTIPLY', M('SUBTRACT', noise(.1, 1), .4), 5., True), (.62, .10, .62), (.18, .16, .80)); col = mix(line, col, tint)
        g = N('ShaderNodeVectorMath'); g.operation = 'SCALE'; L(tint, g.inputs[0]); L(M('MULTIPLY', line, .22), g.inputs['Scale']); shine = g.outputs[0]
    if name == 'raptor-x5-hd' and k in ('shell', 'poly'):      # bandes de peinture de camouflage au pochoir, usées
        q = noise(.085, 3, (.55, 1., 1.5)); tone = (.20, .165, .11) if k == 'shell' else (.075, .072, .06); col = mix(M('MULTIPLY', M('SUBTRACT', q, .515), 60., True), col, tone); col = mix(M('MULTIPLY', M('SUBTRACT', noise(.1, 3, (.6, 1.2, 1.4)), .565), 60., True), col, (.022, .023, .025))
    if name == 'ar-15' and k == 'shell':               # camouflage à taches nettes sur base noire : olive, puis sable
        for sc, st, lim, tone in ((.15, (.6, 1., 1.3), .51, (.052, .058, .026)), (.13, (.65, 1.1, 1.25), .525, (.190, .150, .078))): col = mix(M('MULTIPLY', M('SUBTRACT', noise(sc, 3, st), lim), 60., True), col, tone)
    if dust: col = mix(M('MULTIPLY', dust, .13), col, (.17, .145, .115))
    P['base'] = emit(mix(dirt, mix(wear, col, chip), tuple(q*.12+.004 for q in c))); P['glow'] = emit(shine)
    ro = M('ADD', M('ADD', rough-.14, M('MULTIPLY', mid, .28)), M('MULTIPLY', dirt, .3), True); ro = M('ADD', ro, M('MULTIPLY', dust, .3), True) if dust else ro; ro = M('ADD', M('MULTIPLY', ro, M('SUBTRACT', 1., wear)), M('MULTIPLY', wear, .32), True)
    P['rm'] = emit(rgb(1., ro, M('ADD', M('MULTIPLY', M('SUBTRACT', 1., wear), float(metal)), M('MULTIPLY', wear, float(chipm)), True)))
    if k == 'rubber': g = N('ShaderNodeTexVoronoi'); g.inputs['Scale'].default_value = freq; L(pos, g.inputs['Vector']); h = g.outputs['Distance']
    else: h = noise(freq, 2)
    bu = N('ShaderNodeBump'); bu.inputs['Strength'].default_value = min(1, force); bu.inputs['Distance'].default_value = .02*max(1, force); L(h, bu.inputs['Height']); L(bv.outputs[0], bu.inputs['Normal']); L(bu.outputs[0], b.inputs['Normal'])
if HD:
    for k, c in COL.items(): pbr(k, c)
for k, c in COL.items() if not HD else ():
    # couleur * grain * ombrage de contact * dégradé vertical + usure des arêtes : tout est cuit dans la texture
    m = MATS[k] = bpy.data.materials.new(k); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
    o = N('ShaderNodeOutputMaterial'); e = N('ShaderNodeEmission'); L(e.outputs[0], o.inputs[0]); e.inputs[1].default_value = 1
    if k.startswith('glow'): e.inputs[0].default_value = (*c, 1); continue
    def M(op, a, b, clamp=False):
        q = N('ShaderNodeMath'); q.operation = op; q.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): q.inputs[i].default_value = v
            else: L(v, q.inputs[i])
        return q.outputs[0]
    g = N('ShaderNodeNewGeometry'); pos = N('ShaderNodeTexCoord'); no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = .55; no.inputs['Detail'].default_value = 8; L(pos.outputs['Object'], no.inputs['Vector']); noise = no.outputs[0]
    ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 16; ao.inputs['Distance'].default_value = 2.2; bv = N('ShaderNodeBevel'); bv.samples = 8; bv.inputs['Radius'].default_value = .16
    dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; L(bv.outputs[0], dot.inputs[0]); L(g.outputs['Normal'], dot.inputs[1])
    edge = M('MULTIPLY', M('SUBTRACT', 1., dot.outputs['Value']), 9., True); wear = M('MULTIPLY', edge, M('MULTIPLY', M('SUBTRACT', noise, .38), 3., True), True)
    sep = N('ShaderNodeSeparateXYZ'); L(g.outputs['Normal'], sep.inputs[0]); lit = M('ADD', .88, M('MULTIPLY', sep.outputs[2], .22))
    f = M('MULTIPLY', M('MULTIPLY', M('ADD', .72, M('MULTIPLY', noise, .56)), M('POWER', ao.outputs['AO'], 1.35)), lit)
    mul = N('ShaderNodeVectorMath'); mul.operation = 'SCALE'; mul.inputs[0].default_value = c; L(f, mul.inputs['Scale'])
    mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; L(wear, mx.inputs[0]); L(mul.outputs[0], mx.inputs[6]); mx.inputs[7].default_value = (*[min(1, q*(1.5 if k in ('accent', 'accent2', 'blade') else 2.2)+.10) for q in c], 1); L(mx.outputs[2], e.inputs[0])
fn()
for o, sm in PARTS:
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    for m in [m.name for m in o.modifiers]: bpy.ops.object.modifier_apply(modifier=m)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(sm)); o.select_set(False)
for o in globals().get('CUTTERS', []): bpy.data.objects.remove(o)
if os.environ.get('DRAFT'):
    for t, k, b in sorted(((sum(len(p.vertices)-2 for p in o.data.polygons), o.data.materials[0].name, [round(v) for v in (*o.bound_box[0], *o.bound_box[6])]) for o, _ in PARTS), reverse=True)[:14]: print('PIECE', t, k, b)
for o, _ in PARTS: o.select_set(True)
bpy.ops.object.join(); ob = bpy.context.view_layer.objects.active; ob.name = ob.data.name = name
DRAFT = os.environ.get('DRAFT')                    # aperçu rapide sans cuisson : couleurs unies
if DRAFT:
    for i, m in enumerate(ob.data.materials):
        k = m.name; KIND.setdefault(k, (0, .3)); q = ob.data.materials[i] = bpy.data.materials.new('d'+k); q.use_nodes = True; b = q.node_tree.nodes['Principled BSDF']; c = (*COL[k], 1); g = k.startswith('glow') or k in ('orb', 'tube', 'ember'); b.inputs['Base Color'].default_value = c; b.inputs['Metallic'].default_value = 0 if g else KIND[k][0]; b.inputs['Roughness'].default_value = .5 if g else KIND[k][1]
        if g: b.inputs['Emission Color'].default_value = c; b.inputs['Emission Strength'].default_value = 1
    for v in ob.data.vertices: x, y, z = v.co; v.co = (y*.01, -x*.01, z*.01)
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.ops.export_scene.gltf(filepath=os.path.abspath(out), use_selection=True); sys.exit()
if RICH:                                         # faces enfermées dans l'arme : jamais visibles, elles volaient la place des autres dans la texture
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=bm.faces); tree = BVHTree.FromBMesh(bm); D = [Vector((math.cos(i*2.39996)*math.sqrt(1-(1-(2*i+1)/160)**2), math.sin(i*2.39996)*math.sqrt(1-(1-(2*i+1)/160)**2), 1-(2*i+1)/160)) for i in range(160)]
    def seen(f):
        n = f.normal; c = f.calc_center_median(); V = [v.co for v in f.verts]; m = 7 if f.calc_area() > .15 else 2; P = [c+n*.004]+[(V[0]*(i+.15)+V[1]*(j+.15)+V[2]*(m-i-j+.15))/(m+.45)+n*.004 for i in range(m+1) for j in range(m+1-i)]
        return any(d.dot(n) > .03 and tree.ray_cast(p, d)[0] is None for d in D for p in P)
    dead = [f for f in bm.faces if f.calc_area() < 1e-7 or not seen(f)]; print('faces cachées', len(dead), '/', len(bm.faces)); bmesh.ops.delete(bm, geom=dead, context='FACES'); bm.to_mesh(ob.data); bm.free()
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0025); bpy.ops.uv.select_all(action='SELECT') if RICH else None; bpy.ops.uv.pack_islands(**(dict(shape_method='CONCAVE', margin_method='FRACTION', margin=.0012, rotate=True) if RICH else dict(margin=.003))); bpy.ops.object.mode_set(mode='OBJECT')
S.render.engine = 'CYCLES'; S.cycles.device = 'CPU'; S.cycles.samples = 24; S.cycles.use_denoising = False; S.render.bake.margin = 6; S.view_settings.view_transform = 'Standard'
if RICH:
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
        for q in pr.devices: q.use = q.type == 'OPTIX'
        if any(q.use for q in pr.devices): S.cycles.device = 'GPU'
    except Exception as e: print('CPU', e)
    print('calcul', S.cycles.device); S.render.bake.margin = 4
def bake(im):
    for m in ob.data.materials: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    bpy.ops.object.bake(type='EMIT')
d = os.path.dirname(os.path.abspath(out)); fm = bpy.data.materials.new(name); fm.use_nodes = True; b = fm.node_tree.nodes['Principled BSDF']; b.inputs['Emission Strength'].default_value = 1
if HD:                                           # quatre cartes : couleur, relief, rugosité / métal, lueur (lignes lumineuses seulement)
    S.cycles.samples = 48 if S.cycles.device == 'GPU' else 12; IM = {}
    for q, size in (('base', HD), ('normal', HD), ('rm', HD//2), ('glow', HD//2 if RICH else HD//4)):
        im = IM[q] = bpy.data.images.new(q, size, size, is_data=q in ('normal', 'rm'))
        for t, surf, P in OUT.values(): t.links.new(P[q], surf); n = t.nodes.new('ShaderNodeTexImage'); n.image = im; t.nodes.active = n
        bpy.ops.object.bake(type='NORMAL' if q == 'normal' else 'EMIT'); im.filepath_raw = f'{d}/{q}.png'; im.file_format = 'PNG'; im.save()
    t = fm.node_tree; T = {}
    for q, im in IM.items(): T[q] = t.nodes.new('ShaderNodeTexImage'); T[q].image = im
    nm = t.nodes.new('ShaderNodeNormalMap'); se = t.nodes.new('ShaderNodeSeparateColor'); L = t.links.new
    L(T['base'].outputs[0], b.inputs['Base Color']); L(T['glow'].outputs[0], b.inputs['Emission Color']); L(T['normal'].outputs[0], nm.inputs['Color']); L(nm.outputs[0], b.inputs['Normal']); L(T['rm'].outputs[0], se.inputs[0]); L(se.outputs[1], b.inputs['Roughness']); L(se.outputs[2], b.inputs['Metallic'])
else:
    img = bpy.data.images.new('base', 1024, 1024); bake(img)
    for k, m in MATS.items(): next(n for n in m.node_tree.nodes if n.type == 'EMISSION').inputs[1].default_value = 1. if k.startswith('glow') else .45
    em = bpy.data.images.new('glow', 512, 512); bake(em)   # lueur : lignes lumineuses, plus un léger rappel de la couleur
    for im in (img, em): im.filepath_raw = f'{d}/{im.name}.png'; im.file_format = 'PNG'; im.save()
    b.inputs['Metallic'].default_value = .25; b.inputs['Roughness'].default_value = .5
    for im, s in ((img, 'Base Color'), (em, 'Emission Color')): n = fm.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; fm.node_tree.links.new(n.outputs[0], b.inputs[s])
ob.data.materials.clear(); ob.data.materials.append(fm)
for p in ob.data.polygons: p.material_index = 0
K = .01*{'specter-p': 1.38}.get(name, 1)   # pistolet agrandi : lisible en main, proche du Jackal .45
for v in ob.data.vertices: x, y, z = v.co; v.co = (y*K, -x*K, z*K)   # canon : -Y Blender = +Z GLB ; cm -> m
AR = name == 'ar-15'                       # repère du modèle d'origine (canon sur -X, x1/0,45), partagé avec ar-15-light dans default.asset
if AR:
    for v in ob.data.vertices: x, y, z = v.co/.45; v.co = (y, -x, z)
ob.data.update(); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
for k, (x, z) in SIGHT.items():
    e = bpy.data.objects.new(k, None); S.collection.objects.link(e); e.parent = ob; e.location = (-x*K/.45, 0, z*K/.45) if AR else (0, -x*K, z*K); e.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.abspath(out), export_format='GLB', use_selection=True, export_image_format='JPEG', export_image_quality=88, export_animations=False)
if AR:                                             # mêmes noms et même ordre de nœuds que le modèle d'origine : la référence de default.asset reste valide
    import struct, json; OUTGLB = os.path.abspath(out); b = open(OUTGLB, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n]); r = j['scenes'][0]['nodes'][0]; o = [r]+[i for i in range(len(j['nodes'])) if i != r]
    j['nodes'] = [j['nodes'][i] for i in o]; j['scenes'] = [{'nodes': [0]}]; j['nodes'][0].pop('name', 0); j['meshes'][0].pop('name', 0)
    for q in j['nodes']:
        if 'children' in q: q['children'] = [o.index(i) for i in q['children']]
    t = json.dumps(j, separators=(',', ':')).encode(); t += b' '*(-len(t) % 4); open(OUTGLB, 'wb').write(b[:8]+struct.pack('<I', len(b)-n+len(t))+struct.pack('<I', len(t))+b[16:20]+t+b[20+n:])
print('ARME', name, len(ob.data.polygons), 'tris', os.path.getsize(out)//1024, 'Ko', [round(q, 3) for q in ob.dimensions])
