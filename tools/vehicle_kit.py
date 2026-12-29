"""Outils communs aux véhicules d'Orion (chargés par exec dans Blender). Cotes en mètres : x = avant, y = gauche, z = haut, origine au sol.
Export : avant = +Z du GLB. Chaque panneau est une plaque biseautée posée sur une structure sombre : les joints sont de vrais creux."""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ARG = sys.argv[sys.argv.index('--')+1:]; MODE, OUTF = ARG[:2]        # MODE : apercu | final
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
P, GRP, XF = [], ['Body'], [Matrix()]; EMPTY = {}; WARP = {}; SEG = 1; RIVET = True; VERRE = .55      # WARP : {groupe: fonction (x, y, z)} pour régler les proportions d'un bloc
V = lambda *a: Vector(a)
C = {'paint': (.020, .021, .024), 'metal': (.27, .275, .285), 'dark': (.010, .010, .012), 'steel': (.13, .135, .145), 'rubber': (.014, .014, .015), 'inter': (.030, .030, .033), 'red': (.42, .018, .010), 'armor': (.50, .485, .455)}
SIG = ['orange', 'white', 'redl', 'mark', 'screen']; SIGC = {'orange': ((1., .17, .010), 1), 'white': ((.66, .86, 1.), 1), 'redl': ((1., .020, .008), 1), 'mark': ((.62, .64, .67), 0), 'screen': ((.10, .45, .75), .7)}
HDR = None; WEAR = 1.; ARETE = 0.; MATE = {}; THREADS = 5       # HDR = (facteur d'émission, {couleur: (coeur, bord, base)}) : vraies lampes, voir lampes()
MAT = {k: bpy.data.materials.new(k) for k in [*C, *SIG, 'glass', 'lens']}
def lampes(fact, tab):
    """Palette HDR : coeur presque blanc, bord coloré ; le facteur dépasse 1 dans le GLB, sinon le halo du jeu (seuil 1,1) ne se déclenche jamais."""
    global HDR, SIG
    HDR = (fact, tab); SIG = list(tab)
    for k in SIG:
        if k not in MAT: MAT[k] = bpy.data.materials.new(k)
def lamp(col, pts, w=.02, n=(1, 0, 0), h=.006, both=True, seat=.010, mat='dark', closed=False):
    """Rampe lumineuse : ruban à onglets le long de pts, face vers n, bombé, posé dans un logement sombre ; w = largeur ou liste de largeurs."""
    for s in ((1, -1) if both else (1,)):
        q = [V(a, b*s, c) for a, b, c in pts]; N_ = V(n[0], n[1]*s, n[2]).normalized(); m = len(q); ws = w if isinstance(w, (list, tuple)) else [w]*m; side = []
        for i in range(m):
            a = q[i-1] if i or closed else None; b = q[(i+1) % m] if i < m-1 or closed else None; d0 = (q[i]-a).normalized() if a is not None else None; d1 = (b-q[i]).normalized() if b is not None else None
            u0 = N_.cross(d0 if d0 is not None else d1).normalized(); u1 = N_.cross(d1 if d1 is not None else d0).normalized(); u = (u0+u1).normalized(); side.append(u/max(.45, u.dot(u0)))
        if seat:
            bm = bmesh.new(); L = []
            for i in range(m): e = side[i]*(ws[i]/2+seat); g = side[i]*(ws[i]/2+.001); L.append([bm.verts.new(p) for p in (q[i]-e-N_*.012, q[i]-e+N_*.003, q[i]-g+N_*.003, q[i]-g-N_*.004, q[i]+g-N_*.004, q[i]+g+N_*.003, q[i]+e+N_*.003, q[i]+e-N_*.012)])
            for i in range(m if closed else m-1):
                a, b = L[i], L[(i+1) % m]
                for j in range(8): bm.faces.new((a[j], b[j], b[(j+1) % 8], a[(j+1) % 8]))
            if not closed: bm.faces.new(L[0]); bm.faces.new(L[-1])
            add(bm, mat, 0)
        bm = bmesh.new(); ly = bm.loops.layers.uv.new('lueur'); L = []
        for i in range(m): L.append([bm.verts.new(q[i]+side[i]*ws[i]*k+N_*z) for k, z in ((-.5, 0), (-.26, h), (.26, h), (.5, 0))])
        for i in range(m if closed else m-1):
            a, b = L[i], L[(i+1) % m]
            for j, (v0, v1) in enumerate(((.02, .34), (.34, .66), (.66, .98))):
                f = bm.faces.new((a[j], a[j+1], b[j+1], b[j])); f.normal_update()
                for l in f.loops: l[ly].uv = (.5, v0 if l.vert in (a[j], b[j]) else v1)
        bm.normal_update()
        if sum((f.normal.dot(N_) for f in bm.faces)) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        add(bm, col, 0, smooth=80, orient=False)
def lens(pts, both=True, out=None):
    """Verre transparent devant un bloc optique (matière à part : les vitres fumées cacheraient la lumière)."""
    for s in ((1, -1) if both else (1,)):
        q = [V(x, y*s, z) for x, y, z in pts]; n = newell(q); ref = V(out[0], out[1]*s, out[2]) if out else sum(q, Vector())/len(q)-CORE
        if n.dot(ref) < 0: q.reverse()
        bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in q]); add(bm, 'lens', 0, orient=False)
class grp:
    def __init__(s, n): s.n = n
    def __enter__(s): GRP.append(s.n)
    def __exit__(s, *a): GRP.pop()
class at:
    def __init__(s, x=0, y=0, z=0, rx=0, ry=0, rz=0): s.m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(ry), 4, 'Y') @ Matrix.Rotation(math.radians(rx), 4, 'X')
    def __enter__(s): XF.append(XF[-1] @ s.m)
    def __exit__(s, *a): XF.pop()
def add(bm, mat, bevel=0., seg=1, smooth=35, orient=True):
    if orient: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('p'); bm.transform(XF[-1]); bmesh.ops.reverse_faces(bm, faces=bm.faces) if XF[-1].determinant() < 0 else None; g_ = WARP.get(GRP[-1])
    if g_:
        for v in bm.verts: v.co = g_(*v.co)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('p', me); S.collection.objects.link(o); me.materials.append(MAT[mat])
    if bevel: m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(30); m.use_clamp_overlap = True
    P.append((o, GRP[-1]+('.a' if mat == 'armor' else ''), smooth)); return o
def solid(mat, A, B, bevel=.006, seg=None, **k):
    """Deux contours de même taille reliés et fermés."""
    bm = bmesh.new(); A, B = [[bm.verts.new(p) for p in q] for q in (A, B)]; n = len(A); bm.faces.new(A); bm.faces.new(B[::-1])
    for i in range(n): bm.faces.new((A[i], B[i], B[(i+1) % n], A[(i+1) % n]))
    return add(bm, mat, bevel, seg or SEG, **k)
def newell(q): n = Vector(); [n.__iadd__(a.cross(b)) for a, b in zip(q, q[1:]+q[:1])]; return n.normalized()
def shrink(q, g, n):
    r = []; m = len(q)
    for i in range(m):
        a, b = (q[i]-q[i-1]).normalized(), (q[(i+1) % m]-q[i]).normalized(); u, v = n.cross(a), n.cross(b); k = max(.35, 1+u.dot(v)); r.append(q[i]+(u+v)*(g/k))
    return r
CORE = Vector((0, 0, .95))
def panel(mat, pts, t=.035, gap=.006, bevel=.007, both=True, out=None, back=True, lift=0.):
    """Plaque : contour extérieur 3D ; épaisseur vers l'intérieur ; symétrique si both."""
    for s in ((1, -1) if both else (1,)):
        q = [V(x, y*s, z) for x, y, z in pts]; n = newell(q); c = sum(q, Vector())/len(q); ref = V(*(out or (c-V(CORE.x if abs(c.x) > 1.4 else c.x, 0, CORE.z)))); ref = V(ref.x, ref.y*(s if out else 1), ref.z)
        if n.dot(ref) < 0: q.reverse(); n.negate()
        a = [p+n*lift for p in shrink(q, gap, n)]; solid(mat, a, [p-n*t for p in a], bevel)
        E_ = [(u-v).length for u, v in zip(q, q[1:]+q[:1])]; ar = sum((q[i]-q[0]).cross(q[i+1]-q[0]).length for i in range(1, len(q)-1))/2; inr = 2*ar/sum(E_)
        if RIVET and mat in ('paint', 'metal', 'armor') and inr > .045 and min(E_) > .07:       # boulons d'angle ; grands panneaux : seconde plaque en retrait
            for p in shrink(q, gap+min(.028, inr*.4), n): tube('steel', p+n*(lift-.004), p+n*(lift+.004), .0075, n=6)
            if inr > .115 and min(E_) > .20: b = [p+n*(lift+.0035) for p in shrink(q, gap+.055, n)]; solid(mat, b, [p-n*.006 for p in b], .0025, 1)
        if back: b = [p-n*.02 for p in q]; solid('dark', b, [p-n*.02 for p in b], 0)
def strip(mat, a, b, w=.03, t=.02, up=(0, 0, 1), both=True, bevel=0.):
    """Barrette de section w x t entre deux points."""
    for s in ((1, -1) if both else (1,)):
        A, B = V(a[0], a[1]*s, a[2]), V(b[0], b[1]*s, b[2]); d = (B-A).normalized(); u = V(up[0], up[1]*s, up[2]); u = (u-d*u.dot(d)).normalized(); v = d.cross(u); q = [u*w/2+v*t/2, -u*w/2+v*t/2, -u*w/2-v*t/2, u*w/2-v*t/2]; solid(mat, [A+p for p in q], [B+p for p in q], bevel)
def path(mat, pts, **k): [strip(mat, a, b, **k) for a, b in zip(pts, pts[1:])]
def box(mat, x0, x1, y0, y1, z0, z1, bevel=.008, both=False, seg=1):
    for s in ((1, -1) if both else (1,)): solid(mat, [V(x0, y0*s, z0), V(x1, y0*s, z0), V(x1, y1*s, z0), V(x0, y1*s, z0)], [V(x0, y0*s, z1), V(x1, y0*s, z1), V(x1, y1*s, z1), V(x0, y1*s, z1)], bevel, seg)
def sidep(mat, pts, y0, y1, bevel=.008, both=True):       # profil (x, z) extrudé en y
    for s in ((1, -1) if both else (1,)): solid(mat, [V(x, y0*s, z) for x, z in pts], [V(x, y1*s, z) for x, z in pts], bevel)
def frontp(mat, pts, x0, x1, bevel=.008, both=False):      # profil (y, z) extrudé en x
    for s in ((1, -1) if both else (1,)): solid(mat, [V(x0, y*s, z) for y, z in pts], [V(x1, y*s, z) for y, z in pts], bevel)
def loft(mat, secs, bevel=.01, seg=1, smooth=35, caps=True):
    bm = bmesh.new(); R = [[bm.verts.new(p) for p in q] for q in secs]; n = len(R[0])
    if caps: bm.faces.new(R[0]); bm.faces.new(R[-1])
    for a, b in zip(R, R[1:]):
        for i in range(n): bm.faces.new((a[i], b[i], b[(i+1) % n], a[(i+1) % n]))
    return add(bm, mat, bevel, seg, smooth)
def tube(mat, a, b, r, r2=None, n=12, both=False, bevel=0., hole=0.):
    for s in ((1, -1) if both else (1,)):
        A, B = V(a[0], a[1]*s, a[2]), V(b[0], b[1]*s, b[2]); d = (B-A).normalized(); u = d.orthogonal().normalized(); v = d.cross(u); r2_ = r if r2 is None else r2
        ring = lambda c, q: [c+(u*math.cos(2*math.pi*i/n)+v*math.sin(2*math.pi*i/n))*q for i in range(n)]
        secs = [ring(A, r), ring(B, r2_)]
        if hole: secs += [ring(B, hole), ring(B-d*min(.25, (B-A).length*.8), hole)]
        loft(mat, secs, bevel)
def lathe(mat, prof, n=48, a0=0., a1=360., smooth=35, bevel=0.):
    """Révolution autour de y ; prof = [(rayon, y)…] fermé."""
    bm = bmesh.new(); full = a1-a0 >= 360; m = n if full else n+1; R = []
    for i in range(m): t = math.radians(a0+(a1-a0)*i/n); R.append([bm.verts.new((r*math.cos(t), y, r*math.sin(t))) for r, y in prof])
    k = len(prof)
    for i in range(n):
        a, b = R[i], R[(i+1) % m]
        for j in range(k): bm.faces.new((a[j], b[j], b[(j+1) % k], a[(j+1) % k]))
    if not full: bm.faces.new(R[0]); bm.faces.new(R[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); return add(bm, mat, bevel, 1, smooth)
# marquages : dans le plan local (u à droite, v en haut, n vers l'extérieur)
def frame(o, u, v):
    u, v = V(*u).normalized(), V(*v); v = (v-u*v.dot(u)).normalized(); n = u.cross(v); M = Matrix((u, v, n)).transposed().to_4x4(); M.translation = V(*o); return M
def text(body, size, F, mat='mark', center=True):
    c = bpy.data.curves.new('t', 'FONT'); c.body = body; c.size = size; c.extrude = .0015; c.offset = size*.018; c.resolution_u = 2; c.align_x = 'CENTER' if center else 'LEFT'; t = bpy.data.objects.new('t', c); S.collection.objects.link(t); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t); bm = bmesh.new(); bm.from_mesh(me); bm.transform(F); add(bm, mat, 0, orient=False)
def emblem(h, F, mat='mark'):
    """Emblème ailé d'Orion : deux ailes à trois plumes et un corps en pointe ; h = hauteur."""
    L = [[(.03, -.50), (.13, -.02), (.13, .22), (.04, .10)], [(.17, .02), (.24, .20), (.47, .40), (.44, .50), (.17, .30)], [(.19, -.04), (.27, .14), (.42, .27), (.46, .36), (.23, .17)], [(.17, -.14), (.24, .0), (.35, .13), (.40, .22), (.21, .06)], [(0, .22), (.035, .27), (.035, .36), (0, .41)]]
    for q in L:
        for s in (1, -1):
            bm = bmesh.new(); f = bm.faces.new([bm.verts.new((s*a*h, b*h, .002)) for a, b in (q if newell([V(s*a, b, 0) for a, b in q]).z > 0 else q[::-1])]); bm.transform(F); add(bm, mat, 0, orient=False)
def glassp(pts, both=True, out=None):
    for s in ((1, -1) if both else (1,)):
        q = [V(x, y*s, z) for x, y, z in pts]; n = newell(q); c = sum(q, Vector())/len(q); ref = V(*out) if out else c-CORE
        if n.dot(ref) < 0: q.reverse()
        bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in q]); add(bm, 'glass', 0, orient=False)
def wmin(): pass
# ---------- fabrication ----------
def surface(k, c):
    """Peinture, métal, caoutchouc : couleur, rugosité / métal, relief, à cuire."""
    metal, rough, chip, chipm, wearf = {'paint': (.10, .56, (.26, .27, .29), 1, .9), 'metal': (.55, .50, (.50, .51, .53), 1, .85), 'dark': (0, .62, (.07, .07, .075), 0, .5), 'steel': (.9, .38, (.55, .56, .58), 1, .7), 'rubber': (0, .80, (.035, .034, .033), 0, .5), 'inter': (0, .72, (.05, .05, .05), 0, .2), 'red': (.1, .4, (.5, .3, .25), 1, .5), 'armor': (.12, .50, (.060, .048, .040), 1, 1.)}[k]
    rough = MATE.get(k, rough); m = MAT[k]; m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new; o = N('ShaderNodeOutputMaterial')
    def M(op, a, b, cl=False):
        q = N('ShaderNodeMath'); q.operation = op; q.use_clamp = cl
        for i, v in enumerate((a, b)): L(v, q.inputs[i]) if not isinstance(v, (int, float)) else setattr(q.inputs[i], 'default_value', v)
        return q.outputs[0]
    def mix(f, a, b):
        q = N('ShaderNodeMix'); q.data_type = 'RGBA'; L(f, q.inputs[0])
        for i, v in ((6, a), (7, b)): L(v, q.inputs[i]) if not isinstance(v, tuple) else setattr(q.inputs[i], 'default_value', (*v, 1))
        return q.outputs[2]
    pos = N('ShaderNodeTexCoord').outputs['Object']
    def noise(sc, det=6, st=None):
        q = N('ShaderNodeTexNoise'); q.inputs['Scale'].default_value = sc; q.inputs['Detail'].default_value = det; v = pos
        if st: g = N('ShaderNodeMapping'); g.inputs['Scale'].default_value = st; L(pos, g.inputs[0]); v = g.outputs[0]
        L(v, q.inputs['Vector']); return q.outputs[0]
    bv = N('ShaderNodeBevel'); bv.samples = 6; bv.inputs['Radius'].default_value = .010; geo = N('ShaderNodeNewGeometry'); dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; L(bv.outputs[0], dot.inputs[0]); L(geo.outputs['Normal'], dot.inputs[1])
    big, mid = noise(1.6, 7), noise(9, 8); edge = M('MULTIPLY', M('SUBTRACT', 1., dot.outputs['Value']), 9., True)
    wear = M('MULTIPLY', edge, M('MULTIPLY', M('SUBTRACT', M('ADD', M('MULTIPLY', mid, .5), M('MULTIPLY', big, .5)), .40), 6., True), True)
    if k in ('paint', 'metal', 'steel', 'armor'):
        for sc, st, lim in ((3., (.3, 2., 5.), .655), (4., (4., 2., .5), .67)): wear = M('MAXIMUM', wear, M('MULTIPLY', M('SUBTRACT', noise(sc, 9, st), lim-(.055 if k == 'armor' else 0)), 9., True))
    if k in ('paint', 'metal', 'steel', 'armor'): wear = M('MAXIMUM', wear, M('MULTIPLY', M('MULTIPLY', M('SUBTRACT', noise(26, 6), .655), 14., True), M('MULTIPLY', M('SUBTRACT', big, .47), 9., True)))
    wear = M('MULTIPLY', wear, wearf*WEAR)
    if ARETE and k in ('paint', 'metal', 'steel', 'armor'): wear = M('MAXIMUM', wear, M('MULTIPLY', M('MULTIPLY', M('SUBTRACT', edge, .30), 2.2, True), ARETE))       # filet de métal propre et régulier sur les arêtes
    ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = .16; dirt = M('MULTIPLY', M('SUBTRACT', 1., M('POWER', ao.outputs['AO'], 1.4)), .85, True)
    v = N('ShaderNodeVectorMath'); v.operation = 'SCALE'; v.inputs[0].default_value = c; L(M('ADD', .20, M('MULTIPLY', M('ADD', big, mid), .80)), v.inputs['Scale']); col = mix(dirt, mix(wear, v.outputs[0], chip), tuple(q*.18 for q in c))
    ro = M('ADD', M('ADD', rough-.30, M('MULTIPLY', M('ADD', big, mid), .30)), M('MULTIPLY', dirt, .25), True)
    cc = N('ShaderNodeCombineColor'); cc.inputs[0].default_value = 1; L(ro, cc.inputs[1]); L(M('ADD', M('MULTIPLY', M('SUBTRACT', 1., wear), metal), M('MULTIPLY', wear, float(chipm)), True), cc.inputs[2])
    e = lambda q: (lambda n: (L(q, n.inputs[0]), n.outputs[0])[1])(N('ShaderNodeEmission')); b = N('ShaderNodeBsdfPrincipled'); bu = N('ShaderNodeBump'); bu.inputs['Strength'].default_value = {'rubber': .5, 'inter': .5, 'dark': .35}.get(k, .10); bu.inputs['Distance'].default_value = .004; L(noise(170 if k in ('rubber', 'inter', 'dark') else 60, 3), bu.inputs['Height']); L(bv.outputs[0], bu.inputs['Normal']); L(bu.outputs[0], b.inputs['Normal'])
    return t, o.inputs[0], {'base': e(col), 'rm': e(cc.outputs[0]), 'normal': b.outputs[0]}
def simple(name, c, metal=0., rough=.5, emit=0., alpha=None):
    m = MAT[name]; m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    if emit: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = emit
    if alpha is not None: b.inputs['Alpha'].default_value = alpha; m.surface_render_method = 'BLENDED'
    return m
def signal():       # une seule matière : palette de cases, couleur + lueur
    if HDR:
        fact, tab = HDR; n = len(SIG); W, H = 16*n, 64; im = {q: bpy.data.images.new(q, W, H) for q in ('sig_base', 'sig_glow')}; enc = lambda v: 1.055*v**(1/2.4)-.055 if v > .0031 else v*12.92
        for q, i in im.items():
            px = []
            for y in range(H):
                t = abs((y+.5)/H-.5)*2; t = max(0, min(1, (t-.18)/.72)); t = t*t*(3-2*t)
                for x in range(W): a, b, c = tab[SIG[x//16]]; px += [enc(min(1, max(0, v))) for v in (c if q == 'sig_base' else [(u*(1-t)+v*t)/fact for u, v in zip(a, b)])]+[1]
            i.pixels = px; i.file_format = 'PNG'; i.filepath_raw = f'{WD}/{q}.png'; i.save()
        m = bpy.data.materials.new('Signal'); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .3; b.inputs['Emission Strength'].default_value = 1
        for q, s in (('sig_base', 'Base Color'), ('sig_glow', 'Emission Color')): k = t.nodes.new('ShaderNodeTexImage'); k.image = im[q]; t.links.new(k.outputs[0], b.inputs[s])
        return m
    n = len(SIG); W = 8*n; im = {q: bpy.data.images.new(q, W, 8) for q in ('sig_base', 'sig_glow')}
    for q, i in im.items():
        px = []
        enc = lambda v: 1.055*v**(1/2.4)-.055 if v > .0031 else v*12.92
        for y in range(8):
            for x in range(W): c, e = SIGC[SIG[x//8]]; f = e if q == 'sig_glow' else (.25 if e else 1.); px += [enc(v*f) for v in c]+[1]
        i.pixels = px; i.file_format = 'PNG'; i.filepath_raw = f'{WD}/{q}.png'; i.save()
    m = bpy.data.materials.new('Signal'); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .4; b.inputs['Emission Strength'].default_value = 1
    for q, s in (('sig_base', 'Base Color'), ('sig_glow', 'Emission Color')): k = t.nodes.new('ShaderNodeTexImage'); k.image = im[q]; k.interpolation = 'Closest'; t.links.new(k.outputs[0], b.inputs[s])
    return m
def reflet(a, ob, gs, gid, sigo, m):
    """Lumière des lampes reçue par la carrosserie, cuite en émission : les alentours de chaque rampe s'éclairent sans coûter une lampe au jeu."""
    ids = {gid[g.split('.')[0]] for g in gs}; bm = bmesh.new(); bm.from_mesh(sigo.data); ly = bm.faces.layers.int['gid']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[ly] not in ids], context='FACES'); me = bpy.data.meshes.new('l'); bm.to_mesh(me); bm.free()
    for k in sigo.data.materials:
        q = bpy.data.materials.new('l_'+k.name); q.use_nodes = True; b = next(n for n in q.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); c0, c1, _ = HDR[1][k.name]; e = [(u+v)/2 for u, v in zip(c0, c1)]; t = max(max(e), 1e-4); b.inputs['Emission Color'].default_value = (*[v/t for v in e], 1); b.inputs['Emission Strength'].default_value = t; me.materials.append(q)
    lo = bpy.data.objects.new('l', me); S.collection.objects.link(lo); g = bpy.data.materials.new('gris'); g.use_nodes = True; t = g.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (.5, .5, .5, 1); b.inputs['Roughness'].default_value = .5; b.inputs['Specular IOR Level'].default_value = 0
    im = bpy.data.images.new(a+'_reflet', 1024, 1024, float_buffer=True, is_data=True); n = t.nodes.new('ShaderNodeTexImage'); n.image = im; t.nodes.active = n; ob.data.materials[0] = g; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; sm = S.cycles.samples; S.cycles.samples = 256 if S.cycles.device == 'GPU' else 64
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}); S.cycles.samples = sm; import numpy as np; A = np.array(im.pixels[:], np.float32).reshape(1024, 1024, 4)
    B = A[..., :3]; B = sum(np.roll(np.roll(B, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1))/9*REFLET; B = B/(1+B); B = np.where(B > .0031, 1.055*np.maximum(B, 1e-6)**(1/2.4)-.055, B*12.92); A[..., :3] = B; A[..., 3] = 1
    out = bpy.data.images.new(a+'_lueur', 1024, 1024); out.pixels = A.ravel().tolist(); out.filepath_raw = f'{WD}/{a}_lueur.png'; out.file_format = 'PNG'; out.save(); ob.data.materials[0] = m; bpy.data.objects.remove(lo)
    t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); n = t.nodes.new('ShaderNodeTexImage'); n.image = out; t.links.new(n.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1; print('cuit', a, 'reflet', flush=True)
REFLET = .10
def emission_hdr(f, noms):
    """glTFast ignore KHR_materials_emissive_strength : le facteur est écrit directement dans emissiveFactor."""
    import json, struct; b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n])
    for m in j['materials']:
        if m['name'] in noms: m['emissiveFactor'] = [noms[m['name']]]*3
    h = json.dumps(j, separators=(',', ':')).encode(); h += b' '*(-len(h) % 4); r = b[20+n:]; open(f, 'wb').write(struct.pack('<III', 0x46546C67, 2, 20+len(h)+len(r))+struct.pack('<II', len(h), 0x4E4F534A)+h+r)
def finish(atlas, instances={}, pivots={}, size=2048, density={}):
    """atlas : {nom: [groupes]} ; instances : {groupe: [(nom, matrice)]} ; pivots : {groupe: (x, y, z)}."""
    global WD
    WD = os.path.dirname(os.path.abspath(OUTF))+'/w'; os.makedirs(WD, exist_ok=True); gid = {g: i for i, g in enumerate(dict.fromkeys(g.split('.')[0] for _, g, _ in P))}
    for o, g, sm in P:
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        for m in [m.name for m in o.modifiers]: bpy.ops.object.modifier_apply(modifier=m)
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(sm)); o.select_set(False); a = o.data.attributes.new('gid', 'INT', 'FACE'); a.data.foreach_set('value', [gid[g.split('.')[0]]]*len(o.data.polygons))
    baked = set(C); J = {}
    def join(L, name):
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in L]; bpy.context.view_layer.objects.active = L[0]
        if len(L) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = name; return o
    si = [o for o, _, _ in P if o.data.materials[0].name in SIG]; gl = [o for o, _, _ in P if o.data.materials[0].name in ('glass', 'lens')]
    for a, gs in atlas.items(): J[a] = join([o for o, g, _ in P if g in gs and o.data.materials[0].name in baked], a)
    sigo = join(si, 'sig'); glo = join(gl, 'verre') if gl else None
    if MODE == 'apercu':
        for k, (m, r) in {'paint': (.10, .56), 'metal': (.55, .50), 'dark': (0, .62), 'steel': (.9, .38), 'rubber': (0, .8), 'inter': (0, .7), 'red': (.1, .4), 'armor': (0, .46)}.items(): simple(k, C[k], m, r)
        for k in ([] if HDR else SIG): simple(k, SIGC[k][0], 0, .4, 1.5*SIGC[k][1])
    else:
        SF = {k: surface(k, c) for k, c in C.items()}
        S.render.engine = 'CYCLES'; S.cycles.device = 'CPU'; S.cycles.use_denoising = False; S.render.bake.margin = 5; S.render.threads_mode = 'FIXED'; S.render.threads = THREADS
        try:
            pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
            for q in pr.devices: q.use = q.type == 'OPTIX'
            if any(q.use for q in pr.devices): S.cycles.device = 'GPU'
        except Exception as e: print('CPU', e)
        S.cycles.samples = 32 if S.cycles.device == 'GPU' else 10
        D = [V(math.cos(i*2.39996)*math.sqrt(1-(1-(2*i+1)/90)**2), math.sin(i*2.39996)*math.sqrt(1-(1-(2*i+1)/90)**2), 1-(2*i+1)/90) for i in range(90)]
        for a, ob in J.items():
            bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=bm.faces); tr = BVHTree.FromBMesh(bm)
            def seen(f):
                n = f.normal; c = f.calc_center_median(); Q = [c+n*.0008]+[c.lerp(v.co, .8)+n*.0008 for v in f.verts]
                if f.calc_area() > .02: Q += [f.verts[i].co.lerp(f.verts[(i+1) % 3].co, h).lerp(c, .25)+n*.0008 for i in range(3) for h in (.25, .5, .75)]
                return any(d.dot(n) > .03 and tr.ray_cast(p, d)[0] is None for d in D for p in Q)
            dead = [f for f in bm.faces if f.calc_area() < 1e-8 or not seen(f)]; print('cachees', a, len(dead), '/', len(bm.faces), flush=True); bmesh.ops.delete(bm, geom=dead, context='FACES'); bm.to_mesh(ob.data); bm.free()
            for o in bpy.data.objects: o.hide_render = o is not ob
            bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
            bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=.0015); bpy.ops.object.mode_set(mode='OBJECT'); uvs = ob.data.uv_layers.active.data; nm_ = [m.name for m in ob.data.materials]
            for p in ob.data.polygons:
                k_ = {'inter': .42, 'dark': .5}.get(nm_[p.material_index], 1.)
                if k_ != 1.:
                    for l in p.loop_indices: uvs[l].uv = uvs[l].uv*k_
            bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(shape_method='CONVEX', margin_method='FRACTION', margin=.0010, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
            used = {ob.data.materials[p.material_index].name for p in ob.data.polygons}; T = {}
            sz = size if not isinstance(size, dict) else size[a]
            for q in ('base', 'normal', 'rm'):
                im = T[q] = bpy.data.images.new(f'{a}_{q}', sz, sz, is_data=q != 'base')
                for k in used: t, surf, pp = SF[k]; t.links.new(pp[q], surf); n = t.nodes.new('ShaderNodeTexImage'); n.image = im; t.nodes.active = n
                bpy.ops.object.bake(type='NORMAL' if q == 'normal' else 'EMIT'); im.filepath_raw = f'{WD}/{a}_{q}.png'; im.file_format = 'PNG'; im.save(); print('cuit', a, q, flush=True)
            m = bpy.data.materials.new(a); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); L = t.links.new; X = {}
            for q, im in T.items(): X[q] = t.nodes.new('ShaderNodeTexImage'); X[q].image = im
            nm, se = t.nodes.new('ShaderNodeNormalMap'), t.nodes.new('ShaderNodeSeparateColor'); L(X['base'].outputs[0], b.inputs['Base Color']); L(X['normal'].outputs[0], nm.inputs['Color']); L(nm.outputs[0], b.inputs['Normal']); L(X['rm'].outputs[0], se.inputs[0]); L(se.outputs[1], b.inputs['Roughness']); L(se.outputs[2], b.inputs['Metallic'])
            ob.data.materials.clear(); ob.data.materials.append(m); ob.data.polygons.foreach_set('material_index', [0]*len(ob.data.polygons))
            if HDR: reflet(a, ob, atlas[a], gid, sigo, m)
    if MODE != 'apercu' or HDR:
        names = [m.name for m in sigo.data.materials]; lu = sigo.data.uv_layers.get('lueur'); lv = [l.uv[1] for l in lu.data] if lu else None; uv = sigo.data.uv_layers[0] if sigo.data.uv_layers else sigo.data.uv_layers.new(name='UVMap')
        for p in sigo.data.polygons:
            for l in p.loop_indices: uv.data[l].uv = ((SIG.index(names[p.material_index])+.5)/len(SIG), lv[l] if lv and lv[l] > .01 else .5)
        sm = signal(); sigo.data.materials.clear(); sigo.data.materials.append(sm); sigo.data.polygons.foreach_set('material_index', [0]*len(sigo.data.polygons))
    if HDR: simple('lens', (.75, .82, .90), .0, .04, 0, .10)
    simple('glass', (.012, .014, .017), .0, .05, 0, VERRE)
    every = [*J.values(), sigo]+([glo] if glo else [])
    for o in every: o.hide_render = False
    for o in every[1:]:
        for a in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(a)
    for o in every:
        while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[-1])
        if o.data.uv_layers: o.data.uv_layers[0].name = 'UVMap'
        else: o.data.uv_layers.new(name='UVMap')
    al = join(every, 'tout'); R = Matrix(((0, 1, 0, 0), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))      # avant : -Y Blender = +Z GLB
    res = []
    for g, i in gid.items():
        bm = bmesh.new(); bm.from_mesh(al.data); ly = bm.faces.layers.int['gid']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[ly] != i], context='FACES'); pv = V(*pivots.get(g, (0, 0, 0))); bm.transform(R @ Matrix.Translation(-pv)); me = bpy.data.meshes.new(g); bm.to_mesh(me); bm.free()
        for m in al.data.materials: me.materials.append(m)
        us = sorted({p.material_index for p in me.polygons}); keep = [me.materials[u] for u in us]; idx = [us.index(p.material_index) for p in me.polygons]; me.materials.clear(); [me.materials.append(m) for m in keep]; me.polygons.foreach_set('material_index', idx); me.attributes.remove(me.attributes['gid'])
        for n, (loc, rz) in (instances.get(g) or {g: (pv, 0)}).items(): q = me.copy() if rz else me; q.transform(Matrix.Rotation(math.radians(rz), 4, 'Z')); o = bpy.data.objects.new(n, q); S.collection.objects.link(o); o.location = R @ V(*loc); res.append(o)   # rotation cuite : objets à rotation nulle
    bpy.data.objects.remove(al); tris = sum(len(p.vertices)-2 for o in res for p in o.data.polygons)
    for n, p in EMPTY.items(): e = bpy.data.objects.new(n, None); S.collection.objects.link(e); e.location = R @ V(*p); e.empty_display_size = .1; res.append(e)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in res]
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(OUTF), export_format='GLB', use_selection=True, export_image_format='AUTO' if MODE == 'apercu' else 'JPEG', export_image_quality=88, export_animations=False)
    if HDR: emission_hdr(OUTF, {'Signal': HDR[0]})
    print('VEHICULE', OUTF, tris, 'tris', os.path.getsize(OUTF)//1024, 'Ko', {o.name: len(o.data.polygons) for o in res if o.type == 'MESH'})
def collision(boxes, f):
    """Volumes convexes : listes de sommets ; un objet Collision_N chacun."""
    R = Matrix(((0, 1, 0, 0), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))); L = []
    for i, q in enumerate(boxes):
        bm = bmesh.new(); [bm.verts.new(p) for p in q]; h = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=list({e for e in h['geom_unused']+h['geom_interior'] if isinstance(e, bmesh.types.BMVert)}), context='VERTS'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.transform(R); me = bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(f'Collision_{i}', me); S.collection.objects.link(o); L.append(o)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in L]; bpy.ops.export_scene.gltf(filepath=os.path.abspath(f), export_format='GLB', use_selection=True)
