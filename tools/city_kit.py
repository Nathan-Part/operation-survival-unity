"""Pièces de la map Urban (style semi-réaliste) : murs percés, balcons, stores, escaliers, arbres… Mètres, Z en haut.
Tout est regroupé par matière ; la couleur de sommet porte la teinte et la saleté (bas des murs, coulures)."""
import bpy, bmesh, os, math, random
import numpy as np
from mathutils import Matrix, Vector, noise as mn
B, T, TILE, LIGHTS, PROPS, FAR = {}, [Matrix()], {}, [], {}, [False]
rnd = random.Random(4)
class at:
    def __init__(s, x, y, z=0, r=0): s.m = T[-1] @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(r), 4, 'Z')
    def __enter__(s): T.append(s.m)
    def __exit__(s, *a): T.pop()
def material(name, tex=None, tile=2., color=(1, 1, 1), rough=.6, metal=0., emit=0., mask=False, d='', bump=1.):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; b = next(n for n in N if n.type == 'BSDF_PRINCIPLED'); TILE[name] = tile
    b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    def img(p, data):
        t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p, check_existing=True)
        if data: t.image.colorspace_settings.name = 'Non-Color'
        return t
    if tex:
        c = img(f"{d}/{tex}_c.{'png' if mask else 'jpg'}", False); vc = N.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'; mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1
        L.new(c.outputs[0], mx.inputs[6]); L.new(vc.outputs[0], mx.inputs[7]); L.new(mx.outputs[2], b.inputs['Base Color'])
        n = img(f'{d}/{tex}_n.jpg', True); nm = N.new('ShaderNodeNormalMap'); nm.inputs[0].default_value = bump; L.new(n.outputs[0], nm.inputs[1]); L.new(nm.outputs[0], b.inputs['Normal'])
        r = img(f'{d}/{tex}_r.jpg', True); s = N.new('ShaderNodeSeparateColor'); L.new(r.outputs[0], s.inputs[0]); L.new(s.outputs[1], b.inputs['Roughness']); L.new(s.outputs[2], b.inputs['Metallic'])
        if mask: rd = N.new('ShaderNodeMath'); rd.operation = 'GREATER_THAN'; rd.inputs[1].default_value = .45; L.new(c.outputs[1], rd.inputs[0]); L.new(rd.outputs[0], b.inputs['Alpha']); m.use_backface_culling = False
    else: b.inputs['Base Color'].default_value = (*color, 1)
    if not mask: m.use_backface_culling = True
    if emit: b.inputs['Emission Color'].default_value = (*color, 1); b.inputs['Emission Strength'].default_value = emit
    return name
WALLS = ('plaster', 'plaster2', 'concrete')
STREAK = []        # (x, y, z, rayon, longueur) : coulures sous les appuis et bords de toit
def shade(m, p):
    k = .9+.2*mn.noise(p*.33)+.1*mn.noise(p*1.4)
    if m in WALLS:
        k *= 1-.34*math.exp(-max(0, p.z)/.45)
        for x, y, z, r, l in STREAK:
            if z-l < p.z <= z+.01 and (d := math.hypot(p.x-x, p.y-y)) < r: k *= 1-.3*(1-d/r)*(1-(z-p.z)/l)
    return min(1, k)
def poly(m, pts, uv=None, tint=(1, 1, 1), swap=False, nor=None):
    q = [T[-1] @ Vector(p) for p in pts]; V = [Vector(p) for p in pts]; n = (V[1]-V[0]).cross(V[-1]-V[0]); t = TILE[m]
    if uv is None:
        if abs(n.z) > .7*n.length: uv = [(p.x/t, p.y/t) for p in V]
        else: h = Vector((-n.y, n.x, 0)).normalized(); uv = [(p.dot(h)/t, p.z/t) for p in V]
        if swap: uv = [(b, a) for a, b in uv]
    B.setdefault(m, []).append((q, uv, tint, nor))
def bb(m, x0, y0, z0, x1, y1, z1, b=.012, **k):   # boîte aux arêtes chanfreinées
    lo, hi = (min(x0, x1), min(y0, y1), min(z0, z1)), (max(x0, x1), max(y0, y1), max(z0, z1)); b = 0 if FAR[0] else min(b, *(.45*(hi[i]-lo[i]) for i in range(3)))
    def P(s, ax): return tuple((hi[i]-(0 if i == ax else b)) if s[i] > 0 else (lo[i]+(0 if i == ax else b)) for i in range(3))
    for ax in range(3):
        u, v = [(1, 2), (2, 0), (0, 1)][ax]
        for sg in (-1, 1):
            c = []
            for a, d in ((-1, -1), (1, -1), (1, 1), (-1, 1)): s = [0]*3; s[ax], s[u], s[v] = sg, a, d; c.append(P(s, ax))
            poly(m, c if sg > 0 else c[::-1], **k)
        if b < .005: continue
        for a in (-1, 1):
            for d in (-1, 1):
                s0, s1 = [0]*3, [0]*3; s0[ax], s1[ax] = -1, 1; s0[u] = s1[u] = a; s0[v] = s1[v] = d; c = [P(s0, u), P(s1, u), P(s1, v), P(s0, v)]; poly(m, c if a*d < 0 else c[::-1], **k)
    if b < .005: return
    for i in range(8):
        s = [1 if i >> j & 1 else -1 for j in range(3)]; c = [P(s, 0), P(s, 1), P(s, 2)]; poly(m, c if s[0]*s[1]*s[2] > 0 else c[::-1], **k)
def cb(m, x, y, z, sx, sy, sz, b=.012, **k): bb(m, x-sx/2, y-sy/2, z, x+sx/2, y+sy/2, z+sz, b, **k)
def tube(m, pts, r, n=8, cap=True, vs=1., **k):    # tube le long d'une ligne ; r constant ou liste
    pts = [Vector(p) for p in pts]; R = r if hasattr(r, '__len__') else [r]*len(pts); rings, ref, L = [], None, [0]
    for i, p in enumerate(pts):
        d = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized(); ref = ref or (Vector((1, 0, 0)) if abs(d.x) < .9 else Vector((0, 1, 0))); a = (ref-d*ref.dot(d)).normalized(); ref = a; c = d.cross(a)
        rings.append([p+(a*math.cos(2*math.pi*j/n)+c*math.sin(2*math.pi*j/n))*R[i] for j in range(n)]); L.append(L[-1]+(pts[min(i+1, len(pts)-1)]-p).length)
    t = TILE[m]; per = max(1, round(2*math.pi*max(R)/t))
    for i in range(len(pts)-1):
        for j in range(n): e = (j+1) % n; poly(m, [rings[i][j], rings[i][e], rings[i+1][e], rings[i+1][j]], [(j/n*per, L[i]/t*vs), ((j+1)/n*per, L[i]/t*vs), ((j+1)/n*per, L[i+1]/t*vs), (j/n*per, L[i+1]/t*vs)], **k)
    if cap: poly(m, rings[0][::-1], **k); poly(m, rings[-1], **k)
def lathe(m, x, y, z, prof, n=20, **k):            # révolution : prof = [(rayon, hauteur)…] de bas en haut
    t = TILE[m]; r0 = max(p[0] for p in prof); per = max(1, round(2*math.pi*r0/t)); A = [(math.cos(2*math.pi*j/n), math.sin(2*math.pi*j/n)) for j in range(n+1)]; l = 0
    for (a, h), (b, g) in zip(prof, prof[1:]):
        l2 = l+math.hypot(b-a, g-h)
        for j in range(n):
            q = [(x+a*A[j][0], y+a*A[j][1], z+h), (x+a*A[j+1][0], y+a*A[j+1][1], z+h), (x+b*A[j+1][0], y+b*A[j+1][1], z+g), (x+b*A[j][0], y+b*A[j][1], z+g)]; u = [(j/n*per, l/t), ((j+1)/n*per, l/t), ((j+1)/n*per, l2/t), (j/n*per, l2/t)]
            if a < 1e-6: q, u = q[1:], u[1:]
            elif b < 1e-6: q, u = q[:3], u[:3]
            poly(m, q, u, **k)
        l = l2
def extrude(m, prof, y0, y1, step=9., **k):        # profil (x, z) antihoraire vu de -Y
    n = max(1, math.ceil((y1-y0)/step)); poly(m, [(x, y0, z) for x, z in prof], **k); poly(m, [(x, y1, z) for x, z in prof[::-1]], **k)
    for i in range(n):
        a, b = y0+(y1-y0)*i/n, y0+(y1-y0)*(i+1)/n
        for (x, z), (u, w) in zip(prof, prof[1:]+prof[:1]): poly(m, [(x, b, z), (x, a, z), (u, a, w), (u, b, w)][::-1], **k)
def light(kind, x, y, z): LIGHTS.append((kind, T[-1] @ Vector((x, y, z))))

# ---------- façades ----------
def edge(p, q): return (p[0], p[1], 0, math.degrees(math.atan2(q[1]-p[1], q[0]-p[0]))), math.hypot(q[0]-p[0], q[1]-p[1])
def grid(a, b, cuts, step=.5):
    c = sorted({round(v, 4) for v in [a, b, *cuts] if a <= v <= b}); o = [c[0]]
    for p, q in zip(c, c[1:]): n = max(1, math.ceil((q-p)/step)); o += [p+(q-p)*i/n for i in range(1, n+1)]
    return o
def skin(m, L, z0, z1, ops=(), depth=.2, x0=0, tint=(1, 1, 1)):    # mur percé vu de -Y ; ops : (x, z, l, h, type)
    X = grid(x0, L, [v for o in ops for v in (o[0]-o[2]/2, o[0]+o[2]/2)]); Z = grid(z0, z1, [v for o in ops for v in (o[1], o[1]+o[3])])
    for a, b in zip(X, X[1:]):
        for c, d in zip(Z, Z[1:]):
            u, v = (a+b)/2, (c+d)/2
            if any(abs(u-o[0]) < o[2]/2 and o[1] < v < o[1]+o[3] for o in ops): continue
            poly(m, [(a, 0, c), (b, 0, c), (b, 0, d), (a, 0, d)], tint=tint)
    for x, z, w, h, kind in ops:
        l, r, t = x-w/2, x+w/2, z+h; D = depth
        poly(m, [(l, D, z), (l, 0, z), (l, 0, t), (l, D, t)][::-1], tint=tint); poly(m, [(r, 0, z), (r, D, z), (r, D, t), (r, 0, t)][::-1], tint=tint); poly(m, [(l, 0, t), (r, 0, t), (r, D, t), (l, D, t)], tint=tint); poly(m, [(l, D, z), (r, D, z), (r, 0, z), (l, 0, z)][::-1], tint=tint)
        with at(x, D, z): FILL[kind.split('*')[0]](w, h, kind)
def f_window(w, h, k):
    g = 'glass-lit' if 'lit' in k else 'glass'; y = -.04; poly(g, [(-w/2, y, 0), (w/2, y, 0), (w/2, y, h), (-w/2, y, h)]); f = .055
    if FAR[0]: return
    for a in (-w/2, -f/2, w/2-f): bb('metal', a, y-.05, 0, a+f, y+.02, h, .008)
    for z in (0, h-f, h*.68): bb('metal', -w/2, y-.045, z, w/2, y+.02, z+f*(.7 if z == h*.68 else 1), .008)
    bb('concrete', -w/2-.1, -.32, -.09, w/2+.1, 0, 0, .015, tint=(.95, .92, .88)); bb('concrete', -w/2-.07, -.235, h, w/2+.07, -.15, h+.12, .012)
    p = T[-1] @ Vector((0, -.2, -.09)); STREAK.append((p.x, p.y, p.z, w*.62, 1.5))
    if 'bars' in k:
        for i in range(1, int(w/.13)): cb('metal', -w/2+i*w/int(w/.13), -.15, .0, .016, .016, h, .003)
        for z in (h*.22, h*.78): bb('metal', -w/2, -.158, z, w/2, -.142, z+.03, .003)
def f_shutter(w, h, k):
    t = (.86, .9, .92) if 'b' in k[7:] else (1, .97, .92); poly('shutter', [(-w/2, -.05, 0), (w/2, -.05, 0), (w/2, -.05, h), (-w/2, -.05, h)], tint=t)
    for s in (-1, 1): bb('metal', s*w/2, -.12, 0, s*(w/2-.07), 0, h)
    bb('metal', -w/2, -.1, 0, w/2, -.03, .09); bb('metal', -w/2, -.17, h-.3, w/2, 0, h, .02); cb('metal', 0, -.08, .3, .3, .05, .04)
def f_door(w, h, k):
    t = (.62, .55, .47); poly('metal', [(-w/2, -.03, 0), (w/2, -.03, 0), (w/2, -.03, h), (-w/2, -.03, h)], tint=t)
    for a, b in ((.1, h*.44), (h*.5, h-.12)): bb('metal', -w/2+.13, -.055, a, w/2-.13, -.03, b, .015, tint=t)
    for s in (-1, 1): bb('metal', s*w/2, -.09, 0, s*(w/2-.07), 0, h)
    bb('metal', -w/2, -.09, h-.07, w/2, 0, h); tube('metal', [(w/2-.2, -.06, 1), (w/2-.2, -.12, 1), (w/2-.32, -.12, 1)], .012, 6)
def f_french(w, h, k):
    poly('glass-lit' if 'lit' in k else 'glass', [(-w/2, -.04, 0), (w/2, -.04, 0), (w/2, -.04, h), (-w/2, -.04, h)])
    for a in (-w/2, -.04, w/2-.08): bb('wood', a, -.1, 0, a+.08, .02, h, swap=True)
    for z in (0, .75, h-.09): bb('wood', -w/2, -.09, z, w/2, .02, z+.09)
FILL = dict(window=f_window, shutter=f_shutter, door=f_door, french=f_french)
def offset(P, d):   # polygone convexe antihoraire, vers l'extérieur
    o = []
    for i in range(len(P)):
        a, b, c = (Vector((*P[(i+j) % len(P)][:2], 0)) for j in (-1, 0, 1)); u, v = (b-a).normalized(), (c-b).normalized(); n, m = Vector((u.y, -u.x, 0)), Vector((v.y, -v.x, 0)); s = (n+m).normalized(); o.append(tuple((b+s*d/max(.3, s.dot(n)))[:2]))
    return o
def building(P, H, faces, wall='plaster', bands=(), par=.95, gaps={}):
    for i in range(len(P)):
        q, L = edge(P[i], P[(i+1) % len(P)]); g = gaps.get(i)
        with at(*q):
            for s in range(int(L/2.3)+1): p = T[-1] @ Vector((s*2.3+rnd.random(), 0, H+par if not g else H)); STREAK.append((p.x, p.y, p.z, .5+.6*rnd.random(), .8+1.8*rnd.random()))
            skin(wall, L, 0, H, faces.get(i, ()))
            for z in bands: bb('concrete', -.09, -.09, z-.13, L+.09, .02, z+.13, .02, tint=(1, .96, .9))
            for a, b in ([(0, L)] if not g else [(0, g[0]), (g[1], L)]):
                if b-a < .1: continue
                skin(wall, b, H, H+par, x0=a); poly(wall, [(b, .24, H), (a, .24, H), (a, .24, H+par), (b, .24, H+par)]); bb('concrete', a-(.06 if a == 0 else 0), -.06, H+par, b+(.06 if b == L else 0), .3, H+par+.1, .02, tint=(1, .96, .9))
                for x, s in ((a, 1), (b, -1)):
                    if 0 < x < L: c = [(x, 0, H), (x, .24, H), (x, .24, H+par), (x, 0, H+par)]; poly(wall, c if s < 0 else c[::-1])
    poly('roof', [(*p, H) for p in P])
def on(P, i): return at(*edge(P[i], P[(i+1) % len(P)])[0])
def rail(pts, z, h=1., closed=False):
    for a, b in zip(pts, pts[1:]+([pts[0]] if closed else [])):
        q, L = edge(a, b)
        with at(*q[:2], z, q[3]):
            for s in (.08, h-.02): bb('metal', 0, -.02, s, L, .02, s+.04, .006)
            n = max(1, round(L/.13)); [cb('metal', L*i/n, 0, .1, .016 if i % 10 else .045, .016 if i % 10 else .045, h-.1, .003) for i in range(n+1)]
def awning(x0, x1, z, d=1.35, drop=.55):   # repère de façade
    n = max(2, round((x1-x0)/.5))
    for i in range(n):
        a, b = x0+(x1-x0)*i/n, x0+(x1-x0)*(i+1)/n; sag = .035; e = -d+.03*(i % 2)
        for k in range(3):
            y0, y1 = e*(k+1)/3, e*k/3; f = lambda t: z-drop*t-sag*math.sin(math.pi*t); c = [(a, y0, f((k+1)/3)), (b, y0, f((k+1)/3)), (b, y1, f(k/3)), (a, y1, f(k/3))]; poly('fabric', c); poly('fabric', [(p, q, r-.012) for p, q, r in c][::-1], tint=(.7, .7, .7))
        v = .2+.05*(i % 2); c = [(a, e, z-drop-v), (b, e, z-drop-v), (b, e, z-drop), (a, e, z-drop)]; poly('fabric', c); poly('fabric', [(p, q+.008, r) for p, q, r in c][::-1], tint=(.7, .7, .7))
    for x in (x0+.06, x1-.06, (x0+x1)/2): tube('metal', [(x, 0, z-.02), (x, -d+.04, z-drop-.03)], .02, 6); tube('metal', [(x, 0, z-1.), (x, -d+.1, z-drop-.05)], .014, 6)
def prop(name, x, y, z, a=0, s=1.):     # objet scanné (instances d'un même maillage)
    M = T[-1] @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(a), 4, 'Z') @ Matrix.Scale(s, 4); PROPS.setdefault(name, []).append(M)
def load_props(root, spec):       # spec : nom -> (fichier, objets retenus, part de triangles gardée)
    out = {}
    for name, (f, keep, ratio) in spec.items():
        if name not in PROPS: continue
        old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{root}/{f}/{f}.gltf'); new = [o for o in bpy.data.objects if o not in old]; O = [o for o in new if o.type == 'MESH' and any(o.name.split('.')[0] == k for k in keep)]
        assert O, name
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in O]; bpy.context.view_layer.objects.active = O[0]; bpy.ops.object.make_single_user(object=True, obdata=True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if len(O) > 1: bpy.ops.object.join()
        o = O[0]
        if len(o.data.materials) > 1:      # la 2e matière (grilles à opacité séparée) n'est pas exportable telle quelle
            k = bmesh.new(); k.from_mesh(o.data); bmesh.ops.delete(k, geom=[f for f in k.faces if f.material_index], context='FACES'); k.to_mesh(o.data); k.free(); [o.data.materials.pop() for _ in range(len(o.data.materials)-1)]
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; bpy.ops.object.modifier_apply(modifier='d'); me = o.data; c = [(min(v.co[i] for v in me.vertices)+max(v.co[i] for v in me.vertices))/2 for i in range(3)]; lo = min(v.co.z for v in me.vertices)
        for v in me.vertices: v.co -= Vector((c[0], c[1], lo))
        me.name = 'PROP_'+name; n = sum(len(p.vertices)-2 for p in me.polygons)
        for i, M in enumerate(PROPS[name]): q = bpy.data.objects.new(f'PROP_{name}_{i}', me); q.matrix_world = M; bpy.context.collection.objects.link(q)
        for x in new:
            try: bpy.data.objects.remove(x)
            except ReferenceError: pass
        print(f'  objet {name:12}{n} tri x {len(PROPS[name])}')
SCANS = [False]
def ac(x, z):
    if SCANS[0]: prop('clim', x, -.24, z-.3, 0, 1.); return tube('painted', [(x+.3, -.2, z+.1), (x+.5, -.05, z), (x+.5, -.04, z-1.6)], .02, 6, tint=(.75, .7, .62))
    bb('painted', x-.45, -.42, z, x+.45, -.08, z+.66, .03, tint=(1, 1, 1)); c = (x-.1, -.425, z+.33)
    lathe_y('metal', c, .25); [tube('metal', [(c[0]-r, c[1]-.012, c[2]), (c[0], c[1]-.012, c[2]+r), (c[0]+r, c[1]-.012, c[2]), (c[0], c[1]-.012, c[2]-r), (c[0]-r, c[1]-.012, c[2])], .006, 4, False) for r in (.1, .18)]
    for s in (-.35, .35): bb('metal', x+s-.02, -.45, z-.05, x+s+.02, 0, z-.01, .004); tube('metal', [(x+s, -.4, z-.03), (x+s, 0, z-.38)], .012, 5)
    tube('painted', [(x+.4, -.2, z+.1), (x+.55, -.05, z), (x+.55, -.04, z-1.6)], .02, 6, tint=(.75, .7, .62))
def lathe_y(m, c, r, n=20):
    P = [(c[0]+r*math.cos(2*math.pi*j/n), c[1], c[2]+r*math.sin(2*math.pi*j/n)) for j in range(n)]; poly(m, P, tint=(.35, .35, .35))
    for j in range(5): a = 2*math.pi*j/5; poly(m, [(c[0], c[1]-.006, c[2]), (c[0]+r*.9*math.cos(a), c[1]-.006, c[2]+r*.9*math.sin(a)), (c[0]+r*.9*math.cos(a+.7), c[1]-.006, c[2]+r*.9*math.sin(a+.7))], tint=(.8, .8, .8))
def walllamp(x, z):
    bb('metal', x-.07, -.05, z-.1, x+.07, 0, z+.1); tube('metal', [(x, -.03, z+.05), (x, -.2, z+.12), (x, -.24, z+.06)], .014, 6); lathe('metal', x, -.24, z-.06, [(.13, 0), (.05, .1), (.03, .13)], 12); lathe('bulb', x, -.24, z-.13, [(0, 0), (.05, .03), (.055, .08), (.03, .1)], 10); light('mur', x, -.34, z-.16)
def pipe(x, z0, z1): tube('painted', [(x, -.07, z1), (x, -.07, z0+.3), (x, -.18, z0+.12)], .05, 8, tint=(.6, .54, .47)); [bb('metal', x-.08, -.13, z, x+.08, 0, z+.04) for z in np.arange(z0+.8, z1, 1.6)]

# ---------- mobilier ----------
def crate(x, y, z, sx, sy, sz, r=0):
    with at(x, y, z, r):
        cb('wood', 0, 0, .02, sx-.05, sy-.05, sz-.04, .004, tint=(.72, .68, .62))
        for ax, (a, b) in enumerate(((sx, sy), (sy, sx))):
            for s in (-1, 1):
                with at(0, 0, 0, 90*ax):
                    for q in (.0, sz-.1): bb('wood', -a/2, s*b/2, q, a/2, s*(b/2-.03), q+.1, .006)
                    for q in (-1, 1): bb('wood', q*a/2, s*(b/2+.012), 0, q*(a/2-.1), s*(b/2-.02), sz, .006, swap=True)
def barrier(x, y, r, L=2.6, paint=None, z=0):
    with at(x, y, z, r):
        p = [(-.31, .05), (-.29, 0), (.29, 0), (.31, .05), (.31, .14), (.15, .36), (.1, .86), (.075, .9), (-.075, .9), (-.1, .86), (-.15, .36), (-.31, .14)]; t = .9+.1*rnd.random(); extrude('concrete', p, -L/2, L/2, .65, tint=(t, t*.97, t*.92))
        if paint:
            n = round(L/.33)
            for s in (-1, 1):
                for i in range(n):
                    c = paint if i % 2 else (.95, .92, .86); a, b = -L/2+L*i/n, -L/2+L*(i+1)/n; q = [(s*.129, a, .6), (s*.129, b, .6), (s*.105, b, .845), (s*.105, a, .845)]; poly('paint', q if s > 0 else q[::-1], tint=c)
def drum(x, y, z=0, tint=(.42, .55, .62)): prop('baril', x, y, z, x*70) if SCANS[0] else lathe('painted', x, y, z, [(0, 0), (.28, 0), (.29, .02), (.285, .28), (.3, .3), (.285, .32), (.285, .56), (.3, .58), (.285, .6), (.29, .87), (.3, .89), (.28, .9), (.27, .87), (0, .87)], 22, tint=tint)
def bin_(x, y, z, r=0, tint=(.2, .34, .55)):
    with at(x, y, z, r):
        a, b = .26, .31; q = lambda s, h: [(-s, -s, h), (s, -s, h), (s, s, h), (-s, s, h)]; A, C = q(a, .06), q(b, .92)
        for i in range(4): j = (i+1) % 4; poly('painted', [A[i], A[j], C[j], C[i]], tint=tint)
        bb('painted', -.34, -.36, .92, .34, .34, 1., .03, tint=tint); bb('painted', -.34, -.33, .84, .34, -.29, .92, .01, tint=tint); [tube('metal', [(s, .3, .1), (s*1.2, .3, .1)], .1, 10) for s in (-.25, .25)]
def lamp(x, y, z, r, h=6.2):
    with at(x, y, z, r):
        lathe('metal', 0, 0, 0, [(.17, 0), (.17, .1), (.1, .16), (.085, .9), (.06, 1.), (.045, h)], 12); tube('metal', [(0, 0, h-.3), (.12, 0, h), (.6, 0, h+.16), (1.5, 0, h+.2)], .034, 8)
        bb('metal', 1.35, -.12, h+.12, 2.05, .12, h+.25, .03); bb('bulb', 1.45, -.09, h+.095, 1.98, .09, h+.125, .004); light('rue', 1.7, 0, h-.05)
def wire(a, b, sag=.5, n=9, r=.011): a, b = Vector(a), Vector(b); tube('metal', [a.lerp(b, i/n)-Vector((0, 0, sag*4*(i/n)*(1-i/n))) for i in range(n+1)], r, 4, False, tint=(.3, .3, .3))
def tank(x, y, z, r=.85, h=1.7):
    for i in range(4): a = math.pi/4+i*math.pi/2; tube('metal', [(x+r*.8*math.cos(a), y+r*.8*math.sin(a), z), (x+r*.75*math.cos(a), y+r*.75*math.sin(a), z+.5)], .035, 6)
    lathe('shutter', x, y, z+.5, [(0, 0), (r, 0), (r, h), (r*.93, h+.1), (r*.35, h+.32), (r*.3, h+.42), (0, h+.44)], 26, tint=(.95, .93, .9)); tube('painted', [(x+r, y, z+.7), (x+r+.2, y, z+.65), (x+r+.2, y, z)], .03, 6)
def antenna(x, y, z, h=2.2):
    tube('metal', [(x, y, z), (x, y, z+h)], .02, 6); a = rnd.random()*3
    for k, w in ((.72, .7), (.8, .6), (.88, .5), (.96, .42)): tube('metal', [(x-w*math.cos(a), y-w*math.sin(a), z+h*k), (x+w*math.cos(a), y+w*math.sin(a), z+h*k)], .008, 4)
def dish(x, y, z, r=0):
    with at(x, y, z, r):
        tube('metal', [(0, 0, 0), (0, 0, .7)], .03, 6); P = [[(.42*k/4*math.cos(t), -.1-.12*(1-(k/4)**2)+.18*(0), .85+.42*k/4*math.sin(t)) for t in [2*math.pi*j/16 for j in range(16)]] for k in range(5)]
        for k in range(4):
            for j in range(16): e = (j+1) % 16; c = [P[k][j], P[k+1][j], P[k+1][e], P[k][e]] if k else [P[0][0], P[1][j], P[1][e]]; poly('painted', c, tint=(.75, .72, .68)); poly('painted', c[::-1], tint=(.6, .57, .53))

# ---------- végétation ----------
def card(m, c, up, side, w, h, center, tint=(1, 1, 1)):   # carte de feuillage, base en c ; normales tournées vers l'extérieur
    c, up, side = Vector(c), Vector(up).normalized(), Vector(side); side = (side-up*side.dot(up)).normalized(); q = [c-side*w/2, c+side*w/2, c+side*w/2+up*h, c-side*w/2+up*h]; u = [(0, 0), (1, 0), (1, 1), (0, 1)]
    n = side.cross(up); f = c+up*h/2-Vector(center)
    if n.dot(f) < 0: q, u = [q[1], q[0], q[3], q[2]], [(1, 0), (0, 0), (0, 1), (1, 1)]; n = -n
    k = .5+.5*rnd.random(); poly(m, q, u, tint=tuple(k*v for v in tint), nor=[(((p-Vector(center)).normalized()*1.6+n*.4+Vector((0, 0, .5))).normalized()) for p in q])
def olive(x, y, z, s=1.):
    top = Vector((x, y, z+3.0*s)); ends = []
    def branch(p, d, L, r, lvl):
        pts, rs = [p], [r]
        for i in range(5): d = (d+Vector((rnd.gauss(0, .16), rnd.gauss(0, .16), rnd.gauss(.05, .1)))).normalized(); p = p+d*L/5; pts.append(p); rs.append(r*(1-.1*(i+1)))
        tube('bark', pts, rs, 9 if lvl < 2 else 5, lvl > 1)
        if lvl >= 2: ends.extend([(pts[k], d) for k in (2, 3, 4, 5)])
        if lvl < 4:
            n = (4, 3, 3, 2)[lvl]; a0 = rnd.random()*6
            for i in range(n): a = a0+i*2*math.pi/n+rnd.gauss(0, .3); o = Vector((math.cos(a), math.sin(a), .55+.3*rnd.random())); branch(pts[-1], (d*.55+o*.75).normalized(), L*(.78 if lvl else .62)*rnd.uniform(.7, 1.3), rs[-1]*.68, lvl+1)
    branch(Vector((x, y, z-.1)), Vector((.08, .04, 1)), 1.45*s, .24*s, 0)
    for p, d in ends:
        for _ in range(2 if rnd.random() < .7 else 1): v = (d*1.+(p-top).normalized()*.35+Vector((rnd.gauss(0, .5), rnd.gauss(0, .5), rnd.gauss(.15, .4)))); card('olive', p, v, (rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, .5)), .95*s, .95*s, top, (1, 1, .9))
    print('olivier', len(ends), 'rameaux')
def palm(x, y, z, h=7.):
    lean = (rnd.gauss(0, .5), rnd.gauss(0, .5)); P = [(x+lean[0]*(i/8)**2, y+lean[1]*(i/8)**2, z+h*i/8) for i in range(9)]; tube('bark', P, [.26-.09*i/8+(.03 if i % 2 else 0) for i in range(9)], 10); c = Vector(P[-1])
    for i in range(30):
        a = i*2.4; e = 1.15-1.55*(i/30); L = 2.7+.6*rnd.random(); d = Vector((math.cos(a), math.sin(a), 0)); side = Vector((-d.y, d.x, 0)); pts = [c]; ang = e
        for k in range(6): pts.append(pts[-1]+(d*math.cos(ang)+Vector((0, 0, math.sin(ang))))*L/6); ang -= .2+.05*k
        t = .7+.35*rnd.random()
        for k in range(6):
            u0, u1 = k/6, (k+1)/6; v = Vector((0, 0, .12)); q = [pts[k]-side*.62, pts[k]+side*.62, pts[k+1]+side*.62, pts[k+1]-side*.62]; poly('palm', q, [(0, u0), (1, u0), (1, u1), (0, u1)], tint=(t, t, t*.85), nor=[(d*.4+Vector((0, 0, 1))+s*side*.4).normalized() for s in (-1, 1, 1, -1)])
def vines(m, x0, x1, z, drop, n, tint=(1, 1, 1)):    # repère de façade, retombe devant le mur
    for i in range(n):
        x = x0+(x1-x0)*rnd.random(); w = .75+.35*rnd.random(); L = drop*(.45+.55*rnd.random()); zz = z+.15
        while zz > z-L: card(m, (x+rnd.gauss(0, .08), -.1-.16*rnd.random(), zz+.2), (rnd.gauss(0, .25), -.22, -1), (1, rnd.gauss(0, .35), 0), w, w, (x, 3, zz-.4), tint); zz -= w*.5

# ---------- maillages + export ----------
VEGETAL = ('olive', 'ivy', 'bougain', 'grass', 'palm')
def region(p): return 'loin' if abs(p.x) > 34 or p.y > 28.5 or p.y < -20 else 'no ne so se'.split()[(p.x > 0)+2*(p.y < 1)]
def occlusion(rays=20, reach=3.2):       # ombre douce des recoins, cuite dans la couleur de sommet
    from mathutils.bvhtree import BVHTree
    V, F = [], []
    for m, P in B.items():
        if m in VEGETAL or m in ('paint', 'water', 'bulb'): continue
        for q, *_ in P:
            if region(q[0]) != 'loin': F.append(range(len(V), len(V)+len(q))); V += q
    tree = BVHTree.FromPolygons(V, F); g = random.Random(1); D = [Vector((g.gauss(0, 1), g.gauss(0, 1), g.gauss(0, 1))).normalized() for _ in range(rays)]; memo = {}
    def f(p, n):
        k = (round(p.x, 2), round(p.y, 2), round(p.z, 2), round(n.x), round(n.y), round(n.z))
        if k not in memo:
            o = p+n*.03; h = 0
            for d in D: d = (d+n*1.02).normalized(); t = tree.ray_cast(o, d, reach)[3]; h += 0 if t is None else 1-t/reach
            memo[k] = 1-.72*h/rays
        return memo[k]
    return f
def finish(out, props=None):
    tot = 0; ao = occlusion(); G = {}
    for m, F in B.items():
        for f in F: G.setdefault((m, region(sum(f[0], Vector())/len(f[0]))), []).append(f)
    for (m, reg), F in sorted(G.items()):
        V = {}; vi, faces, uv, col, nor = [], [], [], [], []; vegetal = m in VEGETAL
        for k, (q, u, t, n) in enumerate(F):
            f = []
            for p in q:
                key = (round(p.x, 4), round(p.y, 4), round(p.z, 4), k if vegetal else 0)
                if key not in V: V[key] = len(vi); vi.append(p)
                f.append(V[key])
            if len(set(f)) < len(f):
                f2, u2, q2 = [], [], []; [(f2.append(a), u2.append(b), q2.append(c)) for a, b, c in zip(f, u, q) if a not in f2]; f, u, q = f2, u2, q2; n = None
            if len(f) < 3: continue
            N = (q[1]-q[0]).cross(q[-1]-q[0])
            if N.length < 1e-9: continue
            N.normalize(); L = [1]*len(q) if vegetal or m in ('bulb', 'glass-lit', 'water') else [shade(m, p) for p in q] if m in ('roof', 'sidewalk', 'soil') else [shade(m, p)*(ao(p, N) if reg != 'loin' else 1) for p in q]
            for i in range(1, len(f)-1):     # triangles : tangentes calculables
                I = (0, i, i+1); faces.append([f[j] for j in I]); uv += [u[j] for j in I]; col += [(*(min(1, c*L[j]) for c in t), 1) for j in I]; nor += [n[j] for j in I] if n else [None]*3
        me = bpy.data.meshes.new(f'CITY_{m}_{reg}'); me.from_pydata(vi, [], faces); l = me.uv_layers.new(name='UVMap'); assert len(me.loops) == len(uv), m
        l.data.foreach_set('uv', np.array(uv, 'f4').ravel()); me.materials.append(bpy.data.materials[m]); c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); c.data.foreach_set('color', np.array(col, 'f4').ravel()); me.color_attributes.active_color = c
        me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(38))
        if vegetal: me.normals_split_custom_set([tuple(n) if n else (0, 0, 1) for n in nor])
        me.validate(clean_customdata=False); me.update(); o = bpy.data.objects.new(('VEG_' if vegetal else 'CITY_')+m+'_'+reg, me); bpy.context.collection.objects.link(o); tot += len(faces); print(f'  {m+" "+reg:20}{len(faces)}')
    for i, (kind, p) in enumerate(LIGHTS): e = bpy.data.objects.new(f'LIGHT_{kind}_{i}', None); e.location = p; bpy.context.collection.objects.link(e)
    if props: load_props(*props)
    print('CITY', len(G), 'maillages', tot, 'triangles', len(LIGHTS), 'lampes', sum(map(len, PROPS.values())), 'objets')
def export(out, tex):     # textures à part (compressées par Unity) ; le GLB n'en garde que des vignettes de 8 px
    os.makedirs(tex, exist_ok=True); T8 = []
    for im in bpy.data.images:
        if not im.size[0] or im.name == 'Render Result': continue
        src = bpy.path.abspath(im.filepath); ext = os.path.splitext(src)[1].lower(); n = os.path.splitext(os.path.basename(src))[0]
        if os.path.exists(src): open(f'{tex}/{n}{ext}', 'wb').write(open(src, 'rb').read())
        im.name = n; im.scale(8, 8); T8.append(n)
    bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_image_format='AUTO', export_yup=True, export_tangents=True, export_vertex_color='ACTIVE', export_all_vertex_colors=False); print('CITY', os.path.getsize(out)//1024, 'Ko,', len(T8), 'textures')
