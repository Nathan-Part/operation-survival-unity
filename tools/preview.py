"""Contrôle visuel hors Unity : applique les vrais clips au GLB (skinning NumPy) puis rend une planche.
python preview.py <fichier.glb> <sortie.png> [clip:temps_relatif:angle ...]"""
import sys, os, subprocess, glob, numpy as np, cv2
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import glb
ROOT = os.path.dirname(os.path.abspath(__file__)); BLENDER = os.environ.get('BLENDER', r'C:\Program Files\Blender Foundation\Blender 5.1\blender.exe')
def trs(t, q, s):
    x, y, z, w = q; R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    M = np.eye(4); M[:3, :3] = R*np.array(s); M[:3, 3] = t; return M
def pose(j, clip, u):
    """Matrices monde des noeuds, avec le clip (fichier anim-*.glb) au temps relatif u ; 'bind' = repos."""
    loc = [[n.get('translation', [0, 0, 0]), n.get('rotation', [0, 0, 0, 1]), n.get('scale', [1, 1, 1])] for n in j['nodes']]
    if clip != 'bind':
        a, B = glb.read(f'{ROOT}/../Assets/_Game/Art/Animations/anim-{clip}.glb'); by = {n['name']: i for i, n in enumerate(j['nodes'])}; an = a['animations'][0]
        for c in an['channels']:
            s = an['samplers'][c['sampler']]; t = glb.acc(a, B, s['input']).ravel(); v = glb.acc(a, B, s['output']); T = u*t[-1]; i = min(np.searchsorted(t, T), len(t)-1)
            p = {'translation': 0, 'rotation': 1, 'scale': 2}[c['target']['path']]
            if p != 2: loc[by[a['nodes'][c['target']['node']]['name']]][p] = v[i]
    W = [None]*len(loc)
    def go(i, M):
        W[i] = M @ trs(*loc[i])
        for c in j['nodes'][i].get('children', []): go(c, W[i])
    for r in j['scenes'][0]['nodes']: go(r, np.eye(4))
    return W
def skinned(j, B, clip, u):
    p = j['meshes'][0]['primitives'][0]; at = p['attributes']; v = glb.acc(j, B, at['POSITION']).astype(float); s = j['skins'][0]
    W = pose(j, clip, u); ibm = glb.acc(j, B, s['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1); M = np.stack([W[q] @ m for q, m in zip(s['joints'], ibm)])
    w = glb.acc(j, B, at['WEIGHTS_0']).astype(float); w /= w.sum(1, keepdims=True); jn = glb.acc(j, B, at['JOINTS_0'])
    return np.einsum('vk,vkab,vb->va', w, M[jn], np.c_[v, np.ones(len(v))])[:, :3]
if __name__ == '__main__':
    path, out = sys.argv[1:3]; spec = sys.argv[3:] or ['raw:0:0', 'raw:0:90', 'raw:0:180', 'raw:0:35', 'idle:0.3:0', 'idle:.3:90', 'idle:.3:180', 'walk:.1:0', 'walk:.1:90', 'walk:.6:215', 'run:.2:0', 'run:.2:90', 'run:.7:30', 'attack:.45:20', 'dead:1:60']
    j, B = glb.read(path); p = j['meshes'][0]['primitives'][0]; f = glb.acc(j, B, p['indices']).reshape(-1, 3).astype(int); uv = glb.acc(j, B, p['attributes']['TEXCOORD_0']).copy(); uv[:, 1] = 1-uv[:, 1]
    tmp = f'{ROOT}/work/_prev_{os.path.basename(path)[:-4]}'; os.makedirs(tmp, exist_ok=True); [os.remove(q) for q in glob.glob(tmp+'/r_*.png')]
    im = j['images'][0]; tx = f"{tmp}/t.{im['mimeType'].split('/')[1]}"; open(tx, 'wb').write(glb.view(j, B, im['bufferView']))
    poses, views = [], []
    for s in spec:
        c, u, a = s.split(':'); poses.append(glb.acc(j, B, p['attributes']['POSITION']).astype(float) if c == 'raw' else skinned(j, B, c, float(u))); views.append([float(a)])
    np.savez(f'{tmp}/s.npz', poses=np.array(poses), f=f, uv=uv[f], views=np.array(views), res=[420, 520], ortho=2.15, center=False, tex=os.path.abspath(tx))
    r = subprocess.run([BLENDER, '-b', '--factory-startup', '--python', f'{ROOT}/blender_render.py', '--', f'{tmp}/s.npz', tmp], capture_output=True, text=True, errors='replace')
    ims = [cv2.imread(f'{tmp}/r_{i}_{int(round(a[0]))%360}.png') for i, a in enumerate(views)]
    if any(q is None for q in ims): raise SystemExit(r.stdout[-1500:]+r.stderr[-1500:])
    for q, s in zip(ims, spec): cv2.putText(q, s, (6, 18), 0, .5, (255, 255, 255), 1, cv2.LINE_AA)
    n = 5; ims += [ims[0]*0]*(-len(ims) % n); cv2.imwrite(out, np.vstack([np.hstack(ims[i:i+n]) for i in range(0, len(ims), n)]))
