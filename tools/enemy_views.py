"""Étape 1 : planche 3 vues -> silhouettes + cartes de relief. Lecture seule sur la planche.
Sortie : tools/work/<type>/views.npz (front/side/back : rgb, mask, depth, tous recadrés)."""
import sys, os, glob, numpy as np, cv2, onnxruntime as ort
ROOT = os.path.dirname(os.path.abspath(__file__))
PERSO = 'C:/wamp64/www/projet/games/perso'

SUITS = {'costume-insect': 'insect-viber', 'costume-bone': 'skeleton-ram'}
def load(kind):
    suit = f'{PERSO}/../artefact/accessory/suit/{kind}/{kind}.png'   # costumes : même chaîne que les ennemis
    if kind in SUITS: suit = f'{PERSO}/../artefact/accessory/suit/{SUITS[kind]}/{SUITS[kind]}-3vues.png'
    f = suit if os.path.exists(suit) else sorted(glob.glob(f'{PERSO}/enemie-{kind}/enemie-{kind}*'))[0]
    im = cv2.imdecode(np.fromfile(f, np.uint8), cv2.IMREAD_COLOR)  # format détecté par le contenu
    return cv2.resize(im, None, fx=1024/im.shape[0], fy=1024/im.shape[0], interpolation=cv2.INTER_AREA) if im.shape[0] != 1024 else im

def segment(im):
    """Fond gris lisse : modèle quadratique ajusté sur les zones sûres, puis GrabCut."""
    h, w = im.shape[:2]
    lab = cv2.cvtColor(im, cv2.COLOR_BGR2LAB).astype(np.float32)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); X = xx/w*2-1; Y = yy/h*2-1
    A = np.stack([Y**i * X**j for i in range(8) for j in range(3)], -1)
    # échantillon initial sûr : bords de l'image ; puis on étend aux pixels compatibles
    ok = (xx < 14) | (xx > w-15) | (yy < 5); ok &= yy < h*.93
    for it in range(6):
        W = lab[ok]; step = max(1, len(W)//20000)
        c = np.linalg.lstsq(A[ok][::step], W[::step], rcond=None)[0]
        d = lab - A @ c; e = np.sqrt((d[..., 0]*.7)**2 + (d[..., 1]*2)**2 + (d[..., 2]*2)**2)
        ok = (cv2.GaussianBlur(e, (0, 0), 2) < 9) & (yy < h*.93)
    fg = (e > 15) & (yy < h*.945)
    fg = cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    n, lb, st, _ = cv2.connectedComponentsWithStats(cv2.morphologyEx(fg, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8)))
    big = sorted(np.argsort(-st[1:, 4])[:3]+1, key=lambda i: st[i, 0])
    gc = np.full((h, w), cv2.GC_BGD, np.uint8)
    solid = np.isin(lb, big).astype(np.uint8)
    # bouche les trous intérieurs seulement s'ils sont petits (l'entrejambe reste ouvert)
    gc[cv2.dilate(solid, np.ones((7, 7), np.uint8)) > 0] = cv2.GC_PR_BGD
    gc[(solid & fg) > 0] = cv2.GC_PR_FGD
    gc[cv2.erode((solid & fg).astype(np.uint8), np.ones((5, 5), np.uint8)) > 0] = cv2.GC_FGD
    # l'ombre au sol est neutre et plus claire que les bottes : jamais « sûre » en bas
    low = (yy > h*.84) & (np.hypot(d[..., 1], d[..., 2]) < 4) & (lab[..., 0] > 95)
    gc[low & (gc != cv2.GC_BGD)] = cv2.GC_PR_BGD
    cv2.grabCut(im, gc, None, np.zeros((1, 65)), np.zeros((1, 65)), 3, cv2.GC_INIT_WITH_MASK)
    m = ((gc == 1) | (gc == 3)).astype(np.uint8)
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    n, lb, st, _ = cv2.connectedComponentsWithStats(m)
    big = sorted(np.argsort(-st[1:, 4])[:3]+1, key=lambda i: st[i, 0])
    inv_n, inv_l, inv_s, _ = cv2.connectedComponentsWithStats(1-np.isin(lb, big).astype(np.uint8))
    out = np.isin(lb, big)
    for i in range(1, inv_n):
        if inv_s[i, 4] < 260: out |= inv_l == i
    n, lb, st, _ = cv2.connectedComponentsWithStats(out.astype(np.uint8), connectivity=4)
    big = sorted(np.argsort(-st[1:, 4])[:3]+1, key=lambda i: st[i, 0])
    return [(lb == i, st[i][:4]) for i in big]

def segment_matte(kind, im):
    """Détourage BiRefNet (tools/matte.py) quand il existe : plus fiable que GrabCut, surtout clair sur clair."""
    f = f'{ROOT}/work/matte/enemie-{kind}.png'
    if not os.path.exists(f): f = f'{ROOT}/work/matte/{kind}.png'
    if not os.path.exists(f): return segment(im)
    a = cv2.imdecode(np.fromfile(f, np.uint8), cv2.IMREAD_UNCHANGED)[..., 3]; a = cv2.resize(a, (im.shape[1], im.shape[0]), interpolation=cv2.INTER_AREA)
    m = (a > 128).astype(np.uint8); n, lb, st, _ = cv2.connectedComponentsWithStats(m); big = sorted(np.argsort(-st[1:, 4])[:3]+1, key=lambda i: st[i, 0])
    return [(lb == i, st[i][:4]) for i in big]

_s = None
def depth(rgb):
    global _s
    if _s is None: _s = ort.InferenceSession(f'{ROOT}/models/depth-anything-v2-small.onnx', providers=['CPUExecutionProvider'])
    h, w = rgb.shape[:2]; k = 770/max(h, w); H, W = [max(14, round(v*k/14)*14) for v in (h, w)]
    x = cv2.resize(rgb, (W, H), interpolation=cv2.INTER_CUBIC).astype(np.float32)/255
    x = ((x-[.485, .456, .406])/[.229, .224, .225]).transpose(2, 0, 1)[None].astype(np.float32)
    d = _s.run(None, {_s.get_inputs()[0].name: x})[0][0]
    return cv2.resize(d, (w, h), interpolation=cv2.INTER_CUBIC)

if __name__ == '__main__':
    for kind in sys.argv[1:]:
        im = load(kind); out = {}; prev = []
        for name, (m, (x, y, w, h)) in zip(('front', 'side', 'back'), segment_matte(kind, im)):
            p = 24; x0, y0 = max(0, x-p), max(0, y-p); x1, y1 = min(im.shape[1], x+w+p), min(im.shape[0], y+h+p)
            rgb = im[y0:y1, x0:x1, ::-1].copy(); mm = m[y0:y1, x0:x1]
            flat = rgb.copy(); flat[~mm] = 190
            dd = depth(flat); lo, hi = np.percentile(dd[mm], [1, 99]); dd = np.clip((dd-lo)/(hi-lo), -.2, 1.2)
            out[name+'_rgb'] = rgb; out[name+'_mask'] = mm; out[name+'_depth'] = dd.astype(np.float32); out[name+'_org'] = np.array([x0, y0])
            a = rgb.copy(); a[~mm] = (255, 0, 255)
            prev.append(np.hstack([a, np.repeat((np.clip(dd, 0, 1)*255*mm).astype(np.uint8)[..., None], 3, 2)]))
        os.makedirs(f'{ROOT}/work/{kind}', exist_ok=True)
        np.savez_compressed(f'{ROOT}/work/{kind}/views.npz', **out)
        H = max(a.shape[0] for a in prev)
        cv2.imwrite(f'{ROOT}/work/{kind}/views.png', np.hstack([np.pad(a, ((0, H-a.shape[0]), (0, 0), (0, 0))) for a in prev])[..., ::-1])
        print(kind, [out[n+'_mask'].any(1).sum() for n in ('front', 'side', 'back')])
