"""Masques de la couleur principale (boutique) : un PNG gris par modele + une ligne de reglages pour Unity.
python tools/paint_masks.py [nom ...] [--vue dossier]     (tools/.venv/Scripts/python ; ni Unity ni Blender)

Zone decrite dans tools/paint_masks.json, un bloc par modele (nom = nom du .glb) :
  glb    chemin du modele dans Assets/_Game/Art
  teinte [debut, fin] en degres (peut passer par 0 : [340, 20]) ; absent = toutes
  sat    [min, max] saturation 0-1      val [min, max] luminosite 0-1
  garde / retire  boites [x0,y0,z0,x1,y1,z1] en part (0-1) de l'encombrement du modele (viseur, chargeur...)
  plus   autres zones (memes cles) ajoutees a la premiere, pour un modele a deux couleurs
  ref / contraste  force la luminosite de reference (plus bas = peinture plus claire) et le contraste (absent = automatique)
  meme   nom d'un autre bloc dont on reprend les reglages (tete, version allegee)
La lumiere (texture d'emission) est toujours exclue. Chaque ligne ecrite garde l'empreinte de la texture : un test
Unity (PaintLibraryTests) previent quand un modele a change et que son masque est a refaire.

Nouveau modele (ou modele remplace) :
 1. poser le .glb dans Assets/_Game/Art (une texture de couleur, UV sans superposition entre zones de couleurs differentes) ;
 2. regarder sa texture et choisir LA couleur principale : son bloc dans paint_masks.json (teinte, sat, val) ;
 3. personnage : sa tete seule (Characters/Heads) a son propre bloc, avec "meme" ;
 4. tools/.venv/Scripts/python tools/paint_masks.py NOM NOM-head --vue tools/work/cap/masques
 5. ouvrir NOM.jpg : origine, zone en vert, puis rouge, blanc, noir ; corriger le bloc et relancer tant que ca deborde ;
 6. un viseur, un chargeur ou une poignee colores par erreur : boite "retire" (x largeur, y hauteur, z longueur, de 0 a 1) ;
 7. Unity ferme : bash tools/unity.sh run Game.Runtime.Editor.PaintInstaller.Install
 8. bash tools/unity.sh test EditMode Game.Data.Tests.PaintLibraryTests    (masque a jour, tout le monde couvert)
 9. bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PaintPlayTests (la bonne zone change, le reste non)
10. si le modele change de nom, changer aussi "glb" ici ; l'identifiant de l'arme, lui, ne bouge pas.
"""
import sys, os, io, json, hashlib, numpy as np, cv2
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import glb
ART = f'{HERE}/../Assets/_Game/Art'; OUT = f'{ART}/Paint/Resources/PaintMasks'; SIZE = 1024
PALETTE = {'noir': '#17181c', 'blanc': '#f0f1f3', 'gris': '#7d838c', 'rouge': '#cf1f26', 'orange': '#f06a12', 'jaune': '#f5c211',
           'vert': '#2c9a3f', 'bleu': '#1f5fd6', 'violet': '#7a35d1', 'rose': '#f0569f'}

def image(j, B, tex):
    raw = bytes(glb.view(j, B, j['images'][j['textures'][tex]['source']]['bufferView']))
    return cv2.imdecode(np.frombuffer(raw, 'u1'), cv2.IMREAD_COLOR)[:, :, ::-1].astype('f4')/255, raw

def matrices(j):
    import preview
    W = [None]*len(j['nodes'])
    def go(i, M):
        n = j['nodes'][i]; m = np.array(n['matrix']).reshape(4, 4).T if 'matrix' in n else preview.trs(n.get('translation', [0, 0, 0]), n.get('rotation', [0, 0, 0, 1]), n.get('scale', [1, 1, 1]))
        W[i] = M @ m
        for c in n.get('children', []): go(c, W[i])
    for r in j['scenes'][0]['nodes']: go(r, np.eye(4))
    return W

def load(path):
    """Triangles peints : positions monde, uv, couleur de base, emission."""
    j, B = glb.read(path); W = matrices(j); mi = max(range(len(j['materials'])), key=lambda i: 'baseColorTexture' in j['materials'][i].get('pbrMetallicRoughness', {}))
    P, U = [], []
    for i, n in enumerate(j['nodes']):
        if 'mesh' not in n: continue
        for p in j['meshes'][n['mesh']]['primitives']:
            if p.get('material', 0) != mi: continue
            v = glb.acc(j, B, p['attributes']['POSITION']).astype(float); t = glb.acc(j, B, p['indices']).ravel().reshape(-1, 3)
            if 'skin' not in n: v = (np.c_[v, np.ones(len(v))] @ W[i].T)[:, :3]
            P.append(v[t]); U.append(glb.acc(j, B, p['attributes']['TEXCOORD_0']).astype(float)[t])
    m = j['materials'][mi]; base, raw = image(j, B, m['pbrMetallicRoughness']['baseColorTexture']['index'])
    e = image(j, B, m['emissiveTexture']['index'])[0]*np.array(m.get('emissiveFactor', [1, 1, 1])) if 'emissiveTexture' in m else None
    return np.concatenate(P), np.concatenate(U), base, e, hashlib.sha1(raw).hexdigest()

def ramp(x, a, b, w): return np.clip((x-a)/w+.5, 0, 1)*np.clip((b-x)/w+.5, 0, 1)

def positions(P, U):
    """Position (0-1 dans l'encombrement) de chaque point de la texture."""
    lo, hi = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0); c = ((P.mean(1)-lo)/(hi-lo)).astype('f4'); im = np.full((SIZE, SIZE, 3), -1, 'f4')
    q = np.round(U*SIZE*16).astype(np.int32)
    for k in range(len(q)): cv2.fillConvexPoly(im, q[k], c[k].tolist(), shift=4)
    return im

def mask_of(rule, P, U, base, emi):
    return np.maximum.reduce([zone_of(r, P, U, base, emi) for r in [rule]+rule.get('plus', [])])

def zone_of(rule, P, U, base, emi):
    im = cv2.bilateralFilter(cv2.resize(base, (SIZE, SIZE), interpolation=cv2.INTER_AREA), 5, .08, 2); hsv = cv2.cvtColor(im, cv2.COLOR_RGB2HSV)
    s0, s1 = rule.get('sat', [0, 1]); v0, v1 = rule.get('val', [0, 1])
    m = ramp(hsv[..., 1], s0-(s0 <= 0), s1+(s1 >= 1), .08)*ramp(hsv[..., 2], v0-(v0 <= 0), v1+(v1 >= 1), .05)
    if 'teinte' in rule:
        a, b = rule['teinte']; half = ((b-a) % 360)/2; d = np.abs((hsv[..., 0]-(a+half)+180) % 360-180); m *= np.clip((half-d)/8+.5, 0, 1)
    if emi is not None:
        g = cv2.resize(emi.max(2).astype('f4'), (SIZE, SIZE), interpolation=cv2.INTER_AREA); m *= 1-np.clip((cv2.dilate(g, np.ones((3, 3)))-.12)/.15, 0, 1)
    if 'garde' in rule or 'retire' in rule:
        q = positions(P, U); inside = lambda b: ((q >= np.array(b[:3])) & (q <= np.array(b[3:]))).all(2)
        if 'garde' in rule: m = m*np.any([inside(b) for b in rule['garde']], axis=0)
        for b in rule.get('retire', []): m = m*~inside(b)
    m = cv2.medianBlur((m*255).astype('u1'), 5); return cv2.GaussianBlur(m, (3, 3), 0)

LUM = np.array([.299, .587, .114], 'f4')
def reference(base, m):
    """Luminosite de la peinture d'origine, et contraste (< 1 quand la texture est tres contrastee)."""
    im = cv2.resize(base, (SIZE, SIZE), interpolation=cv2.INTER_AREA); L = (im @ LUM)[m > 200]
    if len(L) < 50: sys.exit('zone vide : revoir les reglages')
    lo, mid, hi = np.percentile(L, [10, 55, 90]); spread = np.log(max(hi, .02)/max(lo, .02))
    return float(mid), float(np.clip(1.0/max(spread, 1e-3), .45, 1)), im[m > 200].mean(0)

def repaint(base, m, ref, contrast, hexa):
    """Meme calcul que PaintBake.shader."""
    t = np.array([int(hexa[i:i+2], 16)/255 for i in (1, 3, 5)], 'f4'); s = ((base @ LUM)/ref)**contrast
    c = t*np.minimum(s, 1)[..., None]; c += (1-c)*(np.clip(s-1, 0, 1)*.45)[..., None]
    k = np.clip((cv2.resize(m, base.shape[1::-1]).astype('f4')/255-.5)*1.6+.5, 0, 1)[..., None]; return base*(1-k)+c*k

def picture(P, U, tex, yaw, size=420):
    a = np.radians(yaw); R = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]); P = P @ R.T
    lo, hi = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0); w = max(hi-lo)*1.04; Q = (P-(lo+hi)/2)/w
    n = np.cross(P[:, 1]-P[:, 0], P[:, 2]-P[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-12; light = .55+.5*np.clip(n @ np.array([.35, .7, .6]), 0, 1)
    area = np.abs(np.cross(Q[:, 1]-Q[:, 0], Q[:, 2]-Q[:, 0])[:, 2])/2*size*size; k = np.ceil(area*3+2).astype(int); f = np.repeat(np.arange(len(k)), k)
    r = np.random.default_rng(1).random((len(f), 2)); flip = r.sum(1) > 1; r[flip] = 1-r[flip]; b = np.c_[1-r.sum(1), r]
    p = np.einsum('ik,ikd->id', b, Q[f]); uv = np.einsum('ik,ikd->id', b, U[f]) % 1; o = np.argsort(p[:, 2]); f = f[o]; p = p[o]; uv = uv[o]
    H, W_ = tex.shape[:2]; c = tex[(uv[:, 1]*H).astype(int) % H, (uv[:, 0]*W_).astype(int) % W_]*light[f][:, None]
    x = np.clip((p[:, 0]+.5)*size, 0, size-1).astype(int); y = np.clip((.5-p[:, 1])*size, 0, size-1).astype(int)
    out = np.full((size, size, 3), .62, 'f4'); out[y, x] = c; return out

def main():
    a = sys.argv[1:]; view = None
    if '--vue' in a: i = a.index('--vue'); view = a[i+1]; del a[i:i+2]
    rules = json.load(open(f'{HERE}/paint_masks.json', encoding='utf8')); os.makedirs(OUT, exist_ok=True); index = f'{ART}/Paint/paint-index.json'
    known = {e['name']: e for e in json.load(open(index))['entries']} if os.path.exists(index) else {}
    for name in a or list(rules):
        rule = dict(rules[name]); rule = {**rules[rule['meme']], **rule} if 'meme' in rule else rule
        P, U, base, emi, sha = load(f"{ART}/{rule['glb']}"); m = mask_of(rule, P, U, base, emi); ref, contrast, rgb = reference(base, m); ref = rule.get('ref', ref); contrast = rule.get('contraste', contrast)
        cv2.imencode('.png', m)[1].tofile(f'{OUT}/{name}.png')
        known[name] = {'name': name, 'glb': f"Assets/_Game/Art/{rule['glb']}", 'reference': round(ref, 4), 'contrast': round(contrast, 3),
                       'original': '#'+''.join('%02x' % int(round(v*255)) for v in rgb), 'textureSha1': sha}
        print(f"{name:20} zone {100*(m > 127).mean():5.1f} %  ref {ref:.3f}  contraste {contrast:.2f}  {known[name]['original']}", flush=True)
        if view:
            small = cv2.resize(base, (2048, 2048), interpolation=cv2.INTER_AREA) if base.shape[0] > 2048 else base; size = np.ptp(P.reshape(-1, 3), axis=0); yaws = [0, 180] if 'Characters' in rule['glb'] or size[0] > size[2] else [90, 270]
            zone = small*.35; zone[..., 1] += cv2.resize(m, small.shape[1::-1])/255.*.6; rows = [small, zone]+[repaint(small, m, ref, contrast, PALETTE[c]) for c in ('rouge', 'blanc', 'noir')]
            sheet = np.vstack([np.hstack([picture(P, U, t, y) for t in rows]) for y in yaws]); os.makedirs(view, exist_ok=True)
            cv2.imencode('.jpg', (np.clip(sheet, 0, 1)*255).astype('u1')[:, :, ::-1])[1].tofile(f'{view}/{name}.jpg')
    json.dump({'entries': [known[n] for n in rules if n in known]}, open(index, 'w', newline='\n'), indent=1)
if __name__ == '__main__': main()
