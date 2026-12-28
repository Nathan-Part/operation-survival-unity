"""Projection d'images sur un maillage déplié : rasterisation des texels puis mélange des vues."""
import numpy as np, cv2

def raster(uv, attrs, size):
    """uv (F,3,2), attrs (F,3,C) -> image (size,size,C) + masque. Vectorisé par triangle."""
    out = np.zeros((size, size, attrs.shape[-1]), 'f4'); mask = np.zeros((size, size), bool)
    P = uv.copy(); P[..., 1] = 1-P[..., 1]; P = P*size-.5
    for t in range(len(P)):
        p = P[t]; x0, y0 = np.floor(p.min(0)).astype(int)-1; x1, y1 = np.ceil(p.max(0)).astype(int)+1
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, size-1), min(y1, size-1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1+1), np.arange(y0, y1+1))
        a, b, c = p; det = (b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(det) < 1e-9: continue
        w0 = ((b[1]-c[1])*(X-c[0])+(c[0]-b[0])*(Y-c[1]))/det; w1 = ((c[1]-a[1])*(X-c[0])+(a[0]-c[0])*(Y-c[1]))/det; w2 = 1-w0-w1
        e = 0.02+0.6/np.sqrt(abs(det)); m = (w0 > -e) & (w1 > -e) & (w2 > -e)
        inside = (w0 >= 0) & (w1 >= 0) & (w2 >= 0); m &= inside | ~mask[y0:y1+1, x0:x1+1]
        if not m.any(): continue
        W = np.stack([w0, w1, w2], -1)[m]
        out[y0:y1+1, x0:x1+1][m] = W @ attrs[t]; mask[y0:y1+1, x0:x1+1][m] = True
    return out, mask

def bleed(rgb, mask, erode=2):
    """Étend les couleurs de l'objet hors silhouette (évite le liseré de fond)."""
    m = cv2.erode(mask.astype('u1'), np.ones((2*erode+1,)*2, 'u1')) if erode else mask.astype('u1')
    if m.sum() < 10: m = mask.astype('u1')
    _, lab = cv2.distanceTransformWithLabels(1-m, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(m); lut = np.zeros((lab.max()+1, 3), 'f4'); lut[lab[ys, xs]] = rgb[ys, xs]
    r = lut[lab]; far = cv2.GaussianBlur(r, (0, 0), 1.5); return np.where(m[..., None] > 0, r, far)

def sample(img, x, y):
    return cv2.remap(img.astype('f4'), x.astype('f4'), y.astype('f4'), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)

def dilate_tex(tex, mask, it=8):
    return bleed(tex, mask, 0)

def zbuffer(v, f, axis, sign, res=0.006):
    """Profondeur visible depuis +/-axis ; renvoie une fonction visible(p, tol)."""
    ax = [i for i in range(3) if i != axis]; lo = v.min(0)-.02; hi = v.max(0)+.02
    W, H = [int((hi[a]-lo[a])/res)+2 for a in ax]; buf = np.full((H, W), -1e9, 'f4')
    T = v[f]; n = 7; bc = [(i/n, j/n, 1-(i+j)/n) for i in range(n+1) for j in range(n+1-i)]
    for b in bc:
        p = np.einsum('k,fkc->fc', np.array(b), T); ix = ((p[:, ax[0]]-lo[ax[0]])/res).astype(int); iy = ((p[:, ax[1]]-lo[ax[1]])/res).astype(int)
        np.maximum.at(buf, (iy, ix), sign*p[:, axis])
    def vis(p, tol=.03):
        ix = np.clip((p[..., ax[0]]-lo[ax[0]])/res, 0, W-1).astype(int); iy = np.clip((p[..., ax[1]]-lo[ax[1]])/res, 0, H-1).astype(int)
        return np.clip(1-(buf[iy, ix]-sign*p[..., axis]-tol)/.02, 0, 1)
    return vis
