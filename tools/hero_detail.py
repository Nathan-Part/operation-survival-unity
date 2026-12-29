"""Matières réalistes d'un héros à partir de sa seule texture couleur : relief, rugosité / métal, occlusion, et néons seuls lumineux
(l'original rend TOUTE la texture lumineuse, donc sans ombre ni reflet). Poids et squelette inchangés.
Visage (FACE) : bosses du maillage lissées, visière unie et yeux redessinés symétriques, sans trame ni taches de métal.
tools/.venv/Scripts/python tools/hero_detail.py source.glb sortie.glb [dossier_apercu]"""
import sys, os, io, json, struct, numpy as np, cv2
from scipy.ndimage import distance_transform_edt, map_coordinates
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import glb
src, out = sys.argv[1:3]; prev = sys.argv[3] if len(sys.argv) > 3 else None
rng = np.random.default_rng(7); j, B = glb.read(src); prim = j['meshes'][0]['primitives'][0]; at = prim['attributes']
V, UV = (glb.acc(j, B, at[k]).astype(np.float32) for k in ('POSITION', 'TEXCOORD_0')); F = glb.acc(j, B, prim['indices']).reshape(-1, 3).astype(int)
img = cv2.imdecode(np.frombuffer(glb.view(j, B, j['images'][0]['bufferView']), 'u1'), cv2.IMREAD_COLOR)[..., ::-1].astype(np.float32)/255; S = img.shape[0]

FACE = {'robot': dict(chin=1.385, slope=.55, eye=(.045, 1.519), size=(.0185, .0085), tilt=.2)}.get(os.path.basename(out).split('.')[0].split('-')[0])
def smooth_face():
    """Lisse les bosses en escalier de la tête (Taubin : sans rétrécir) et recalcule ses normales, sommets doublés aux coutures compris."""
    from scipy.sparse import coo_matrix, diags
    u, inv = np.unique(np.round(V, 5), axis=0, return_inverse=True); inv = inv.ravel(); f = inv[F]; n = len(u); e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); e = np.vstack([e, e[:, ::-1]])
    A = coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)).tocsr(); A.data[:] = 1; A = diags(1/np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
    w = head(u)[:, None]; q = u.astype(np.float64)
    for k in range(120): q = q+w*(.5 if k % 2 == 0 else -.51)*(A @ q-q)
    t = q[f]; fn = np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]); vn = np.zeros((n, 3)); [np.add.at(vn, f[:, k], fn) for k in range(3)]; vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)
    q = u+vn*((q-u)*vn).sum(1, keepdims=True)                          # selon la normale seulement : la texture ne glisse pas
    t = q[f]; fn = np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]); vn = np.zeros((n, 3)); [np.add.at(vn, f[:, k], fn) for k in range(3)]
    for _ in range(6): vn = vn+w*(A @ vn-vn)*.5
    vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12); N = glb.acc(j, B, at['NORMAL']); m = N*(1-w[inv])+vn[inv]*w[inv]; m /= np.maximum(np.linalg.norm(m, axis=1, keepdims=True), 1e-9)
    print('tete : sommets', int((w > .5).sum()), 'deplacement max mm', round(float(np.linalg.norm(q-u, axis=1).max()*1000), 1)); return q[inv].astype(np.float32), m.astype(np.float32)
def head(p): return np.clip((p[..., 1]-FACE['chin']-FACE['slope']*np.clip(.1-p[..., 2], 0, .3))/.012, 0, 1)
def store(i, a):
    a = np.ascontiguousarray(a, 'f4'); c = j['accessors'][i]; v = j['bufferViews'][c['bufferView']]; assert v.get('byteStride', 12) == 12
    o = v.get('byteOffset', 0)+c.get('byteOffset', 0); B[o:o+a.nbytes] = a.tobytes()
    if 'min' in c: c['min'], c['max'] = a.min(0).tolist(), a.max(0).tolist()
print('bornes', V.min(0), V.max(0))
if FACE: B = bytearray(B); V, N = smooth_face(); store(at['POSITION'], V); store(at['NORMAL'], N)

def raster():
    """Position 3D de chaque texel (dépliage UV) ; nan hors des îlots."""
    P = np.full((S, S, 3), np.nan, np.float32); t = UV[F]*S-.5; lo = np.floor(t.min(1)).astype(int); hi = np.ceil(t.max(1)).astype(int); size = (hi-lo).max(1)+1
    a, b, c = t[:, 0], t[:, 1], t[:, 2]; det = (b[:, 0]-a[:, 0])*(c[:, 1]-a[:, 1])-(c[:, 0]-a[:, 0])*(b[:, 1]-a[:, 1]); ok = np.abs(det) > 1e-9
    edges = [0, 4, 8, 16, 32, 64, 128, 256, 4096]
    for e0, e1 in zip(edges, edges[1:]):
        ids = np.where(ok & (size > e0) & (size <= e1))[0]; n = min(e1, S)
        for k in range(0, len(ids), max(1, 4000000//n**2)):
            i = ids[k:k+max(1, 4000000//n**2)]; gy, gx = np.mgrid[:n, :n]; x = lo[i, 0][:, None, None]+gx; y = lo[i, 1][:, None, None]+gy; r = lambda q: q[i][:, None, None]
            u = ((x-r(a[:, 0]))*r(c[:, 1]-a[:, 1])-(y-r(a[:, 1]))*r(c[:, 0]-a[:, 0]))/r(det); v = ((y-r(a[:, 1]))*r(b[:, 0]-a[:, 0])-(x-r(a[:, 0]))*r(b[:, 1]-a[:, 1]))/r(det)
            m = (u >= -.02) & (v >= -.02) & (u+v <= 1.02) & (x >= 0) & (y >= 0) & (x < S) & (y < S); q, _, _ = np.where(m); T = V[F[i[q]]]; uu, vv = u[m][:, None], v[m][:, None]
            P[y[m], x[m]] = T[:, 0]*(1-uu-vv)+T[:, 1]*uu+T[:, 2]*vv
    return P
P = raster(); inside = ~np.isnan(P[..., 0]); near = distance_transform_edt(~inside, return_distances=False, return_indices=True); P = P[near[0], near[1]]; img = img[near[0], near[1]]
print('texels couverts', round(inside.mean(), 2))
step = lambda a, b, x: np.clip((x-a)/(b-a), 0, 1)**2*(3-2*np.clip((x-a)/(b-a), 0, 1)); blur = lambda x, s: cv2.GaussianBlur(x.astype(np.float32), (0, 0), s)
vol = rng.random((48, 48, 48)).astype(np.float32)
def noise(period, oct=3):                                              # bruit 3D : aucune couture entre les îlots
    r = 0; w = 0
    for o in range(oct): k = .5**o; r = r+k*map_coordinates(vol, (P.reshape(-1, 3).T/period*2**o+7.3*o), order=1, mode='grid-wrap').reshape(S, S); w += k
    return r/w
lum = img @ np.float32([.3, .59, .11]); sat = img.max(2)-img.min(2); blue = img[..., 2]-img[..., 0]
glow = blur(step(.22, .42, blue)*step(.55, .8, img[..., 2]), .8); halo = cv2.dilate(glow, np.ones((9, 9))); glow = np.maximum(glow, blur(step(.8, .92, lum)*step(.5, .9, halo), .8))   # cœur blanc des néons
k_ = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (27, 27)); glow = np.maximum(glow, blur(cv2.morphologyEx(glow, cv2.MORPH_CLOSE, k_)*step(.6, .75, lum), .8))   # et des bandes larges (nuque)
plate = step(.5, .66, lum)*(1-step(.2, .35, sat))*(1-glow); plate = cv2.medianBlur((plate*255).astype(np.uint8), 5).astype(np.float32)/255; dark = np.clip(1-plate-glow, 0, 1)
steel = dark*step(.05, .1, blue); visor = eye = np.zeros((S, S), np.float32)
if FACE:                                                               # visière unie ; yeux dessinés de face, en miroir
    hd = head(P).astype(np.float32); ex, ey = np.abs(P[..., 0])-FACE['eye'][0], P[..., 1]-FACE['eye'][1]; ct, st = np.cos(FACE['tilt']), np.sin(FACE['tilt'])
    d = np.hypot((ex*ct+ey*st)/FACE['size'][0], (ey*ct-ex*st)/FACE['size'][1]); front = step(.0, .05, P[..., 2]); zone = front*(1-step(.8, 1.05, np.hypot(ex/.046, ey/.038)))
    eye = (1-step(.85, 1.05, d))*front; aura = np.exp(-np.clip(d-1, 0, None)*1.7)*front*.45; aura = np.where(d < 6, aura, 0)
    plate = plate*(1-zone); glow = glow*(1-zone); dark = np.clip(1-plate-glow, 0, 1); visor = hd*dark*(1-eye); steel = steel*(1-hd)
    base = np.median(img[(hd > .9) & (P[..., 2] > .05) & (plate < .1) & (glow < .05) & (sat < .2)], axis=0); print('visiere', base)
    img = img*(1-zone[..., None])+base*zone[..., None]; lum = img @ np.float32([.3, .59, .11])
L8 = (cv2.bilateralFilter(lum, 5, .08, 2)*255).astype(np.uint8); el = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11))
groove = blur(step(.03, .16, cv2.morphologyEx(L8, cv2.MORPH_BLACKHAT, el).astype(np.float32)/255), .7)
_, lab, st_, _ = cv2.connectedComponentsWithStats(inside.astype(np.uint8), connectivity=4); tiny = ((st_[:, 4] < 900) & (np.arange(len(st_)) > 0))[lab][near[0], near[1]]; groove = groove*~tiny   # miettes d'UV : leurs voisins sont ailleurs sur le corps
print('miettes', round(float(tiny[inside].mean()), 4))
# trame du textile technique : nid d'abeille de 6 mm projeté sur les deux axes les plus vus
def hexa(a, b, s):
    a, b = a/s, b/s/np.sqrt(3); d = lambda o: ((a-o) % 1-.5)**2+(((b-o) % 1-.5)*np.sqrt(3))**2; return np.sqrt(np.minimum(d(0), d(.5)))
gz = np.abs(np.gradient(blur(P[..., 2], 2), axis=1))+np.abs(np.gradient(blur(P[..., 2], 2), axis=0)); gx = np.abs(np.gradient(blur(P[..., 0], 2), axis=1))+np.abs(np.gradient(blur(P[..., 0], 2), axis=0))
side = step(.4, .6, gz/(gz+gx+1e-6)); hx = hexa(P[..., 0], P[..., 1], .006)*(1-side)+hexa(P[..., 2], P[..., 1], .006)*side; mesh = 1-step(.3, .48, hx); mesh = mesh*(1-hd)+hd if FACE else mesh
scr = np.zeros((S, S), np.uint8)
for _ in range(900):
    p = rng.integers(0, S, 2); t = rng.uniform(0, np.pi); l = rng.uniform(8, 60); cv2.line(scr, tuple(int(q) for q in p), (int(p[0]+l*np.cos(t)), int(p[1]+l*np.sin(t))), int(rng.integers(60, 200)), 1, cv2.LINE_AA)
scr = scr/255.*step(.45, .65, noise(.12))
grime, chips = noise(.09, 4), noise(.018, 3)
raised = blur(plate, 1.6); rim = np.clip(plate-blur(plate, 5), 0, 1)*2
wear = plate*step(.12, .4, rim)*step(.6, .7, chips)
height = .0016*raised-.0011*groove*(1-glow)+.00035*mesh*(dark-steel).clip(0)*(1-visor)+.0005*blur(noise(.05, 2), 1.5)*plate-.00018*scr*plate-.0004*wear-.0006*blur(glow, 1.5)
def slope(axis):
    d = lambda q: np.roll(q, -1, axis)-np.roll(q, 1, axis); m = np.linalg.norm(d(P), axis=2); typ = np.median(m[inside]); good = (m < 6*typ) & (m > typ*.15) & (np.roll(inside, 1, axis) & np.roll(inside, -1, axis))
    return np.where(good, d(height)/np.maximum(m, typ*.4), 0)
n = np.dstack([-slope(1), slope(0), np.ones((S, S))]); n[..., :2] = np.clip(n[..., :2], -1.6, 1.6); n[tiny] = [0, 0, 1]; n /= np.linalg.norm(n, axis=2, keepdims=True)
cavity = np.clip(1-.6*groove-np.clip(blur(height, 5)-height, 0, 1)*330, .25, 1); cavity[tiny] = 1
dirt = step(.5, .75, grime)*.25+(1-cavity)*.45
col = img.copy(); col = col*(1-.25*plate[..., None])+plate[..., None]*.25*np.float32([.76, .80, .85])
col *= (.9+.2*noise(.3))[..., None]; col = col*(1-dirt[..., None]*plate[..., None])+np.float32([.23, .2, .17])*dirt[..., None]*plate[..., None]
col *= (.45+.55*cavity)[..., None]; col = col*(1-.35*(mesh < .4)*(dark-steel).clip(0))[..., None]
col = col*(1-wear[..., None])+np.float32([.42, .42, .43])*wear[..., None]; col = col+(scr*plate*-.1)[..., None]; col = col*(1-.7*glow[..., None])*(1-.5*(visor*(1-step(.05, .2, sat)))[..., None])
rough = plate*(.3+.3*dirt+.12*noise(.04)+.25*scr)+(dark-steel).clip(0)*(.72-.12*mesh)+steel*(.36+.2*grime)+glow*.2; rough = rough*(1-visor)+visor*(.24+.1*grime); rough = rough*(1-wear)+.34*wear
metal = np.clip(steel*.75+wear, 0, 1)
emis = np.clip(img*1.35+[0, .05, .15], 0, 1)*glow[..., None]
if FACE: emis = np.maximum(emis, (aura[..., None]*np.float32([.01, .45, .7])*visor[..., None])); core = (1-step(.0, .9, d))[..., None]; emis = emis*(1-eye[..., None])+eye[..., None]*(np.float32([.05, .75, 1])*(1-core)+np.float32([.75, 1, 1])*core)
def enc(a, size, q=92): a = (np.clip(a, 0, 1)*255+.5).astype(np.uint8); a = cv2.resize(a, (size, size), interpolation=cv2.INTER_AREA) if size != S else a; return cv2.imencode('.jpg', a[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, q])[1].tobytes()
maps = [('couleur', enc(col, S)), ('relief', enc(n*.5+.5, S, 95)), ('matiere', enc(np.dstack([cavity, np.clip(rough, .08, 1), metal]), S//2)), ('neons', enc(emis, S if FACE else S//2))]
if prev:
    os.makedirs(prev, exist_ok=True)
    for k, d in maps: open(f'{prev}/{k}.jpg', 'wb').write(d)
# réécriture : mêmes tampons sauf l'image d'origine, remplacée par les quatre cartes
drop = {i['bufferView'] for i in j['images']}; new = bytearray(); views = []; ix = {}
def push(d, extra={}):
    new.extend(b'\0'*(-len(new) % 4)); views.append({**extra, 'buffer': 0, 'byteOffset': len(new), 'byteLength': len(d)}); new.extend(d); return len(views)-1
for i, v in enumerate(j['bufferViews']):
    if i not in drop: ix[i] = push(glb.view(j, B, i), {k: v[k] for k in ('target', 'byteStride') if k in v})
for a in j['accessors']: a['bufferView'] = ix[a['bufferView']]
j['images'] = [{'name': k, 'mimeType': 'image/jpeg', 'bufferView': push(d)} for k, d in maps]; j['bufferViews'] = views; j['buffers'] = [{'byteLength': len(new)}]
j['textures'] = [{'sampler': 0, 'source': i} for i in range(4)]
j['materials'] = [{'name': 'Material_1', 'doubleSided': True, 'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}, 'metallicRoughnessTexture': {'index': 2}, 'metallicFactor': 1, 'roughnessFactor': 1},
                   'normalTexture': {'index': 1}, 'occlusionTexture': {'index': 2}, 'emissiveTexture': {'index': 3}, 'emissiveFactor': [1, 1, 1]}]
j.pop('extensionsUsed', None); new.extend(b'\0'*(-len(new) % 4)); j['buffers'][0]['byteLength'] = len(new)
t = json.dumps(j, separators=(',', ':')).encode(); t += b' '*(-len(t) % 4)
open(out, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28+len(t)+len(new))+struct.pack('<II', len(t), 0x4E4F534A)+t+struct.pack('<II', len(new), 0x4E4942)+bytes(new)); print(out, (28+len(t)+len(new))//1024, 'Ko')
