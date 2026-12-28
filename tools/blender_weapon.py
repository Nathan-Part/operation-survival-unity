"""blender -b --factory-startup --python blender_weapon.py -- nom sortie.glb : armes modélisées à la main (aucune image requise).
Cotes en cm : x = vers le canon, z = haut, y = épaisseur ; l'origine est au creux de la main. GLB : canon +Z, Y haut."""
import bpy, bmesh, sys, math, os
from mathutils import Vector
name, out = sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; PARTS = []; MATS = {}

def add(bm, mat, bevel=0., seg=1, smooth=40):
    me = bpy.data.meshes.new('p'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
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
    box('steel', x-2.4, x+2.4, z, z+1., 2.6, .15); prism('poly', [(x-1.9, z+1), (x+2.2, z+1), (x+2.2, z+4), (x+1.6, z+4.5), (x-1.2, z+4.5), (x-1.9, z+3.8)], 3., .3)
    for e in (x-1.93, x+2.23): box('glow', e-.05, e+.05, z+1.5, z+3.9, 2.1, 0)
def scope(x0, x1, z, r, bell, zr):
    L = x1-x0; cyl('poly', x0+L*.18, x1-L*.3, z, r, bevel=.05); cyl('poly', x1-L*.32, x1-L*.2, z, r, bell); cyl('poly', x1-L*.2, x1, z, bell, hole=bell*.84)
    cyl('poly', x0+L*.2, x0+L*.12, z, r, r*1.3); cyl('poly', x0+L*.12, x0, z, r*1.3, hole=r*1.05); m = x0+L*.42
    cyl('glow', x1-2.6, x1-2.3, z, bell*.84); cyl('glow', x0+2.2, x0+2.5, z, r*1.04); cyl('accent', x1-1.6, x1-.9, z, bell+.12, hole=bell*.84); cyl('steel', m-1.7, m+1.7, z, r+.35, bevel=.15)
    prism('steel', [(m-1, z), (m+1, z), (m+1, z+r+1.6), (m-1, z+r+1.6)], 2., .3); box('steel', m-1, m+1, z-1, z+1, 2*r+3., .3)
    for c in (x0+L*.27, x0+L*.6): prism('steel', [(c-1.2, zr), (c+1.2, zr), (c+1., z+.6), (c-1., z+.6)], 2.4, .2); cyl('steel', c-.9, c+.9, z, r+.4, bevel=.1)

# ---------- Les armes ----------
def raptor():
    prism('poly', [(-6, 3.6), (14, 3.6), (14.6, 7.2), (-8, 7.2)], 4., .3); prism('shell', [(-9, 7), (21, 7), (22, 11), (19, 12.6), (-7, 12.6), (-9.5, 10.6)], 4.6, .45, seg=2)
    prism('accent', [(21, 6.2), (26, 5.6), (39, 7), (42.5, 9.2), (42.5, 11.2), (40, 12.6), (21, 12.6)], 5., .6, seg=2)
    for i in range(4): x = 24+i*4; sideprism('dark', [(x, 8.4), (x+2.4, 8.4), (x+3.2, 10.8), (x+.8, 10.8)], 5., .12)
    cyl('steel', 42, 52, 9.9, 1.05); cyl('steel', 42, 44, 9.9, 1.7, 1.3); cyl('poly', 49, 56, 9.9, 1.75, bevel=.15, hole=.9)
    for i in range(3): sides('dark', 50.4+i*1.8, 51.3+i*1.8, 9.2, 10.6, 3.3, .15)
    mag('poly', 'dark', 10.6, 5.6, 5, 17, 2.7, 5.5); prism('poly', [(6.6, 3), (14.6, 2.6), (15, 5), (6.4, 5)], 3.8, .3)
    grip('poly', 'dark'); guard('steel', 7.2); rail('steel', -6, 40, 12.5); reddot(3, 13.4)
    cyl('steel', -20, -9, 9.8, 1.5); prism('shell', [(-13, 12), (-26, 12.6), (-28.4, 11.6), (-28.4, 1.4), (-26, .6), (-22.5, 5.6), (-13, 7.6)], 3.6, .5, seg=2); box('dark', -29.3, -28.2, 1.2, 12, 3.4, .3)
    sideprism('dark', [(-16, 8.6), (-23, 8.6), (-24.6, 5.6), (-23.6, 5.4), (-21, 7.6), (-16, 8)], 3.6, .1)
    sides('dark', 5, 12, 9.4, 11.4, 4.6, .1); sides('steel', 6, 11.4, 9.9, 10.9, 4.6, .2); sides('glow', -6.5, 3, 8.1, 8.55, 4.6, .12); sideprism('glow', [(23, 7.2), (37, 8), (37, 8.35), (23, 7.6)], 5., .12); sides('accent', -5, 1.5, 9.8, 11.2, 4.6, .15, .1)
    for x, z in ((-4.4, 5.6), (13, 5.8), (17, 8.6)): pin('steel', x, z, .5, 4.9)
    prism('steel', [(41, 12.5), (43, 12.5), (42.4, 15.6), (41.6, 15.6)], .7, .1)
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
    sides('steel', 2.6, 7.2, 6.2, 7.6, 2.9, .1); box('steel', 2.6, 7.2, 7.5, 7.98, 2., .05); prism('steel', [(-3.8, 7.8), (-2.2, 7.8), (-2.5, 8.8), (-3.8, 8.8)], 2., .1); prism('steel', [(14.2, 7.8), (15.6, 7.8), (15.2, 8.7), (14.6, 8.7)], .6, .05)
    box('glow', 14.1, 14.3, 8.2, 8.6, .3, 0)
    for s in (-1, 1): box('glow', -3.9, -3.75, 8.2, 8.6, .3, 0, s*.65)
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
    prism('steel', [(18.6, 13), (20, 13), (21, 18.4), (31, 18.4), (31, 19.8), (20.2, 19.8)], 1.6, .3); rail('steel', -8, 15, 15.1); reddot(1, 16)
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
    sides('steel', 2.6, 9.4, 9.6, 11.8, 5.4, .15, .06); rail('steel', -5, 14, 12.8, step=1.6); prism('steel', [(48.6, 13), (50.6, 13), (50, 15), (49.2, 15)], .8, .1); prism('steel', [(-3.6, 13.6), (-1.6, 13.6), (-2, 15.2), (-3.2, 15.2)], 2.2, .1)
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
    sides('steel', 2, 7.4, 5.2, 6.8, 3.6, .12); prism('steel', [(-5, 9), (-2.6, 9), (-3, 10.4), (-5, 10.4)], 2.4, .12); prism('steel', [(15.4, 9), (17.4, 9), (16.8, 10.3), (16, 10.3)], .8, .08); box('glow', 15.4, 15.75, 9.5, 10, .4, 0)
    for s in (-1, 1): box('glow', -5.12, -4.9, 9.5, 10, .35, 0, s*.8)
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
    sides('glow2', -10, 2, 6.2, 6.7, 6.4, .12); sides('glow2', -9, 1, 11.5, 12, 6.9, .12); sides('steel', 3, 10.6, 10.2, 12.4, 6.9, .18, .08); sideprism('glow2', [(29.6, 3.5), (42.4, 3.5), (42.4, 3.9), (29.6, 3.9)], 6., .1); prism('steel', [(54.4, 13), (56.4, 13), (55.8, 15), (55, 15)], 1., .1)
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

W = {  # nom: (fonction, poly, steel, accent, shell, glow) en couleurs linéaires, puis matières en plus
 'raptor-x5': (raptor, (.035, .037, .042), (.16, .165, .18), (.62, .13, .02), (.10, .105, .12), (1., .30, .03)),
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
fn, poly, steel, accent, shell, glow = W[name][:6]
COL = {'poly': poly, 'steel': steel, 'accent': accent, 'shell': shell, 'glow': glow, 'dark': (.008, .008, .01), 'blade': (.42, .44, .47), **(W[name][6] if len(W[name]) > 6 else {})}
for k, c in COL.items():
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
    if o.modifiers: bpy.ops.object.modifier_apply(modifier='b')
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(sm)); o.select_set(False)
for o, _ in PARTS: o.select_set(True)
bpy.ops.object.join(); ob = bpy.context.view_layer.objects.active; ob.name = ob.data.name = name
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0025); bpy.ops.uv.pack_islands(margin=.003); bpy.ops.object.mode_set(mode='OBJECT')
S.render.engine = 'CYCLES'; S.cycles.device = 'CPU'; S.cycles.samples = 24; S.cycles.use_denoising = False; S.render.bake.margin = 6; S.view_settings.view_transform = 'Standard'
def bake(im):
    for m in ob.data.materials: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    bpy.ops.object.bake(type='EMIT')
img = bpy.data.images.new('base', 1024, 1024); bake(img)
for k, m in MATS.items(): next(n for n in m.node_tree.nodes if n.type == 'EMISSION').inputs[1].default_value = 1. if k.startswith('glow') else .45
em = bpy.data.images.new('glow', 512, 512); bake(em)   # lueur : lignes lumineuses, plus un léger rappel de la couleur
d = os.path.dirname(os.path.abspath(out))
for im in (img, em): im.filepath_raw = f'{d}/{im.name}.png'; im.file_format = 'PNG'; im.save()
fm = bpy.data.materials.new(name); fm.use_nodes = True; b = fm.node_tree.nodes['Principled BSDF']; b.inputs['Metallic'].default_value = .25; b.inputs['Roughness'].default_value = .5; b.inputs['Emission Strength'].default_value = 1
for im, s in ((img, 'Base Color'), (em, 'Emission Color')): n = fm.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; fm.node_tree.links.new(n.outputs[0], b.inputs[s])
ob.data.materials.clear(); ob.data.materials.append(fm)
for p in ob.data.polygons: p.material_index = 0
K = .01*{'specter-p': 1.38}.get(name, 1)   # pistolet agrandi : lisible en main, proche du Jackal .45
for v in ob.data.vertices: x, y, z = v.co; v.co = (y*K, -x*K, z*K)   # canon : -Y Blender = +Z GLB ; cm -> m
ob.data.update(); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.abspath(out), export_format='GLB', use_selection=True, export_image_format='JPEG', export_image_quality=88, export_animations=False)
print('ARME', name, len(ob.data.polygons), 'tris', os.path.getsize(out)//1024, 'Ko', [round(q, 3) for q in ob.dimensions])
