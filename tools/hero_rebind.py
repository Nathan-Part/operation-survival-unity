"""Recale un héros sur le squelette de référence (guard), celui des animations : le bassin et la colonne du Cyborg étaient orientés
autrement, chaque clip lui tordait le bassin. Maillage, poids et textures inchangés ; matrices de liaison et pose de repos refaites.
Retire aussi les débris flottants (petits morceaux détachés). python hero_rebind.py heros.glb guard.glb sortie.glb"""
import sys, os, json, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import glb
from enemy_build import rot_between, connected
src, ref, out = sys.argv[1:4]; DROP = float(sys.argv[4]) if len(sys.argv) > 4 else 0   # abaissement en plus des épaules, en mètres
j, B = glb.read(src); g, G = glb.read(ref); B = bytearray(B)
mats = lambda q, b: glb.acc(q, b, q['skins'][0]['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float)
nm = lambda q: [q['nodes'][i]['name'] for i in q['skins'][0]['joints']]
names, gi = nm(j), dict(zip(nm(g), mats(g, G)))
P = {n: np.linalg.inv(m)[:3, 3] for n, m in zip(names, mats(j, B))}; J = {n: np.linalg.inv(m)[:3, 3] for n, m in gi.items()}
for b in ('Arm', 'ForeArm', 'Hand'):                                   # épaules décalées dans l'original : symétrie
    x = (P['Left'+b][0]-P['Right'+b][0])/2; P['Left'+b][0], P['Right'+b][0] = x, -x
s = (J['head_end'][1]-J['LeftToeBase'][1])/(P['head_end'][1]-P['LeftToeBase'][1]); print('échelle', round(s, 3))
def aff(R, a, b): M = np.eye(4); M[:3, :3] = R; M[:3, 3] = b-R @ a; return M
# les clips imposent un buste plus court : cou, tête et épaules gardent quand même leurs écarts d'origine (sinon épaules remontées, cou tassé)
T = {n: q.copy() for n, q in J.items()}; up = lambda a, b: (P[a][1]-P[b][1])*s; arm = lambda q: (q['LeftArm'][1]+q['RightArm'][1])/2
lack = max(0, up('Head', 'neck')-(J['Head'][1]-J['neck'][1])), max(0, (P['neck'][1]-arm(P))*s-(J['neck'][1]-arm(J))); T['neck'][1] += sum(lack)/2
T['Head'][1] = T['neck'][1]+max(up('Head', 'neck'), J['Head'][1]-J['neck'][1]); T['head_end'][1] = T['Head'][1]+J['head_end'][1]-J['Head'][1]
for d in ('Left', 'Right'): T[d+'Arm'][1] = T['neck'][1]-max((P['neck'][1]-arm(P))*s, J['neck'][1]-arm(J))-DROP
for b in ('Spine02', 'Spine01', 'Spine'): T[b][1] = J['Hips'][1]+(P[b][1]-P['Hips'][1])*(T['neck'][1]-J['Hips'][1])/(P['neck'][1]-P['Hips'][1])
print('cou', np.round(T['neck'][1]-J['neck'][1], 3), 'tête', np.round(T['Head'][1]-J['Head'][1], 3), 'épaules', np.round(T['LeftArm'][1]-J['LeftArm'][1], 3))
A = {}; chain = ['Hips', 'Spine02', 'Spine01', 'Spine', 'neck', 'Head']
for a, b in zip(chain, chain[1:]+['head_end']):
    A[a] = aff(np.diag([s, (T[b][1]-T[a][1])/(P[b][1]-P[a][1]) if a != 'Head' else s, s]), P[a], T[a])
A['head_end'] = A['headfront'] = A['Head']
for d in ('Left', 'Right'):
    for a, b in (('UpLeg', 'Leg'), ('Leg', 'Foot'), ('Arm', 'ForeArm'), ('ForeArm', 'Hand')):
        p, r = P[d+b]-P[d+a], T[d+b]-T[d+a]; u = p/np.linalg.norm(p); k = np.linalg.norm(r)/np.linalg.norm(p)
        A[d+a] = aff(rot_between(p, r) @ (s*(np.eye(3)-np.outer(u, u))+k*np.outer(u, u)), P[d+a], T[d+a])
    A[d+'Hand'] = aff(rot_between(P[d+'Hand']-P[d+'ForeArm'], J[d+'Hand']-J[d+'ForeArm'])*s, P[d+'Hand'], J[d+'Hand'])
    A[d+'Shoulder'] = aff(np.eye(3)*s, P[d+'Arm'], T[d+'Arm'])
    A[d+'Foot'] = A[d+'ToeBase'] = aff(np.diag([s, J[d+'Foot'][1]/P[d+'Foot'][1], s]), P[d+'Foot'], J[d+'Foot'])
for n in A: print(f'{n:14}', np.round(np.linalg.norm(A[n][:3, :3], axis=0), 2))
def put(i, a):
    q = j['accessors'][i]; v = j['bufferViews'][q['bufferView']]; o = v.get('byteOffset', 0)+q.get('byteOffset', 0); d = a.astype(glb.DT[q['componentType']]).tobytes(); B[o:o+len(d)] = d
put(j['skins'][0]['inverseBindMatrices'], np.stack([(gi[n] @ A[n]).T for n in names]).reshape(-1, 16))
gn = {n['name']: n for n in g['nodes'] if 'name' in n}
for n in j['nodes']:
    if n.get('name') in gn and 'mesh' not in n:
        for k in ('translation', 'rotation', 'scale', 'matrix'):
            n.pop(k, None)
            if k in gn[n['name']]: n[k] = gn[n['name']][k]
for p in j['meshes'][0]['primitives']:
    v = glb.acc(j, B, p['attributes']['POSITION']); f = glb.acc(j, B, p['indices']).reshape(-1, 3).astype(int); u, inv = np.unique(np.round(v, 5), axis=0, return_inverse=True); inv = inv.ravel()
    l = connected(len(u), inv[f])[inv]; big = np.bincount(l); keep = big[l] > .02*len(v); F = f[keep[f].all(1)]; print('débris retirés :', len(f)-len(F), 'triangles')
    new = np.zeros_like(f); new[:len(F)] = F; put(p['indices'], new.reshape(-1, 1)); j['accessors'][p['indices']]['count'] = F.size
    q = v[np.unique(F)]; j['accessors'][p['attributes']['POSITION']].update(min=q.min(0).tolist(), max=q.max(0).tolist())
t = json.dumps(j, separators=(',', ':')).encode(); t += b' '*(-len(t) % 4)
open(out, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28+len(t)+len(B))+struct.pack('<II', len(t), 0x4E4F534A)+t+struct.pack('<II', len(B), 0x4E4942)+bytes(B)); print(out)
