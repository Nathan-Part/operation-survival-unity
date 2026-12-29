"""Armes très détaillées (gravures, câbles, usure poussée), chargé par blender_weapon.py : raptor-x5-hd, aeterna-c1, ember-6."""
def groove(o, w, *paths, t=.13, d=.09):
    """Lignes de panneau gravées sur les deux flancs, après le chanfrein de la pièce."""
    bm = bmesh.new()
    for pts in paths:
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            l = math.hypot(x1-x0, z1-z0); u = ((x1-x0)/l*t/2, (z1-z0)/l*t/2); n = (-u[1], u[0])
            q = [(x0-u[0]+n[0], z0-u[1]+n[1]), (x1+u[0]+n[0], z1+u[1]+n[1]), (x1+u[0]-n[0], z1+u[1]-n[1]), (x0-u[0]-n[0], z0-u[1]-n[1])]
            for s in (-1, 1):
                A, B = [[bm.verts.new((x, s*(w/2+k), z)) for x, z in q] for k in (-d, .5)]; bm.faces.new(A); bm.faces.new(B)
                for i in range(4): bm.faces.new((A[i], B[i], B[(i+1) % 4], A[(i+1) % 4]))
    c = add(bm, 'dark'); PARTS.pop(); CUTTERS.append(c)
    m = o.modifiers.new('g', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.solver = 'EXACT'; m.use_self = True; m.object = c
def frame_(x0, z0, x1, z1, c=.5): return [(x0+c, z0), (x1-c, z0), (x1, z0+c), (x1, z1-c), (x1-c, z1), (x0+c, z1), (x0, z1-c), (x0, z0+c), (x0+c, z0)]
def spline(P, n=6):
    """Courbe lissée passant par tous les points."""
    P = [Vector(p) for p in P]; Q = [P[0]*2-P[1]]+P+[P[-1]*2-P[-2]]; r = []
    for a, b, c, d in zip(Q, Q[1:], Q[2:], Q[3:]):
        for i in range(n): t = i/n; r.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return r+[P[-1]]
def tube(mat, P, r, k=10, n=6, taper=None, smooth=True, flat=1.):
    pts = spline(P, n) if smooth else [Vector(p) for p in P]; bm = bmesh.new(); rows = []; up = None
    for i, p in enumerate(pts):
        d = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized()
        if up is None: up = d.orthogonal().normalized()
        up = (up-d*up.dot(d)).normalized(); sd = d.cross(up); q = r*(taper(i/(len(pts)-1)) if taper else 1)
        rows.append([bm.verts.new(p+up*q*math.cos(2*math.pi*j/k)+sd*q*math.sin(2*math.pi*j/k)) for j in range(k)])
    for a, b in zip(rows, rows[1:]):
        for j in range(k): bm.faces.new((a[j], a[(j+1) % k], b[(j+1) % k], b[j]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); return add(bm, mat, smooth=60)
def turn(mat, prof, z, y=0., n=48, bevel=0.):
    """Solide de révolution autour du canon : profil fermé (x, rayon)."""
    bm = bmesh.new(); R = [[bm.verts.new((x, y+r*math.cos(2*math.pi*i/n), z+r*math.sin(2*math.pi*i/n))) for i in range(n)] for x, r in prof]
    for a, b in zip(R, R[1:]+R[:1]):
        for i in range(n): bm.faces.new((a[i], b[i], b[(i+1) % n], a[(i+1) % n]))
    return add(bm, mat, bevel, 2 if bevel else 1)
def pipe(mat, x0, x1, z, r, ri, y=0., n=40, bevel=.08): return turn(mat, [(x0, ri), (x0, r), (x1, r), (x1, ri)], z, y, n, bevel)
def ball(mat, x, y, z, r, u=40, v=24):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=r)
    for q in bm.verts: q.co += Vector((x, y, z))
    return add(bm, mat, smooth=60)
def petal(mat, secs, zc, n=16, bevel=.12):
    """Coque cintrée autour du canon ; sections (x, rayon, demi-ouverture en degrés, épaisseur), centrée sur l'angle a."""
    def f(a):
        S_ = []
        for x, r, h, t in secs:
            A = [math.radians(a-h+2*h*i/n) for i in range(n+1)]; S_.append((x, [(r*math.cos(q), zc+r*math.sin(q)) for q in A]+[((r-t)*math.cos(q), zc+(r-t)*math.sin(q)) for q in A[::-1]]))
        return loft(mat, S_, bevel, 2)
    return f
def on(R, zc, s, x, a, d=0.): return (x, s*(R+d)*math.cos(a/R), zc+(R+d)*math.sin(a/R))     # (x, arc) posé sur un tube de rayon R, flanc s
def scroll(mat, R, zc, stem, curls, r=.13):
    """Volutes en relief sur un corps rond : une tige, puis des spirales (x, arc, rayon, angle de départ, sens, tours)."""
    for s in (-1, 1):
        ends = lambda t: .35+.65*math.sin(math.pi*min(1, max(0, t)))**.5
        for st in stem: tube(mat, [on(R, zc, s, x, a, .02) for x, a in st], r, 6, 5, ends)
        for x, a, q, a0, w, tr in curls:
            N = int(16*tr); tube(mat, [on(R, zc, s, x+q*(1-.86*i/N)*math.cos(a0+w*2*math.pi*tr*i/N), a+q*(1-.86*i/N)*math.sin(a0+w*2*math.pi*tr*i/N), .02) for i in range(N+1)], r, 6, 1, lambda t: 1-.55*t, False)
            p = on(R, zc, s, x, a, .03); ball(mat, *p, r*1.7, 10, 6)
def wraptext(mat, body, x, z, size, R, zc):
    text(mat, body, x, z, size, 0, False); o = PARTS[-1][0]
    for v in o.data.vertices: v.co.y = math.sqrt(max(.1, R*R-(v.co.z-zc)**2))+v.co.y+math.copysign(.03, v.co.y)
def rivets(P, w, r=.17, mat='steel'):
    for x, z in P: pin(mat, x, z, r, w+.12, 10, .06, 2)
def holo(x, z, mat='poly', label='HOLO'):
    """Viseur holographique ouvert, socle et boutons ; x = arrière du capot, z = dessus du rail."""
    box('steel', x-2.2, x+8.4, z-.1, z+.8, 2.9, .15); loft(mat, [(x-2, octo(3.9, z+.6, z+2.8, .5)), (x+8.2, octo(3.9, z+.6, z+2.8, .5))], .2, 2)
    h = loft(mat, [(x, octo(4.9, z+1.8, z+6.8, .9)), (x+6.4, octo(4.9, z+1.8, z+6.8, .9)), (x+7.2, octo(4.7, z+1.8, z+6.2, .9))], .16, 3); cut(h, box('dark', x-5, x+12, z+2.95, z+6.1, 3.9, 0))
    groove(h, 4.9, frame_(x+.7, z+3.3, x+5.7, z+6.)); cyl(mat, x+6.6, x+10, z+1.6, 1.15, n=28, bevel=.15); cyl('steel', x+9.4, x+10.2, z+1.6, .95, n=28, bevel=.1)
    for q in (x-.4, x+6.8): screw(q, z+1.5, .34, 4.)
    for i in range(2): pin('rubber', x+1.1+i*1.7, z+1.9, .42, 4.15, 20, .08, 2)
    pin('steel', x+3.2, z+.35, .62, 3.7, 6, .08); pin('steel', x+3.2, z+.35, .3, 4.1, 14, .05); text('mark', label, x+5.2, z+4.2, .8, 2.45, False); SIGHT['SightLens'] = (x, z+4.52)
    for i in range(4): box('dark', x+1.2+i*1.1, x+1.7+i*1.1, z+6.74, z+6.84, 2.6, 0)
def rgrip(mat, trim='steel'):
    """Poignée ergonomique : creux des doigts, plaques quadrillées, talon vissé."""
    g = prism(mat, [(2.6, 4.4), (-3., 4.4), (-4., 3.1), (-3.7, 1.8), (-2.9, .4), (-3.5, -2.2), (-4.5, -5.3), (-5.6, -8.2), (-1.3, -9.), (-.6, -6.6), (-.75, -5.6), (.05, -4.3), (-.1, -3.2), (.75, -1.9), (.5, -.9), (1.5, .6), (1.9, 2.4)], 3.2, .95, seg=4)
    sideprism('rubber', [(.1, -1.4), (-2.2, -.6), (-3.3, -3.4), (-4.7, -7.5), (-1.9, -8.1), (-1.1, -5.6), (-.5, -4.2)], 3.2, .13, .1)
    prism('rubber', [(-2.75, .2), (-3.15, .1), (-5.85, -8.), (-5.3, -8.)], 2., .18, seg=2); prism(trim, [(-5.9, -8.15), (-1.1, -9.05), (-1.2, -9.7), (-6.1, -8.8)], 3.35, .22, seg=2); screw(-3.5, 2.9, .4, 3.3); screw(.9, 3.4, .32, 3.3); return g

def raptor_hd():
    raptor(); up, lo, hg, st = (REF[k] for k in ('up', 'lo', 'hg', 'st'))
    # lignes de panneau et rivets
    groove(up, 4.6, [(-3.4, 11.5), (2.1, 11.5), (2.7, 10.9), (2.7, 8.3), (15.4, 8.3), (15.4, 11.5), (19.6, 11.5)], [(16.2, 7.9), (16.2, 11.9)], frame_(16.9, 8.4, 19.6, 10.8)); groove(lo, 4., [(-7.4, 6.72), (14.6, 6.72)], [(5.75, 3.6), (5.75, 6.7)], [(7.6, 5.2), (14.2, 5.2)])
    groove(st, 3.7, [(-14.6, 7.7), (-19.6, 6.), (-25.2, 1.5)], [(-15, 11.4), (-27.4, 11.5), (-27.6, 1.6)]); groove(hg, 5.2, [(22.4, 11.35), (38, 11.35)])
    rivets([(17.4, 8.9), (19.1, 8.9), (17.4, 10.3), (19.1, 10.3)], 4.6); rivets([(8.2, 6.0), (12.4, 6.0), (5., 4.)], 4.); rivets([(-15.6, 8.), (-26.8, 2.4), (-26.8, 10.9)], 3.7)
    # arrêtoir strié, douilles visibles par la fenêtre du chargeur
    for i in range(4): box('dark', 5.75+i*.42, 5.92+i*.42, 5.3, 6.5, .06, 0, 2.42)
    L, C = 17, 5.5
    for i in range(9):
        k = .2+i*.075; a = math.atan(2*C*k/L); u = (math.cos(a), math.sin(a)); q = lambda p, r: (10.6+C*k*k+u[0]*p-u[1]*r, 5-L*k+u[1]*p+u[0]*r)
        sideprism('dark', [q(1.15, -.34), q(2.1, -.34), q(2.1, .34), q(1.15, .34)], 2.7, .03); sideprism('brass', [q(1.22, -.2), q(2.03, -.2), q(2.03, .2), q(1.22, .2)], 2.7, .08, .05)
        if i < 8: sideprism('poly', [q(-2.3, .62), q(.7, .62), q(.7, .86), q(-2.3, .86)], 2.7, .1, .05)
    # boîtier laser sur le rail, câble et contacteur ; réduit pour rester sous la ligne de visée
    k0, k1 = len(PARTS), len(CUTTERS)
    lb = loft('shell', [(28.4, octo(4.3, 13.5, 15.35, .45)), (36.8, octo(4.3, 13.5, 15.35, .45))], .16, 3); groove(lb, 4.3, [(31.2, 13.7), (31.2, 15.2)], [(33.8, 13.7), (33.8, 15.2)]); box('steel', 29.4, 35.8, 13.2, 13.8, 2.8, .1)
    for s in (-1, 1): turn('steel', [(36.6, .35), (36.6, .72), (37.7, .72), (37.7, .5), (37.1, .5), (37.1, .35)], 14.45, s*1.15, 24); cyl('lens', 36.9, 37.15, 14.45, .5, y=s*1.15, n=20)
    for x in (29.6, 32.5): pin('steel', x, 14.4, .55, 4.75, 20, .1, 2); pin('dark', x, 14.4, .12, 4.8, 8, 0)
    box('label', 33.98, 36.3, 13.95, 14.95, 4.34, 0); text('dark', 'LASER', 36.15, 14.3, .5, 2.18, False); text('dark', 'IR 5MW', 34.1, 14.3, .42, 2.18, True)
    for o in [q[0] for q in PARTS[k0:]]+CUTTERS[k1:]:
        for v in o.data.vertices: v.co = Vector((32.5, 0, 13.3))+(v.co-Vector((32.5, 0, 13.3)))*.65
    tube('rubber', [(29.95, .8, 13.95), (28.2, 1.2, 14.), (26., 2.2, 13.7), (25.2, 2.62, 12.4), (24.6, 2.72, 11.7)], .17, 10); tube('rubber', [(30.2, .8, 13.95), (29.5, .8, 13.95)], .24, 12); box('rubber', 22.9, 24.8, 11.45, 12., .32, .1, 2.6)
    # butée de main, anneaux de sangle, repères peints
    hs = prism('poly', [(24.4, 6.3), (33.2, 6.3), (33.2, 5.6), (29.6, 4.9), (27.4, 2.7), (26., 2.5), (25.2, 4.2)], 2.6, .5, seg=4); cut(hs, prism('dark', [(26.6, 5.2), (28.7, 5.2), (27.2, 3.7), (26.5, 3.7)], 6, 0)); screw(25.4, 5.8, .3, 2.7); screw(32.2, 5.9, .3, 2.7)
    for x, z in ((-8.6, 6.6), (-27.3, .75)): ring('steel', x, z-.95, .62, .92, .34, 24, .08); prism('steel', [(x-.45, z+.5), (x+.45, z+.5), (x+.3, z-.45), (x-.3, z-.45)], .9, .1, seg=2)
    for i in range(4): sideprism('mark', [(39.+i*.85, 8.6), (39.45+i*.85, 8.6), (40.05+i*.85, 10.9), (39.6+i*.85, 10.9)], 4.78-.17*i, .02)
    text('mark', '07', -20.8, 9.05, 1.5, 1.98, False); text('mark', '07', -23.6, 9.05, 1.5, 1.98, True); box('label', -5.6, .2, 3.72, 4.42, 4.04, 0); text('dark', 'ATTENTION - ARME CHARGEE', .05, 3.95, .34, 2.02, False); text('mark', 'SUR', -4.4, 6.2, .42, 2.03, False); text('mark', 'FEU', -.4, 6.15, .42, 2.03, False)
    # appui-joue, cannelures du canon, molette du viseur
    loft('rubber', [(-15.2, octo(3.2, 12.1, 13., .4)), (-26., octo(3.2, 12.4, 13.35, .4))], .22, 3)
    for i in range(9): box('dark', -16.6-i*1.05, -16.25-i*1.05, 12.7, 13.12+i*.034, 2.5, 0)
    for i in range(8): a = i*math.pi/4+.39; cyl('dark', 46.9, 48.3, 9.9+1.0*math.sin(a), .16, y=1.0*math.cos(a), n=8)
    for i in range(10): a = i*math.pi/5; cyl('dark', 3.38, 4.82, 15+.5*math.sin(a), .07, y=-2.2+.5*math.cos(a), n=6)
    for x in (24.2, 27.2, 30.2, 33.2, 36.2): pin('steel', x, 12.0, .2, 3.95, 6, .04)

def aeterna():
    Z = 12.5; R = 6.3
    # bouche : large tube creux, collerette, gorge
    turn('accent', [(41.5, 4.9), (41.5, 6.2), (43, 6.75), (50.4, 6.95), (51.4, 6.7), (51.6, 6.2), (51.2, 5.6), (50.2, 5.35), (44, 5.2)], Z, n=64, bevel=.1); pipe('steel', 40.6, 41.8, Z, 6.75, 4.9, n=64, bevel=.14)
    turn('dark', [(33, .5), (33, 5.1), (44.6, 5.24), (44.6, 5.0), (34, 4.6), (34, .5)], Z, n=48); ball('glow', 33.6, 0, Z, 2.2, 28, 16)
    for i in range(12): a = i*math.pi/6; tube('steel', [(35, 4.55*math.cos(a), Z+4.55*math.sin(a)), (43, 5.0*math.cos(a), Z+5.0*math.sin(a))], .16, 6, 1, None, False)
    turn('dark', [(42, 5.05), (42, 5.3), (50, 5.36), (50.2, 5.22)], Z, n=64)
    pipe('trim', 43.6, 43.9, Z, 6.86, 6., n=64, bevel=.05); pipe('trim', 49.7, 50., Z, 7.02, 6., n=64, bevel=.05)
    # carter avant et carter arrière, ornés
    turn('accent', [(29.6, 1), (29.6, 5.5), (30.4, 6.1), (32, R), (40, R), (41, 6.1), (41, 1)], Z, n=64, bevel=.12); turn('accent', [(-2.6, 1), (-2.6, 5.2), (-1.8, 5.75), (11.2, 5.75), (13.4, 5.3), (14.2, 4.6), (14.2, 1)], Z, n=64, bevel=.12)
    scroll('trim', R, Z, [[(31, 5.6), (33, 4.4), (35.6, 4.9), (38, 3.6), (39.8, 1.4), (38.6, -.6)], [(31, -5.4), (33.2, -4.6), (35.8, -5.2), (38.2, -4.), (39.9, -2.)], [(34.4, 3.9), (36.4, 2.6), (36.6, .8)]], [(33.4, 6.3, 1.7, -1.6, 1, 1.9), (37.4, 6., 1.7, -2.2, 1, 1.9), (36.6, 1.6, 1.75, .4, -1, 1.9), (39.2, 3.2, .9, 2.6, -1, 1.5), (34.6, 2.4, .8, -.4, 1, 1.4), (33.8, -6.6, 1.7, 1.6, -1, 1.9), (37.8, -6.2, 1.55, 2., -1, 1.8), (37., -2.6, 1.6, -.6, 1, 1.8), (39.4, -.6, .8, 2.4, 1, 1.4), (34.8, -3.2, .85, .5, -1, 1.4)], .24)
    scroll('trim', 5.75, Z, [[(-1.4, 3.), (.8, 4.4), (3.4, 3.4), (6., 4.8), (8.8, 3.6), (11, 4.6)], [(1.2, 4.2), (2.4, 5.4), (4.6, 5.2)]], [(-.2, 5.1, 1.2, -1.8, 1, 1.8), (3.2, 5.8, 1.15, 3.6, -1, 1.8), (6.8, 6.4, 1.25, -2., 1, 1.8), (9.8, 5.9, 1.1, 3.4, -1, 1.7), (1.6, 3.1, .65, 1.8, 1, 1.4), (5., 3., .65, 1.2, -1, 1.4), (8.4, 2.8, .6, 1.8, 1, 1.4)], .19)
    scroll('trim', 5.75, Z, [[(9.6, -2.4), (7, -3.4), (4., -2.6), (1.2, -3.6), (-1.6, -2.6)]], [(6.4, -4.6, 1.05, 1.7, 1, 1.7), (2.6, -4.4, 1.05, 1.5, -1, 1.7), (-.6, -4.4, .8, 1.6, 1, 1.5)], .18)
    wraptext('mark', 'AETERNA C1', 6.5, 12.6, 1.12, 5.75, Z); wraptext('mark', 'PHOTONIC CASTER', 6.4, 11.6, .54, 5.75, Z)
    for s in (-1, 1): tube('mark', [on(5.75, Z, s, 6.5, -.2, 0), on(5.75, Z, s, -1.3, -.2, 0)], .05, 6, 1, None, False)
    # sphère d'énergie, berceaux et griffes
    ball('orb', 21.9, 0, Z, 7.1, 72, 40)
    for x, k in ((29.4, 1), (14.4, -1)):
        turn('steel', [(x, .6), (x, 5.9), (x-k*1.7, 5.9), (x-k*2.4, 5.35), (x-k*1.9, 5.), (x-k*.6, 4.6), (x-k*.6, .6)], Z, n=56, bevel=.1)
        for i in range(20): a = i*math.pi/10; q = lambda r, x_: (x_, r*math.cos(a), Z+r*math.sin(a)); tube('dark', [q(5.9, x-k*.35), q(5.9, x-k*1.5)], .26, 6, 1, None, False)
        pipe('trim', min(x-k*.05, x-k*.3), max(x-k*.05, x-k*.3), Z, 6.05, 5, n=56, bevel=.05)
    for s in (-1, 1):
        for x0, x1 in ((28.6, 24.6), (15.2, 18.6)):
            for dz in (0,): tube('steel', [(x0, s*5.9, Z+dz), ((x0+x1)/2, s*7.05, Z+dz), (x1, s*7.25, Z+dz)], .62, 12, 5, lambda t: 1-.35*t)
    # arche supérieure et longeron inférieur
    ar = prism('accent', [(39.4, 18.2), (35.6, 19.4), (29.6, 21.2), (13, 21.4), (8.6, 19.2), (4, 18), (4, 17.2), (9.6, 18), (14, 19.9), (28.6, 19.8), (34, 17.8), (39.4, 17.2)], 6.4, .4, seg=3); groove(ar, 6.4, [(35, 18.9), (29.4, 20.6), (13.6, 20.8)])
    low = prism('accent', [(42.6, 6.6), (43, 1.4), (41.4, -1.2), (38.6, -1.5), (27, 1.), (13, 2.2), (6, 1.6), (6, 5.4), (10, 7.2), (15, 5.4), (28.6, 5.2), (31, 7)], 7.4, .7, seg=4); groove(low, 7.4, [(40.4, 5.8), (30.6, 5.8), (28, 4.2), (15.6, 4.4), (10.4, 5.8)], [(33.4, .6), (33.4, 5.)], [(14.6, 2.9), (26.6, 1.9)])
    sideprism('rubber', [(32.4, -.4), (26.6, 1.3), (19.4, 1.9), (20.6, 3.7), (27.6, 3.5), (31.6, 2.4)], 7.4, .3, .2)
    for i in range(4): sideprism('dark', [(22.6+i*2.3, 2.1-.1*i), (23.5+i*2.3, 2.0-.1*i), (24.5+i*2.3, 3.2), (23.6+i*2.3, 3.2)], 8., .03)
    for x, z in ((35, 4.2), (37, 4.8), (38.8, 4.), (36, 2.4), (38, 2.)): pin('trim', x, z, .62, 7.65, 24, .1, 2); pin('dark', x, z, .42, 7.7, 20, 0); pin('trim', x, z, .16, 7.75, 10, 0)
    for y, z in ((-1.2, 3.8), (1.2, 3.8), (0, 1.5)): turn('steel', [(42.2, .4), (42.2, 1.15), (43.7, 1.15), (43.7, .8), (43.1, .75), (43.1, .4)], z, y, 28); cyl('lens', 42.6, 43.3, z, .78, y=y, n=24)
    loft('dark', [(42.4, octo(5., -.4, 5.6, 1.4)), (43.05, octo(5., -.4, 5.6, 1.4))], .1)
    # conduits lumineux et raccords, des deux côtés
    for s in (-1, 1):
        for i, P in enumerate(([(33.4, 4.6, 14.6), (31.4, 6.6, 14.4), (28.4, 8.2, 12.2), (23.6, 9., 7.8), (18., 9., 6.2), (13.2, 8.3, 8.8), (10.6, 7., 13.4), (9., 5.2, 16.2), (7.8, 3.6, 17.2)], [(33.4, 4.8, 11.2), (31.4, 6.6, 10.8), (28.8, 8.2, 8.2), (24.6, 9., 3.6), (18.6, 9.2, 1.4), (13.2, 8.8, 3.6), (10.2, 7.6, 9.4), (8.8, 5.9, 13.4), (7.8, 4.4, 14.6)], [(31., 3., 3.9), (29.2, 5.4, 3.1), (26.2, 7.6, .4), (20.6, 8., -1.5), (14.2, 7.6, .2), (10.6, 5.8, 3.6), (9., 4., 5.)])):
            tube('tube', [(x, s*y, z) for x, y, z in P], (.82, .82, .66)[i], 16, 7)
            for q in ((P[0], P[1]), (P[-1], P[-2])):
                a, b = [Vector((x, s*y, z)) for x, y, z in q]
                for k0, k1, r in ((-.1, .82, 1.12), (.8, 1., 1.22), (.4, .5, 1.24)): tube('steel', [a.lerp(b, k0), a.lerp(b, k1)], r*(.8 if i == 2 else 1), 20, 1, None, False)
    # pivot, poignée et cadre
    pin('steel', 8.6, 5.6, 2.15, 8., 40, .2, 3); pin('dark', 8.6, 5.6, 1.6, 8.1, 36, 0); pin('steel', 8.6, 5.6, 1.35, 8.4, 36, .12, 2); pin('trim', 8.6, 5.6, .5, 8.55, 20, .08, 2)
    for i in range(12): a = i*math.pi/6; pin('dark', 8.6+1.87*math.cos(a), 5.6+1.87*math.sin(a), .13, 8.06, 8, 0)
    fr = prism('accent', [(10.4, 4.6), (4.6, -8.2), (3., -9.7), (-5.4, -9.9), (-6.2, -8.8), (-1.6, -8.4), (2.2, -7.4), (6.6, 4.6)], 3., .45, seg=3); groove(fr, 3., [(8.6, 3.), (3.8, -7.8), (2.4, -9.), (-4.6, -9.2)])
    prism('accent', [(7, 7.6), (7, 3.9), (4., 4.2), (2.8, 3.7), (-3.4, 3.9), (-4.6, 5.4), (-3.2, 8.4)], 4.6, .6, seg=4); g = rgrip('accent'); prism('steel', [(4.1, 4.1), (4.9, 4.1), (4.7, 1.9), (5.2, .7), (4.5, .5), (3.8, 1.9)], .95, .16, seg=3); sides('glow', -4.2, -3.4, -7.4, -6.2, 3.3, .12)
    pin('steel', -2.2, 6.1, .85, 4.95, 24, .12, 2); sideprism('steel', [(-2.4, 5.7), (.8, 5.8), (.8, 6.3), (-2.4, 6.5)], 4.7, .28, .1); sides('dark', 1.6, 4.2, 6., 6.35, 4.6, .03); text('mark', 'ON', 3.8, 6.55, .45, 2.33, False)
    # refroidisseur arrière
    turn('steel', [(-10.8, .5), (-10.8, 3.6), (-10.2, 4.5), (-4, 4.6), (-2.6, 5.1), (-2.6, .5)], Z, n=48, bevel=.12); pipe('glow3', -3.5, -3.1, Z, 5.05, 4, n=56, bevel=0); pipe('steel', -4.3, -3.6, Z, 5.35, 4, n=56, bevel=.1)
    for i in range(7):
        x = -4.9-i*.86
        for k in (1, -1): prism('steel', [(x, Z+k*3.6), (x-.46, Z+k*3.6), (x-1.2, Z+k*6.1), (x-.74, Z+k*6.1)], 6.4-.12*i, .1)
    prism('steel', [(-3.6, Z+4.4), (-3.2, Z+6.6), (-8.8, Z+6.8), (-10.6, Z+4.4)], 2.2, .3, seg=2); prism('steel', [(-3.6, Z-4.4), (-3.2, Z-6.4), (-8.8, Z-6.4), (-10.6, Z-4.4)], 2., .3, seg=2)
    for s in (-1, 1):
        box('dark', -9.8, -4.6, Z+.7, Z+1.7, .5, .1, s*4.42); box('dark', -9.8, -4.6, Z-1.7, Z-.7, .5, .1, s*4.42)
        for i in range(3): box('glow', -6.1-i*1.6, -4.9-i*1.6, Z+.98, Z+1.42, .3, .05, s*4.62); box('glow3', -6.1-i*1.6, -4.9-i*1.6, Z-1.42, Z-.98, .3, .05, s*4.62)
    turn('dark', [(-11.2, .4), (-11.2, 2.6), (-10.7, 3.), (-10.7, .4)], Z, n=36); cyl('glow', -11.3, -11.1, Z, .9, n=28)
    # rail, lunette numérique ouverte
    TR = 18.1; box('steel', -1.6, 12.6, TR-.6, TR+.3, 2.4, .15)
    for i in range(12): box('steel', -1.4+i*1.15, -.75+i*1.15, TR+.2, TR+.75, 2.3, .06)
    prism('steel', [(1., TR+.4), (9.4, TR+.4), (8.4, TR+2.4), (2., TR+2.4)], 3., .3, seg=3); screw(2.6, TR+1.2, .4, 3.2); screw(7.8, TR+1.2, .4, 3.2); z = TR+4.4; SIGHT['SightLens'] = (-3.4, z)
    turn('accent', [(-2, 1.45), (-2, 2.1), (-.6, 2.35), (8.8, 2.35), (10, 2.6), (10, 1.45)], z, n=48, bevel=.1); pipe('steel', -3.4, -1.8, z, 2.35, 1.5, n=40, bevel=.15); pipe('trim', .9, 1.2, z, 2.45, 2., bevel=.04); pipe('trim', 7.6, 7.9, z, 2.45, 2., bevel=.04)
    fp = loft('steel', [(9.6, octo(6.2, z-2.5, z+2.5, 1.1)), (12.2, octo(6.2, z-2.5, z+2.5, 1.1))], .25, 3); cut(fp, cyl('dark', 8, 14, z, 1.75, n=40)); pipe('glow', 11.9, 12.3, z, 1.95, 1.68, bevel=0); pipe('steel', 11.8, 12.7, z, 2.25, 1.93, bevel=.06)
    for a in (-1, 1):
        for b in (-1, 1): turn('steel', [(12., .3), (12., .62), (12.6, .62), (12.6, .45), (12.3, .42), (12.3, .3)], z+b*1.6, a*2.35, 20); cyl('lens', 12.1, 12.4, z+b*1.6, .44, y=a*2.35, n=18)
    for x, r in ((5.4, 1.15), (1.9, .7)):      # molettes évidées : elles ne traversent pas la ligne de visée
        for o in (pin('steel', x, z+.1, r, 5.2, 32, .12, 2), pin('dark', x, z+.1, r*.62, 5.26, 28, 0), pin('steel', x, z+.1, r*.48, 5.34, 24, .06)): cut(o, cyl('dark', x-3, x+3, z, 1.75, n=32))
    for i in range(3): screw(12+i*0-26*0, 18.9+i*.0, .3, 6.5) if i == 0 else None
    rivets([(34.6, 18.7), (30.6, 20.3), (26, 20.6), (18, 20.6)], 6.4, .24, 'trim'); rivets([(41.4, 1.6), (41.2, 5.), (30., 2.9), (12.4, 3.4)], 7.4, .22, 'trim')

def ember():
    Z = 13.
    # tuyère de cuivre : bobinage plissé, coeur incandescent
    turn('copper', [(38.2, .6), (38.2, 4.2), (47.4, 4.4), (48.4, 4.1), (49.4, 3.1), (49.8, 2.35), (49.2, 2.1), (47.6, 2.05), (40, 1.7), (40, .6)], Z, n=56, bevel=.08); cyl('glow', 40.1, 40.6, Z, 1.72, n=32); pipe('glow', 48.6, 49.2, Z, 2.2, 2.0, n=40, bevel=0)
    for i in range(20):
        a = i*2*math.pi/20; q = lambda x, r: (x, r*math.cos(a), Z+r*math.sin(a)); tube('copper', [q(41.5, 4.3), q(45, 4.85), q(48., 4.95), q(49.7, 4.2), q(50.2, 3.1), q(49.4, 2.25)], .68, 10, 5, lambda t: 1-.5*t)
    for i in range(4): pipe('steel', 38.6+i*.8, 39.0+i*.8, Z, 4.65, 4, n=48, bevel=.05)
    # corps central sombre, six tubes de cuivre
    loft('poly', [(5, octo(6.4, 7.2, 18.4, 2.2)), (24, octo(6.4, 7.2, 18.4, 2.2)), (38, octo(6., 8.4, 17.4, 2.4))], .25, 2)
    for s in (-1, 1):
        for i in range(3):
            z = Z+1.05-i*1.05; tube('copper', [(38.4, s*4.1, z), (33, s*4.35, z), (25.4, s*4.4, z)], .47, 14, 4)
        for x in (26.4, 31.2, 36.6): box('poly', x, x+1.1, Z-2., Z+2., 1.7, .22, s*4.1); box('steel', x+.25, x+.85, Z-2.15, Z+2.15, 1.5, .08, s*4.32)
        # câbles qui contournent le réacteur
        for k, P in ((1, [(26, 4.4, 14.2), (23.4, 4.7, 15.6), (20.6, 4.9, 17.9), (15, 5., 18.7), (9.6, 4.9, 18.2), (6.6, 4.8, 15.6), (4.6, 4.6, 13.), (1.6, 4.4, 12.2)]), (2, [(26, 4.4, 11.8), (23.6, 4.7, 10.2), (20.8, 4.9, 7.7), (15, 5., 6.9), (10.2, 4.9, 7.8), (6.8, 4.8, 10.), (3.8, 4.6, 11.2), (.6, 4.4, 11.4)])):
            tube('copper', [(x, s*y, z) for x, y, z in P], .42, 12, 6); tube('copper', [(x, s*(y+.1), z+(.8 if k == 1 else -.8)*min(1, (26-x)/5+.0001)) for x, y, z in P], .34, 12, 6)
        for x, z in ((13.8, 19.1), (13.8, 6.5), (7., 16.6), (7.2, 9.1)): box('steel', x, x+1.2, z-.95, z+.95, 1.3, .15, s*4.9)
    # pétales violets gravés, lèvres évasées
    f = petal('accent', [(7, 5.9, 40, .9), (22, 6.5, 50, .9), (36, 7., 54, .85), (47, 7.1, 52, .8), (51.4, 7.5, 47, .7), (53.6, 8.2, 40, .5)], Z, 22); f(90); f(270)
    f = petal('accent', [(36.6, 5.2, 14, .9), (39, 5.9, 21, .9), (44, 6.5, 25, .85), (48.6, 6.6, 24, .75), (51.4, 6.9, 20, .5)], Z, 14); f(0); f(180)
    for a in (90, 270): petal('steel', [(6.6, 6.05, 41, 1.2), (8.2, 6.15, 42, 1.2)], Z, 20)(a); petal('steel', [(23.4, 6.75, 51, .7), (24.4, 6.8, 51, .7)], Z, 20)(a)
    for a in (90, 270):
        for s in (-1, 1):
            for x in (11, 16.5, 29, 34, 43): t = math.radians(a+s*(36 if x < 20 else 43)); r = 6.1+min(1, x/36)*.9; ball('steel', x, r*math.cos(t), Z+r*math.sin(t), .3, 12, 8)
    # réacteur rouge sous grille alvéolée
    c = loft('accent', [(9.4, octo(9., 7.9, 17.7, 1.9)), (21, octo(9., 7.9, 17.7, 1.9)), (23.2, octo(7.6, 9.2, 16.4, 1.7))], .28, 3); hexa = []
    for i in range(5):
        for j in range(3):
            x = 11.3+i*1.72; z = 10.9+j*1.98+(.99 if i % 2 else 0)
            if z < 15.8: hexa.append(prism('dark', [(x+.88*math.cos(q*math.pi/3), z+.88*math.sin(q*math.pi/3)) for q in range(6)], 14, 0))
    cut(c, *hexa, box('dark', 19.6, 21.9, 10.2, 15.4, 14, 0), *[prism('dark', [(12+i*1.2, 16.5), (12.5+i*1.2, 16.5), (13.1+i*1.2, 17.3), (12.6+i*1.2, 17.3)], 9.2, 0) for i in range(5)]); groove(c, 9., frame_(10.1, 9.8, 22.4, 16.1, .8))
    box('ember', 10, 22.2, 9.6, 16.2, 7., .3)
    for s in (-1, 1):
        for i in range(5): tube('steel', [(19.6, s*4.1, 10.7+i*1.1), (21.9, s*4., 10.7+i*1.1)], .16, 8, 1, None, False)
    for i in range(5): sideprism('dark', [(12.2+i*1.2, 8.35), (12.7+i*1.2, 8.35), (13.2+i*1.2, 9.1), (12.7+i*1.2, 9.1)], 8.4, .05)
    rivets([(10.3, 10.1), (10.3, 15.8), (22.1, 10.1), (22.1, 15.8)], 8.9, .24)
    # barillet de cuivre à six chambres, bobines et antennes : côté gauche
    y = 4.6
    for i in range(6): a = i*math.pi/3; p = (y+.9*math.cos(a), 15.2+1.25*math.sin(a)); turn('copper', [(2.6, .35), (2.6, .72), (6.6, .72), (6.6, .5), (6.1, .46), (6.1, .35)], p[1], p[0]+.0, 20); cyl('glow', 6.05, 6.3, p[1], .47, y=p[0], n=16)
    cyl('steel', 1.8, 3., 15.2, 2.2, y=y-.2, n=32, bevel=.2); cyl('copper', 3.8, 4.4, 15.2, 2.1, y=y, n=32, bevel=.1); box('poly', -1.6, 1.8, 13.6, 16.8, 2.2, .3, 3.9); box('steel', -1.2, 1.2, 14.2, 16.2, .5, .1, 5.05)
    for P, r in (([(-.6, 4.4, 16.6), (-2.2, 5., 18.6), (-4.4, 5.8, 21.8)], .3), ([(-1.4, 4.2, 16.4), (-4., 4.6, 19.4), (-7.4, 5.2, 23.4)], .2), ([(-1.4, 4.7, 14.6), (-5.2, 5.6, 16.2), (-9.4, 6.4, 18.2)], .48)):
        tube('steel' if r < .4 else 'rubber', P, r, 12, 4); a, b = Vector(P[-2]), Vector(P[-1]); tube('copper', [a.lerp(b, .9), a.lerp(b, 1.12)], r*1.5, 14, 1, None, False); ball('glow', *a.lerp(b, 1.18), r*1.3, 16, 10); m = Vector(P[0]).lerp(a, .3)
        tube('copper', [Vector(P[0]).lerp(a, .15+.012*i)+(.26+r)*Vector((0, math.cos(i*1.05), math.sin(i*1.05))) for i in range(43)], .1, 6, 1, None, False)
    tube('copper', [(1.6, 4.4, 12.2), (-1.6, 4.2, 11.2), (-4.6, 3.8, 11.), (-8.4, 3., 11.3)], .34, 12, 6); tube('copper', [(-3.+.0-.09*i, 4.02+.5*math.cos(i*.9), 11.05+.5*math.sin(i*.9)) for i in range(36)], .12, 6, 1, None, False); turn('steel', [(-10.6, .2), (-10.6, .55), (-8., .7), (-8., .2)], 11.35, 2.95, 18)
    # boîtier arrière et crosse
    rb = loft('accent', [(9, octo(6.6, 7.4, 18.2, 1.8)), (0, octo(5.6, 8., 18., 1.6)), (-7, octo(5., 9.2, 17.4, 1.5))], .3, 3); groove(rb, 5.9, [(8, 9.6), (-4.6, 10.4)]); loft('poly', [(-6.4, octo(4., 9.6, 13.8, .8)), (-24, octo(3.8, 10., 13.6, .8))], .25, 2)
    ck = loft('accent', [(-6, octo(4.8, 13.2, 17.4, 1.4)), (-12, octo(5., 13., 17.6, 1.5)), (-23, octo(4.8, 12.8, 17., 1.4)), (-24.4, octo(4.2, 13.2, 16.6, 1.2))], .25, 3); groove(ck, 4.96, [(-7.6, 14.2), (-12.4, 14.2), (-13.4, 13.5), (-22.8, 13.5)])
    sf = prism('poly', [(-16.4, 10.6), (-23, 10.6), (-26.4, 12.), (-26.4, -1.4), (-23.4, -2.2), (-21.2, -.6), (-19, 6.4)], 3.4, .55, seg=4); cut(sf, prism('dark', [(-19.6, 8.4), (-23.6, 8.4), (-24., 1.4), (-22.8, 1.)], 6, 0)); groove(sf, 3.4, [(-25.3, 10.6), (-25.3, -.4)]); prism('rubber', [(-26.2, 16.4), (-27.6, 16.), (-28.2, 8), (-27.9, -1.4), (-26.2, -1.8)], 3.9, .55, seg=4)
    for i in range(14): box('dark', -28.3, -27.75, -.4+i*1.12, .1+i*1.12, 2.9, 0)
    pin('steel', -23, 11.8, .95, 4.3, 28, .12, 2); pin('dark', -23, 11.8, .6, 4.4, 24, 0); sides('steel', -21, -16.4, 11.1, 12.4, 3.8, .22, .1); sides('dark', -20.4, -17, 11.55, 11.95, 4.1, .1); wraptext('mark', 'EMBER-6', -7.4+0, 15.3, 1., 2.52, 15.6)
    # poignées et bras articulé
    prism('poly', [(9.6, 8.4), (9.6, 5.6), (6.4, 4.6), (2.4, 3.9), (-3.6, 4.), (-6.6, 6.4), (-7, 9.6)], 4.2, .6, seg=4); rgrip('poly'); guard('steel', 7.6, 5.); pin('steel', -1.8, 6.4, .8, 4.6, 24, .12, 2); pin('glow2', -1.8, 6.4, .3, 4.7, 16, 0); sides('glow2', -5., -4.2, -8.1, -7.3, 3.3, .06)
    K, A, B, C = (12.6, 3.), (16.6, -2.4), (23.4, -7.2), (8., -9.6)
    def link(p, q, w, h0, h1, mat='poly'):
        l = math.hypot(q[0]-p[0], q[1]-p[1]); u = ((q[0]-p[0])/l, (q[1]-p[1])/l); f = lambda a, b: (p[0]+u[0]*a-u[1]*b, p[1]+u[1]*a+u[0]*b); o = prism(mat, [f(0, -h0), (f(l*.3, -h0*1.05)), f(l*.45, -h1*.8), f(l, -h1), f(l, h1), f(l*.45, h1*.8), f(l*.3, h0*1.05), f(0, h0)], w, .3, seg=3)
        groove(o, w, [f(l*.18, h0*.45), f(l*.42, h1*.3), f(l*.86, h1*.3)], [f(l*.18, -h0*.45), f(l*.42, -h1*.3), f(l*.86, -h1*.3)]); sideprism('steel', [f(l*.5, -h1*.2), f(l*.8, -h1*.2), f(l*.8, h1*.2), f(l*.5, h1*.2)], w, .12, .05)
    prism('accent', [(17.6, 8.2), (8.4, 8.2), (9.6, 4.6), (11., 1.6), (14.4, 1.6), (16., 4.4)], 4.8, .6, seg=4); link(K, A, 3.4, 1.7, 1.3); link(A, B, 2.8, 1.3, 1.1); link(K, C, 2.8, 1.6, 1.2); link(C, (-3.6, -8.8), 2.2, 1., .8)
    for (x, z), r, w in ((K, 2.3, 5.6), (A, 1.45, 4.2), (B, 1.35, 3.8), (C, 1.5, 3.8)): pin('steel', x, z, r, w, 40, .2, 3); pin('dark', x, z, r*.78, w+.08, 36, 0); pin('steel', x, z, r*.64, w+.3, 32, .1, 2); pin('accent', x, z, r*.36, w+.42, 24, .06, 2)
    prism('poly', [(37.6, 6.6), (23.4, 6.6), (22.6, 5.2), (24.6, 4.2), (34.4, 4.2), (36., 3.4), (36.3, .9), (37.9, .7), (38.9, 3.4), (38.9, 5.6)], 3., .35, seg=3); screw(25.6, 5.4, .4, 3.2); screw(35.2, 5.4, .4, 3.2); sides('steel', 28.6, 31.6, 4.7, 6.2, 3., .2, .08)
    prism('poly', [(33.4, 4.6), (27.4, 4.6), (26.8, 2.6), (27.3, .8), (26.5, -.8), (26.7, -2.4), (25.7, -4.), (24.6, -8.6), (30.2, -9.2), (31.6, -5.), (32.8, -.6)], 3.3, .95, seg=4); sideprism('rubber', [(31.6, 1.6), (28.4, 1.8), (28., -2.2), (26.4, -7.), (29.6, -7.6), (30.8, -4.)], 3.3, .14, .1); prism('steel', [(30.4, -9.), (24.4, -8.4), (24.1, -9.2), (30.4, -9.9)], 3.5, .2, seg=2)
    for i in range(3): pin('steel', 30.8-.35*i, 3.4-i*1.1, .28, 3.5, 16, .06, 2)
    # rail supérieur et viseur
    box('poly', -.6, 24.4, 18.6, 19.9, 3.4, .3); 
    for i in range(20): box('steel', -.2+i*1.2, .45+i*1.2, 19.8, 20.35, 2.4, .06)
    for x in (.6, 11.4, 23): screw(x, 19.25, .3, 3.5)
    holo(5.4, 20.1, 'poly', 'EX6')

HDS.update({'raptor-x5-hd': 2048, 'aeterna-c1': 2048, 'ember-6': 2048}); RICH = name in ('raptor-x5-hd', 'aeterna-c1', 'ember-6')
W['raptor-x5-hd'] = (raptor_hd, (.030, .031, .034), (.24, .245, .26), (.46, .092, .014), (.085, .088, .094), (1., .30, .03), {'rubber': (.012, .012, .013), 'mark': (.5, .5, .48), 'brass': (.62, .36, .10), 'label': (.72, .43, .03), 'lens': (.10, .02, .16)})
W['aeterna-c1'] = (aeterna, (.022, .023, .026), (.17, .155, .14), (.055, .088, .165), (.05, .10, .22), (.10, .80, 1.), {'rubber': (.014, .014, .016), 'mark': (.62, .68, .74), 'trim': (.42, .40, .36), 'lens': (.01, .10, .12), 'orb': (.35, .68, 1.), 'tube': (.06, .34, 1.), 'glow3': (.10, 1., .42)})
W['ember-6'] = (ember, (.020, .020, .022), (.14, .135, .135), (.050, .020, .085), (.06, .03, .1), (1., .26, .02), {'rubber': (.012, .012, .013), 'mark': (.55, .42, .62), 'copper': (.46, .17, .045), 'ember': (1., .03, .015), 'glow2': (1., .12, .25)})
