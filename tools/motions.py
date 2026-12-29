"""Mouvements du jeu : python -E -P tools/motions.py mesure | ecrire
Lit tools/work/animations/source/*.glb (fichier unique téléchargé avec le squelette du 2e soldat) et le transpose sur le
squelette commun du jeu : même direction de chaque os dans l'espace, longueurs d'os du jeu.
ecrire -> Assets/_Game/Art/Animations/motions.glb (squelette + clips, sans maillage) et motions.json (vitesse, étendue au sol)."""
import json, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, 'tools'))
import glb, numpy as np
P = lambda *a: os.path.join(ROOT, *a)
SRC, CAL = P('tools/work/animations/source/mouvements-46.glb'), P('tools/work/animations/source/chute2-soldat1.glb')
GAME = P('Assets/_Game/Art/Animations/')

def mul(a, b):
    x1, y1, z1, w1 = np.moveaxis(a, -1, 0); x2, y2, z2, w2 = np.moveaxis(b, -1, 0)
    return np.stack([w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2], -1)
def inv(q): return q*np.array([-1, -1, -1, 1.])
def rot(q, v):
    u = q[..., :3]; t = 2*np.cross(u, v); return v+q[..., 3:]*t+np.cross(u, t)
def ang(a, b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)), 0, 1)))
def norm(q): return q/np.linalg.norm(q, axis=-1, keepdims=True)
def mean(q):
    w, v = np.linalg.eigh(np.einsum('ni,nj->ij', q, q)); return v[:, -1]

class Rig:
    def __init__(s, path):
        s.j, s.b = glb.read(path); s.n = s.j['nodes']; s.name = [x.get('name') for x in s.n]; s.par = {}
        for i, x in enumerate(s.n):
            for c in x.get('children', []): s.par[s.name[c]] = s.name[i]
        s.order = []
        def walk(b):
            s.order.append(b)
            for c in s.n[s.name.index(b)].get('children', []): walk(s.name[c])
        walk('Hips')
    def clip(s, name=None):
        a = s.j['animations'][0] if name is None else next(a for a in s.j['animations'] if a['name'] == name)
        raw = {}
        for c in a['channels']:
            sm = a['samplers'][c['sampler']]
            raw[s.name[c['target']['node']], c['target']['path']] = (glb.acc(s.j, s.b, sm['input'])[:, 0].astype('f8'), glb.acc(s.j, s.b, sm['output']).astype('f8'))
        end = max(k[-1] for k, _ in raw.values()); n = int(round(end*30))+1; t = np.linspace(0, end, n); out = {}
        for key, (k, v) in raw.items(): # chaque canal a ses propres instants : tout est ramené à 30 images/s
            if len(k) == 1: out[key] = np.repeat(v, n, 0); continue
            i = np.clip(np.searchsorted(k, t, 'right')-1, 0, len(k)-2); f = np.clip((t-k[i])/(k[i+1]-k[i]), 0, 1)[:, None]; u, w = v[i], v[i+1]
            if key[1] == 'rotation': w = np.where((u*w).sum(1, keepdims=True) < 0, -w, w)
            r = u+(w-u)*f; out[key] = norm(r) if key[1] == 'rotation' else r
        return t, out
    def world(s, c):
        """rotations et positions des os, repère du rig (centimètres)"""
        R, T = {}, {}
        for b in s.order:
            q, p = norm(c[b, 'rotation']), c[b, 'translation']; u = s.par[b]
            if u in R: R[b] = mul(R[u], q); T[b] = T[u]+rot(R[u], p)
            else: R[b], T[b] = q, p
        return R, T

def calibrate(src, ref):
    """décalage fixe de chaque os entre les deux squelettes, sur le même mouvement des deux côtés"""
    _, a = src.clip('Fall2'); _, b = ref.clip(); A, TA = src.world(a); B, TB = ref.world(b)
    off = {k: mean(mul(inv(A[k]), B[k])) for k in src.order}
    return off, {k: b[k, 'translation'].mean(0) for k in src.order if k != 'Hips'}

def leg(rest): return np.linalg.norm(rest['LeftLeg'])+np.linalg.norm(rest['LeftFoot'])

def transpose(src, off, rest, scale, lift, name):
    t, c = src.clip(name); R, T = src.world(c); W = {k: mul(R[k], np.broadcast_to(off[k], R[k].shape)) for k in src.order}; out = {}
    for k in src.order:
        u = src.par[k]; q = norm(mul(inv(W[u]), W[k])) if u in W else W[k]
        for i in range(1, len(q)):
            if (q[i]*q[i-1]).sum() < 0: q[i] = -q[i]
        out[k, 'rotation'] = q
        out[k, 'translation'] = np.broadcast_to(rest[k], (len(q), 3)).copy() if k != 'Hips' else c[k, 'translation']*scale+lift
    return t, out

def setup():
    src, ref = Rig(SRC), Rig(CAL); off, rest = calibrate(src, ref)
    _, a = src.clip('Fall2'); _, b = ref.clip(); x, y = a['Hips', 'translation'], b['Hips', 'translation']
    xc, yc = x-x.mean(0), y-y.mean(0); s = (xc*yc).sum()/(xc*xc).sum(); return src, ref, off, rest, s, y.mean(0)-s*x.mean(0)

if __name__ == '__main__' and sys.argv[1] == 'mesure':
    src, ref, off, rest, s, lift = setup(); print('échelle bassin', s, lift)
    for name, file in (('Fall2', CAL), ('Running', GAME+'anim-run.glb'), ('Walking', GAME+'anim-walk.glb')):
        r = Rig(file); t, c = transpose(src, off, rest, s, lift, name); tr, d = r.clip(); print(name, len(t), len(tr), r.j['animations'][0]['name'])
        n = min(len(t), len(tr)); A, TA = src.world(c); B, TB = r.world(d)
        print('  rot max°', {k: round(float(ang(A[k][:n], B[k][:n]).max()), 1) for k in ('Hips', 'Spine02', 'Head', 'LeftForeArm', 'RightHand', 'LeftLeg', 'RightFoot')},
              ' pos max cm', {k: round(float(np.linalg.norm(TA[k][:n]-TB[k][:n], axis=1).max()), 1) for k in ('Hips', 'Head', 'RightHand', 'LeftFoot')}, 'bassin', d['Hips','translation'][0].round(1), c['Hips','translation'][0].round(1))

# clé du jeu : (nom d'origine, début, fin, options)  boucle = jointure lissée, place = bassin au-dessus des pieds du personnage,
# derive = déplacement retiré (le code avance), buste = geste du haut du corps, sol = mort qui garde son déplacement (court : réduit de moitié),
# vol = projection, retourne = demi-tour (il visait derrière lui), redresse = finit face à l'avant
MOTIONS = {
 'death_blown': ('Shot_and_Blown_Back', .55, 2.1, 'sol court'), 'death_back': ('Shot_and_Fall_Backward', .95, 3.1, 'sol'),
 'death_front': ('Shot_and_Fall_Forward', .3, 2.17, 'sol'), 'death_belly': ('Fall_Dead_from_Abdominal_Injury', .1, 3.2, 'sol'),
 'death_drop': ('dying_backwards', .35, 1.9, 'sol'), 'death_slow': ('Shot_and_Slow_Fall_Backward', 1.3, 4.0, 'sol'),
 'death_shock': ('Electrocuted_Fall', 2.0, 5.4, 'sol'), 'death_blast': ('Knock_Down', .2, 1.95, 'vol'),
 'hit_chest': ('Hit_Reaction_1', 0, 1.0, 'buste'), 'hit_waist': ('Hit_Reaction_to_Waist', .13, 1.5, 'buste'), 'hit_face': ('Face_Punch_Reaction', .4, 2.6, 'buste'),
 'shock': ('Electrocution_Reaction', 0, 4.27, 'place boucle'), 'dazed': ('Head_Hold_in_Pain', 0, 3.7, 'place boucle'),
 'rise_front': ('Stand_Up4', 0, 1.67, 'centre redresse'), 'rise_back': ('Arise', 0, 1.83, 'centre'),
 'reload': ('Standing_Reload', 0, 3.3, 'buste'), 'back_fire': ('Walk_Backward_While_Shooting_inplace', 0, 1.27, 'place boucle pas'),
 'strafe_left': ('Cautious_Crouch_Walk_Left_inplace', 0, 1.17, 'place boucle pas'), 'strafe_right': ('Cautious_Crouch_Walk_Right_inplace', 0, 1.27, 'place boucle pas'),
 'airborne': ('Fall2', 0, .67, 'place boucle'),
 'rifle_run': ('Rifle_Charge_inplace', 0, .5, 'place boucle pas'), 'rifle_walk': ('Walk_Fight_Forward', 0, 1.7, 'place boucle pas'),
 'lean_run': ('Lean_Forward_Sprint_inplace', 0, .57, 'place boucle pas'), 'fast_run': ('RunFast', 0, .47, 'place boucle pas'),
 'mad_run': ('run_fast_2_inplace', 0, .53, 'place boucle pas'), 'heavy_walk': ('Slow_Orc_Walk', 0, 5.5, 'place boucle pas'),
 'sneak': ('Sneaky_Walk_inplace', 0, 2.83, 'place boucle pas'), 'strut': ('Proud_Strut', 0, 4.5, 'place boucle pas'),
 'kneel_aim': ('Side_Shot', .9, 1.9, 'centre retourne'), 'kick': ('Spartan_Kick', .35, 1.25, 'place'), 'hook': ('Left_Hook_from_Guard', .1, .85, 'place'),
 'uppercut': ('Right_Uppercut_from_Guard', .35, 1.0, 'place'), 'hammer': ('Heavy_Hammer_Swing', .85, 1.83, 'place'),
 'guard': ('Combat_Stance', 0, 1.67, 'place boucle'), 'parry': ('Sword_Parry_Backward_2', 0, .53, 'buste'),
 'pitch': ('baseball_pitching', 1.1, 2.4, 'buste'), 'heal': ('mage_soell_cast', .2, 1.7, 'buste'), 'order': ('Personalized_Gesture', .1, 1.3, 'buste'),
 'roar': ('Zombie_Scream', .2, 2.6, 'buste'),
 'pose_guard': ('Relax_arms_then_strike_battle_pose', 0, 4, 'place'), 'pose_robot': ('Show_Both_Arm_Muscles', 0, 1.87, 'place'), 'pose_blue': ('Victory_Fist_Pump', 0, 1.5, 'place'),
 'roll': ('Roll_Dodge_3', 0, 1.63, 'derive'), 'slam': ('Charged_Ground_Slam', .2, 2.8, 'place'), 'slide': ('slide_light', .1, 1.3, 'derive'),
 'prone_reload': ('Prone_Reload', 0, 6.4, 'centre'),
}

def write(out):
    src, ref, off, rest, s, lift = setup(); w = glb.Writer()
    nodes = [{k: v for k, v in n.items() if k not in ('mesh', 'skin')} for n in ref.n]
    _, walk = Rig(GAME+'anim-walk.glb').clip(); front = mean(norm(walk['Hips', 'rotation'])); anims, rows = [], []
    for key, (name, t0, t1, opt) in MOTIONS.items():
        t, c = transpose(src, off, rest, s, lift, name); opt = opt.split()
        m = (t >= t0-1e-6) & (t <= t1+.02); t = t[m]-t[m][0]; c = {k: v[m].copy() for k, v in c.items()}; h = c['Hips', 'translation']; n = len(t)
        if 'retourne' in opt: c['Hips', 'rotation'] = mul(np.broadcast_to(np.array([0, 1., 0, 0]), (n, 4)), c['Hips', 'rotation']); h[:, [0, 2]] *= -1
        if 'redresse' in opt:
            R, _ = src.world(c); v = rot(R['Spine02'][-1], np.array([0, 0, 1.])); a = -np.arctan2(v[0], v[2])*np.clip(t/t[-1]*1.25, 0, 1)/2
            c['Hips', 'rotation'] = mul(np.stack([0*a, np.sin(a), 0*a, np.cos(a)], -1), c['Hips', 'rotation'])
        if 'court' in opt: h[:, [0, 2]] = h[0, [0, 2]]+(h[:, [0, 2]]-h[0, [0, 2]])*.5
        if 'sol' in opt: h[:, [0, 2]] -= h[0, [0, 2]]
        elif 'centre' in opt or 'vol' in opt: h[:, [0, 2]] = 0
        elif 'derive' in opt: h[:, [0, 2]] -= h[0, [0, 2]]+(h[-1, [0, 2]]-h[0, [0, 2]])*np.linspace(0, 1, n)[:, None]
        elif 'boucle' in opt: h[:, [0, 2]] -= h[:, [0, 2]].mean(0)
        else: h[:, [0, 2]] -= h[0, [0, 2]]
        if 'vol' in opt: # la hauteur du vol vient du jeu : pieds au sol au départ, corps posé à 0,63 s (EnemyMotions.FlightLanding)
            _, T = src.world(c); low = min(T[b][0, 1] for b in src.order)
            h[:, 1] = np.minimum(h[:, 1], np.interp(t, [0, .63], [h[0, 1]-low+2, h[-1, 1]]))
        if 'buste' in opt: # joué au-dessus d'une autre démarche : la rotation du bassin passe dans le buste
            c['Spine', 'rotation'] = norm(mul(mul(np.broadcast_to(inv(front), (n, 4)), c['Hips', 'rotation']), c['Spine', 'rotation']))
        if 'boucle' in opt:
            k = min(4, n//4); f = np.linspace(0, 1, k+1)[1:, None]
            for b, v in c.items():
                e = np.where((v[0]*v[-k:]).sum(1, keepdims=True) < 0, -v[0], v[0]) if b[1] == 'rotation' else v[0]
                v[-k:] = v[-k:]*(1-f)+e*f
                if b[1] == 'rotation': v[-k:] = norm(v[-k:])
        R, T = src.world(c); row = {'key': key, 'speed': 0., 'x': 0., 'z': 0., 'loop': 'boucle' in opt}
        if 'pas' in opt: # vitesse du pied d'appui (le plus bas)
            foot = np.stack([T['LeftToeBase'], T['RightToeBase']]); low = foot[:, :, 1].argmin(0)[:-1]; v = np.diff(foot, axis=1)*30/100
            row['speed'] = round(float(np.median(np.hypot(v[low, np.arange(n-1), 0], v[low, np.arange(n-1), 2]))), 2)
        if 'sol' in opt:
            p = np.concatenate([T[b][:, [0, 2]] for b in ('Head', 'Hips', 'LeftFoot', 'RightFoot')])/100; f = p[np.hypot(*p.T).argmax()]; row['x'], row['z'] = round(-float(f[0]), 2), round(float(f[1]), 2)
        if key in ('kneel_aim', 'prone_reload', 'roll', 'slide'): print('  tête min', T['Head'][:, 1].min().round(), 'fin', T['Head'][-1].round(), '(debout 146)')
        ti = w.add(t.astype('f4'), 'SCALAR', minmax=True); t2 = w.add(t[[0, -1]].astype('f4'), 'SCALAR', minmax=True); ch, sm = [], []
        for (b, path), v in c.items():
            if path == 'scale': continue
            still = np.abs(v-v[0]).max() < (1e-5 if path == 'rotation' else 1e-3)
            sm.append({'input': t2 if still else ti, 'output': w.add((v[[0, -1]] if still else v).astype('f4'), 'VEC4' if path == 'rotation' else 'VEC3'), 'interpolation': 'LINEAR'})
            ch.append({'sampler': len(sm)-1, 'target': {'node': ref.name.index(b), 'path': path}})
        anims.append({'name': key, 'channels': ch, 'samplers': sm}); rows.append(row)
        print(f"{key:13s} {t[-1]:.2f}s vitesse {row['speed']} étendue ({row['x']}, {row['z']}) plus bas {min(T[b][:, 1].min() for b in src.order):.0f} cm")
    w.j.update(nodes=nodes, scenes=ref.j['scenes'], scene=ref.j.get('scene', 0), animations=anims); w.save(out+'motions.glb')
    json.dump({'rows': rows}, open(out+'motions.json', 'w'), indent=0)

if __name__ == '__main__' and sys.argv[1] == 'ecrire': write(sys.argv[2] if len(sys.argv) > 2 else GAME)
