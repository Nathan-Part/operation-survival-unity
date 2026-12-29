"""Suite des armes très détaillées, au niveau du raptor-x5-hd ; chargé par blender_weapon.py après weapon_hd.py."""
HD2 = {}
def toprail2(mat, x0, x1, z, w=1.):
    """Rail Picatinny ; z = dessous, sommet à z + 1,05."""
    loft(mat, [(x0, octo(1.7*w, z, z+.6, .1)), (x1, octo(1.7*w, z, z+.6, .1))], 0); T = [(-.75*w, z+.5), (.75*w, z+.5), (1.06*w, z+.75), (.8*w, z+1.05), (-.8*w, z+1.05), (-1.06*w, z+.75)]
    for i in range(int(x1-x0)): loft(mat, [(x0+.1+i, T), (x0+.63+i, T)], .03, 1)
def rds(x, z, mat='poly', label='RDS'):
    """Point rouge ouvert détaillé, même fenêtre et même repère que reddot()."""
    box('steel', x-2.5, x+2.6, z-.1, z+.75, 2.7, .12); loft(mat, [(x-2.3, octo(3.8, z+.5, z+1.25, .3)), (x+2.8, octo(3.8, z+.5, z+1.25, .3))], .12, 2)
    h = loft(mat, [(x-1.9, octo(4.5, z+.7, z+5., .85)), (x+1.7, octo(4.5, z+.7, z+5., .85)), (x+2.3, octo(4.2, z+.8, z+4.7, .8))], .14, 3); cut(h, box('dark', x-6, x+6, z+1.3, z+4.35, 3.45, 0)); groove(h, 4.5, frame_(x-1.4, z+1.5, x+1.3, z+4.1, .4))
    for i in range(3): box('dark', x-1.2+i*.9, x-.8+i*.9, z+4.95, z+5.05, 2.2, 0)
    pin('steel', x-1.1, z+.35, .5, 3.4, 6, .07); pin('steel', x-1.1, z+.35, .24, 3.8, 12, .05); pin('rubber', x+1.6, z+.95, .28, 4.05, 16, .06, 2); pin('steel', x+.2, z+4.45, .2, 4.65, 12, .04)
    text('mark', label, x+1.1, z+2.5, .55, 2.25, False); box('glow', x+1.7, x+2., z+1.24, z+1.34, .6, 0); SIGHT['SightLens'] = (x-1.9, z+2.75)
def port(o, x0, x1, z0, z1, w):
    """Fenêtre d'éjection à droite : culasse, cartouche, volet et déflecteur."""
    cut(o, box('dark', x0, x1, z0, z1, w*.32, 0, -w*.42)); z = (z0+z1)/2; r = (z1-z0)*.46; y = -w*.27
    cyl('steel', x0-.3, x1+.3, z, r, y=y, n=28); cyl('dark', x0+(x1-x0)*.42, x0+(x1-x0)*.48, z, r+.05, y=y, n=28); box('brass', x0+(x1-x0)*.55, x1-.7, z-.25, z+.25, .5, .15, -w*.44)
    for i in range(3): box('dark', x0+.5+i*.55, x0+.75+i*.55, z-r*.6, z+r*.6, .1, 0, y-r*.93)
    box('steel', x0, x1, z0-.75, z0-.1, .2, .06, -w/2-.05); cyl('steel', x0-.2, x1+.2, z0-.06, .16, y=-w/2-.07, n=12)
def trig(mat, x1, z, low=-.7):
    """Pontet cintré et détente striée."""
    prism(mat, [(1.2, low+.2), (x1-1.6, low), (x1-.5, low+.5), (x1, low+1.6), (x1, z), (x1-.65, z), (x1-.65, low+1.8), (x1-1., low+1.), (x1-1.8, low+.6), (1.2, low+.8)], 1.5, .14, seg=2)
    prism('steel', [(3.7, z), (4.7, z), (4.75, 2.4), (5., 1.2), (5.5, .4), (5.2, .15), (4.4, .7), (3.9, 1.7)], .85, .16, seg=2)
    for i in range(3): pin('dark', 4.72+.05*i, 1.95-i*.42, .07, .9, 8, 0)
def pad(x, z0, z1, w):
    """Plaque de couche striée ; x = avant de la plaque."""
    prism('rubber', [(x+.2, z1+.2), (x-1., z1), (x-1.5, z1-2), (x-1.3, z0+2), (x-1.1, z0), (x+.2, z0-.1)], w, .4, seg=3)
    for i in range(int((z1-z0-1)/.9)): box('dark', x-1.37, x-1.05, z0+.8+i*.9, z0+1.2+i*.9, w*.72, 0)
def sling(x, z, up=False):
    s = 1 if up else -1; ring('steel', x, z+s*.95, .6, .9, .34, 24, .08); prism('steel', [(x-.45, z-s*.5), (x+.45, z-s*.5), (x+.3, z+s*.45), (x-.3, z+s*.45)], .9, .1, seg=2)
def warn(x, z, s='ATTENTION - ARME CHARGEE', w=4.2, l=5.8, right=False):
    """Étiquette d'avertissement sur un flanc (x = bord avant)."""
    y = w/2; k = -1 if right else 1; box('label', x-l, x, z, z+.72, .06, 0, k*y); text('dark', s, x-l+.12 if right else x-.12, z+.2, min(.46, l/len(s)/.72), y+.03, right)
def marks(x, z, w, lab=(('SUR', 1.1), ('FEU', -.9))):
    """Sélecteur de tir, axes et repères."""
    pin('steel', x, z, .72, w+.45, 24, .1, 2); sideprism('steel', [(x, z-.42), (x+2.4, z-.24), (x+2.6, z), (x+2.4, z+.24), (x, z+.42)], w, .32, .09)
    for i in range(3): sideprism('dark', [(x+1.4+i*.3, z-.2), (x+1.52+i*.3, z-.2), (x+1.52+i*.3, z+.2), (x+1.4+i*.3, z+.2)], w, .34)
    for t, d in lab: text('mark', t, x+2.2, z+d-.15, .4, w/2+.02, False)
def bolt(x, z, w, s=1, l=2.):
    """Levier d'armement latéral."""
    y = s*w/2; box('steel', x-.6, x+.6, z-.45, z+.45, .5, .1, y+.1); tube('steel', [(x, y, z), (x-.1, y+l*.6, z+.05), (x-.35, y+l, z+.1)], .3, 14, 4); tube('poly', [(x-.25, y+l*.72, z+.07), (x-.42, y+l*1.25, z+.12)], .46, 16, 1, None, False)
def coil(p, q, r, mat='copper', core='glow', turns=9, wr=.1):
    """Bobine entre deux points : noyau lumineux, fil enroulé, embouts."""
    p, q = Vector(p), Vector(q); d = q-p; n = d.normalized(); a = n.orthogonal().normalized(); b = n.cross(a); tube(core, [p, q], r*.72, 14, 1, None, False); turns = max(5, turns*3//4); N = turns*7
    tube(mat, [p+d*(.14+.72*i/N)+(a*math.cos(i*2*math.pi/7)+b*math.sin(i*2*math.pi/7))*r*.86 for i in range(N+1)], wr*1.25, 4, 1, None, False)
    for k in (.02, .88): tube('steel', [p+d*k, p+d*(k+.1)], r*1.12, 16, 1, None, False)

def cyclone_hd():
    # boîtier : bas vissé, haut à pans coupés, fenêtre d'éjection
    lo = prism('poly', [(-8, 3.6), (16.4, 3.6), (17.2, 7.2), (-10.4, 7.2), (-9.6, 5)], 4.2, .34, seg=3); up = loft('shell', [(-12.4, octo(3.9, 7.6, 12., .9)), (-9.8, octo(5., 6.9, 13.1, 1.1)), (20.2, octo(5., 6.9, 13.1, 1.1)), (23.4, octo(4.7, 7.6, 12.9, 1.1))], .2, 3)
    port(up, 5.2, 13., 9.3, 11.6, 5.); cut(up, box('dark', 5.2, 13., 9.3, 11.6, .35, 0, 2.5))
    groove(up, 5., [(-9.2, 8.9), (-1.4, 8.9), (-.4, 9.9), (-.4, 11.9), (3.6, 11.9)], frame_(14.4, 8.8, 19.4, 11.8, .6), [(21., 7.8), (21., 12.6)]); groove(lo, 4.2, [(-8.6, 6.2), (15.8, 6.2)], [(6.9, 3.7), (6.9, 6.1)])
    sideprism('glow', [(-9, 7.85), (3, 7.85), (3.5, 8.3), (-9, 8.3)], 5., .07); sideprism('steel', [(-9.6, 8.1-.45), (-9.1, 7.65), (3.2, 7.65), (3.9, 8.3), (3.7, 8.5), (3.1, 7.9), (-9.1, 7.9)], 5., .1, .03)
    for i in range(5): sideprism('dark', [(-8.6+i*1.2, 9.5), (-8.1+i*1.2, 9.5), (-7.3+i*1.2, 11.7), (-7.8+i*1.2, 11.7)], 5., .06)
    for i in range(4): sideprism('steel', [(15.2+i*.95, 9.3), (15.6+i*.95, 9.3), (16.3+i*.95, 11.3), (15.9+i*.95, 11.3)], 5., .1, .03)
    box('accent', 5.6, 12.6, 9.7, 11.2, .16, .05, 2.38); text('mark', 'CYCLONE', 12.3, 10.1, .95, 2.47, False); rivets([(14.9, 8.4), (18.9, 12.1), (-10.2, 9.4), (4.4, 12.4), (13.6, 12.4)], 5.); rivets([(8.4, 4.6), (15.2, 4.6)], 4.2)
    for x, z in ((-7.4, 5.2), (1.6, 5.5), (18.4, 8.1)): screw(x, z, .48, 4.4 if z < 7 else 5.12)
    marks(-3.4, 5.1, 4.2); bolt(18.6, 10.4, 5., 1, 1.5); prism('steel', [(7.2, 3.8), (8.4, 3.6), (8.7, 5.6), (7.4, 5.8)], 4.7, .14, seg=2); warn(15.6, 6.35+.0, 'BOBINES HAUTE TENSION', 4.2, 5.6)
    # garde-main ouvert sur quatre bobines
    hg = loft('accent', [(23., octo(5.2, 6.3, 13.2, 1.3)), (37, octo(5.2, 7., 13., 1.3)), (43.6, octo(4., 8.4, 12.6, 1.1))], .24, 3); cut(hg, prism('dark', [(26, 8.3), (39.6, 8.9), (41, 10.1), (39.6, 11.6), (26, 11.7), (25.2, 10.)], 9, 0), *[prism('dark', [(26.4+i*2.2, 6.), (27.6+i*2.2, 6.), (27.6+i*2.2, 7.4), (26.4+i*2.2, 7.4)], 2.2, 0) for i in range(5)])
    groove(hg, 5.2, [(24.2, 7.3), (38., 7.9)], [(24.2, 12.4), (38, 12.35)]); cyl('dark', 24, 42.4, 10., 1.15, n=24)
    for i in range(4):
        x = 28.+i*3.4
        for s in (-1, 1): coil((x-1.35, s*1.35, 10.), (x+1.35, s*1.35, 10.), .95, 'copper', 'glow', 8, .11)
        if i < 3: box('steel', x+1.45, x+1.95, 8.3, 11.8, 4.4, .12)
    rivets([(25.1, 8.1), (25.1, 12.), (40.9, 11.4), (40.7, 9.2)], 4.75, .24); pass
    for x in (31, 36): pin('steel', x, 7.6, .24, 5.24, 6, .05)
    tube('rubber', [(23.2, 2.3, 8.), (25, 2.75, 7.4), (30, 2.8, 7.5), (35, 2.6, 7.8), (39, 2.2, 8.4)], .22, 10); tube('rubber', [(23.2, -2.3, 8.), (25, -2.75, 7.4), (30, -2.8, 7.5), (35, -2.6, 7.8), (39, -2.2, 8.4)], .22, 10)
    for x in (26, 33):
        for s in (-1, 1): box('steel', x, x+.6, 6.95, 8., .5, .08, s*2.75)
    # canon et bouche à bobines
    pipe('steel', 42, 60, 10.4, 1.1, .7, n=32); turn('steel', [(43., 1.2), (43., 2.), (44.2, 2.), (47.2, 1.45), (47.2, 1.1)], 10.4, n=36, bevel=.1)
    for i in range(6): a = i*math.pi/3; cyl('dark', 47.6, 52.2, 10.4+1.08*math.sin(a), .17, y=1.08*math.cos(a), n=8)
    mz = pipe('poly', 53, 62, 10.4, 1.9, .95, n=40, bevel=.16); cut(mz, *[box('dark', 59.8, 61.2, 9.95, 10.85, 6, 0), box('dark', 59.8, 61.2, 11., 14, .9, 0)])
    for x in (55.2, 57.7): pipe('glow', x, x+.5, 10.4, 1.94, 1.5, n=40, bevel=0); pipe('steel', x-.4, x, 10.4, 2.05, 1.5, n=40, bevel=.06); pipe('steel', x+.5, x+.9, 10.4, 2.05, 1.5, n=40, bevel=.06)
    cyl('steel', 52.2, 53.1, 10.4, 1.65, n=6, bevel=.1)
    # chargeur rotatif : la roue à bobines de l'image
    x, z, w = 12.4, -2.2, 4.6; pin('dark', x, z, 5.6, 2.2, 40); wh = ring('shell', x, z, 5.2, 6.9, w, 56, .3)
    for i in range(12):
        a = i*math.pi/6
        if math.sin(a) < .8: pin('steel', x+6.1*math.cos(a), z+6.1*math.sin(a), .3, w+.12, 12, .06, 2)
        if i % 2: b = a; sideprism('dark', [(x+r*math.cos(t), z+r*math.sin(t)) for r, t in ((6.75, b-.12), (6.75, b+.12), (6.3, b+.09), (6.3, b-.09))], w, .05)
    ring('steel', x, z, 4.95, 5.3, w-.5, 48, .08); ring('glow', x, z, 4.6, 4.75, w-1.6, 48, 0); pin('steel', x, z, 1.95, w+.3, 36, .18, 3); ring('accent', x, z, 1.35, 1.65, w+.5, 36, .06); pin('glow', x, z, 1.2, w+.42, 28, .1, 2); pin('steel', x, z, .42, w+.7, 6, .08)
    for i in range(6):
        a = i*math.pi/3+math.pi/6; u = Vector((math.cos(a), 0, math.sin(a)))
        for s in (-1, 1): c = Vector((x, s*1.5, z)); coil(c+u*2., c+u*4.95, .78, 'copper', 'glow', 8, .1)
        a += math.pi/6; u = (math.cos(a), math.sin(a)); q = lambda p, r: (x+u[0]*p-u[1]*r, z+u[1]*p+u[0]*r); sideprism('steel', [q(1.8, -.35), q(5.1, -.2), q(5.1, .2), q(1.8, .35)], w-1.4, .25, .06)
    mw = prism('poly', [(7.2, 2.), (8.2, 3.4), (8.2, 5.), (17, 5), (17, 3.4), (17.8, 2.), (16.2, 2.6), (9., 2.6)], 4.7, .28, seg=3); text('mark', '60 CPS', 15.4, 3.5, .8, 2.38, False)
    rgrip('poly'); trig('steel', 7., 4.); sling(-9.2, 6.4)
    # crosse à tube et appui
    cyl('steel', -20, -12, 10.2, 1.35, n=32)
    for i in range(5): pipe('steel', -14.6-i*.0+i*.42, -14.4+i*.42, 10.2, 1.5, 1.2, n=32, bevel=.04)
    st = prism('shell', [(-15, 12.6), (-27, 13), (-29.6, 11.6), (-29.6, 1), (-27, .2), (-24, 5.8), (-15, 7.6)], 3.8, .6, seg=4); cut(st, prism('dark', [(-21.6, 7.3), (-27.4, 7.5), (-27.4, 3.4), (-26.8, 2.6), (-24.6, 6.4)], 6, 0)); groove(st, 3.8, [(-16.2, 8.4), (-20.4, 8.4), (-21.2, 9.), (-28.6, 9.)], [(-28.6, 11.2), (-28.6, 1.6)], [(-16.2, 12.), (-26.6, 12.3)])
    sideprism('glow', [(-17, 9.65), (-27, 9.95), (-27, 10.35), (-17, 10.05)], 3.8, .07); text('mark', 'MK3', -23.4, 10.8, .95, 1.93, False); text('mark', 'MK3', -26.4, 10.8, .95, 1.93, True)
    screw(-16.1, 9.4, .34, 3.95); screw(-28.1, 8., .34, 3.95); rivets([(-28., 2.2), (-20.6, 7.7)], 3.8); loft('rubber', [(-16.4, octo(3.2, 12.3, 13.1, .4)), (-26., octo(3.2, 12.6, 13.5, .4))], .22, 3); pad(-29.4, .9, 12., 3.7); sling(-27.4, .9)
    toprail2('steel', -9, 22, 13.); rds(2, 14, 'poly', 'CYC')
HD2['cyclone-mk3'] = (cyclone_hd, {'rubber': (.012, .012, .013), 'mark': (.42, .52, .60), 'brass': (.62, .36, .10), 'label': (.62, .50, .05), 'copper': (.46, .17, .045)})

def cmag(mat, x, w, z, length, t, curve, lab, rib='poly', n=12, k0=.3, shells=7):
    """Chargeur courbe : corps, nervures, fenêtre et cartouches, talon."""
    F, B = [], []
    def fr(k): a = math.atan(2*curve*k/length); u = (math.cos(a), math.sin(a)); return lambda p, r: (x+curve*k*k+u[0]*p-u[1]*r, z-length*k+u[1]*p+u[0]*r)
    for i in range(n+1): q = fr(i/n); F.append(q(w/2, 0)); B.append(q(-w/2, 0))
    o = prism(mat, F+B[::-1], t, .34, seg=3); cut(o, prism('dark', [fr(k0+(.9-k0)*i/8)(w*.4, 0) for i in range(9)]+[fr(.9-(.9-k0)*i/8)(w*.14, 0) for i in range(9)], t+2, 0)); prism('dark', [fr(k0-.03+(.95-k0)*i/8)(w*.44, 0) for i in range(9)]+[fr(.92-(.95-k0)*i/8)(w*.08, 0) for i in range(9)], t-.5, 0)
    for i in range(shells): q = fr(k0+.05+(.8-k0)*i/max(1, shells-1)); h = min(.24, (.8-k0)*length/shells*.36); prism('brass', [q(w*.12, -h), q(w*.36, -h), q(w*.41, 0), q(w*.36, h), q(w*.12, h)], t-.16, .06)
    for i in range(6): q = fr(.2+i*.125); sideprism(rib, [q(-w*.42, -.17), q(w*.04, -.17), q(w*.04, .17), q(-w*.42, .17)], t, .1, .05)
    q = fr(1); prism('poly', [q(-w/2-.35, -.9), q(w/2+.35, -.9), q(w/2+.35, .35), q(-w/2-.35, .35)], t+.6, .26, seg=3); p = q(0, -.25); pin('steel', p[0], p[1], .26, t+.72, 12, .05)
    p = fr(.1)(w*.38, 0); text('mark', lab, p[0], p[1], .5, t/2+.02, False)
def scope2(x0, x1, z, r, bell, zr, lab='6-24x50'):
    """Lunette : corps tourné, tourelles crantées, colliers vissés ; mêmes cotes que scope()."""
    SIGHT['SightLens'] = (x0, z); L = x1-x0; e = r*1.32; a, b, c, d = x0+L*.13, x0+L*.2, x1-L*.32, x1-L*.2; m = x0+L*.42
    turn('poly', [(x0, e*.8), (x0, e), (a, e), (b, r), (c, r), (d, bell), (x1, bell), (x1, bell*.86), (x1-1.6, bell*.84), (x1-1.6, .2), (x0+1.2, .2), (x0+1.2, e*.8)], z, n=48, bevel=.1)
    cyl('lens', x1-1.62, x1-1.3, z, bell*.845, n=40); cyl('lens', x0+1., x0+1.3, z, e*.81, n=32); pipe('glow', x1-1.32, x1-1.18, z, bell*.85, bell*.74, n=40, bevel=0); pipe('accent', x1-1.9, x1-1.1, z, bell+.1, bell*.9, n=48, bevel=.06); pipe('rubber', x0-.35, x0+.9, z, e+.14, e*.82, n=40, bevel=.1)
    for i in range(20): t = i*math.pi/10; cyl('dark', a-1.9, a-.5, z+(e+.01)*math.sin(t), .11, y=(e+.01)*math.cos(t), n=6)
    pipe('steel', a-2.1, a-1.98, z, e+.09, r, n=40, bevel=.02); pipe('steel', a-.42, a-.3, z, e+.09, r, n=40, bevel=.02); cyl('poly', m-1.9, m+1.9, z, r+.38, n=40, bevel=.16)
    def turret(p, d):
        p, d = Vector(p), Vector(d); u = Vector((1, 0, 0)); v = d.cross(u); tube('poly', [p, p+d*.9], .95, 28, 1, None, False); tube('steel', [p+d*.9, p+d*1.], 1.02, 28, 1, None, False); tube('poly', [p+d*1., p+d*1.9], .98, 28, 1, None, False); tube('steel', [p+d*1.9, p+d*2.], .5, 20, 1, None, False)
        for i in range(16): t = i*math.pi/8; o = (u*math.cos(t)+v*math.sin(t))*.97; tube('dark', [p+o+d*1.1, p+o+d*1.8], .09, 5, 1, None, False)
        for i in range(8): t = i*math.pi/4+.2; o = (u*math.cos(t)+v*math.sin(t))*.93; tube('mark', [p+o+d*.62, p+o+d*.85], .045, 4, 1, None, False)
    turret((m, 0, z+r+.1), (0, 0, 1)); turret((m, -r-.1, z), (0, -1, 0)); turret((m, r+.1, z), (0, 1, 0))
    for q in (x0+L*.27, x0+L*.6):
        prism('steel', [(q-1.1, zr-.3), (q+1.1, zr-.3), (q+1.1, zr+.6), (q+.8, zr+1.1), (q+.8, z), (q-.8, z), (q-.8, zr+1.1), (q-1.1, zr+.6)], 2.3, .16, seg=2); pipe('steel', q-.8, q+.8, z, r+.36, r-.1, n=40, bevel=.12)
        for s in (-1, 1): box('steel', q-.8, q+.8, z-.42, z+.42, .75, .1, s*(r+.5))
        for k in (-.42, .42): pin('steel', q+k, z+.0, .24, 2*(r+.93), 12, .05); pin('dark', q+k, z, .12, 2*(r+.95), 6, 0)
        pin('steel', q, zr+.1, .5, 3., 6, .08); pin('steel', q, zr+.1, .24, 3.4, 12, .05)
    wraptext('mark', lab, x1-2.3, z-.25, .7, bell+.02, z)
def bipod(x0, x1, z0, z1, w):
    """Bipied replié : jambes tubulaires télescopiques, crans, pieds caoutchouc ; x1 = pivot."""
    for s in (-1, 1):
        y = s*w; p, q = Vector((x1, y, z1)), Vector((x0, y, z0)); d = q-p; tube('steel', [p, p+d*.58], .46, 16, 1, None, False); tube('steel', [p+d*.5, p+d*.93], .32, 14, 1, None, False); tube('poly', [p+d*.52, p+d*.6], .62, 20, 1, None, False); tube('rubber', [p+d*.9, p+d], .58, 18, 1, None, False); ball('steel', *(p+d*.56+Vector((0, s*.6, 0))), .22, 10, 8)
        for i in range(5): t = .64+i*.05; tube('dark', [p+d*t, p+d*(t+.012)], .335, 14, 1, None, False)
def bolthandle(x, z, w, l=3.2):
    """Culasse manuelle à droite."""
    cyl('steel', x-1., x+1., z, .8, y=-w*.2, n=24, bevel=.1); tube('steel', [(x, -w*.3, z), (x-.2, -w/2-l*.35, z-.25), (x-.7, -w/2-l*.8, z-1.2)], .34, 14, 6); ball('poly', x-.85, -w/2-l*.98, z-1.55, .85, 24, 16)
def smag(x0, x1, z0, z1, t, lab):
    """Petit chargeur droit de fusil de précision."""
    o = prism('poly', [(x0, z1), (x1, z1), (x1+.2, z0+.6), (x0+.2, z0+.6)], t, .26, seg=3); groove(o, t, frame_(x0+.8, z0+1.5, x1-.6, z1-1.6, .4)); prism('poly', [(x0-.2, z0+.8), (x1+.5, z0+.8), (x1+.5, z0), (x0-.2, z0)], t+.5, .22, seg=3)
    for i in range(4): sides('steel', x0+1.3+i*1.2, x0+1.8+i*1.2, z0+2., z1-2.1, t, .08, .03)
    text('mark', lab, x1-.6, z0+1., .5, t/2+.02, False)

def hornet_hd():
    # deux coques jaunes serrées sur un châssis noir
    up = prism('accent', [(-11.4, 9.1), (-9, 12), (20, 12), (23.5, 9.8), (23.5, 9.1)], 4.9, .55, seg=4); lo = prism('accent', [(-11, 7.8), (23.5, 7.8), (23.5, 7.2), (21, 4.2), (-6, 3.6), (-11, 5)], 4.9, .6, seg=4); md = prism('poly', [(-11.8, 7.2), (24.2, 7.2), (24.2, 9.7), (-11.8, 9.7)], 4.5, .2, seg=2)
    port(up, 4.4, 11.4, 9.75, 11.35, 4.9); groove(up, 4.9, [(-8.4, 10.), (-6.6, 11.3), (2.6, 11.3)], frame_(13.4, 9.9, 20.2, 11.3, .4)); groove(lo, 4.9, [(-10., 7.1), (22.6, 7.1)], [(5.4, 4.1), (5.4, 7.)], [(14.6, 4.2), (14.6, 7.)])
    sides('glow', -8, 3, 8.25, 8.65, 4.5, .07); sides('glow', 12, 22.6, 8.25, 8.65, 4.5, .07)
    for x in (-9.6, 5.2, 7.4, 9.6): box('steel', x-.35, x+.35, 7.9, 9., 4.66, .08)
    for i in range(4): x = -8.3+i*2.3; sideprism('dark', [(x, 4.9), (x+1.15, 4.9), (x+2., 6.7), (x+.85, 6.7)], 4.9, .05)
    for i in range(3): x = 15.4+i*2.1; sideprism('dark', [(x, 5.), (x+1.05, 5.), (x+1.75, 6.7), (x+.7, 6.7)], 4.9, .05)
    for x, z in ((-6.8, 10.5), (21., 10.2), (12.3, 10.6), (13.2, 5.)): screw(x, z, .46, 5.02)
    rivets([(-9.2, 5.6), (22., 6.4), (19.6, 11.), (19.6, 10.2)], 4.9); text('mark', 'HORNET', 11.2, 10.1, 1.1, 2.47, False); text('dark', 'PDW', 19.2, 10.2, .8, 2.47, False); text('dark', 'PDW', 14.6, 10.2, .8, 2.47, True)
    marks(1.4, 5.7, 4.9); warn(-3.4+.8, 9.95, '9x30 MM', 4.9, 2.6); bolt(14.6, 10.6, 4.9, 1, 1.4); prism('steel', [(6.2, 4.), (7.3, 3.8), (7.6, 5.8), (6.3, 6.)], 5.2, .12, seg=2)
    # canon, frein à fentes
    pipe('steel', 22, 26, 8.6, 1.05, .6, n=32); cyl('steel', 23.8, 25., 8.6, 1.5, n=6, bevel=.1); mz = pipe('poly', 25, 31, 8.6, 1.9, .85, n=44, bevel=.18); cut(mz, *[box('dark', 26.3+i*1.5, 27.1+i*1.5, 8.1, 9.1, 6, 0) for i in range(3)], *[box('dark', 26.3+i*1.5, 27.1+i*1.5, 9., 12, 1., 0) for i in range(3)])
    for i in range(16): a = i*math.pi/8; cyl('dark', 25.2, 25.9, 8.6+1.86*math.sin(a), .13, y=1.86*math.cos(a), n=6)
    pipe('steel', 30.4, 30.7, 8.6, 1.96, 1., n=44, bevel=.03)
    # poignée avant à rainures, chargeur, puits
    fg = prism('poly', [(16., 4.8), (20.9, 4.8), (20.3, 2.6), (20.6, 1.4), (20., .2), (20.2, -1.), (19.8, -2.6), (18.6, -3.5), (17, -2.7), (16.6, 1.)], 3., .75, seg=4); sideprism('rubber', [(17.3, 2.8), (19.6, 2.8), (19.3, -1.9), (18.4, -2.5), (17.5, -1.9)], 3., .12, .1); screw(18.4, 3.8, .36, 3.12)
    mw = prism('poly', [(7.6, 5), (14., 5), (13.9, 2.2), (13.4, 1.6), (7.9, 1.8), (7.3, 2.4)], 4., .34, seg=3); groove(mw, 4., [(7.7, 2.7), (13.6, 2.6)]); cmag('poly', 10.6, 4.4, 5, 16, 2.7, 1.2, '40', 'accent', 12, .34, 9)
    rgrip('poly'); trig('poly', 7.4, 4.2)
    # crosse à deux tiges
    for s in (-1, 1):
        cyl('steel', -20.6, -8, 10.3, .42, y=s*1.7, n=18, bevel=.05)
        for i in range(5): cyl('dark', -18.6+i*1.5, -18.2+i*1.5, 10.3, .43, y=s*1.7, n=18)
    box('steel', -12.6, -11.2, 9.7, 10.95, 4.4, .16); st = prism('poly', [(-19.6, 11.7), (-21.6, 11.9), (-22.6, 10.9), (-22.6, 1.8), (-21.6, 1), (-20, 1.8), (-20.2, 7.6), (-19.6, 9.)], 4.2, .5, seg=4); groove(st, 4.2, [(-20.9, 11.), (-20.9, 2.2)]); cut(st, prism('dark', [(-21.9, 6.8), (-20.9, 6.8), (-20.9, 3.), (-21.9, 2.6)], 8, 0)); pad(-22.4, 1.4, 11.2, 4.); screw(-20.5, 9.9, .36, 4.35); sling(-21.2, 1.3)
    toprail2('steel', -7, 20, 11.85); rds(2, 12.8, 'poly', 'HNT')

HD2['hornet-pdw'] = (hornet_hd, {'rubber': (.012, .012, .013), 'mark': (.55, .55, .52), 'brass': (.62, .36, .10), 'label': (.70, .68, .62)})

def storm_hd():
    up = loft('shell', [(-10.6, octo(3.9, 7.4, 12.2, .9)), (-8.4, octo(4.8, 6.4, 13., 1.1)), (26, octo(4.8, 6.4, 13., 1.1)), (30, octo(4., 7.2, 12.2, 1.))], .22, 3); lo = prism('shell', [(-8.6, 6.9), (-6, 4.), (14, 4), (16, 6.9)], 4.3, .34, seg=3)
    port(up, 2., 9.4, 8.7, 10.9, 4.8); cut(up, box('dark', 2., 9.4, 8.7, 10.9, .35, 0, 2.4)); box('steel', 2.4, 9., 9.1, 10.5, .16, .05, 2.26); text('mark', 'STORM-9', 8.7, 9.45, .95, 2.35, False)
    groove(up, 4.8, [(.6, 6.9), (.6, 12.6)], [(10.8, 6.9), (10.8, 12.6)], [(-7.6, 8.55), (-.2, 8.55)], [(16.4, 7.2), (15.4, 8.6), (11.6, 8.6)]); groove(lo, 4.3, [(.6, 6.2), (15., 6.2)], [(5.9, 4.1), (5.9, 6.1)])
    fr = prism('accent', [(12, 9.4), (31, 9.4), (32.4, 10.6), (30, 13.4), (14, 13.4)], 5.3, .5, seg=4); groove(fr, 5.3, [(14.6, 12.5), (29.2, 12.5)], [(28.8, 9.6), (29.8, 10.8), (28.4, 13.2)]); bk = prism('accent', [(-10.9, 9), (-2, 9), (0, 11), (-1.6, 13.3), (-8.4, 13.3), (-11, 11.4)], 5.2, .45, seg=4); groove(bk, 5.2, [(-9.6, 9.8), (-2.6, 9.8), (-1.4, 11.), (-2.4, 12.4), (-8., 12.4)])
    sideprism('glow', [(14.5, 10.9), (27.8, 10.9), (28.2, 11.35), (14.9, 11.35)], 5.3, .07); sides('glow', -8.4, -3., 10.8, 11.2, 5.2, .07)
    for i in range(4): sideprism('dark', [(15.4+i*2.6, 7.), (17+i*2.6, 7.), (17.9+i*2.6, 8.7), (16.3+i*2.6, 8.7)], 4.8, .06)
    for i in range(4): sideprism('dark', [(16+i*.7, 11.7), (16.35+i*.7, 11.7), (16.6+i*.7, 12.2), (16.25+i*.7, 12.2)], 5.3, .05)
    for x, z, w in ((-5.4, 5.3, 4.42), (12.2, 7.6, 4.95), (13.4, 5.2, 4.42), (30., 10.4, 5.42), (13.6, 10.1, 5.42), (-9.8, 10.2, 5.32)): screw(x, z, .44, w)
    rivets([(26.6, 8.), (-.6, 7.4), (9.9, 12.), (1.3, 12.), (1.3, 7.4)], 4.8); marks(-2.6, 5.2, 4.3); bolt(-6.9, 7.3, 4.8, 1, 1.3); warn(-1.5, 7.6, 'CAL 9 MM SILENCE', 4.8, 4.5); text('mark', '09', 26.4, 9.65, .9, 2.67, False); text('mark', '09', 15.6, 9.65, .9, 2.67, True)
    # silencieux monobloc : chambres, ailettes, embout percé
    pipe('steel', 29.6, 33, 9.6, 1.15, .6, n=32); cyl('steel', 31., 32.2, 9.6, 1.7, n=8, bevel=.1); pipe('poly', 32, 46, 9.6, 2.1, .9, n=48, bevel=.22)
    for i in range(4): pipe('steel', 34+i*3, 34.7+i*3, 9.6, 2.26, 1.6, n=48, bevel=.08)
    for i in range(3):
        for j in range(10): a = j*math.pi/5+.15; cyl('dark', 35.2+i*3, 36.6+i*3, 9.6+2.06*math.sin(a), .16, y=2.06*math.cos(a), n=8)
    for j in range(6): a = j*math.pi/3; cyl('dark', 45.6, 46.02, 9.6+1.5*math.sin(a), .2, y=1.5*math.cos(a), n=10)
    pipe('accent', 44.4, 44.8, 9.6, 2.16, 1.6, n=48, bevel=.03)
    # poignées, puits et chargeur long
    prism('poly', [(19.2, 6.8), (25.8, 6.8), (25., 4.2), (25., 2.9), (24.3, 1.7), (24.2, .2), (22.6, -.7), (21, .1), (20.4, 3.)], 3.1, .75, seg=4); sideprism('rubber', [(21.4, 5.), (24.2, 5.), (23.6, 1.), (22.6, .3), (21.6, 1.)], 3.1, .12, .1); screw(22.8, 6., .34, 3.22)
    mw = prism('poly', [(6.4, 6), (16, 6), (15.6, 2.4), (15., 1.7), (7., 1.9), (6.5, 2.6)], 4.7, .36, seg=3); groove(mw, 4.7, frame_(7.4, 2.8, 15., 5.4, .5)); text('mark', '9 MM', 14.3, 3.7, .95, 2.37, False); rivets([(8., 4.1)], 4.7); cmag('steel', 10.8, 6.6, 5.4, 21, 3.3, 2.4, '32', 'dark', 14, .28, 9)
    rgrip('poly'); trig('poly', 6.6, 4.2)
    for s in (-1, 1): cyl('steel', -24, -10, 10.9, .55, y=s*.75, n=20, bevel=.05)
    for i in range(5): pin('dark', -12.4-i*1.15, 10.9, .2, 2.66, 10, 0)
    st = prism('poly', [(-18, 12.4), (-25, 12.6), (-26.6, 11.4), (-26.6, 2), (-24.6, 1.2), (-23, 7), (-18, 9.4)], 3.5, .6, seg=4); groove(st, 3.5, [(-19., 10.1), (-23.6, 8.2), (-25.6, 2.4)], [(-19, 11.7), (-25.4, 11.8)]); pad(-26.4, 1.6, 12., 3.3); screw(-19.4, 10.9, .36, 3.65); sideprism('accent', [(-20.6, 10.5), (-24.8, 10.5), (-24.8, 11.2), (-20.6, 11.2)], 3.5, .06, .03); sling(-25.4, 1.4); rivets([(-25.6, 4.)], 3.5)
    toprail2('steel', -7, 13, 12.9); rds(3, 13.8, 'poly', 'STM')
HD2['storm-9'] = (storm_hd, {'rubber': (.012, .012, .013), 'mark': (.55, .60, .66), 'brass': (.62, .36, .10), 'label': (.60, .62, .64)})

def eclipse_hd():
    ch = prism('shell', [(-14, 5), (10, 4.2), (34, 6.4), (37, 8), (34, 9.6), (-14, 9.6)], 4.6, .7, seg=4); rc = loft('steel', [(-13, octo(2.8, 9.4, 11.4, .5)), (-11.8, octo(3.7, 9., 12.05, .6)), (29.6, octo(3.7, 9., 12.05, .6)), (31.4, octo(3., 9.4, 11.8, .6))], .14, 2)
    port(rc, 6, 15, 10.05, 11.55, 3.7); groove(rc, 3.7, [(-11, 10.85), (3.6, 10.85), (4.4, 11.3), (4.4, 11.8)], [(17., 9.3), (17., 11.9)], frame_(18.6, 10., 27.6, 11.6, .4)); text('mark', 'ECLIPSE SR', 15.4, 10.3, .95, 1.87, False)
    groove(ch, 4.6, [(-12.4, 8.7), (33.2, 8.9)], [(-2.8, 5.), (-1.2, 6.5), (16, 6.7)], [(18.4, 5.6), (19.4, 7.)]); sideprism('glow', [(-10, 7.1), (32, 7.95), (32, 8.3), (-10, 7.45)], 4.6, .07)
    sideprism('accent', [(-12, 5.8), (-3, 5.6), (-1.6, 6.6), (-12, 6.7)], 4.6, .1, .05); sideprism('accent', [(20, 8.6), (33, 8.9), (33.8, 9.4), (20, 9.5)], 4.6, .1, .04)
    for i in range(5): sideprism('dark', [(20.4+i*2., 6.), (21.5+i*2., 6.1), (22.1+i*2., 7.2), (21.+i*2., 7.1)], 4.6, .05)
    # croissants gravés le long du fût, vis, repères
    for i in range(5):
        x, z = 3.+i*3., 5.6; sideprism('trim', [(x+.62*math.cos(t), z+.62*math.sin(t)) for t in [math.radians(50+j*26) for j in range(11)]]+[(x+.24+.5*math.cos(t), z+.05+.5*math.sin(t)) for t in [math.radians(296-j*24) for j in range(10)]], 4.6, .05)
    for x, z, w in ((-12.6, 7.7, 4.72), (30.6, 7.2, 4.72), (17.6, 8.3-.0, 4.72), (-9.4, 11., 3.82), (28.6, 10.8, 3.82)): screw(x, z, .42, w)
    marks(-4.6, 9.85, 3.7, ()); warn(-3.6+.0, 5.75-.05, 'CAL .338', 4.8, 3.)
    # crosse : anneau, croissant de cristal, volutes
    x, z = -25.4, 6.2; rg = ring('shell', x, z, 5.2, 7.4, 3.6, 64, .5, ); ring('trim', x, z, 4.95, 5.35, 3.1, 56, .1); ring('glow', x, z, 4.6, 4.8, 1.6, 56, 0); ring('accent', x, z, 6.1, 6.35, 3.72, 56, .04)
    A = [(x+4.2*math.cos(t), z+4.2*math.sin(t)) for t in [math.radians(50+i*13) for i in range(21)]]; B = [(x+1.5+3.35*math.cos(t), z+.4+3.35*math.sin(t)) for t in [math.radians(298-i*12.5) for i in range(20)]]; prism('glow', A+B, 1.5, .25, seg=2)
    for i in range(12):
        a = i*math.pi/6+.26; p = (x+6.75*math.cos(a), z+6.75*math.sin(a)); pin('trim', *p, .22, 3.74, 10, .05)
    prism('shell', [(-13, 5), (-19, 3.6), (-19.6, 8), (-19, 11), (-13, 11.4)], 4., .5, seg=3); bs = prism('shell', [(-31, 12.4), (-36.6, 12.8), (-38, 11.6), (-38, -2.4), (-36.4, -3.2), (-32.4, 0), (-32.8, 6)], 3.6, .6, seg=4); groove(bs, 3.6, [(-34.2, 11.6), (-36.8, 11.6), (-36.8, -1.6)]); pad(-37.8, -2.8, 12., 3.5); screw(-34.6, 9.4, .4, 3.72); screw(-35., .6, .4, 3.72)
    ck = prism('accent', [(-14, 11), (-24, 13), (-33, 12.6), (-33, 14), (-24, 14.6), (-14, 13)], 2.9, .45, seg=4); groove(ck, 2.9, [(-15.4, 12.), (-24, 13.7), (-32, 13.4)]); text('mark', 'SR', -15., 8.4, 1.3, 2.02, False); sling(-34.4, -.9)
    # canon à anneaux, frein évasé
    turn('steel', [(30, .3), (30, 1.4), (34, 1.4), (78, 1.05), (78, .3)], 10.6, n=36)
    for i in range(5):
        q = 36+i*8; turn('accent', [(q, 1.1), (q, 1.75), (q+.4, 1.95), (q+1.2, 1.95), (q+1.6, 1.75), (q+1.6, 1.1)], 10.6, n=40, bevel=.06); pipe('trim', q-.25, q, 10.6, 1.6, 1.1, n=36, bevel=.04); pipe('glow', q+1.65, q+2., 10.6, 1.55, 1., n=36, bevel=0); pipe('trim', q+2., q+2.25, 10.6, 1.7, 1., n=36, bevel=.04)
        for j in range(8): a = j*math.pi/4; cyl('dark', q+.5, q+1.1, 10.6+1.93*math.sin(a), .13, y=1.93*math.cos(a), n=6)
    mz = turn('poly', [(75, 1.), (75, 1.8), (86, 2.3), (86, 1.1), (76.5, 1.)], 10.6, n=48, bevel=.12); cut(mz, *[box('dark', 77.2+i*2., 78.3+i*2., 10., 11.2, 7, 0) for i in range(3)]); pipe('glow', 83.4, 83.8, 10.6, 2.27, 1.2, n=48, bevel=0); pipe('trim', 85.3, 85.7, 10.6, 2.36, 1.2, n=48, bevel=.05); pipe('trim', 75.4, 75.8, 10.6, 1.92, 1.2, n=48, bevel=.05)
    rgrip('poly', 'trim'); trig('accent', 8., 4.7); smag(9.1, 16.3, -2., 5., 2.9, '5 CPS'); prism('shell', [(8.6, 5.4), (17., 5.6), (16.8, 3.2), (8.9, 3.)], 3.6, .25, seg=3)
    bipod(18.4, 33.4, 3., 5.8, 2.); box('steel', 31.4, 34.6, 4.8, 7, 4.9, .3); pin('steel', 33.4, 5.8, .5, 5.3, 20, .1, 2); bolthandle(1.4, 10.6, 3.7); toprail2('steel', -11, 28, 11.95); scope2(-10, 26, 16.6, 1.6, 2.7, 12.6)
HD2['eclipse-sr'] = (eclipse_hd, {'rubber': (.012, .012, .013), 'mark': (.60, .52, .70), 'brass': (.62, .36, .10), 'label': (.52, .40, .62), 'trim': (.40, .26, .20), 'lens': (.12, .03, .22)})

def irons2(rear, front, zr, zf, top, gap=.5, post=.3):
    """Hausse réglable et guidon protégé ; mêmes repères que irons()."""
    box('steel', rear-1.2, rear+1.2, zr-.1, top-1., 2.7, .12)
    for s in (-1, 1):
        prism('steel', [(rear-.9, top-1.2), (rear+.9, top-1.2), (rear+.6, top), (rear-.7, top)], .75, .07, s*(gap+.375), seg=2); box('glow', rear-.8, rear-.68, top-.55, top-.25, .28, 0, s*(gap+.375))
        for i in range(3): box('dark', rear-.95-.0, rear-.75, top-.95-i*.0+i*.14-.3, top-.9+i*.14-.3, 2., 0) if s > 0 else None
    pin('steel', rear+.2, zr+.35, .36, 3.1, 16, .06, 2); pin('dark', rear+.2, zr+.35, .07, 3.14, 6, 0)
    prism('steel', [(front-1.1, zf-.1), (front+1.1, zf-.1), (front+.8, zf+.6), (front+.4, top), (front-.4, top), (front-.9, zf+.6)], post*2, .05, seg=2); box('steel', front-1.3, front+1.3, zf-.15, zf+.35, 1.5, .1); box('glow', front-.62, front-.38, top-.42, top-.04, post*1.4, 0)
    SIGHT['SightRear'] = (rear, top-.12); SIGHT['SightFront'] = (front, top-.12)

def phantom_hd():
    ch = prism('shell', [(-12, 4.4), (22, 4.4), (40, 6.2), (42, 7.6), (40, 9.2), (-12, 9.2)], 5., .7, seg=4); rc = loft('steel', [(-10.6, octo(3., 9.2, 11.3, .5)), (-9.4, octo(4., 8.8, 12.05, .65)), (21.6, octo(4., 8.8, 12.05, .65)), (23, octo(3.4, 9.2, 11.8, .6))], .14, 2)
    port(rc, 6, 15, 10.05, 11.55, 4.); groove(rc, 4., [(-8.4, 10.2), (3.8, 10.2), (4.6, 11.1), (4.6, 11.8)], [(16.6, 9.2), (16.6, 11.9)]); text('mark', 'PHANTOM', 15.2, 10.3, .95, 2.02, False); text('mark', 'L115', 21., 10.3, .8, 2.02, False)
    groove(ch, 5., [(-10.6, 8.6), (1.4, 8.6)], [(3., 8.6), (38.4, 8.7)], [(-1.4, 4.8), (.4, 6.4), (15.6, 6.4)]); sideprism('glow', [(4, 6.85), (36, 7.7), (36, 8.05), (4, 7.25)], 5., .07); ap = prism('accent', [(-9, 5.4), (0, 5.4), (1.4, 8.2), (-8, 8.2)], 5.2, .12, seg=2); groove(ap, 5.2, [(-7.6, 6.1), (-.6, 6.1), (.2, 7.6)])
    for i in range(6):
        x = 18.4+i*2.9; sideprism('dark', [(x, 5.3+i*.09), (x+1.5, 5.4+i*.09), (x+2.1, 6.4+i*.09), (x+.6, 6.3+i*.09)], 5., .05)
    for x, z, w in ((-10.6, 7., 5.12), (3., 5.4, 5.12), (39.4, 7.6, 5.12), (-7.6, 11., 4.12)): screw(x, z, .46, w)
    rivets([(5., 5.4), (14.8, 5.3), (-6.6, 7.4)], 5.05); text('mark', '.338 LM', -1.2, 6.45, .85, 2.62, False); marks(-5., 9.8, 4., (('S', .75),))
    # crosse à trou de pouce, joue réglable
    st = prism('shell', [(-11, 4.4), (-11, 9.2), (-20, 11.6), (-39, 11.8), (-41, 10.8), (-41, -1), (-38, -2), (-32, .4), (-24, 1.2), (-17, 2.8)], 4., .75, seg=4); cut(st, prism('dark', [(-20., 7.4), (-32.6, 7.2), (-34.4, 5.5), (-32.8, 3.9), (-21., 5.3), (-19.2, 6.3)], 8, 0)); groove(st, 4., [(-14., 8.8), (-20.6, 10.6), (-36.6, 10.7)], [(-37.4, 9.6), (-37.4, -.6)], [(-14, 4.9), (-23., 3.2), (-32., 2.4)])
    sideprism('glow', [(-22, 9.), (-36, 9.2), (-36, 9.55), (-22, 9.35)], 4., .07); ck = prism('accent', [(-22, 11.9), (-36, 12.1), (-36, 13.2), (-34.6, 13.8), (-23.6, 13.6)], 3.2, .5, seg=4); groove(ck, 3.2, [(-23.4, 12.6), (-35, 12.7)])
    for x in (-25, -33): pin('steel', x, 11.9, .34, 2.2, 16, .05); box('steel', x-.4, x+.4, 11.2, 12.4, 1.2, .08)
    pin('steel', -29, 10.7, .62, 4.5, 20, .12, 2); pin('dark', -29, 10.7, .3, 4.56, 6, 0); pad(-40.8, -1.2, 11.2, 3.9); screw(-39., 7.4, .4, 4.12); screw(-39., 1., .4, 4.12); sling(-35.6, -.9); sling(17.2, 4.5)
    prism('poly', [(-33.6, .2), (-38.6, -1.9), (-38.6, -3.), (-36.8, -3.2), (-33.8, -1.)], 2.2, .35, seg=3)
    # canon lourd cannelé, frein trois chambres
    turn('steel', [(22, .3), (22, 1.95), (33, 1.75), (34, 1.5), (78, 1.2), (78, .3)], 10.4, n=40)
    for i in range(8): a = i*math.pi/4; tube('dark', [(38, 1.42*math.cos(a), 10.4+1.42*math.sin(a)), (68, 1.24*math.cos(a), 10.4+1.24*math.sin(a))], .24, 6, 1, None, False)
    for q in (35.4, 70.4): pipe('accent', q, q+.7, 10.4, 1.62, 1.1, n=40, bevel=.08)
    mz = pipe('poly', 73, 84, 10.4, 2.1, .95, n=48, bevel=.2); cut(mz, *[prism('dark', [(75+i*2.6, 9.6), (76.5+i*2.6, 9.6), (77.+i*2.6, 11.2), (75.5+i*2.6, 11.2)], 7, 0) for i in range(3)]); pipe('glow', 82.2, 82.6, 10.4, 2.14, 1.2, n=48, bevel=0); cyl('steel', 72., 73.1, 10.4, 1.8, n=8, bevel=.1); pipe('steel', 83.4, 83.8, 10.4, 2.18, 1.1, n=48, bevel=.05)
    for i in range(12): a = i*math.pi/6; cyl('dark', 73.4, 74.4, 10.4+2.07*math.sin(a), .13, y=2.07*math.cos(a), n=6)
    rgrip('poly'); trig('steel', 7.9, 4.6); smag(8.6, 16.8, -3., 5., 3., '10 CPS'); prism('shell', [(8., 5.4), (17.6, 5.4), (17.4, 3.), (8.3, 2.9)], 3.9, .28, seg=3); bolthandle(.4, 10.4, 4.)
    bipod(17.2, 39., 3.1, 5.8, 2.3); box('steel', 37, 40.6, 4.6, 7, 5.3, .32); pin('steel', 39., 5.8, .55, 5.7, 20, .1, 2); toprail2('steel', -9, 22, 11.95); scope2(-13, 25, 17.2, 1.75, 3.1, 12.6, '8-32x56')
HD2['phantom-l115'] = (phantom_hd, {'rubber': (.012, .012, .013), 'mark': (.55, .50, .62), 'brass': (.62, .36, .10), 'label': (.52, .46, .60), 'lens': (.10, .03, .20)})

def devastator_hd():
    bd = prism('shell', [(-12, 4), (18, 4), (22, 6), (22, 13.4), (-8, 13.4), (-13, 10)], 6.4, .8, seg=4); ap = prism('accent', [(-9, 9.6), (15, 9.6), (18, 11.6), (17, 14), (-7, 14), (-10.4, 11.4)], 6.9, .5, seg=4)
    port(ap, 3., 12., 10.3, 12.6, 6.9); groove(bd, 6.4, [(-11., 8.6), (8.8, 8.6), (10.2, 9.4)], [(-10.6, 5.), (9.6, 5.), (11., 6.2)], [(20.6, 6.6), (20.6, 12.6)]); groove(ap, 6.9, [(-8.4, 10.5), (1.6, 10.5), (1.6, 13.2)], [(13.4, 10.2), (15.8, 11.8), (15.2, 13.2)]); text('mark', 'DEVASTATOR', 12.6, 10.9, 1.05, 3.47, False)
    sides('glow2', -9.6, 2, 6.2, 6.6, 6.4, .07); sides('glow2', -8, .4, 11.6, 12., 6.9, .07)
    for x, z, w in ((-10.6, 9.4-.2, 6.52), (7.6, 6.3, 6.52), (20., 7.6, 6.52), (20., 12., 6.52), (-8.8, 12.6, 7.02), (15.4, 12.8, 7.02), (3.6, 7.6, 6.52)): screw(x, z, .55, w)
    rivets([(-11.2, 7.6), (-3.6, 7.6), (0., 13.3), (14.2, 10.4)], 6.45, .24); marks(-6.6, 7.6, 6.4, (('S', .85),))
    # réacteur hexagonal : grille, cœur bleu, boulons
    h = lambda r, a=0.: [(14.4+r*math.cos(i*math.pi/3+a), 7+r*math.sin(i*math.pi/3+a)) for i in range(6)]
    fr = prism('poly', h(3.1), 7.1, .22, seg=3); cut(fr, prism('dark', h(2.35), 9, 0)); prism('steel', h(2.5), 6.5, 0); pin('glow', 14.4, 7, 1.95, 6.8, 32, .15, 2)
    for i in range(6):
        a = i*math.pi/3; u = (math.cos(a), math.sin(a)); q = lambda p, r: (14.4+u[0]*p-u[1]*r, 7+u[1]*p+u[0]*r); sideprism('steel', [q(.5, -.2), q(2.35, -.13), q(2.35, .13), q(.5, .2)], 6.9, .12, .04); pin('steel', *q(2.72, 0), .2, 7.24, 6, .04)
    pin('steel', 14.4, 7, .72, 7.2, 24, .1, 2); pin('glow2', 14.4, 7, .34, 7.3, 16, 0)
    # deux canons, brides boulonnées, cache-flammes
    for s in (-1, 1):
        y = s*1.95; pipe('steel', 21, 51, 11, 1.8, 1.3, y=y, n=36); mz = pipe('poly', 50, 58, 11, 2.2, 1.45, y=y, n=40, bevel=.16); pipe('glow2', 53.4, 53.9, 11, 2.24, 1.6, y=y, n=40, bevel=0); pipe('steel', 57.2, 57.6, 11, 2.27, 1.5, y=y, n=40, bevel=.05); cut(mz, *[box('dark', 54.9, 56.4, 12., 14, .9, 0, y)], box('dark', 54.9, 56.4, 10.4, 11.6, 2., 0, s*4.1))
        for i in range(10): a = i*math.pi/5; cyl('dark', 50.6, 52.6, 11+2.16*math.sin(a), .15, y=y+2.16*math.cos(a), n=6)
    for x in (27, 38, 48):
        b = loft('steel', [(x, octo(8.2, 8.8, 13.3, .9)), (x+1.8, octo(8.2, 8.8, 13.3, .9))], .2, 2); pin('steel', x+.9, 9.6, .4, 8.7, 6, .06); pin('steel', x+.9, 12.4, .4, 8.7, 6, .06); box('dark', x+.75, x+1.05, 13.2, 13.36, 4., 0)
    box('steel', 23, 50, 12.35, 12.9, 1., .1)
    for i in range(13): box('steel', 23.4+i*2., 24.4+i*2., 12.8, 13.2, 1.3, .08) if not any(abs(23.9+i*2.-q-.9) < 1.6 for q in (27, 38, 48)) else None
    cyl('steel', 21, 48, 6.2, 1.7, n=36); turn('poly', [(46.2, .4), (46.2, 1.9), (47, 2.05), (49.6, 2.05), (50.2, 1.6), (50.2, .4)], 6.2, n=36, bevel=.08); pin('steel', 48.4, 6.2, .3, 4.2, 12, .05)
    pm = prism('shell', [(27, 3.2), (43, 3.2), (45.4, 5), (45.4, 7.6), (42, 8.6), (28, 8.6), (26, 7)], 6., .8, seg=4); groove(pm, 6., [(27.4, 6.4+.0), (27.4, 4.2), (43., 4.2), (44.4, 5.4)]); sideprism('glow2', [(29.6, 3.55), (42.4, 3.55), (42.4, 3.85), (29.6, 3.85)], 6., .06)
    for i in range(5): sideprism('dark', [(28.6+i*2.9, 4.6), (30+i*2.9, 4.6), (31+i*2.9, 7.8), (29.6+i*2.9, 7.8)], 6., .06); sideprism('rubber', [(30.4+i*2.9, 4.8), (30.9+i*2.9, 4.8), (31.7+i*2.9, 7.5), (31.2+i*2.9, 7.5)], 6., .14, .05)
    # radiateur rouge, tuyaux de cuivre, arceau et viseur
    for i in range(7): x = -6.4+i*2.; f = prism('accent2', [(x, 13.6), (x+1.1, 13.6), (x+1.1, 17.-.1*abs(i-3)), (x+.8, 17.3-.1*abs(i-3)), (x, 16.8-.1*abs(i-3))], 4.6-.25*abs(i-3), .16, seg=3)
    for s in (-1, 1): cyl('steel', -7.2, 7.8, 15.6, .26, y=s*1.3, n=14); tube('copper', [(6.6, s*2.2, 14.6), (9., s*2.7, 15.), (12., s*3.1, 14.6), (16., s*3.2, 14.3), (19.6, s*3., 14.2), (22.6, s*2.4, 13.)], .3, 12, 6)
    box('steel', -7.4, 8, 14, 14.8, 3.6, .2)
    for x in (-6.9, 7.5): pin('steel', x, 14.4, .3, 3.76, 6, .05)
    hd = prism('steel', [(9.8, 13.6), (11.6, 13.6), (13, 18), (24, 18), (25.6, 13), (27.2, 13), (25.4, 19.6), (12, 19.6)], 1.9, .45, seg=3); screw(11.6, 16., .36, 2.02); screw(25.8, 15.6, .36, 2.02); box('poly', 13.4, 23.4, 17.7, 19.9, 2.6, .4)
    for i in range(6): box('dark', 14.4+i*1.4, 14.9+i*1.4, 17.6, 19., 2.66, .0)
    rds(18.5, 19.8, 'poly', 'DVS'); rgrip('poly'); trig('steel', 8.4, 4.6)
    st = prism('shell', [(-11, 5), (-11, 12), (-20, 12.6), (-30, 12.4), (-31.6, 11), (-31.6, -.4), (-29, -1.4), (-25, 3), (-18, 4.6)], 4.8, .85, seg=4); groove(st, 4.8, [(-12.6, 5.9), (-18.4, 5.6), (-25.6, 4.), (-29.6, .2)], [(-12.6, 11.2), (-29.8, 11.4)]); pad(-31.4, -.8, 11.4, 4.6); sling(-28., -.6)
    for i in range(4): sideprism('accent2', [(-19-i*2.3, 6.2), (-17.8-i*2.3, 6.2), (-17.8-i*2.3, 10.4), (-19-i*2.3, 10.4)], 4.8, .26, .12)
    text('mark', '870', -13.2, 8., 1.4, 2.42, False); text('mark', '870', -16.2, 8., 1.4, 2.42, True); screw(-29.6, 8.6, .42, 4.92); screw(-29.6, 1.6, .42, 4.92); loft('rubber', [(-14, octo(3.6, 11.9, 12.8, .4)), (-28.4, octo(3.6, 12., 13., .4))], .22, 3)
HD2['devastator-870'] = (devastator_hd, {'rubber': (.012, .012, .013), 'mark': (.60, .55, .68), 'brass': (.55, .06, .04), 'label': (.70, .42, .05), 'copper': (.46, .17, .045)})

def breacher_hd():
    bd = prism('shell', [(-9, 3.8), (16, 3.8), (18, 6), (18, 12.4), (-6, 12.4), (-10.6, 9.6)], 5., .6, seg=4); ap = prism('accent', [(-7.6, 8.8), (12, 8.8), (14, 10.4), (14, 12.9), (-5, 12.9), (-8.6, 10.8)], 5.4, .4, seg=4)
    port(ap, 2.6, 10.2, 9.7, 11.8, 5.4); groove(ap, 5.4, [(-6.8, 9.6), (1.2, 9.6), (1.2, 12.2)], [(11.4, 9.4), (12.8, 10.6), (12.8, 12.2)]); groove(bd, 5., [(-8., 4.6), (15.4, 4.6), (17.2, 6.6), (17.2, 11.8)], [(-8., 8.35), (16.6, 8.35)]); text('dark', 'BREACHER', 10.6, 10.1, 1.1, 2.72, False)
    # réserve de cartouches incandescentes sous grille
    cut(bd, box('dark', -4.6, 13.2, 5.1, 7.9, 1.1, 0, 2.3), box('dark', -4.6, 13.2, 5.1, 7.9, 1.1, 0, -2.3))
    for s in (-1, 1):
        for i in range(4):
            x = -3.4+i*4.4; y = s*2.05; cyl('glow', x, x+2.6, 6.5, .95, y=y, n=24, bevel=.1); pipe('brass', x-.6, x+.15, 6.5, 1.05, .5, y=y, n=28, bevel=.08); pipe('brass', x+2.45, x+3.2, 6.5, 1.05, .5, y=y, n=28, bevel=.08); box('steel', x+3.3, x+3.7, 5.2, 7.8, .9, .1, s*2.25) if i < 3 else None
        for z in (5.6, 7.4): cyl('steel', -4.5, 13.1, z, .13, y=s*2.68, n=10)
    for x, z, w in ((-7.4, 6.4, 5.12), (15.4, 6.6, 5.12), (16., 11.2, 5.12), (-6.6, 11.4, 5.52), (0., 11.9, 5.52)): screw(x, z, .48, w)
    rivets([(-8.6, 8.9), (14.4, 4.9), (-5.2, 4.4), (11.8, 12.2), (3.4, 12.4)], 5.05, .22)
    # canon ventilé, tube magasin, bouche de brèche
    pipe('steel', 17, 50, 10.8, 1.75, 1.3, n=40); box('steel', 18, 45, 12.35, 12.65, .9, .05); mz = pipe('poly', 45, 53, 10.8, 2.5, 1.5, n=48, bevel=.2)
    for i in range(3): pipe('glow', 47+i*1.9, 47.5+i*1.9, 10.8, 2.54, 1.8, n=48, bevel=0); pipe('steel', 46.7+i*1.9, 47+i*1.9, 10.8, 2.62, 1.8, n=48, bevel=.05)
    for i in range(8): a = i*math.pi/4+.39; turn('steel', [(52.6, .01), (52.6, .42), (53.7, .2), (53.7, .01)], 10.8+2.*math.sin(a), 2.*math.cos(a), 10)
    for i in range(6): x = 18.4+i*4.4; box('steel', x, x+3.6, 12.55, 13.05, 1.8, .14); [box('dark', x+.7+j*.8, x+1.1+j*.8, 12.98, 13.08, 1.3, 0) for j in range(3)]
    cyl('steel', 17, 46, 6.6, 1.5, n=36); turn('poly', [(43.8, .4), (43.8, 1.75), (44.6, 1.9), (47, 1.9), (47.6, 1.5), (47.6, .4)], 6.6, n=36, bevel=.08); pipe('accent', 45.4, 45.9, 6.6, 1.95, 1.4, n=36, bevel=.05); prism('steel', [(41., 4.7), (43., 4.7), (43., 12.6), (41., 12.6)], 1.6, .2, seg=2); pipe('steel', 41., 43., 10.8, 2.05, 1.6, n=40, bevel=.1); pipe('steel', 41., 43., 6.6, 1.8, 1.4, n=36, bevel=.1); pin('steel', 42, 8.8, .4, 2.2, 6, .06)
    pm = prism('accent', [(23, 4), (37, 4), (39, 5.6), (39, 8.2), (36, 9.2), (24, 9.2), (22, 8)], 5., .75, seg=4); cut(pm, *[box('dark', 24.4+i*2.1, 25.4+i*2.1, 4.7, 8.5, .5, 0, s*2.5) for i in range(6) for s in (-1, 1)]); groove(pm, 5., [(37.6, 5.4), (37.6, 8.2)]); [sides('rubber', 24.55+i*2.1, 25.25+i*2.1, 4.9, 8.3, 4.62, .14, .05) for i in range(6)]
    for z in (6.6,): [box('steel', 17, 23, z-.25, z+.25, .4, .06, s*1.9) for s in (-1, 1)]
    rgrip('poly'); trig('steel', 8.2, 4.4)
    st = prism('shell', [(-8, 10.6), (-20, 11.4), (-22, 10.4), (-22, .4), (-19.6, -.4), (-16.4, 4.6), (-8, 6)], 4., .75, seg=4); groove(st, 4., [(-10, 6.8), (-16.8, 5.6), (-20.4, .8)], [(-10., 10.), (-20.4, 10.6)]); sa = prism('accent', [(-11, 8), (-19.6, 8.4), (-20, 9.8), (-11, 9.2)], 4.24, .12, seg=2); text('dark', 'MK2', -13., 8.35, .8, 2.14, False); text('dark', 'MK2', -15., 8.35, .8, 2.14, True); screw(-19.8, 5.4, .42, 4.12); screw(-10.2, 7.4, .36, 4.12); pad(-21.8, 0., 10.7, 3.8); sling(-19.4, .1)
    loft('rubber', [(-10, octo(3., 10.4, 11.4, .4)), (-19., octo(3., 11., 12., .4))], .22, 3); toprail2('steel', -5, 14, 12.75); irons2(-2.6, 49.6, 13.6, 13, 15.8, .5, .45)
HD2['breacher-mk2'] = (breacher_hd, {'rubber': (.012, .012, .013), 'mark': (.06, .05, .04), 'brass': (.62, .30, .07), 'label': (.70, .42, .05), 'copper': (.46, .17, .045)})

def curve2(P, n=5): return [(p.x, p.y) for p in spline([(x, z, 0) for x, z in P], n)]

def pgrip(mat, trim, w, dz=0., back=0.):
    """Crosse de pistolet : creux des doigts, plaquettes quadrillées vissées, talon de chargeur."""
    P = [(2.6, 3.), (-3.4, 3.), (-4.5, 2.2), (-3.5, .8), (-3.7, -1.), (-4.6, -4.), (-5.8, -8.2), (-.5, -8.8), (0, -7.4), (-.2, -6.2), (.5, -5.), (.3, -3.8), (1., -2.6), (.8, -1.4), (1.7, 0), (1.8, 1.4)]
    g = prism(mat, [(x-back*max(0, 1-z)/9, z*(1-dz) if z < 0 else z) for x, z in P], w, .8, seg=4); f = lambda x, z: (x-back*max(0, 1-z)/9, z*(1-dz) if z < 0 else z)
    sideprism('rubber', [f(*p) for p in ((.6, .6), (-2.5, .4), (-3., -1.4), (-3.9, -4.4), (-4.8, -7.2), (-1.2, -7.6), (-.8, -5.2), (-.1, -3.2), (.2, -1.4))], w, .13, .1); prism('rubber', [f(*p) for p in ((-3.2, .4), (-3.7, .2), (-5.95, -7.8), (-5.4, -7.9))], w*.6, .18, seg=2)
    prism(trim, [f(*p) for p in ((-.2, -8.7), (-6., -8.05), (-6.4, -9.1), (0, -9.9))], w-.15, .3, seg=3); a = f(-1.1, -.4); b = f(-2.9, -6.6); screw(a[0], a[1], .34, w+.32); screw(b[0], b[1], .34, w+.32)
    m = f(-2.1, -3.4); pin(trim, m[0], m[1], .85, w+.3, 28, .08, 2); return m
def specter_hd():
    # culasse à pans, fenêtre d'éjection, stries ; carcasse à rail
    sl = loft('shell', [(-4.8, octo(2.6, 4.5, 7.5, .5)), (-4.2, octo(2.9, 4.25, 7.9, .55)), (15.4, octo(2.9, 4.25, 7.9, .55)), (16.4, octo(2.6, 4.4, 7.4, .6))], .12, 3); cut(sl, box('dark', 2.6, 7.2, 6.3, 8.4, 2.2, 0, -.7), *[box('dark', 9.6+i*1.5, 10.5+i*1.5, 6.9, 8.4, 1.1, 0) for i in range(2)])
    cyl('steel', 2.4, 15.6, 6.55, .82, n=28); box('brass', 3.2, 5.6, 6.95, 7.35, .5, .1, -.5); box('steel', 2.7, 3.5, 7.2, 7.75, 1.5, .1)
    groove(sl, 2.9, [(-3.8, 4.75), (15.2, 4.75)], [(1.6, 5.), (2., 5.7), (7.8, 5.7), (8.2, 6.2), (8.2, 7.3)], t=.1, d=.07)
    for i in range(7): sideprism('dark', [(-3.8+i*.68, 5.05), (-3.5+i*.68, 5.05), (-3.1+i*.68, 7.2), (-3.4+i*.68, 7.2)], 2.9, .05)
    for i in range(4): sideprism('dark', [(11.6+i*.75, 5.05), (11.9+i*.75, 5.05), (12.3+i*.75, 7.2), (12.+i*.75, 7.2)], 2.9, .05)
    fr = prism('poly', [(-4.8, 4.3), (15.8, 4.3), (15.8, 2.6), (8, 2.4), (6.6, 1.8), (-3, 1.8), (-5.6, 3.4)], 2.7, .3, seg=3); groove(fr, 2.7, [(-2.8, 2.6), (6.2, 2.6), (7.2, 3.)], t=.1, d=.07); [box('dark', 9.3+i*1.4, 9.9+i*1.4, 2.4, 2.9, 3., 0) for i in range(5)]
    sides('glow', 8.6, 14.8, 3.42, 3.62, 2.7, .05); text('mark', 'SPECTER', 7.6, 4.98, .62, 1.47, False); text('mark', '9 MM', 9.4, 5.05, .5, 1.47, True)
    # levier de démontage, arrêtoir strié, sûreté
    prism('steel', [(-1.6, 3.4), (2.2, 3.35), (2.4, 4.), (.4, 4.05), (-1.6, 3.9)], 2.98, .1, seg=2); [sides('dark', .9+i*.3, 1.02+i*.3, 3.45, 3.95, 2.98, .03) for i in range(4)]; pin('steel', 5.6, 3.35, .42, 3.05, 20, .07, 2); pin('dark', 5.6, 3.35, .2, 3.08, 6, 0); pin('steel', -2.7, 3.4, .5, 3.06, 20, .08, 2); sideprism('steel', [(-2.7, 3.15), (-4.1, 3.6), (-4., 4.), (-2.7, 3.7)], 2.7, .16, .05); pin('steel', 3.6, 2.1, .28, 2.95, 14, .05); pin('mark', -3.4, 2.7, .13, 2.78, 10, 0)
    pipe('steel', 15.8, 17.4, 6.1, .85, .52, n=36, bevel=.08); pipe('dark', 16.2, 17.2, 6.1, .56, .3, n=24, bevel=0); cyl('steel', 15.6, 16.5, 4.35, .42, n=20, bevel=.06); cyl('dark', 16.45, 16.52, 4.35, .24, n=16)
    m = pgrip('poly', 'steel', 3., .05); sideprism('accent2', [(m[0]-.35, m[1]), (m[0], m[1]+.55), (m[0]+.35, m[1]), (m[0], m[1]-.55)], 3., .19)
    trig('poly', 7.4, 2.7, -1.2); prism('steel', [(-4.6, 5.4), (-6., 7.), (-5.7, 7.5), (-5., 7.4), (-4.2, 6.6)], .95, .14, seg=2); [box('dark', -5.95+i*.22, -5.85+i*.22, 7.2, 7.5, .8, 0) for i in range(3)]
    irons2(-3, 14.6, 7.8, 7.8, 9.3, .36, .2)
HD2['specter-p'] = (specter_hd, {'rubber': (.012, .012, .013), 'mark': (.55, .58, .60), 'brass': (.62, .36, .10), 'accent2': (.10, .32, .38)})

def jackal_hd():
    bd = prism('shell', [(-6, 4.2), (-7, 6.6), (-5.6, 9), (17, 9), (19.4, 8), (19.4, 4.6)], 3.6, .5, seg=4); fr = prism('poly', [(-6.4, 4.4), (17.6, 4.4), (17.6, 2.4), (9, 2.2), (7.4, 1.4), (-4, 1.4), (-7, 3.2)], 3.3, .38, seg=3)
    cp = prism('accent', [(-6.2, 6.8), (-5.3, 9.2), (17.2, 9.2), (18.6, 8.5), (18, 7.9), (2, 7.6), (0, 6.8)], 3.95, .24, seg=3); cut(cp, box('dark', 2.6, 7.6, 7.9, 9.8, 2.2, 0, -.9)); cut(bd, box('dark', 2.6, 7.6, 7.3, 9.8, 2.2, 0, -.9)); cyl('steel', 2.4, 7.8, 8.1, .85, n=28); box('brass', 3.4, 6., 8.5, 8.95, .5, .1, -.7); groove(cp, 3.95, [(-4.8, 7.4), (-.4, 7.4), (1.6, 8.2), (16.8, 8.4)], t=.1, d=.07)
    dn = prism('accent', [(8, 2), (17.8, 2.2), (20.4, 3.4), (20.4, 4.6), (9.4, 4.4)], 3.55, .32, seg=3); sideprism('glow', [(10, 3), (18.4, 3.1), (18.4, 3.35), (10, 3.25)], 3.55, .05); screw(18.9, 4., .32, 3.65)
    # accélérateur : bobines visibles sous vitrage
    cut(bd, box('dark', 8.6, 16.8, 5.1, 7.2, 1., 0, 1.7), box('dark', 8.6, 16.8, 5.1, 7.2, 1., 0, -1.7))
    for s in (-1, 1):
        cyl('steel', 8.4, 17, 6.15, .3, y=s*1.45, n=12)
        for i in range(3): coil((9.+i*2.6, s*1.45, 6.15), (11.1+i*2.6, s*1.45, 6.15), .82, 'copper', 'glow', 8, .09)
    text('mark', 'JACKAL .45', 7.4, 5.5, .85, 1.82, False); text('mark', '.45', 2.6, 5.5, 1., 1.82, True); groove(bd, 3.6, [(-5.4, 5.), (7.9, 5.), (7.9, 7.2)], t=.1, d=.07)
    for i in range(6): sideprism('dark', [(-5+i*.95-.5, 5.3), (-4.6+i*.95-.5, 5.3), (-4.2+i*.95-.5, 6.6), (-4.6+i*.95-.5, 6.6)], 3.6, .05) if i < 5 else None
    # mâchoires du canon, cristal hexagonal
    cyl('steel', 19, 21.4, 6.8, 1.45, n=32, bevel=.1); pipe('accent', 20.6, 21.2, 6.8, 1.6, .8, n=36, bevel=.08); turn('glow', [(21.2, .1), (21.2, .95), (23.4, .7), (24.2, .1)], 6.8, n=6)
    for s in (-1, 1): j = prism('steel', [(18.8, 4.4), (22.4, 4.5), (25, 5.2), (25.6, 6.6), (25, 8.3), (22.4, 9.), (18.8, 9)], 1., .26, y=s*1.75, seg=3); prism('dark', [(20.2, 5.6), (23.6, 5.8), (24.2, 6.6), (23.6, 7.8), (20.2, 8.)], .06, 0, y=s*2.26); prism('glow', [(20.8, 6.5), (23.2, 6.55), (23.2, 6.9), (20.8, 6.95)], .06, 0, y=s*2.29)
    screw(19.6, 5.05, .3, 4.6); screw(19.6, 8.45, .3, 4.6)
    m = pgrip('poly', 'accent', 3.5, -.06, .8); text('mark', 'J', m[0]+.32, m[1]-.36, 1., 1.92, False)
    trig('accent', 8.8, 2.6, -1.5); pin('steel', 6, 3.4, .5, 3.6, 20, .08, 2); pin('dark', 6, 3.4, .24, 3.64, 6, 0); prism('steel', [(-1.8, 3.2), (2.8, 3.1), (3., 3.9), (-1.8, 3.9)], 3.62, .1, seg=2); [sides('dark', .9+i*.4, 1.05+i*.4, 3.25, 3.75, 3.62, .03) for i in range(4)]; pin('steel', -3.4, 3., .5, 3.6, 20, .08, 2); prism('steel', [(-6.2, 6.6), (-7.8, 8.2), (-7.5, 8.9), (-6.6, 8.9), (-5.6, 7.8)], 1.1, .16, seg=2)
    tube('copper', [(9.4, 1.7, 4.6), (7.6, 1.95, 4.5), (4.6, 1.95, 4.45), (1.4, 1.92, 4.45), (-1.4, 1.9, 4.6), (-3.2, 1.7, 4.9)], .17, 10); rivets([(-5.2, 8.), (17.4, 8.5), (-5.9, 6.2)], 3.98, .2); irons2(-3.8, 16.2, 8.95, 8.95, 10.8, .48, .27)
HD2['jackal-45'] = (jackal_hd, {'rubber': (.010, .018, .019), 'mark': (.62, .55, .44), 'brass': (.62, .36, .10), 'copper': (.46, .17, .045)})

def thunderer_hd():
    bd = prism('shell', [(-13, 4), (-14, 8), (-12, 13), (24, 13), (26, 11), (26, 5.6), (18, 3.8)], 6., .6, seg=4); tp = loft('steel', [(-10, octo(4.6, 12.6, 14.4, .5)), (-8, octo(5.4, 12.6, 15.2, .8)), (16, octo(5.4, 12.6, 15.2, .8)), (18, octo(4.8, 12.6, 14.2, .5))], .16, 3)
    port(bd, 5., 14., 9.4, 11.4, 6.); groove(bd, 6., [(-12.4, 6.4), (3., 6.4), (4., 7.6), (4., 12.2)], [(15.6, 4.6), (15.6, 12.2)], [(-11.4, 12.2), (3., 12.2)]); groove(tp, 5.4, [(-6.4, 13.6), (14.8, 13.6)], [(4.2, 13.7), (4.2, 14.6)]); box('accent', 5.4, 13.6, 9.3, 11., .2, .06, 3.); text('dark', 'THUNDERER', 13.2, 9.8, .95, 3.12, False); text('mark', 'LMG 100', 13.2, 8., .8, 3.02, False)
    pl = sideprism('accent', [(-11.6, 8.8), (-1, 8.8), (1.4, 11.6), (-10.6, 11.6)], 6., .14, .08); [sideprism('dark', [(-9.6+i*1.5, 9.4), (-9.+i*1.5, 9.4), (-7.9+i*1.5, 11.), (-8.5+i*1.5, 11.)], 6.28, .04) for i in range(5)]; sides('glow', -10.5, 2, 7.2, 7.6, 6., .07)
    for x, z in ((-8, 5.2), (22.4, 6), (22.4, 11.4), (17.4, 8.6), (-12.6, 8.)): screw(x, z, .58, 6.12)
    rivets([(18., 12.), (24.8, 8.6), (16.6, 5.), (0., 5.), (18., 6.4)], 6., .26); marks(-3.4, 5.2, 6.); bolt(18.6, 10.3, 6., -1, 2.4); warn(24.6, 9.7, 'CANON CHAUD', 6., 4.6)
    # canon sous manchon ajouré, collier, guidon, cache-flamme
    pipe('steel', 24, 73, 11, 1.7, 1.1, n=36); jk = pipe('poly', 26, 58, 11, 2.7, 2.15, n=40, bevel=.12)
    cut(jk, *[box('dark', 29.2+i*4.8, 32.2+i*4.8, 10.3, 11.7, 8, 0) for i in range(6)], *[box('dark', 29.2+i*4.8, 32.2+i*4.8, 7, 15, 1.4, 0) for i in range(6)])
    for i in range(7): pipe('steel', 27.4+i*4.8, 28.+i*4.8, 11, 2.82, 2.2, n=40, bevel=.06)
    pipe('accent', 57.4, 59.6, 11, 3., 1.6, n=48, bevel=.2); [cyl('dark', 57.8, 59.2, 11+2.97*math.sin(a), .16, y=2.97*math.cos(a), n=6) for a in [i*math.pi/8 for i in range(16)]]
    mz = turn('poly', [(72, 1.2), (72, 2.4), (74, 2.5), (83, 2.9), (83, 1.5), (76, 1.2)], 11, n=48, bevel=.14); cut(mz, *[box('dark', 75+i*2.5, 76.4+i*2.5, 10.2, 11.8, 8, 0) for i in range(3)], *[box('dark', 75+i*2.5, 76.4+i*2.5, 11, 16, 1.2, 0) for i in range(3)]); pipe('steel', 82., 82.5, 11, 2.96, 1.6, n=48, bevel=.05); cyl('steel', 70.6, 72, 11, 2., n=8, bevel=.12)
    pipe('steel', 65.8, 68.6, 11, 2.05, 1.6, n=36, bevel=.12); prism('steel', [(66, 12.6), (68.4, 12.6), (67.6, 16.6), (66.8, 16.6)], .9, .12, seg=2); [prism('steel', [(66.2, 12.7), (68.2, 12.7), (67.9, 15.6), (66.9, 15.6)], .22, .06, y=s*.85) for s in (-1, 1)]
    # garde-main cuivré, bipied, poignée de transport
    hg = prism('accent', [(26, 5), (47, 5.8), (49, 7.6), (47, 9.2), (26, 9.2)], 6., .75, seg=4); groove(hg, 6., [(27, 8.4), (46.6, 8.4)], [(27., 5.9), (45.6, 6.5)]); sideprism('glow', [(28, 7), (45, 7.3), (45, 7.65), (28, 7.35)], 6., .06); [box('dark', 28.4+i*2.4, 29.4+i*2.4, 4.6, 5.9+i*.09, 4., 0) for i in range(7)]; screw(26.9, 7.6, .4, 6.12); screw(47.2, 7.6, .4, 6.12)
    bipod(31.4, 55., 3.6, 7.6, 2.7); box('steel', 53.6, 57, 6.8, 9.4, 5.6, .35); pin('steel', 55.2, 7.8, .7, 6., 24, .12, 2)
    tube('steel', [(18.8, 0, 13.2), (19.6, 0, 15.2), (21., 0, 16.), (23., 0, 16.1)], .55, 16, 6); tube('rubber', [(21.6, 0, 16.08), (31.4, 0, 16.1)], .85, 20, 1, None, False); [tube('dark', [(22.6+i*1.1, 0, 16.09), (22.9+i*1.1, 0, 16.09)], .87, 20, 1, None, False) for i in range(8)]; ball('steel', 31.5, 0, 16.1, .78, 16, 10); box('steel', 17.8, 19.8, 12.8, 13.8, 2.2, .2)
    # tambour de 100 coups : nervures, fenêtre, ressort, cartouches
    x, z = 14, -2.6; dr = pin('poly', x, z, 7.4, 7.4, 56, .6, 4); ring('steel', x, z, 5.3, 5.8, 7.9, 56, .1); pin('dark', x, z, 5.3, 7.56, 48, 0); pin('accent', x, z, 2.5, 8.3, 40, .2, 3); pin('steel', x, z, 1.2, 8.7, 28, .12, 2); pin('dark', x, z, .55, 8.76, 6, 0); ring('accent', x, z, 4.7, 4.9, 7.8, 48, .04)
    for i in range(12):
        a = i*math.pi/6+.26; u = (math.cos(a), math.sin(a)); q = lambda p, r: (x+u[0]*p-u[1]*r, z+u[1]*p+u[0]*r)
        if i % 2: pin('glow', *q(3.6, 0), .4, 7.72, 16, 0); ring('steel', *q(3.6, 0), .42, .6, 7.84, 16, .04)
        else: sideprism('steel', [q(2.4, -.28), q(4.8, -.2), q(4.8, .2), q(2.4, .28)], 7.56, .16, .05)
        if math.sin(a) < .75: sideprism('dark', [q(6.2, -.5), q(7., -.55), q(7., .55), q(6.2, .5)], 7.4, .06); pin('steel', *q(6.6, 1.7), .24, 7.52, 10, .05)
    mw = box('poly', 9.4, 18.6, 2.8, 5.4, 5.4, .3); text('mark', '100', 16., 3.4, 1.2, 2.72, False)
    rgrip('poly'); trig('steel', 6.4, 4.4); toprail2('steel', -8, 15, 15.05); rds(1, 16, 'poly', 'THN')
    st = prism('shell', [(-13, 5), (-13, 12), (-22, 12.6), (-35, 12.6), (-37, 11.4), (-37, -.6), (-34, -1.8), (-30, 1.6), (-20, 4.4)], 4.4, .8, seg=4); cut(st, prism('dark', [(-19, 6.8), (-30.4, 4.6), (-32.4, 6.2), (-30.6, 9.2), (-19, 9.2)], 8, 0)); groove(st, 4.4, [(-14.6, 6.), (-20.6, 5.4), (-30., 3.), (-35., .2)], [(-14.6, 11.2), (-35.2, 11.6)]); cyl('steel', -31, -18, 7.4, .75, n=20); tube('steel', [Vector((-19.-.0115*8*i, 1.05*math.cos(i*.8), 7.4+1.05*math.sin(i*.8))) for i in range(118)], .14, 5, 1, None, False); pad(-36.8, -1., 11.8, 4.3); screw(-34.8, 8.4, .44, 4.52); screw(-35., 1.8, .44, 4.52); text('mark', 'TH-100', -14.6, 9.8, 1.0, 2.22, False); sling(-33., -1.)
    loft('rubber', [(-20, octo(3.4, 12.2, 13., .4)), (-33.6, octo(3.4, 12.2, 13.1, .4))], .22, 3)
HD2['thunderer-lmg'] = (thunderer_hd, {'rubber': (.012, .012, .013), 'mark': (.62, .58, .46), 'brass': (.62, .36, .10), 'label': (.70, .42, .05)})

def franche_hd():
    # lame : dos épais, émouture creuse, gouttière, tranchant affûté
    def prof(k):
        x = 6.4+17.6*k; return x, 1.55-max(0, (k-.62)/.38)**1.5*1.75, -1.6+max(0, (k-.55)/.45)**2.2*1.4
    N = 40; bm = bmesh.new(); rows = []
    for i in range(N+1):
        k = i/N; x, top, bot = prof(k); h = top-bot; t = .27*(1-.6*max(0, (k-.6)/.4)); half = [(t*.8, top), (t, top-.06*h), (t, top-h*.3), (t, top-h*.5), (t*.7, top-h*.68), (t*.38, bot+.13*h)]
        rows.append([bm.verts.new((x, y, z)) for y, z in half]+[bm.verts.new((x, 0, bot))]+[bm.verts.new((x, -y, z)) for y, z in half[::-1]])
    for a, b in zip(rows, rows[1:]):
        for j in range(13): bm.faces.new((a[j], a[(j+1) % 13], b[(j+1) % 13], b[j]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); bl = add(bm, 'blade', 0, smooth=4)
    bm = bmesh.new()                             # fil affûté, plus clair, posé sur le tranchant
    E = [[bm.verts.new((v.x, v.y*1.03+math.copysign(.004, v.y) if abs(v.y) > .001 else 0, v.z-(.012 if abs(v.y) < .001 else 0))) for v in q] for q in [[bl.data.vertices[i*13+j].co for j in (5, 6, 7)] for i in range(N+1)]]
    for a, b in zip(E, E[1:]):
        for j in (0, 1): bm.faces.new((a[j], a[j+1], b[j+1], b[j]))
    add(bm, 'edge', 0, smooth=4)
    cut(bl, *[prism('dark', [(8, .5), (17.2, .5), (18., .8), (17.2, 1.1), (8, 1.1), (7.7, .8)], .3, 0, y=s*.33) for s in (-1, 1)], *[prism('dark', [(7.4+i*.95, 1.9), (7.62+i*.95, 1.12), (8.3+i*.95, 1.9)], 2, 0) for i in range(8)], *[pin('dark', 9.3+i*1.9, .8, .2, 2, 14, 0) for i in range(4)])
    text('dark', 'FRANCHE', 15.6, -.42, .72, .275, False); text('dark', 'N7', 8.4, -.42, .72, .275, True); sideprism('steel', [(6.5, -1.5), (7.3, -1.4), (7.3, 1.4), (6.5, 1.5)], .6, .05, .02)
    # garde ajourée, manche moulé vissé, pommeau brise-vitre
    gd = prism('steel', [(5.4, -2.9), (6.2, -3.), (6.7, -2.4), (6.75, 2.2), (6.3, 2.8), (5.5, 2.6)], 1.95, .3, seg=4); cut(gd, pin('dark', 6.05, -2.2, .32, 4, 20, 0)); [box('dark', 5.7+i*.3, 5.82+i*.3, 2.62, 2.85, 1.3, 0) for i in range(3)]
    gp = prism('poly', curve2([(5.5, 1.45), (3.2, 1.75), (0, 1.7), (-3.4, 1.4), (-6, 1.6)], 5)+curve2([(-6, -1.5), (-4.6, -1.95), (-2.6, -1.3), (-.2, -1.8), (2.2, -1.3), (4.4, -1.85), (5.5, -1.5)], 4), 2.3, .7, seg=5)
    sideprism('rubber', curve2([(4., 1.), (0, 1.2), (-4.4, 1.)], 4)+curve2([(-4.6, -1.2), (-2.6, -.85), (-.2, -1.2), (2.2, -.85), (4., -1.2)], 4), 2.3, .1, .07); [sideprism('dark', [(-3.9+i*1.1, -.9), (-3.65+i*1.1, -.9), (-3.25+i*1.1, .95), (-3.5+i*1.1, .95)], 2.5, .02) for i in range(7)]
    for x in (3.6, -4.4): pin('steel', x, 0, .46, 2.62, 24, .07, 2); pin('dark', x, 0, .22, 2.66, 6, 0)
    prism('accent', [(4.5, -1.62), (5.2, -1.62), (5.2, 1.56), (4.5, 1.6)], 2.42, .2, seg=3)
    pm = prism('steel', [(-5.9, 1.7), (-7.2, 1.35), (-7.7, .7), (-8, 0), (-7.7, -.8), (-7.2, -1.45), (-5.9, -1.7)], 2.05, .4, seg=4); cut(pm, pin('dark', -6.9, 0, .5, 4, 28, 0)); ring('steel', -6.9, 0, .5, .72, 2.14, 28, .05)
HD2['lame-franche'] = (franche_hd, {'edge': (.75, .77, .80), 'rubber': (.012, .012, .013)})

def ar15_hd():
    # boîtier inférieur sable usé : puits évasé, renforts, marquages gravés
    lo = prism('shell', [(-5.8, 5.6), (-6.2, 7.1), (15.1, 7.1), (15.1, 3.4), (7.4, 3.4), (4.8, 4.1), (-3, 4.1), (-4.6, 4.7)], 3.4, .4, seg=4); mw = prism('shell', [(7.6, 6.4), (15.3, 6.4), (15.4, 2.), (15., 1.1), (14.4, 1.3), (8.6, 1.6), (7.9, 1.5), (7.5, 2.4)], 4., .45, seg=4); prism('shell', [(7.6, 1.2), (15.4, .8), (15.6, 1.5), (7.5, 2.)], 4.3, .2, seg=3)
    groove(mw, 4., frame_(8.6, 2.6, 14.7, 5.9, .7)); text('mark', 'AR-15', 14.1, 4.4, 1.25, 2.02, False); text('mark', 'CAL 5.56 MM', 14.1, 3.6, .56, 2.02, False); text('mark', 'AR-15', 9.2, 4.2, 1.25, 2.02, True); text('mark', 'CAL 5.56 MM', 9.2, 3.4, .56, 2.02, True); groove(lo, 3.4, [(1.2, 6.7), (7., 6.7)])
    prism('shell', curve2([(-6, 5.4), (-8.4, 6.6), (-9.2, 9.), (-8.8, 11.2), (-6, 11.7)], 4)+[(-5, 11.6), (-5, 5.4)], 3.4, .5, seg=4)
    # boîtier supérieur : éjection, arrêtoir, assistance, levier d'armement net
    up = loft('shell', [(-6.2, octo(3.2, 7.2, 12.4, .8)), (-5.4, octo(3.6, 7.05, 12.55, .9)), (17, octo(3.6, 7.05, 12.55, .9))], .2, 3); port(up, 3.4, 11.2, 8.8, 10.8, 3.6); groove(up, 3.6, [(-4.2, 8.1), (1.6, 8.1), (2.4, 8.9), (2.4, 11.4)], [(12.6, 7.4), (12.6, 12.2)], [(13.6, 8.1), (16.4, 8.1)]); cut(up, box('dark', 3.6, 11.8, 9.3, 11.1, .24, 0, 1.8)); box('poly', 4., 11.4, 9.6, 10.8, .1, .03, 1.72); text('mark', 'CARABINE', 11., 9.9, .72, 1.78, False)
    prism('shell', [(.4, 8.4), (2.9, 8.9), (2.9, 10.9), (1.6, 11.2)], 1.1, .3, y=-1.9, seg=4); cyl('steel', -4.6, -.8, 10., .8, y=-2., n=28, bevel=.1); cyl('steel', -5.6, -4.5, 10., 1., y=-2., n=28, bevel=.16); [cyl('dark', -5.4, -4.7, 10+1.*math.sin(a), .1, y=-2+1.*math.cos(a), n=6) for a in [i*math.pi/6 for i in range(12)]]
    box('steel', -8.4, -5, 11.7, 12.4, 1.9, .16); ch = loft('steel', [(-9.3, octo(5.4, 11.6, 12.5, .35)), (-7.9, octo(5.8, 11.6, 12.5, .35))], .12, 3); [box('dark', -9.1+i*.3, -8.97+i*.3, 11.7, 12.4, .12, 0, s*2.85) for i in range(4) for s in (-1, 1)]
    marks(-1.8, 5.55, 3.4, (('SUR', .95), ('FEU', -.72))); prism('steel', [(4.5, 5.2), (6., 4.9), (6.6, 5.6), (6.5, 7.), (4.7, 7.)], .5, .14, y=1.85, seg=3); [box('dark', 4.9+i*.4, 5.05+i*.4, 5.3, 6.8, .06, 0, 2.1) for i in range(4)]; pin('steel', 6.6, 4.6, .58, 3.8, 24, .1, 2)
    for x, z in ((-3.9, 6.1), (13.9, 6.5), (2.9, 4.9)): pin('steel', x, z, .42, 3.7 if x < 13 else 4.12, 20, .08, 2); pin('dark', x, z, .18, 3.74 if x < 13 else 4.16, 12, 0)
    # garde-main noir M-LOK : fentes, canon et tube de gaz visibles
    hg = loft('shell', [(17.4, octo(5., 6.4, 12.7, 1.4)), (45.6, octo(5., 6.4, 12.7, 1.4))], .2, 3); sl = lambda x, z: prism('dark', [(x, z-.45), (x+.45, z-.8), (x+3.6, z-.8), (x+4.05, z-.45), (x+4.05, z+.45), (x+3.6, z+.8), (x+.45, z+.8), (x, z+.45)], 9, 0)
    cut(hg, cyl('dark', 18.6, 47, 9.6, 2., n=32), *[sl(x, 9.5) for x in (19.6, 25.2, 30.8, 36.4)], *[prism('dark', [(x, 6), (x+3.4, 6), (x+3.4, 7.6), (x, 7.6)], 1., 0) for x in (43.,)]); groove(hg, 5., [(18.6, 11.9), (44.8, 11.9)], [(41.6, 7.), (41.6, 11.8)])
    loft('steel', [(16.4, octo(4.6, 6.7, 12.4, 1.3)), (18.3, octo(5.4, 6.1, 12.8, 1.5))], .16, 3); [screw(x, z, .3, 5.1) for x, z in ((24.4, 7.4), (35.8, 7.4), (44., 7.4), (44., 11.2))]
    cyl('steel', 16, 50, 9.6, .95, n=32); turn('steel', [(46.2, .4), (46.2, 1.35), (49.4, 1.35), (49.8, .95), (57, .85), (57, .4)], 9.6, n=32, bevel=.06); cyl('steel', 17, 44, 11.2, .26, n=14); box('steel', 46.6, 49, 10.4, 11.8, 1.3, .25); pin('steel', 47.8, 11.2, .22, 1.5, 12, .04)
    # cache-flamme à trois bagues
    mz = turn('poly', [(56, .85), (56, 1.3), (57, 1.55), (62.8, 1.55), (62.8, .85)], 9.6, n=44, bevel=.1); cut(mz, *[box('dark', 57.8+i*1.6, 58.7+i*1.6, 8.9, 10.3, 6, 0) for i in range(3)], *[box('dark', 57.8+i*1.6, 58.7+i*1.6, 10, 13, .9, 0) for i in range(3)]); [pipe('steel', 57.3+i*1.6, 57.65+i*1.6, 9.6, 1.68, .9, n=44, bevel=.05) for i in range(4)]; cyl('steel', 55.4, 56.1, 9.6, 1.3, n=6, bevel=.08)
    # poignée avant triangulaire, coins doux
    fg = prism('poly', curve2([(41.8, 6.5), (41.6, 5.8), (39.8, 5.1), (35, 2.6), (30.6, .3), (28.9, -.4), (27.4, .2), (26.6, 2.2), (25.4, 5.6), (25.4, 6.5)], 3), 2.8, .6, seg=4); cut(fg, prism('dark', curve2([(29.4, 5.), (33, 5.05), (36.6, 5.), (33.6, 3.3), (30.5, 1.8), (29.5, 2.4), (29.4, 5.)], 3)[:-1], 8, 0)); [sideprism('rubber', [(30.6+i*1.5, .95+i*.8), (31.2+i*1.5, 1.27+i*.8), (30.7+i*1.5, 1.75+i*.8), (30.3+i*1.5, 1.55+i*.8)], 2.8, .08) for i in range(6)]; screw(27., 5.8, .32, 2.95); screw(39.8, 5.85, .32, 2.95)
    # lampe : corps moleté, tête à ailettes, lentille en retrait, montage vissé
    y = 3.75; cyl('poly', 30.6, 42, 11., 1.15, y=y, n=36, bevel=.05); pipe('poly', 41.6, 46.8, 11., 1.75, 1.4, y=y, n=44, bevel=.12); cyl('lens', 45.4, 45.7, 11., 1.42, y=y, n=36); cyl('glow', 45.6, 45.9, 11., .5, y=y, n=24); [pipe('steel', 42.2+i*.7, 42.5+i*.7, 11., 1.84, 1.5, y=y, n=44, bevel=.03) for i in range(4)]; cyl('rubber', 29.5, 30.8, 11., 1.05, y=y, n=28, bevel=.2); pipe('steel', 30.7, 31., 11., 1.22, .9, y=y, n=36, bevel=.03)
    [cyl('dark', 35.2, 37.4, 11+1.12*math.sin(a), .1, y=y+1.12*math.cos(a), n=5) for a in [i*math.pi/8 for i in range(16)]]
    for x in (32.4, 38.8): box('steel', x, x+1.6, 9.7, 12.3, 1.7, .22, 2.8); pipe('steel', x, x+1.6, 11., 1.45, 1.1, y=y, n=36, bevel=.1); pin('steel', x+.8, 12.6, .3, 1., 6, .05)
    tube('rubber', [(29.6, y, 11.), (28.4, 3.5, 11.2), (26.8, 2.8, 12.), (25., 2.65, 12.3), (22.6, 2.62, 12.2)], .16, 10); box('rubber', 20.4, 22.8, 11.95, 12.55, .4, .12, 2.5)
    # chargeur, poignée brune, pontet
    cmag('poly', 11.6, 5.7, 4.4, 16.4, 2.6, 3., '30', 'poly', 14, .3, 9); rgrip('accent', 'poly'); trig('poly', 7.8, 4.3)
    # crosse triangulaire arrondie, tube cranté, appui-joue sable
    cyl('steel', -20, -8.6, 9.8, 1.4, n=36); pipe('steel', -10.2, -8.8, 9.8, 1.9, 1.3, n=12, bevel=.14); [box('dark', -18.4+i*1.6, -17.8+i*1.6, 8.3, 8.7, .7, 0) for i in range(4)]
    st = prism('poly', curve2([(-12.6, 11.8), (-14, 12.2), (-24.6, 12.5), (-26.8, 12.1), (-27.1, 10.6)], 3)+curve2([(-27.1, .6), (-26.8, -1.2), (-25.4, -1.6), (-24.2, -.6), (-22.4, 1.8), (-17., 5.), (-12.8, 7.2)], 3), 3.7, .8, seg=5); cut(st, prism('dark', curve2([(-17., 7.2), (-20.6, 7.4), (-24.2, 7.4), (-24.6, 5.4), (-24.2, 3.), (-22.6, 3.6), (-17., 7.2)], 4)[:-1], 8, 0)); groove(st, 3.7, [(-13.6, 8.), (-25.8, 8.)], [(-25.9, 7.4), (-25.9, .4)])
    loft('shell', [(-13.6, octo(3.3, 10.2, 12.75, .8)), (-14.6, octo(3.95, 9.9, 12.95, 1.)), (-24.6, octo(3.95, 10., 13.1, 1.)), (-25.8, octo(3.3, 10.4, 12.9, .8))], .3, 4); prism('steel', [(-13.6, 7.1), (-17.4, 5.), (-17.8, 5.5), (-17., 6.3), (-13.8, 7.9)], 2.2, .22, seg=3); pin('steel', -25.7, 5.2, .55, 3.85, 24, .08, 2); pin('dark', -25.7, 5.2, .34, 3.9, 20, 0); text('mark', 'AR-15', -15.6, 10.9, 1., 2., False); pad(-26.9, -1., 11.8, 3.5)
    # rail net, viseur holographique, hausse et guidon rabattus
    toprail2('steel', -5.4, 45.2, 12.4); holo(9.8, 13.4, 'poly', 'HOLO')
    for a in (41, -5): box('poly', a, a+3.4, 13.35, 13.95, 1.9, .14); pin('steel', a+.5, 13.75, .28, 2.3, 14, .05); [box('dark', a+1.2+i*.5, a+1.45+i*.5, 13.93, 13.98, 1.4, 0) for i in range(4)]
HD2['ar-15'] = (ar15_hd, {'rubber': (.012, .012, .013), 'mark': (.55, .53, .47), 'brass': (.62, .36, .10), 'lens': (.35, .42, .5)})
W['ar-15'] = (None, (.024, .024, .025), (.20, .20, .205), (.040, .040, .042), (.022, .022, .023), (.85, .92, 1.))

KIND2 = {'edge': (1, .12, 20, .02, (.9, .9, .9), 1), 'accent2': (.45, .42, 16, .16, (.55, .56, .60), 1)}
if name in HD2:
    f, extra = HD2[name]; HDS[name] = 2048; RICH = True; b = W[name]; W[name] = (f, *b[1:6], {**(b[6] if len(b) > 6 else {}), **extra})
