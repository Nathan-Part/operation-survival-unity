"""Squelette et animations de l'EXOSUIT MK-II, ajoutés directement dans un GLB dont les pièces sont à plat (rotation nulle).
Cotes : x avant, y gauche, z haut. Pose de repos = pose de visée (canon droit à l'horizontale, vers l'avant). python tools/exosuit_rig.py fichier.glb"""
import json, math, struct, sys
J = {'Rig': (None, (0, 0, 0)), 'Hips': ('Rig', (0, 0, 1.36)), 'Torso': ('Hips', (0, 0, 1.52)),        # nom: (parent, pivot dans le monde)
     'Shoulder_L': ('Torso', (-.05, .60, 2.22)), 'Elbow_L': ('Shoulder_L', (-.08, .72, 1.76)), 'Hand_L': ('Elbow_L', (-.02, .74, 1.27)), 'Fingers_L': ('Hand_L', (.006, .753, 1.088)), 'Thumb_L': ('Hand_L', (.084, .662, 1.179)),
     'Shoulder_R': ('Torso', (-.05, -.60, 2.22)), 'Elbow_R': ('Shoulder_R', (-.08, -.72, 1.76)), 'Cannon': ('Elbow_R', (.12, -.74, 1.76)),
     **{f'{n}_{s}': (p, (x, k*y, z)) for s, k in (('L', 1), ('R', -1)) for n, p, x, y, z in (('Thigh', 'Hips', 0, .30, 1.36), ('Shin', f'Thigh_{s}', .14, .47, .92), ('Foot', f'Shin_{s}', -.10, .66, .24))}}
EMPTY = {'Seat': ('Torso', (-.02, 0, 1.92)), 'Cam_FirstPerson': ('Torso', (.19, 0, 2.33)), 'FX_Smoke': ('Torso', (-.28, 0, 2.55)), 'Muzzle_Gun': ('Cannon', (1.72, -.74, 1.76)), 'Exit': ('Rig', (1.7, 0, .05))}
K = 1.10          # échelle générale : 2,8 m debout
BAS = .08          # buste posé plus bas sur le bassin
ARMX, ARMY = .08, .10          # bras avancés et écartés
swap = lambda n: n and (n[:-1]+{'L': 'R', 'R': 'L'}[n[-1]] if n[-2:] in ('_L', '_R') else n)
def flip(D):                   # tracé d'origine : canon à droite ; la photo le montre au bras gauche
    o = {}
    for n, (p, (x, y, z)) in D.items(): a = n.split('_')[0] in ('Shoulder', 'Elbow', 'Hand', 'Fingers', 'Thumb', 'Cannon', 'Muzzle'); o[swap(n)] = (swap(p), (K*(x+ARMX*a), -K*(y+(ARMY if y > 0 else -ARMY)*a) if y else 0, K*(z-BAS*(a or n in ('Seat', 'Cam_FirstPerson', 'FX_Smoke')))))
    return o
J, EMPTY = flip(J), flip(EMPTY)
G = lambda p: [p[1], p[2], p[0]]
sin, cos, pi = math.sin, math.cos, math.pi
ease = lambda t: (lambda q: q*q*(3-2*q))(min(1, max(0, t)))
def key(t, K):
    """Interpolation douce entre (temps, valeur)."""
    if t <= K[0][0]: return K[0][1]
    for (a, x), (b, y) in zip(K, K[1:]):
        if t <= b: return x+(y-x)*ease((t-a)/(b-a))
    return K[-1][1]
A1, A2 = math.hypot(.14, .44), math.hypot(.24, .68); R1, R2 = math.atan2(-.44, .14), math.atan2(-.68, -.24)
def leg(P, s, foot, hip, pitch=0.):
    """Cinématique inverse : foot = (x, z) de la cheville, hip = (x, z) de la hanche ; genou vers l'avant."""
    dx, dz = foot[0]-hip[0], foot[1]-hip[1]; d = min(math.hypot(dx, dz), (A1+A2)*.998); a = math.atan2(dz, dx); k = math.acos(max(-1, min(1, (A1*A1+d*d-A2*A2)/(2*A1*d)))); t1 = a+k; kx, kz = hip[0]+A1*cos(t1), hip[1]+A1*sin(t1); t2 = math.atan2(hip[1]+d*sin(a)-kz, hip[0]+d*cos(a)-kx)
    d1, d2 = [math.degrees((u+pi) % (2*pi)-pi) for u in (t1-R1, t2-R2)]; P[f'Thigh_{s}'] = (0, -d1, 0); P[f'Shin_{s}'] = (0, d1-d2, 0); P[f'Foot_{s}'] = (0, d2+pitch, 0)      # angle trigonométrique (x vers z) = -rotation autour de y
def stand(P, dz=0., dx=0., spread=.15, pitch=0.):
    P['Hips@'] = (dx, 0, dz)
    for s, k in (('L', 1), ('R', -1)): leg(P, s, (-.10+k*spread, .24), (dx, 1.36+dz)); a = P[f'Thigh_{s}']; 
LEAN = 7
def carry(P, sway=0.):          # bras au repos : canon baissé, main gauche détendue
    P.update({'Shoulder_R': (-9, 2+sway, 0), 'Elbow_R': (0, 40, 0), 'Shoulder_L': (9, 4-sway, 0), 'Torso': (0, LEAN, 0), 'Elbow_L': (0, -22, 0), 'Hand_L': (0, 0, 0), 'Fingers_L': (0, -18, 0), 'Thumb_L': (0, -10, 0)})
def gait(P, t, T, S, duty, lift, drop, lean, bob, arm):
    p = t/T; dz = -drop+bob*cos(4*pi*p); P['Hips@'] = (0, .035*sin(2*pi*p), dz); P['Hips'] = (2.2*sin(2*pi*p), 0, 5*cos(2*pi*p))
    for s, o in (('L', 0.), ('R', .5)):
        q = (p+o) % 1
        if q < duty: x = S/2-S*q/duty; z = 0; f = 0
        else: u = (q-duty)/(1-duty); x = -S/2+S*ease(u); z = lift*sin(pi*u); f = 26*sin(pi*u)*(1-u)-14*sin(pi*u)*u
        c = math.radians(f); z = max(z, max(.24*cos(c)+u_*sin(c) for u_ in (.45, -.23))-.24)          # pied incliné : la cheville monte assez pour que ni la pointe ni le talon ne passent sous le sol
        k, ro = (1 if s == 'L' else -1), P['Hips'][0]          # le bassin roule : on rend sa hauteur et son aplomb au pied
        leg(P, s, (-.02+x, .24+(.010 if duty > .5 else 0)+z-k*.66*sin(math.radians(ro))), (0, 1.36+dz), f); P[f'Foot_{s}'] = (-ro, P[f'Foot_{s}'][1], 0)
    carry(P); w = cos(2*pi*p); P['Torso'] = (-1.5*sin(2*pi*p), lean, -7*w*arm); P['Shoulder_L'] = (9, 4+22*arm*w, 0); P['Elbow_L'] = (0, -26-10*arm*w, 0); P['Shoulder_R'] = (-9, 2-12*arm*w, 0); P['Elbow_R'] = (0, (38 if lean < 12 else 22)+5*arm*w, 0)
def clip(n, t):          # animations écrites canon à droite, puis reflétées
    return {swap(k.rstrip('@'))+'@'*k.endswith('@'): ((K*x, -K*y, K*z) if k.endswith('@') else (-x, y, -z)) for k, (x, y, z) in clip0(n, t).items()}
def clip0(n, t):
    P = {}; w = 2*pi*t
    if n == 'Idle': b = sin(w/3.); stand(P, -.09+.010*b); carry(P, 1.2*b); P['Torso'] = (0, LEAN+1.2*b, 0); P['Fingers_L'] = (0, -18-6*b, 0)
    elif n == 'Walk': gait(P, t, 1.05, .80, .60, .15, .15, 9, .018, .55)
    elif n == 'Run': gait(P, t, .66, .95, .42, .24, .18, 16, .035, 1.)
    elif n == 'TurnTorso': stand(P, -.09); carry(P); P['Torso'] = (0, LEAN, key(t, [(0, 0), (.6, 50), (.9, 50), (2.1, -50), (2.4, -50), (3., 0)]))
    elif n == 'Fire': r = key(t, [(0, 0), (.04, 1), (.10, .8), (.32, 0)]); P.update({'Shoulder_R': (0, 3*r, 0), 'Elbow_R': (0, -5*r, 0), 'Torso': (0, -2.*r, 2.5*r), 'Cannon@': (-.10*r, 0, 0)})
    elif n == 'Punch':
        g = key(t, [(0, 0), (.24, -1), (.40, 1), (.52, 1), (.9, 0)]); f = max(0, g); b = max(0, -g); stand(P, -.09-.05*abs(g), .10*f); carry(P)
        P['Torso'] = (0, LEAN+6*f, 24*b-32*f); P['Shoulder_L'] = (9+6*b, 4+38*b-88*f, 0); P['Elbow_L'] = (0, -22-78*b+16*f, 0); P['Elbow_R'] = (0, 40-14*max(b, f), 0); P['Fingers_L'] = (0, -18-72*max(b, f), 0); P['Thumb_L'] = (0, -10-40*max(b, f), 0)
    elif n == 'Spawn':
        h = 7*(1-min(1, t/.55)**2); P['Rig@'] = (0, 0, h); c = key(t, [(0, 0), (.50, .02), (.66, .40), (.95, .34), (1.7, .09)]); stand(P, -c, -.05*c); carry(P); k = c/.40; P['Torso'] = (0, LEAN+17*k, 0); P['Shoulder_L'] = (9+19*k, 4, 0); P['Shoulder_R'] = (-9-19*k, 2-26*k, 0)
    elif n == 'Shutdown':
        c = key(t, [(0, 0), (.35, .15), (1.5, 1)]); stand(P, -.09-.34*c, -.04*c); carry(P); P['Torso'] = (0, LEAN+21*c, 0); P['Shoulder_L'] = (9, 4-24*c, 0); P['Elbow_L'] = (0, -22+12*c, 0); P['Shoulder_R'] = (-9, 2-26*c, 0); P['Elbow_R'] = (0, 40-16*c, 0); P['Fingers_L'] = (0, -18+8*c, 0)
    return P
CLIPS = {'Idle': 3., 'Walk': 1.05, 'Run': .66, 'TurnTorso': 3., 'Fire': .36, 'Punch': .9, 'Spawn': 1.7, 'Shutdown': 1.5}
def quat(r):          # degrés, ordre X puis Y puis Z autour des axes fixes ; rendu dans le repère GLB
    q = (0, 0, 0, 1)
    for a, i in zip(r, range(3)): h = math.radians(a)/2; e = [0, 0, 0]; e[i] = sin(h); (x, y, z), w = e, cos(h); X, Y, Z, W = q; q = (w*X+x*W+y*Z-z*Y, w*Y-x*Z+y*W+z*X, w*Z+x*Y-y*X+z*W, w*W-x*X-y*Y-z*Z)
    return [q[1], q[2], q[0], q[3]]
def apply(f, fps=30):
    d = open(f, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20+n]); buf = bytearray(d[28+n:]); N = {q['name']: q for q in j['nodes']}
    for k in ('Rig', *EMPTY):
        if k not in N: N[k] = {'name': k}
    names = [*J, *EMPTY]; assert not set(N)-set(names), set(N)-set(names)
    par = {**J, **EMPTY}; out = [{**N.get(k, {}), 'name': k} for k in names]
    for k, q in zip(names, out):
        p, w = par[k]; o = par[p][1] if p else (0, 0, 0); q.pop('rotation', None); q['translation'] = G([a-b for a, b in zip(w, o)]); ch = [names.index(c) for c in names if par[c][0] == k]; q.pop('children', None)
        if ch: q['children'] = ch
    j['nodes'] = out; j['scenes'] = [{'nodes': [0]}]; j['scene'] = 0; j['animations'] = []
    def acc(rows, typ):
        while len(buf) % 4: buf.append(0)
        o = len(buf); w = len(rows[0]); buf.extend(b''.join(struct.pack(f'<{w}f', *r) for r in rows)); j['bufferViews'].append({'buffer': 0, 'byteOffset': o, 'byteLength': len(buf)-o}); a = {'bufferView': len(j['bufferViews'])-1, 'componentType': 5126, 'count': len(rows), 'type': typ}
        if typ == 'SCALAR': a['min'], a['max'] = [min(rows)[0]], [max(rows)[0]]
        j['accessors'].append(a); return len(j['accessors'])-1
    for c, T in CLIPS.items():
        m = round(T*fps); ts = [T*i/m for i in range(m+1)]; F = [clip(c, t) for t in ts]; ti = acc([[t] for t in ts], 'SCALAR'); a = {'name': c, 'channels': [], 'samplers': []}
        for k in F[0]:
            b = k.rstrip('@')
            if k.endswith('@'): base = names and out[names.index(b)]['translation']; rows = [[u+v for u, v in zip(base, G(p[k]))] for p in F]; path, typ = 'translation', 'VEC3'
            else:
                rows = [quat(p[k]) for p in F]; path, typ = 'rotation', 'VEC4'
                for u, v in zip(rows, rows[1:]):
                    if sum(x*y for x, y in zip(u, v)) < 0: v[:] = [-x for x in v]
            a['samplers'].append({'input': ti, 'output': acc(rows, typ), 'interpolation': 'LINEAR'}); a['channels'].append({'sampler': len(a['samplers'])-1, 'target': {'node': names.index(b), 'path': path}})
        j['animations'].append(a)
    while len(buf) % 4: buf.append(0)
    j['buffers'][0]['byteLength'] = len(buf); s = json.dumps(j, separators=(',', ':')).encode(); s += b' '*(-len(s) % 4); open(f, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28+len(s)+len(buf))+struct.pack('<I4s', len(s), b'JSON')+s+struct.pack('<I4s', len(buf), b'BIN\0')+buf)
    print('squelette', f, len(names), 'noeuds', [(a['name'], CLIPS[a['name']]) for a in j['animations']])
if __name__ == '__main__': apply(sys.argv[1])
