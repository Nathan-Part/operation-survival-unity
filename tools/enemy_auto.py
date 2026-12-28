"""Déduit des silhouettes les réglages d'un ennemi (séparation bras/torse, épaule, profondeur du bras) -> tools/enemies.json.
python enemy_auto.py <type>... ; les clés déjà présentes sont conservées. Contrôle visuel : tools/work/<type>/auto.png"""
import sys, os, json, numpy as np, cv2
from scipy import ndimage as nd
R = os.path.dirname(os.path.abspath(__file__))
def runs(r): d = np.diff(np.concatenate([[0], r.astype(int), [0]])); return list(zip(np.nonzero(d == 1)[0], np.nonzero(d == -1)[0]))
def side(m, H, top, pad=0):
    """moitié où le bras est à gauche de l'image : renvoie séparation, aisselle, épaule, bas de main"""
    gaps = {}
    for y in range(int(top+.2*H), int(top+.66*H)):
        rr = [q for q in runs(m[y]) if q[1]-q[0] > 3]
        if len(rr) >= 2 and rr[1][0]-rr[0][1] > 2 and rr[0][1]-rr[0][0] < .16*H: gaps[y] = (rr[0][1], rr[1][0])
    ys = sorted(gaps); best = []; cur = []
    for y in ys:                                    # plus longue suite (trous de quelques lignes admis)
        if cur and (y-cur[-1] > .05*H or abs(np.mean(gaps[y])-np.mean(gaps[cur[-1]])) > .025*H): best = max(best, cur, key=len); cur = []
        cur.append(y)
    ys = max(best, cur, key=len); pit = ys[0]; ax = np.mean(gaps[pit])
    # bas de main : dernière ligne où la première bande reste celle du bras
    end = ys[-1]; sep = [[ax+.004*H-pad*H, top+(.06 if not pad else .0)*H], [ax+.004*H-pad*H, pit-(.06 if not pad else .11)*H], [ax-pad*.3*H, pit-.05*H], [ax, pit]] if pad else [[ax+.004*H, top+.06*H], [ax+.004*H, pit-.06*H], [ax, pit]]   # pad : épaulière rigide, solidaire du torse
    for y in np.linspace(pit+4, end, 7).astype(int): y = min(ys, key=lambda q: abs(q-y)); sep.append([np.mean(gaps[y]), y])
    dx = (sep[-1][0]-sep[-3][0])/max(1, sep[-1][1]-sep[-3][1]); sep.append([sep[-1][0]+np.clip(dx, -.5, .5)*.03*H, end+.03*H])
    sy = pit-.078*H; r = runs(m[int(sy)]); sh = [(r[0][0]*.45+ax*.55), sy]
    return sep, sh, pit, end
def auto(kind, cfg):
    d = np.load(f'{R}/work/{kind}/views.npz'); m = d['front_mask']; o = d['front_org']; ys = np.nonzero(m.any(1))[0]; top, H = ys[0], np.ptp(ys); w = m.shape[1]
    out = {}; res = {}
    for s, mm in (('Right', m), ('Left', m[:, ::-1])):
        sep, sh, pit, end = side(mm, H, top, cfg.get('pad', 0)); f = (lambda x: x) if s == 'Right' else (lambda x: w-1-x)
        res[s] = ([[round(float(f(x)+o[0]), 1), round(float(y+o[1]), 1)] for x, y in sep], [round(float(f(sh[0])+o[0]), 1), round(float(sh[1]+o[1]), 1)], pit, end)
    out['sep'] = {s: res[s][0] for s in res}; out['shoulder'] = {s: res[s][1] for s in res}
    # profil : le bras est la partie la plus proche de la caméra
    sm, sd, so = d['side_mask'], d['side_depth'], d['side_org']; sy = np.nonzero(sm.any(1))[0]; t2, H2 = sy[0], np.ptp(sy); hip = sm[int(t2+.40*H2):int(t2+.55*H2)]; cz = np.median(np.nonzero(hip)[1]); P = []
    a0, a1 = (res['Right'][1][1]-o[1]-top)/H, (res['Right'][3]-top)/H; b = cv2.GaussianBlur(sd, (0, 0), 6)
    for q in np.linspace(a0, a1+.02, 9):
        y = int(t2+q*H2); r = np.nonzero(sm[y])[0]; v = b[y, r]; k = v > np.percentile(v, 99)-.10; P.append([np.average(r[k], weights=(v[k]-v[k].min()+.02)), y])
    P = np.array(P); P[:, 0] = nd.gaussian_filter1d(P[:, 0], 1.2, mode='nearest'); out['armz'] = [[round(float(x+so[0]), 1), round(float(y+so[1]), 1)] for x, y in P]
    if cfg.get('profile') is None:                  # les bottes pointent vers l'avant
        ft = sm[int(t2+.965*H2):t2+H2]; an = sm[int(t2+.86*H2):int(t2+.90*H2)]; fx, ax = np.nonzero(ft.any(0))[0], np.nonzero(an.any(0))[0]; out['profile'] = 'left' if (ax[0]-fx[0]) > (fx[-1]-ax[-1]) else 'right'
    out.update(cfg); im = d['front_rgb'].copy(); im[~m] = 90; pr = d['side_rgb'].copy(); pr[~sm] = 90
    for s in ('Right', 'Left'):
        q = out['sep'][s] if isinstance(out['sep'], dict) else out['sep']; cv2.polylines(im, [np.int32(np.array(q)-o)], False, (0, 255, 255), 3); h = out['shoulder'][s] if isinstance(out['shoulder'], dict) else out['shoulder']; cv2.circle(im, tuple(np.int32(np.array(h)-o)), 8, (255, 0, 255), -1)
    cv2.polylines(pr, [np.int32(np.array(out['armz'])-so)], False, (0, 255, 0), 4); h = max(im.shape[0], pr.shape[0]); W = np.hstack([np.pad(z, ((0, h-z.shape[0]), (0, 0), (0, 0))) for z in (im, pr)]); cv2.putText(W, f"{kind} {out['profile']}", (5, 22), 0, .8, (255, 255, 0), 2); cv2.imwrite(f'{R}/work/{kind}/auto.png', W[..., ::-1]); return out
if __name__ == '__main__':
    F = f'{R}/enemies.json'; C = json.load(open(F, encoding='utf-8')); C['default'].pop('profile', None); C['grenadier']['profile'] = 'left'
    for k in sys.argv[1:]:
        try: C[k] = auto(k, C.get(k, {}))
        except Exception as e: print('ECHEC', k, repr(e)[:200])
    open(F, 'w', encoding='utf-8').write('{\n'+',\n'.join(f'{json.dumps(k)}: {json.dumps(v)}' for k, v in C.items())+'\n}\n')
