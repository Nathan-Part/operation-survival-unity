"""python tools/vehicle_proto.py : versions grossières R-79 et HX-47 (dimensions, noms et pivots du contrat), sans Blender.
Cotes : x avant, y gauche, z haut, en mètres ; GLB : avant +Z, haut +Y. Tous les objets ont une rotation nulle."""
import json, math, os, struct
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'work', 'vehicules', 'proto')
G = lambda p: (p[1], p[2], p[0])
def box(x0, x1, y0, y1, z0, z1, tx=0., ty=0.):
    """Pavé ; tx, ty : resserrement du dessus."""
    a = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)]; b = [(x0+tx, y0+ty, z1), (x1-tx, y0+ty, z1), (x1-tx, y1-ty, z1), (x0+tx, y1-ty, z1)]
    return hull(a, b)
def hull(a, b):
    """Deux contours reliés (a puis b), triangles tournés vers l'extérieur."""
    n = len(a); F = [a[::-1], b]+[[a[i], a[(i+1) % n], b[(i+1) % n], b[i]] for i in range(n)]; c = [sum(p[k] for p in a+b)/(2*n) for k in range(3)]; T = []
    for f in F:
        for i in range(1, len(f)-1):
            t = [f[0], f[i], f[i+1]]; u, v = [[t[k][j]-t[0][j] for j in range(3)] for k in (1, 2)]; m = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])
            T.append(t if sum(m[j]*(t[0][j]-c[j]) for j in range(3)) >= 0 else [t[0], t[2], t[1]])
    return T
def cyl(axis, c, r, h, n=20):
    def ring(s):
        q = []
        for i in range(n):
            t = 2*math.pi*i/n; p = {'x': (s*h/2, r*math.cos(t), r*math.sin(t)), 'y': (r*math.cos(t), s*h/2, r*math.sin(t)), 'z': (r*math.cos(t), r*math.sin(t), s*h/2)}[axis]; q.append(tuple(p[k]+c[k] for k in range(3)))
        return q
    return hull(ring(-1), ring(1))
def write(name, objs, empties):
    """objs : {nom: (pivot, [(matière, triangles)…])}, triangles relatifs au pivot."""
    M = {'noir': (.03, .03, .035), 'metal': (.35, .36, .38), 'orange': (1., .3, .04), 'verre': (.05, .07, .09)}; mats = list(M); buf = bytearray(); acc, bv, meshes, nodes = [], [], [], []
    for n, (pv, parts) in objs.items():
        prim = []
        for m, T in parts:
            P, N = [], []
            for t in T:
                q = [G(p) for p in t]; u, v = [[q[k][j]-q[0][j] for j in range(3)] for k in (1, 2)]; w = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]); l = math.sqrt(sum(k*k for k in w)) or 1; P += q; N += [tuple(k/l for k in w)]*3
            ids = []
            for D in (P, N):
                bv.append({'buffer': 0, 'byteOffset': len(buf), 'byteLength': 12*len(D), 'target': 34962}); buf += b''.join(struct.pack('<3f', *p) for p in D); ids.append(len(acc))
                acc.append({'bufferView': len(bv)-1, 'componentType': 5126, 'count': len(D), 'type': 'VEC3', 'min': [min(p[k] for p in D) for k in range(3)], 'max': [max(p[k] for p in D) for k in range(3)]})
            prim.append({'attributes': {'POSITION': ids[0], 'NORMAL': ids[1]}, 'material': mats.index(m)})
        meshes.append({'name': n, 'primitives': prim}); nodes.append({'name': n, 'mesh': len(meshes)-1, 'translation': list(G(pv))})
    nodes += [{'name': n, 'translation': list(G(p))} for n, p in empties.items()]
    j = {'asset': {'version': '2.0'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes, 'meshes': meshes, 'accessors': acc, 'bufferViews': bv, 'buffers': [{'byteLength': len(buf)}],
         'materials': [{'name': 'Signal' if k == 'orange' else k, 'pbrMetallicRoughness': {'baseColorFactor': [*c, 1], 'metallicFactor': .2, 'roughnessFactor': .5}, **({'emissiveFactor': list(c)} if k == 'orange' else {})} for k, c in M.items()]}
    s = json.dumps(j).encode(); s += b' '*(-len(s) % 4); f = os.path.join(OUT, name+'.glb')
    with open(f, 'wb') as h: h.write(struct.pack('<4sII', b'glTF', 2, 28+len(s)+len(buf))+struct.pack('<I4s', len(s), b'JSON')+s+struct.pack('<I4s', len(buf), b'BIN\0')+buf)
    print(name, sum(len(T) for _, p in objs.values() for _, T in p), 'tris', os.path.getsize(f)//1024, 'Ko')
O = (0, 0, 0)
def r79():
    WX, WY, R, W = 1.68, 1.02, .57, .46
    body = [('noir', box(-2.6, 2.7, -.62, .62, .45, 1.10)), ('noir', box(-.95, .95, -1.0, 1.0, .5, 1.10)), ('noir', box(-2.45, 2.45, -1.0, 1.0, 1.15, 1.40, .1, .08)), ('verre', box(-2.2, 1.08, -.94, .94, 1.40, 1.95, .6, .28)), ('metal', box(-1.4, -.45, -.4, .4, 1.95, 2.16, .1, .1)),
            ('orange', box(2.44, 2.47, -.9, .9, 1.16, 1.21)), ('orange', box(-2.47, -2.44, -.9, .9, 1.25, 1.30))]
    objs = {'Body': (O, body)}
    for n, x, y in (('Wheel_FL', WX, WY), ('Wheel_FR', WX, -WY), ('Wheel_RL', -WX, WY), ('Wheel_RR', -WX, -WY)): s = 1 if y > 0 else -1; objs[n] = ((x, y, R), [('noir', cyl('y', O, R, W)), ('metal', cyl('y', (0, s*.02, 0), .36, W, 5))])
    objs['SteeringWheel'] = ((.56, .42, 1.235), [('noir', cyl('x', O, .175, .03, 16))])
    write('r-79', objs, {'Seat_Driver': (.05, .42, .90), 'Cam_FirstPerson': (0, .42, 1.62), 'Exit_L': (.15, 1.85, .05), 'Exit_R': (.15, -1.85, .05), 'FX_Smoke': (1.75, 0, 1.30), 'Light_HeadL': (2.58, .62, 1.05), 'Light_HeadR': (2.58, -.62, 1.05)})
    write('r-79-collision', {f'Collision_{i}': (O, [('metal', b)]) for i, b in enumerate((box(-2.6, 2.7, -1., 1., .45, 1.10), box(-2.45, 2.45, -1., 1., 1.10, 1.40, .1, .08), box(-2.2, 1.08, -.94, .94, 1.40, 1.95, .6, .26), box(-1.4, -.45, -.42, .42, 1.95, 2.16, .1, .08)))}, {})
def hx47():
    ROT, TAIL, GUN = (0, 0, 3.78), (-7.05, 0, 2.55), (4.0, 0, .76)
    body = [('noir', box(-2.6, 3.3, -.95, .95, .85, 2.0, .15, -.05)), ('noir', box(-2.8, 1.2, -.9, .9, 2.0, 3.2, .5, .25)), ('verre', box(.9, 4.2, -.8, .8, 1.75, 2.75, .9, .3)), ('noir', hull([(3.3, y, z) for y, z in ((-.9, .9), (.9, .9), (.8, 1.9), (-.8, 1.9))], [(5.2, y, z) for y, z in ((-.25, 1.2), (.25, 1.2), (.2, 1.6), (-.2, 1.6))])),
            ('noir', hull([(-2.4, y, z) for y, z in ((-.6, 1.6), (.6, 1.6), (.5, 2.9), (-.5, 2.9))], [(-6.3, y, z) for y, z in ((-.18, 2.3), (.18, 2.3), (.16, 2.85), (-.16, 2.85))])), ('metal', cyl('z', (0, 0, 3.4), .22, .6)), ('noir', box(-7.9, -6.9, -.07, .07, 3.4, 4.5, .15, .02)), ('noir', box(-5.6, -4.9, -1.5, 1.5, 2.5, 2.57)),
            ('metal', box(-7.8, -6.3, -.12, .12, 1.92, 2.05)), ('metal', box(-7.8, -6.3, -.12, .12, 3.45, 3.58)), ('metal', cyl('x', (3.55, 0, 1.0), .2, .5)), ('noir', box(-.6, .6, -2.1, 2.1, 1.55, 1.68))]
    for s in (1, -1):
        body += [('metal', cyl('x', (.55, s*1.95, 1.45), .32, 1.9, 6)), ('orange', cyl('x', (1.5, s*1.95, 1.45), .27, .04, 6)), ('noir', box(-1.9, 2.3, s*1.25-.07, s*1.25+.07, 0, .12))]
        body += [('metal', hull([(x-.06, s*1.25-.05, .1), (x+.06, s*1.25-.05, .1), (x+.06, s*1.25+.05, .1), (x-.06, s*1.25+.05, .1)], [(x-.09, s*.8-.06, .95), (x+.09, s*.8-.06, .95), (x+.09, s*.8+.06, .95), (x-.09, s*.8+.06, .95)])) for x in (-1.2, 1.4)]
    blades = [('metal', cyl('z', O, .3, .25))]+[('noir', box(.2, 6., -.19, .19, -.03, .03)), ('noir', box(-6., -.2, -.19, .19, -.03, .03)), ('noir', box(-.19, .19, .2, 6., -.03, .03)), ('noir', box(-.19, .19, -6., -.2, -.03, .03))]
    tail = [('metal', cyl('y', O, .14, .18, 12))]+[('noir', b) for b in (box(-.62, .62, -.02, .02, -.07, .07), box(-.07, .07, -.02, .02, -.62, .62))]
    gun = [('metal', cyl('x', (.64, .055*math.cos(a), .055*math.sin(a)), .02, 1.28, 8)) for a in [i*math.pi/3 for i in range(6)]]+[('noir', cyl('x', (x, 0, 0), .09, .05, 12)) for x in (-.2, .3, .7)]
    write('hx-47', {'Body': (O, body), 'Rotor_Main': (ROT, blades), 'Rotor_Tail': (TAIL, tail), 'Gun_Barrel': (GUN, gun)},
          {'Seat_Pilot': (2.30, 0, 1.47), 'Cam_FirstPerson': (2.42, 0, 2.20), 'Exit_L': (1.6, 2.9, .05), 'Exit_R': (1.6, -2.9, .05), 'FX_Smoke': (-1.2, 0, 3.15), 'Muzzle_Gun': (5.29, 0, .76), 'Muzzle_RocketL': (1.56, 1.95, 1.38), 'Muzzle_RocketR': (1.56, -1.95, 1.38)})
    write('hx-47-collision', {f'Collision_{i}': (O, [('metal', b)]) for i, b in enumerate((box(-2.8, 4.2, -.98, .98, .85, 2.0), box(-2.8, 3.4, -.9, .9, 2.0, 3.4, .5, .25), box(3.3, 5.2, -.6, .6, .75, 2.0, .2, .1), box(-7.9, -2.4, -.35, .35, 1.9, 3.0), box(-7.9, -6.3, -.12, .12, 3.0, 4.5), box(-.6, 1.5, -2.3, 2.3, 1.12, 1.78), box(-1.9, 2.3, -1.35, 1.35, 0, .85)))}, {})
def exosuit():
    import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import exosuit_rig as rig
    P = lambda n: rig.J[n][1]
    def seg(m, a, b, w, d):          # membre du pivot a vers b, relatif à a
        e = [q-p for p, q in zip(a, b)]; return m, hull([(-d, -w, .02), (d, -w, .02), (d, w, .02), (-d, w, .02)], [(e[0]-d*.8, e[1]-w*.8, e[2]), (e[0]+d*.8, e[1]-w*.8, e[2]), (e[0]+d*.8, e[1]+w*.8, e[2]), (e[0]-d*.8, e[1]+w*.8, e[2])])
    o = {'Hips': (P('Hips'), [('noir', box(-.16, .18, -.18, .18, -.20, .14))]), 'Torso': (P('Torso'), [('noir', box(-.15, .15, -.15, .15, 0, .22)), ('metal', box(-.45, .42, -.42, .42, .20, .72, -.04, -.03)), ('verre', box(-.02, .50, -.27, .27, .72, 1.16, .16, .08)), ('noir', box(-.48, .05, -.32, .32, .72, 1.28, .08, .06)), ('orange', box(.45, .47, .12, .36, .56, .62)), ('orange', box(.45, .47, -.36, -.12, .56, .62))])}
    for s, k in (('L', 1), ('R', -1)):
        o[f'Shoulder_{s}'] = (P(f'Shoulder_{s}'), [('metal', box(-.28, .28, *sorted((-.10*k, .26*k)), -.24, .28, .05, .03)), seg('noir', P(f'Shoulder_{s}'), P(f'Elbow_{s}'), .09, .09)])
        o[f'Thigh_{s}'] = (P(f'Thigh_{s}'), [seg('metal', P(f'Thigh_{s}'), P(f'Shin_{s}'), .13, .15)]); o[f'Shin_{s}'] = (P(f'Shin_{s}'), [seg('metal', P(f'Shin_{s}'), P(f'Foot_{s}'), .11, .11), ('orange', box(.10, .13, -.06, .06, -.06, 0))]); o[f'Foot_{s}'] = (P(f'Foot_{s}'), [('noir', box(-.22, .34, -.15, .15, -.24, .02, .10, .03))])
    o['Elbow_R'] = (P('Elbow_R'), [seg('metal', P('Elbow_R'), P('Hand_R'), .12, .13)]); o['Hand_R'] = (P('Hand_R'), [('noir', box(-.08, .08, -.05, .05, -.14, .02))]); o['Fingers_R'] = (P('Fingers_R'), [('noir', box(-.08, .08, -.03, .03, -.17, 0))]); o['Thumb_R'] = (P('Thumb_R'), [('noir', box(-.02, .04, -.03, .03, -.13, 0))])
    o['Elbow_L'] = (P('Elbow_L'), [('metal', box(-.14, .24, -.13, .13, -.13, .13))]); o['Cannon'] = (P('Cannon'), [('noir', box(-.05, .95, -.11, .11, -.13, .13)), ('orange', box(.10, .80, -.115, .115, .05, .08)), ('noir', cyl('x', (1.32, 0, 0), .075, .75, 10))])
    write('exosuit-mk2', o, {}); rig.apply(os.path.join(OUT, 'exosuit-mk2.glb'))
    write('exosuit-mk2-collision', {f'Collision_{i}': (O, [('metal', b)]) for i, b in enumerate((box(-.42, .48, -.74, .74, 0, 1.40), box(-.55, .80, -.50, .50, 1.40, 2.80, .10, .10), box(-.32, .40, .56, 1.08, 1.60, 2.68), box(-.32, .40, -1.08, -.56, 1.05, 2.68)))}, {})
r79(); hx47(); exosuit()
