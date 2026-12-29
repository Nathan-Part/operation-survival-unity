"""Outils de carrosserie : surface implicite, découpe exacte des joints et vitres, petites pièces, matières.

Le script appelant fournit `field(p)` (négatif à l'intérieur) dans `kit.field`. Avant vers +x, sol à z = 0, en mètres."""
import bpy, bmesh, math, os, tempfile, numpy as np
from mathutils import Vector, Euler
field = None

# ---------- champ ----------
def smax(a, b, r): h = np.maximum(r-np.abs(a-b), 0)/r; return np.maximum(a, b)+h*h*r*.25
def smin(a, b, r): return -smax(-a, -b, r)
def step(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def curve(xs, ys):
    """Courbe lisse passant par les points (Hermite, tangentes estimées)."""
    xs, ys = np.array(xs, float), np.array(ys, float); m = np.gradient(ys, xs)
    def f(x):
        x = np.clip(x, xs[0], xs[-1]); i = np.clip(np.searchsorted(xs, x)-1, 0, len(xs)-2); h = xs[i+1]-xs[i]; t = (x-xs[i])/h
        return (2*t**3-3*t**2+1)*ys[i]+(t**3-2*t**2+t)*h*m[i]+(3*t**2-2*t**3)*ys[i+1]+(t**3-t**2)*h*m[i+1]
    return f
def grad(p): e = 1.5e-3; return np.stack([(field(p+d)-field(p-d))/(2*e) for d in np.eye(3)*e], -1)
def normal(p): g = grad(p); return g/np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-9)
def project(p, n=3):
    for _ in range(n): g = grad(p); p = p-(field(p)/np.maximum((g*g).sum(-1), 1e-6))[:, None]*g
    return p
def ray(o, d, t0=0, t1=2.5, n=4000):
    """Dernier point intérieur le long de o + t d."""
    t = np.linspace(t0, t1, n)[:, None]; p = np.asarray(o, float)+t*np.asarray(d, float); return p[np.nonzero(field(p) < 0)[0].max()]

def surface_net(lo, hi, h):
    lo, hi = np.array(lo), np.array(hi); n = np.ceil((hi-lo)/h).astype(int)
    G = np.stack(np.meshgrid(*[lo[i]+h*np.arange(n[i]+1) for i in range(3)], indexing='ij'), -1); f = field(G); s = f < 0
    acc = np.zeros((*n, 3)); cnt = np.zeros(n); S = lambda o: tuple(slice(o[i], n[i]+o[i]) for i in range(3))
    for a in [(a, b, c) for a in (0, 1) for b in (0, 1) for c in (0, 1)]:
        for ax in range(3):
            if a[ax]: continue
            b = tuple(v+(i == ax) for i, v in enumerate(a)); fa, fb = f[S(a)], f[S(b)]; m = (fa < 0) != (fb < 0)
            t = np.where(m, fa/np.where(m, fa-fb, 1), 0)[..., None]; acc += m[..., None]*(G[S(a)]*(1-t)+G[S(b)]*t); cnt += m
    act = cnt > 0; idx = -np.ones(n, int); idx[act] = np.arange(act.sum()); V = acc[act]/cnt[act][:, None]; Q = []
    for ax in range(3):
        u, v = (ax+1) % 3, (ax+2) % 3; a = [slice(1, n[i]) for i in range(3)]; a[ax] = slice(0, n[ax]); b = list(a); b[ax] = slice(1, n[ax]+1)
        sa, sb = s[tuple(a)], s[tuple(b)]; I = np.argwhere(sa != sb); I[:, u] += 1; I[:, v] += 1; flip = sa[sa != sb]
        def cell(du, dv): J = I.copy(); J[:, u] -= du; J[:, v] -= dv; return idx[tuple(J.T)]
        q = np.stack([cell(1, 1), cell(0, 1), cell(0, 0), cell(1, 0)], 1); q[~flip] = q[~flip][:, ::-1]; Q.append(q)
    return V, np.concatenate(Q)
def decimate(V, Q, ratio):
    me = bpy.data.meshes.new('t'); me.from_pydata(V.tolist(), [], Q.tolist()); o = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(o)
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; m.use_collapse_triangulate = True
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles()
    v = np.array([x.co[:] for x in e.vertices]); f = np.array([t.vertices[:] for t in e.loop_triangles]); bpy.data.objects.remove(o); return v, f

# ---------- découpe ----------
def edges_of(F): return np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1)
def split_edges(V, F, tag, E, P):
    """Coupe les arêtes E (paires triées) aux points P, sans jonction en T."""
    key = {(int(a), int(b)): len(V)+i for i, (a, b) in enumerate(E)}; V = np.concatenate([V, P]); out, ot = [], []
    g = lambda a, b: key.get((a, b) if a < b else (b, a))
    for (a, b, c), t in zip(F.tolist(), tag.tolist()):
        m = [g(a, b), g(b, c), g(c, a)]; k = sum(x is not None for x in m)
        if k == 0: T = [(a, b, c)]
        elif k == 3: T = [(a, m[0], m[2]), (m[0], b, m[1]), (m[2], m[1], c), (m[0], m[1], m[2])]
        else:
            while (m[0] is None) if k == 1 else (m[2] is not None): a, b, c = b, c, a; m = m[1:]+m[:1]
            if k == 1: T = [(a, m[0], c), (m[0], b, c)]
            else:
                p, q = m[0], m[1]; T = [(p, b, q)]
                T += [(a, p, q), (a, q, c)] if np.sum((V[a]-V[q])**2) < np.sum((V[p]-V[c])**2) else [(a, p, c), (p, q, c)]
        out += T; ot += [t]*len(T)
    return V, np.array(out), np.array(ot)
def refine(V, F, tag, fs, h):
    for _ in range(5):
        E = np.unique(edges_of(F), axis=0); L = np.linalg.norm(V[E[:, 0]]-V[E[:, 1]], axis=1); M = (V[E[:, 0]]+V[E[:, 1]])/2
        k = (L > h) & (np.min([np.abs(f(M)) for f in fs], 0) < L*.75)
        if not k.any(): break
        V, F, tag = split_edges(V, F, tag, E[k], project(M[k]))
    return V, F, tag
def cut(V, F, tag, f, snap=.0014):
    """Coupe le maillage sur f = 0 ; renvoie aussi le masque des faces intérieures (f < 0)."""
    d = f(V); d[np.abs(d) < snap] = 0; E = np.unique(edges_of(F), axis=0); k = d[E[:, 0]]*d[E[:, 1]] < 0
    if k.any():
        E = E[k]; a, b = V[E[:, 0]], V[E[:, 1]]; lo, hi = np.zeros(len(E)), np.ones(len(E)); s = d[E[:, 0]] > 0
        for _ in range(14): m = (lo+hi)/2; g = f(a+(b-a)*m[:, None]) > 0; lo = np.where(g == s, m, lo); hi = np.where(g == s, hi, m)
        P = project(a+(b-a)*((lo+hi)/2)[:, None]); n = len(V); V, F, tag = split_edges(V, F, tag, E, P); d = np.concatenate([d, np.zeros(len(V)-n)])
    q = d[F]; big = np.take_along_axis(q, np.abs(q).argmax(1)[:, None], 1)[:, 0]
    return V, F, tag, big < 0
def poly(pts, r=0):
    """Distance signée à un polygone 2D aux coins arrondis de rayon r (les points donnent le contour extérieur)."""
    P = np.array(pts, float); A = .5*np.sum(P[:, 0]*np.roll(P[:, 1], -1)-np.roll(P[:, 0], -1)*P[:, 1])
    if A < 0: P = P[::-1]
    if r:
        d = np.roll(P, -1, 0)-P; d /= np.linalg.norm(d, axis=1, keepdims=True); n = np.stack([-d[:, 1], d[:, 0]], 1)
        P = np.array([P[i]+(n[i-1]+n[i])/(1+n[i-1]@n[i])*r for i in range(len(P))])
    def f(u, v):
        d = np.full(np.shape(u), 1e9); s = np.ones(np.shape(u))
        for i in range(len(P)):
            a, b = P[i], P[(i+1) % len(P)]; e = b-a; wx, wy = u-a[0], v-a[1]; t = np.clip((wx*e[0]+wy*e[1])/(e@e), 0, 1)
            d = np.minimum(d, (wx-e[0]*t)**2+(wy-e[1]*t)**2); c1, c2, c3 = v >= a[1], v < b[1], e[0]*wy > e[1]*wx
            s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
        return s*np.sqrt(d)-r
    return f
def box2(u0, u1, v0, v1, r): return poly([(u0, v0), (u1, v0), (u1, v1), (u0, v1)], r)

# ---------- pièces ----------
B = {m: ([], [], [], []) for m in ('paint', 'glass', 'trim')}       # sommets, faces, normales par coin, uv par coin
uv_paint = uv_trim = None                                           # fournis par l'appelant : (coins, normales de face, matière) -> uv
def facen(V, F): T = V[F]; return np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0])
def add(mat, V, F, N=None, sw='black'):
    """N : normales par sommet, ou None pour des faces plates."""
    V, F = np.asarray(V, float), np.asarray(F, int)
    if not len(F): return
    v, f, n, u = B[mat]; o = sum(map(len, v)); q = facen(V, F); q /= np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-12)
    v.append(V); f.append(F+o); n.append(np.repeat(q[:, None], 3, 1) if N is None else np.asarray(N)[F]); u.append(uv_trim(V[F], q, sw) if mat == 'trim' else uv_paint(V[F], q))
def both(mat, V, F, N=None, sw='black'):
    s = np.array([1, -1, 1]); add(mat, V, F, N, sw); add(mat, np.asarray(V)*s, np.asarray(F)[:, ::-1], None if N is None else np.asarray(N)*s, sw)
def boundary(F):
    E = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]).tolist(); S = {tuple(e) for e in E}; return [e for e in E if (e[1], e[0]) not in S]
def compact(V, F): u, i = np.unique(F, return_inverse=True); return V[u], i.reshape(-1, 3)
def smooth_normals(V, F):
    N = np.zeros_like(V); q = facen(V, F); [np.add.at(N, F[:, i], q) for i in range(3)]; return N/np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
def tris(Q): Q = np.array(Q); return np.concatenate([Q[:, [0, 1, 2]], Q[:, [0, 2, 3]]])
def grid(P):
    """Nappe à partir de P[i][j]."""
    P = np.array(P, float); a, b = P.shape[:2]; return P.reshape(-1, 3), tris([(i*b+j, i*b+j+1, (i+1)*b+j+1, (i+1)*b+j) for i in range(a-1) for j in range(b-1)])
def lathe(prof, n, wave=None):
    """Révolution autour de y ; prof = [(y, rayon)] ; wave(i, j) corrige le rayon."""
    P = np.array(prof); a = 2*math.pi*np.arange(n)/n; m = len(P); r = np.tile(P[:, 1], (n, 1))
    if wave: r = r+np.array([[wave(i, j) for j in range(m)] for i in range(n)])
    V = np.stack([np.cos(a)[:, None]*r, np.tile(P[:, 0], (n, 1)), np.sin(a)[:, None]*r], -1).reshape(-1, 3)
    return V, tris([(i*m+j, i*m+j+1, (i+1) % n*m+j+1, (i+1) % n*m+j) for i in range(n) for j in range(m-1)])
def shade(V, F, ang=35):
    """Lissage limité par l'angle : sommets dédoublés sur les arêtes vives."""
    q = facen(V, F); u = q/np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-12); by = {}
    for i, f in enumerate(F.tolist()): [by.setdefault(v, []).append(i) for v in f]
    c = math.cos(math.radians(ang)); V2, N2 = [], []
    for i, f in enumerate(F.tolist()):
        for v in f: J = np.array(by[v]); J = J[u[J]@u[i] > c]; n = q[J].sum(0) if len(J) else q[i]; N2.append(n/max(np.linalg.norm(n), 1e-12)); V2.append(V[v])
    return np.array(V2), np.arange(len(V2)).reshape(-1, 3), np.array(N2)
def soft(mat, VF, sw='black', two=True, ang=50): V, F, N = shade(np.asarray(VF[0], float), np.asarray(VF[1], int), ang); (both if two else add)(mat, V, F, N, sw)
def outward(VF, ref=None):
    """Oriente les faces vers l'extérieur du centre, ou vers la direction ref."""
    V, F = np.asarray(VF[0], float), np.asarray(VF[1], int); n = facen(V, F); s = np.sum(n*(V[F].mean(1)-V.mean(0))) if ref is None else np.sum(n*ref); return V, F if s > 0 else F[:, ::-1]
def rbox(c, s, r=.02, seg=2, rot=(0, 0, 0), taper=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co = Vector([v.co[i]*s[i] for i in range(3)])
        if taper and v.co.z > 0: v.co.x *= taper[0]; v.co.y *= taper[1]
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=r, segments=seg, profile=.5, affect='EDGES'); bmesh.ops.triangulate(bm, faces=bm.faces[:])
    M = Euler(rot).to_matrix(); bm.verts.index_update(); V = np.array([(M@v.co+Vector(c))[:] for v in bm.verts]); F = np.array([[v.index for v in f.verts] for f in bm.faces]); bm.free(); return V, F
def tube(P, r, n=8, closed=False):
    P = np.array(P, float); k = len(P); T = np.roll(P, -1, 0)-np.roll(P, 1, 0) if closed else np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); R = np.broadcast_to(r, k)
    up = np.array([0, 0, 1.]) if np.abs(T[:, 2]).max() < .9 else np.array([.3, 1., 0]); A = np.cross(T, up); A /= np.linalg.norm(A, axis=1, keepdims=True); C = np.cross(A, T); a = 2*math.pi*np.arange(n)/n
    N = A[:, None]*np.cos(a)[None, :, None]+C[:, None]*np.sin(a)[None, :, None]; V = (P[:, None]+N*R[:, None, None]).reshape(-1, 3)
    F = tris([(i*n+j, i*n+(j+1) % n, (i+1) % k*n+(j+1) % n, (i+1) % k*n+j) for i in range(k if closed else k-1) for j in range(n)])
    if np.sum(facen(V, F)*N.reshape(-1, 3)[F[:, 0]]) < 0: F = F[:, ::-1]
    return (V, F) if closed else caps(V, F, n, k, T)
def caps(V, F, n, k, T):
    for o, d in ((0, -T[0]), ((k-1)*n, T[-1])): c = np.array([(o, o+j, o+j+1) for j in range(1, n-1)]); F = np.concatenate([F, c if np.sum(facen(V, c)@d) > 0 else c[:, ::-1]])
    return V, F
def sweep(P, N, prof):
    """Profil [(saillie, hauteur)] extrudé le long de P ; N = direction de saillie en chaque point."""
    P, N = np.array(P, float), np.array(N, float); n, k = len(prof), len(P); T = np.gradient(P, axis=0); V = np.array([[p+q*a+np.array([0, 0, h]) for a, h in prof] for p, q in zip(P, N)]).reshape(-1, 3)
    F = tris([(i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j) for i in range(k-1) for j in range(n)]); m = np.repeat(np.array([[q*a+np.array([0, 0, h]) for a, h in prof] for q in N]).reshape(k, n, 3)-0, 1, 0)
    c = V.reshape(k, n, 3).mean(1); s = np.sum(facen(V, F)*(V[F].mean(1)-c[np.minimum(F.min(1)//n, k-1)])); F = F if s > 0 else F[:, ::-1]; return caps(V, F, n, k, T)

# ---------- matières et export ----------
def noise(h, w, fy, fx, seed, octaves=4):
    """Bruit doux entre 0 et 1."""
    R = np.random.default_rng(seed); o = np.zeros((h, w), np.float32); a, tot = 1., 0.
    for _ in range(octaves):
        g = R.random((int(fy)+2, int(fx)+2), dtype=np.float32); y, x = np.linspace(0, int(fy), h, dtype=np.float32), np.linspace(0, int(fx), w, dtype=np.float32); i, j = np.minimum(y.astype(int), int(fy)), np.minimum(x.astype(int), int(fx)); v, u = y-i, x-j
        v, u = (v*v*(3-2*v))[:, None], (u*u*(3-2*u))[None]; o += a*((g[i][:, j]*(1-u)+g[i][:, j+1]*u)*(1-v)+(g[i+1][:, j]*(1-u)+g[i+1][:, j+1]*u)*v); tot += a; a *= .5; fy *= 2; fx *= 2
    return o/tot
def srgb(c): c = np.clip(c, 0, 1); return np.where(c < .0031, c*12.92, 1.055*c**(1/2.4)-.055)
def image(name, A, data=False, ext='jpg'):
    """A : lignes du haut vers le bas, 3 ou 4 canaux ; couleurs linéaires sauf si data."""
    h, w = A.shape[:2]; P = np.ones((h, w, 4), np.float32); P[..., :3] = A[..., :3] if data else srgb(A[..., :3])
    if A.shape[2] == 4: P[..., 3] = A[..., 3]
    t = bpy.data.images.new(name+'_t', w, h, alpha=True); t.colorspace_settings.name = 'Non-Color'; t.alpha_mode = 'CHANNEL_PACKED'; t.pixels.foreach_set(P[::-1].ravel()); f = os.path.join(tempfile.gettempdir(), name+'.'+ext); t.filepath_raw = f; t.file_format = 'JPEG' if ext == 'jpg' else 'PNG'
    bpy.context.scene.render.image_settings.quality = 90; t.save(); im = bpy.data.images.load(f); im.name = name; im.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; im.pack(); return im
def material(name, color, mr=None, rough=.5, coat=0, blend=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; I = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED').inputs; m.use_backface_culling = True; I['Roughness'].default_value = rough
    a = t.nodes.new('ShaderNodeTexImage'); a.image = color; t.links.new(a.outputs[0], I['Base Color'])
    if blend: t.links.new(a.outputs[1], I['Alpha']); m.surface_render_method = 'BLENDED'
    if mr: a = t.nodes.new('ShaderNodeTexImage'); a.image = mr; s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(a.outputs[0], s.inputs[0]); t.links.new(s.outputs[1], I['Roughness']); t.links.new(s.outputs[2], I['Metallic'])
    if coat: I['Coat Weight'].default_value = coat; I['Coat Roughness'].default_value = .12
    return m
def export(out, mats):
    [bpy.data.objects.remove(o) for o in list(bpy.data.objects)]; tot = 0
    for k, (v, f, n, u) in B.items():
        V, F, N, U = map(np.concatenate, (v, f, n, u)); q = np.linalg.norm(facen(V, F), axis=1) > 1e-9; F, N, U = F[q], N[q], U[q]
        me = bpy.data.meshes.new(k); me.from_pydata(V.tolist(), [], F.tolist()); me.uv_layers.new(name='UVMap').data.foreach_set('uv', U.reshape(-1)); me.shade_smooth(); me.normals_split_custom_set(N.reshape(-1, 3).tolist()); me.materials.append(mats[k])
        bpy.context.scene.collection.objects.link(bpy.data.objects.new('car_'+k, me)); tot += len(F); print(k, len(F))
    b = np.concatenate([np.concatenate(x[0]) for x in B.values()]); print('TOTAL', tot, 'min', b.min(0).round(3), 'max', b.max(0).round(3))
    bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_yup=True)
