"""Pièces détaillées des intérieurs d'Orion Research : laboratoire A-02 et entrepôt C-02."""
from orion_kit import *
import orion_kit as OK
PEINT = dict(a02=(0, 0, 512, 256), logo=(0, 256, 512, 512), c02=(512, 0, 512, 512), b02=(512, 512, 512, 256), bandes=(512, 768, 512, 128), a03=(0, 768, 512, 256))
def peint(k, x, z, w, y=0, tint=(1, 1, 1)):      # lettrage peint, face à -Y, centré en x
    a, b, c, d = PEINT[k]; S = 1024; h = w*d/c; poly('opeint', [(x-w/2, y, z), (x+w/2, y, z), (x+w/2, y, z+h), (x-w/2, y, z+h)], [(a/S, 1-(b+d)/S), ((a+c)/S, 1-(b+d)/S), ((a+c)/S, 1-b/S), (a/S, 1-b/S)], tint=tint)
def chemin(P, w=.11, z=.03):       # bande au sol à angles raccordés
    for i, (a, b) in enumerate(zip(P, P[1:])): line(*a, *b, w, z=z+.0005*(i % 2)); 
GL, GD, BL = dict(tint=(.62, .62, .63)), dict(tint=(.54, .54, .55)), dict(tint=(1.2, 1.2, 1.18))
def bloc_tiroirs(x0, x1, y0, y1, z0, z1, k=3, grille=False):
    bb('owhitep', x0, y0+.02, z0, x1, y1, z1, .01, **GD); g = (z1-z0-.02)/(k+.6)
    Z = [z1-.01-g*j for j in range(k)]+[z0+.01]
    for t, b in zip(Z, Z[1:]): bb('owhitep', x0+.015, y0-.004, b+.008, x1-.015, y0+.03, t-.004, .008, **GL); c = (x0+x1)/2; q = min(.16, (x1-x0)*.3); zz = t-.075; tube('ochrome', [(c-q, y0-.03, zz), (c+q, y0-.03, zz)], .008, 6); [bb('ochrome', c+e*q-.008, y0-.03, zz-.006, c+e*q+.008, y0, zz+.006, 0) for e in (-1, 1)]
    if grille: [bb('orubber', x0+.04, y0-.008, z0+.05+i*.025, x0+.2, y0, z0+.06+i*.025, 0) for i in range(5)]
def paillasse(x, y, a=0, w=3.6, siege=True, k=2, garni=True, z=.02):     # paillasse de labo : plateau blanc, blocs à tiroirs, caisson roulant ; côté utilisateur -Y
    with at(x, y, z, a):
        h = w/2; bb('owhitep', -h, -.44, .87, h, .42, .925, .018, **BL); bb('owhitep', -h, .38, .925, h, .42, 1.02, .01, **BL); bb('orubber', -h+.05, -.34, 0, h-.05, .36, .08, 0)
        b = min(1.05, w*.3); bloc_tiroirs(-h+.03, -h+.03+b, -.38, .38, .08, .865, 3, True); bloc_tiroirs(h-.03-b*.85, h-.03, -.38, .38, .08, .865, 3)
        bb('owhitep', -h+b, .3, .1, h-b*.85, .36, .86, .005, tint=(.4, .4, .41)); bloc_tiroirs(-h+b+.08, -h+b+.52, -.4, .1, .06, .7, 2)
        if garni:
            monitor(-h+.55, .12, .925, k, .86, 6); keyboard(-h+.75, -.22, .925); microscope_hd(-h+1.45, -.02, .925, -65); portoir(-h+.28, -.24, .925, 5, 'oblue'); portoir(-h+.95, .22, .925, -5, 'oambre')
            if w > 3: monitor(h-1.25, .16, .925, (k+2) % 16, .72, -6); erlen(-h+2.02, .1, .925, 'oviolet', .8); erlen(-h+2.3, -.02, .925, 'oholo', 1.15); portoir(h-.7, .02, .925, 4, 'ored'); portoir(h-.62, .24, .925, -4, 'oviolet')
            else: erlen(h-.35, .1, .925, 'oholo', 1.); portoir(h-.35, -.2, .925, 8, 'oviolet')
        if siege: chaise(h-b*.85-.75, -.78, 172)
def portoir(x, y, z, a=0, m='oblue', n=6):       # portoir à tubes à essai
    with at(x, y, z, a):
        c = dict(tint=(.03, .16, .75)) if m == 'oblue' else dict(tint=(.7, .7, .7)); L = n*.045
        for zz in (.012, .075): bb('olaq', -L/2-.01, -.045, zz, L/2+.01, .045, zz+.01, .003, **c)
        [bb('olaq', e*L/2-.006, -.045, 0, e*L/2+.006, .045, .085, .002, **c) for e in (-1, 1)]
        for j in (-1, 1):
            for i in range(n): u, v = -L/2+.0225+i*.045, j*.021; f = .045+.02*((i*7+j) % 3); lathe('oglass', u, v, .02, [(.013, 0), (.015, .152)], 5); lathe(m, u, v, .021, [(.012, 0), (.012, f), (0, f)], 4)
def erlen(x, y, z, m='oholo', s=1.):
    lathe('oglass', x, y, z, [(.075*s, 0), (.08*s, .012*s), (.03*s, .15*s), (.027*s, .22*s), (.033*s, .23*s)], 14 if s > .95 else 7); lathe(m, x, y, z+.003, [(.07*s, 0), (.073*s, .012*s), (.046*s, .085*s), (0, .085*s)], 14 if s > .95 else 7)
def bocal(x, y, z, m, s=1.): lathe('oglass', x, y, z, [(.05*s, 0), (.055*s, .01), (.055*s, .15*s), (.035*s, .18*s), (.035*s, .21*s)], 7); lathe(m, x, y, z+.004, [(.049*s, 0), (.05*s, .09*s), (0, .09*s)], 7); lathe('orubber', x, y, z+.21*s, [(.038*s, 0), (.038*s, .025*s), (0, .025*s)], 6)
def cyl(m, p, q, r0, r1=None, n=12, **k): tube(m, [p, q], [r0, r1 or r0], n, **k)
def microscope_hd(x, y, z, a=0, s=1.12):      # statif blanc en C, platine, tourelle à 3 objectifs, tête binoculaire inclinée ; oculaires vers -Y
    with at(x, y, z, a):
        W = dict(tint=(1.5, 1.5, 1.48)); S = lambda *p: tuple(v*s for v in p)
        hull('owhitep', [(-.10*s, [(.15*s, 0), (.155*s, .02*s), (.14*s, .05*s)]), (.10*s, [(.15*s, 0), (.155*s, .02*s), (.14*s, .05*s)])], **W); bb('orubber', *S(-.085, -.13, .05), *S(.085, .02, .056), 0)
        for (y0, z0, d0), (y1, z1, d1) in zip(((.12, .03, .05), (.135, .12, .042), (.13, .22, .04), (.09, .31, .045)), ((.135, .12, .042), (.13, .22, .04), (.09, .31, .045), (.03, .35, .045))):
            A, C = [(-.036*s, (y0-d0)*s, z0*s), (.036*s, (y0-d0)*s, z0*s), (.036*s, (y0+d0)*s, z0*s), (-.036*s, (y0+d0)*s, z0*s)], [(-.036*s, (y1-d1)*s, z1*s), (.036*s, (y1-d1)*s, z1*s), (.036*s, (y1+d1)*s, (z1+.02)*s), (-.036*s, (y1+d1)*s, (z1+.02)*s)]
            [poly('owhitep', [A[i], A[(i+1) % 4], C[(i+1) % 4], C[i]], **W) for i in range(4)]
        bb('orubber', *S(-.085, -.115, .155), *S(.085, .06, .172), .004); bb('orubber', *S(-.03, -.03, .11), *S(.03, .1, .155), .004); lathe('ochrome', 0, -.035*s, .056*s, [(.032*s, 0), (.03*s, .03*s), (.018*s, .035*s), (0, .035*s)], 12); lathe('oglass', 0, -.035*s, .174*s, [(.02*s, 0), (0, .002*s)], 8)
        bb('owhitep', *S(-.042, -.1, .3), *S(.042, .09, .36), .014, **W); lathe('ochrome', 0, -.035*s, .278*s, [(.03*s, 0), (.042*s, .012*s), (.042*s, .025*s)], 14)
        for t, l in ((-90, .075), (30, .055), (150, .06)): c, q = math.cos(math.radians(t)), math.sin(math.radians(t)); cyl('ochrome', S(c*.022, -.035+q*.022, .285), S(c*.04, -.035+q*.04, .285-l), .013*s, .009*s, 9); cyl('orubber', S(c*.034, -.035+q*.034, .285-l*.62), S(c*.036, -.035+q*.036, .285-l*.75), .0125*s, n=9)
        hull('owhitep', [(-.05*s, [(.035*s, .36*s), (.04*s, .4*s), (.025*s, .425*s)]), (.05*s, [(.035*s, .36*s), (.04*s, .4*s), (.025*s, .425*s)])], **W)
        for e in (-1, 1): cyl('owhitep', S(e*.028, -.01, .395), S(e*.032, -.085, .445), .021*s, n=12, **W); cyl('orubber', S(e*.032, -.08, .442), S(e*.033, -.135, .478), .019*s, .021*s); cyl('orubber', S(e*.05, .13, .1), S(e*.085, .13, .1), .034*s, n=14); cyl('oblue', S(e*.082, .13, .1), S(e*.087, .13, .1), .02*s, n=12); cyl('ochrome', S(e*.085, .13, .1), S(e*.1, .13, .1), .016*s, n=10)
def chaise(x, y, a=0, z=.02):       # siège de bureau : piètement chromé à 5 roulettes, assise galbée, dossier résille courbe, accoudoirs ; l'utilisateur regarde -Y
    with at(x, y, z, a):
        for i in range(5):
            t = i*1.2566+.3; c, q = math.cos(t), math.sin(t); tube('orubber', [(c*.03, q*.03, .13), (c*.2, q*.2, .1), (c*.31, q*.31, .075)], [.03, .024, .017], 6)
            for e in (-1, 1): p = Vector((c*.31-q*e*.018, q*.31+c*e*.018, .032)); cyl('orubber', p, p+Vector((-q*e*.014, c*e*.014, 0)), .032, n=10)
        lathe('orubber', 0, 0, .09, [(.04, 0), (.04, .06), (.03, .08), (.03, .2)], 10); lathe('ochrome', 0, 0, .28, [(.018, 0), (.018, .14)], 8); bb('orubber', -.13, -.13, .4, .13, .15, .435, .01)
        n = 20; se = lambda t, k=.6: (math.copysign(abs(math.cos(t))**k, math.cos(t)), math.copysign(abs(math.sin(t))**k, math.sin(t))); R = []
        for r_, zz in ((.8, .43), (.98, .45), (1., .485), (.94, .515), (.7, .525), (.35, .518)): R.append([(se(2*math.pi*i/n)[0]*.25*r_, se(2*math.pi*i/n)[1]*.245*r_, zz-(.012 if se(2*math.pi*i/n)[1] < -.7 else 0)) for i in range(n)])
        F = dict(tint=(.55, .75, 1.7))
        for A, C in zip(R, R[1:]): [poly('ofabric', [A[i], A[(i+1) % n], C[(i+1) % n], C[i]], **F) for i in range(n)]
        poly('ofabric', R[-1], **F); poly('orubber', R[0][::-1])
        def dos(u, v): w = .225*(1-.12*(v-.45)**2*3)*(1 if v < .9 else .97); return (u*w, .255+.05*v-.05*(1-u*u)*-1*.6-.03*math.sin(v*3.1)+.05*v*v, .56+v*.55)
        U, V_ = [-1, -.6, -.2, .2, .6, 1], [0, .15, .3, .45, .6, .75, .9, 1]
        for v0, v1 in zip(V_, V_[1:]):
            for u0, u1 in zip(U, U[1:]): q = [dos(u0, v0), dos(u1, v0), dos(u1, v1), dos(u0, v1)]; poly('orubber', q, tint=(1.6, 1.6, 1.7)); poly('orubber', [(p[0], p[1]+.012, p[2]) for p in q[::-1]], tint=(1.2, 1.2, 1.2))
        ct = [dos(-1, v) for v in V_]+[dos(u, 1) for u in U[1:]]+[dos(1, v) for v in V_[-2::-1]]+[dos(u, 0) for u in U[-2::-1]]; tube('orubber', ct, .016, 6, False); tube('orubber', [(0, .14, .42), (0, .29, .46), (0, .34, .62), (0, .335, .85)], [.03, .028, .022, .015], 6)
        for e in (-1, 1): tube('orubber', [(e*.16, .02, .42), (e*.3, .02, .46), (e*.31, .03, .67)], .016, 6); bb('orubber', e*.31-.04, -.17, .67, e*.31+.04, .11, .7, .014)
def colonne_adn(x, y, H=4.08, k=1.32):     # colonne d'ADN : socle et chapeau chromés à étages, verre épais, couronne segmentée au plafond
    lathe = lambda m, a, b, h, prof, n, **q: OK.lathe(m, a, b, h, [(p*k, v) for p, v in prof], n, **q); arc = lambda m, a, b, h, R, *q: lathe_arc(m, a, b, h, R*k, *q[:3], *[v*k for v in q[3:]])
    z = .02; lathe('orubber', x, y, z, [(1.28, 0), (1.28, .07), (1.22, .1)], 48); lathe('ochrome', x, y, z, [(1.22, .08), (1.22, .2), (1.2, .22)], 48); lathe('oblack', x, y, z, [(1.2, .2), (1.18, .22), (1.18, .3), (1.2, .31)], 48)
    for i in range(6): arc('oblue', x, y, z+.235, 1.185, .05, i*60+8, i*60+48)
    lathe('ochrome', x, y, z, [(1.2, .3), (1.23, .33), (1.23, .62), (1.2, .65), (1.12, .67), (1.12, .73), (1.15, .75), (1.15, .83), (1.08, .86), (.98, .87)], 48); [lathe('oblack', x, y, z+h, [(1.233, 0), (1.235, .006), (1.233, .012)], 48) for h in (.42,)]
    lathe('oblue', x, y, z+.87, [(.98, 0), (.9, .012)], 40); lathe('owhitep', x, y, z+.875, [(.9, 0), (0, .01)], 32, tint=(.4, .7, 1.2)); g0, g1 = z+.86, H-.92
    lathe('oglassv', x, y, g0, [(1.05, 0), (1.05, g1-g0)], 48); lathe('oglassv', x, y, g0, [(.99, g1-g0), (.99, 0)], 48); [lathe('ochrome', x, y, h, [(1.05, 0), (1.075, .012), (1.075, .05), (1.05, .062)], 48) for h in (g0, g1-.062)]; pass
    for t in range(0, 360, 60): c, q = math.cos(math.radians(t+20)), math.sin(math.radians(t+20)); cyl('ochrome', (x+c*1.02*k, y+q*1.02*k, g0), (x+c*1.02*k, y+q*1.02*k, g1), .012, n=6)
    N_, R_, h0, h1 = 44, .52, g0+.08, g1-.05; A = [[(x+R_*math.cos(t*.2+p), y+R_*math.sin(t*.2+p), h0+(h1-h0)*t/N_) for t in range(N_+1)] for p in (0, math.pi)]
    for P in A: tube('oglace', P, .05, 8)
    for i, (a, b) in enumerate(list(zip(*A))[1::2]): c = tuple((u+v)/2 for u, v in zip(a, b)); tube('oholo', [a, c], .024, 6, False); tube('oglace' if i % 2 else 'oholo', [c, b], .024, 6, False)
    lathe('oblue', x, y, g1-.02, [(0, 0), (.92, 0)][::-1], 40)
    lathe('ochrome', x, y, g1, [(1.05, .05), (1.16, .08), (1.16, .16), (1.12, .18), (1.12, .24), (1.24, .28), (1.24, .74), (1.2, .78), (1.3, .82), (1.3, H-g1)], 48); lathe('oblack', x, y, g1+.18, [(1.121, 0), (1.121, .06)], 48)
    zc = H-.5; lathe('oring', x, y, zc, [(2.16, .16), (2.16, .03), (2.2, 0), (2.66, 0), (2.7, .03), (2.7, .16), (2.66, .19), (2.2, .19), (2.16, .16)], 64); lathe('oring', x, y, zc+.2, [(1.3, .1), (1.62, .06), (1.62, .16), (1.3, .2)], 48); [tube('oring', [(x+math.cos(t)*1.5*k, y+math.sin(t)*1.5*k, zc+.3), (x+math.cos(t)*2.2*k, y+math.sin(t)*2.2*k, zc+.12)], .045, 6) for t in [i*math.pi/4 for i in range(8)]]
    for i in range(6): arc('oglace', x, y, zc-.008, 2.48, 0, i*60+4, i*60+50, 2.36)
    for t in range(0, 360, 45): c, q = math.cos(math.radians(t)), math.sin(math.radians(t)); tube('orail', [(x+c*2.4*k, y+q*2.4*k, zc+.28), (x+c*2.4*k, y+q*2.4*k, H+.02)], .025, 5)
    [light('adn', x+math.cos(t)*2.2, y+math.sin(t)*2.2, 1.9) for t in (.6, 2.2, 3.8, 5.4)]
def plinthe_labo(L, ops):      # murs du labo : plinthe noire, joints creux, bandeau technique et voyants au-dessus des portes
    X = sorted({.3, L-.3, *[v for o in ops if o[1] < .4 for v in (o[0]-o[2]/2-.05, o[0]+o[2]/2+.05)]})
    for a, b in zip(X, X[1:]):
        if b-a > .1 and not any(abs((a+b)/2-o[0]) < o[2]/2 and o[1] < .4 for o in ops): bb('oblack', a, .29, .02, b, .34, .16, 0)
    bb('odark', .3, .29, 3.62, L-.3, .4, 3.8, .01); bb('orail', .3, .29, 3.8, L-.3, .36, 4.08, 0, tint=(1.6, 1.6, 1.6))
    for x, z, w, h, k in ops: [bb('oblack', x+e*(w/2+.03)-.05, .29, z, x+e*(w/2+.03)+.05, .36, z+h+.05, .01) for e in (-1, 1)]; bb('oblack', x-w/2, .29, z+h, x+w/2, .36, z+h+.1, .01); bb('owhite', x-w/2+.3, .36, z+h+.03, x+w/2-.3, .37, z+h+.06, 0) if z < .1 else None
def lathe_arc(m, x, y, z, R, h, a0, a1, Rin=None, n=8):
    A = [math.radians(a0+(a1-a0)*i/n) for i in range(n+1)]
    for a, b in zip(A, A[1:]):
        p = lambda q, r_, zz: (x+r_*math.cos(q), y+r_*math.sin(q), zz)
        if Rin: poly(m, [p(b, R, z), p(a, R, z), p(a, Rin, z), p(b, Rin, z)][::-1] if False else [p(a, Rin, z), p(b, Rin, z), p(b, R, z), p(a, R, z)])
        else: poly(m, [p(a, R, z), p(b, R, z), p(b, R, z+h), p(a, R, z+h)])
def dalle_lum(x, y, z, L=1.5, w=.42, a=0, kind='labo'):      # luminaire suspendu blanc neutre
    with at(x, y, z, a):
        bb('orail', -L/2, -w/2, 0, L/2, w/2, .11, .012, tint=(1.5, 1.5, 1.5)); bb('owhite', -L/2+.03, -w/2+.03, -.012, L/2-.03, w/2-.03, .01, 0); [tube('orail', [(e*L*.36, f*w*.3, .1), (e*L*.36, 0, 4.06-z)], .008, 4) for e in (-1, 1) for f in (-1, 1)]
    if kind: light(kind, x, y, z-.35)
def cuve(x, y, z=.02, m='oholo', s=1.):       # enceinte de culture : socle gris, vitrage à montants, dôme chromé
    with at(x, y, z, 12):
        bb('owhitep', -.42*s, -.42*s, 0, .42*s, .42*s, .85, .03, **GD); bb('oblue', -.3*s, -.425*s, .7, .3*s, -.418*s, .73, 0); P = octo(-.42*s, -.42*s, .42*s, .42*s, .14*s); band('ochrome', P, [(0, .85), (.03, .87), (.03, .97), (-.02, 1.)]); band('oglassv', P, [(-.03, 1.), (-.03, 1.75)]); band('ocrystal', offset(P, -.14*s), [(0, 1.), (0, 1.75)]); [tube('ochrome', [(p[0]*.93, p[1]*.93, 1.), (p[0]*.93, p[1]*.93, 1.75)], .014, 5) for p in P]
        band('ochrome', P, [(-.02, 1.75), (.03, 1.78), (.03, 1.9), (-.06, 2.0), (-.2*s, 2.08)]); tess('ochrome', [offset(P, -.2*s)], 2.08); lathe('ochrome', 0, 0, 2.08, [(.1, 0), (.1, .1), (.06, .14), (0, .14)], 14); dna(0, 0, 1.03, .66, .11, m)
def etagere_labo(x, y, a=0, w=1.6, z=.02, k=0):      # armoire vitrée garnie
    with at(x, y, z, a):
        bb('owhitep', -w/2, -.4, 0, w/2, 0, .8, .01, **GD); [bb('owhitep', -w/2+.02+i*w/2, -.415, .03, (i+1)*w/2-w/2-.01, -.39, .78, .006, **GL) for i in (0, 1)]; [tube('ochrome', [(e*.05, -.43, .5), (e*.05, -.43, .7)], .007, 5) for e in (-1, 1)]
        [bb('orail', e*w/2-.02, -.38, .8, e*w/2+.02, 0, 2.2, 0, tint=(1.5, 1.5, 1.5)) for e in (-1, 0, 1)]; bb('orail', -w/2, -.38, 2.2, w/2, 0, 2.26, .005); bb('owhite', -w/2+.05, -.3, 2.185, w/2-.05, -.24, 2.2, 0); M_ = ('oholo', 'oambre', 'oviolet', 'owhitep')
        for j in range(3):
            zz = .82+j*.46; bb('oglass', -w/2+.02, -.36, zz-.015, w/2-.02, -.02, zz, 0) if j else None
            for i in range(int(w/.17)): u = -w/2+.12+i*.17; q = (i*3+j*5+k) % 7; (bocal if q % 2 else erlen)(u, -.18, zz, M_[q % 4], .8) if q != 6 else None
def vitrine(x, y, a, L, g=0):       # niche vitrée du labo : étagères garnies, appareils et réglettes derrière un vitrage à montants noirs
    with at(x, y, .02, a):
        D = .46; bb('omur', -L/2, -.03, .1, L/2, 0, 3.45, 0, tint=(1.1, 1.12, 1.16)); [bb('oblack', *q) for q in ((-L/2-.05, -D-.03, 0, L/2+.05, 0, .14), (-L/2-.05, -D-.03, 3.42, L/2+.05, 0, 3.6))]; bb('odark', -L/2, -D+.04, .14, L/2, -.03, .75, .01, tint=(1.6, 1.6, 1.65)); n = max(2, round(L/1.35))
        for i in range(n+1): u = -L/2+L*i/n; bb('oblack', u-.04, -D-.03, .1, u+.04, -D+.04, 3.45, .005); bb('oblack', u-.02, -D, .75, u+.02, -.02, 3.42, 0)
        poly('oglass', [(-L/2, -D, .14), (L/2, -D, .14), (L/2, -D, 3.42), (-L/2, -D, 3.42)]); bb('owhite', -L/2+.1, -.2, 3.38, L/2-.1, -.14, 3.42, 0); bb('owhite', -L/2+.1, -.06, 2.06, L/2-.1, -.03, 2.09, 0); M_ = ('oholo', 'owhitep', 'oviolet', 'oambre')
        for i in range(n):
            c = -L/2+L*(i+.5)/n; w = L/n-.14; k = (i+g) % 3; [bb('oglass', c-w/2, -D+.08, z, c+w/2, -.04, z+.02, 0) for z in (1.62, 2.1, 2.55)]
            if k == 0: microscope_hd(c-.15, -.22, .75, 10, .95); erlen(c+.35, -.2, .75, 'oholo', .9)
            elif k == 1: screen((g*3+i*2+1) % 16, c, -.2, .86, w*.8, .5)
            else: bb('owhitep', c-.4, -.36, .75, c+.4, -.06, 1.25, .02, **GL); bb('oblack', c-.3, -.37, .85, c+.12, -.355, 1.15, 0); bb('oblue', c+.2, -.37, 1.05, c+.3, -.36, 1.08, 0)
            for j, z in enumerate((1.64, 2.12)): [(bocal if (q+j) % 2 else erlen)(c-w/2+.15+q*.24, -.2, z, M_[(q+i+j) % 4], .85) for q in range(int(w/.24))]
def comptoir(x, y, a=0, L=2., d=.95):      # comptoir blanc arrondi à poignée jaune
    with at(x, y, .02, a):
        P = octo(-L/2, -d/2, L/2, d/2, .2); band('orubber', offset(P, -.06), [(0, 0), (0, .1)]); band('owhitep', P, [(-.02, .1), (0, .12), (0, .84), (-.03, .86)], tint=(.62, .62, .63)); band('owhitep', offset(P, .05), [(-.05, .86), (0, .88), (0, .94), (-.02, .96)], tint=(1.2, 1.2, 1.18)); tess('owhitep', [offset(P, .03)], .96, tint=(1.2, 1.2, 1.18))
        for e in (-1, 1): bb('oblack', e*L*.22-.16, -d/2-.012, .22, e*L*.22+.16, -d/2+.01, .78, .005); bb('ojaune', e*L*.22-.05, -d/2-.03, .42, e*L*.22+.05, -d/2, .66, .008); bb('oblack', e*(L/2+.012)-.01, -.2, .22, e*(L/2+.012)+.01, .2, .78, .003); bb('ojaune', e*(L/2+.03)-.012, -.06, .42, e*(L/2+.03)+.012, .06, .66, .004)
        portoir(-.5, .1, .96, 5, 'oambre'); erlen(.1, .15, .96, 'oambre', 1.1); laptop(.55, -.05, .96, 185)
def cloison(x0, y0, L, H, E):       # cloison vitrée à montants noirs : E = [(u0, u1, genre)]
    with at(x0, y0, .02):
        bb('oblack', 0, -.09, H-.42, L, .09, H, .01); bb('odark', 0, -.07, 0, L, .07, .02, 0)
        for u0, u1, k in E:
            if k == 'vide': [bb('oblack', u, -.09, 0, v, .09, H-.4, .01) for u, v in ((u0-.05, u0+.05), (u1-.05, u1+.05))]; bb('owhite', u0+.2, -.1, H-.5, u1-.2, -.09, H-.47, 0); continue
            if k == 'plein': bb('omur', u0, -.13, 0, u1, .13, H-.02, .015); bb('oblack', (u0+u1)/2-.004, -.133, .1, (u0+u1)/2+.004, -.128, H-.1, 0) if u1-u0 > 2 else None; continue
            n = max(1, round((u1-u0)/1.45)); bb('oblack', u0, -.07, 0, u1, .07, .14, .005); poly('oglass', [(u0, 0, .14), (u1, 0, .14), (u1, 0, H-.42), (u0, 0, H-.42)]); [bb('oblack', u0+(u1-u0)*i/n-.035, -.07, .1, u0+(u1-u0)*i/n+.035, .07, H-.4, .005) for i in range(n+1)]
# ---------- entrepôt ----------
def garde(pts, z, h=1.05, m='ojaune', pas=1.4):
    for a, b in zip(pts, pts[1:]):
        L = math.dist(a, b); n = max(1, round(L/pas)); P = lambda t, zz: (a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t, z+zz)
        [tube(m, [P(0, v), P(1, v)], q, 6) for v, q in ((h, .024), (h*.52, .017))]; [tube(m, [P(i/n, 0), P(i/n, h)], .02, 5) for i in range(n+1)]
        q, _ = edge(a, b)
        with at(q[0], q[1], z, q[3]): bb(m, 0, -.012, 0, L, .012, .1, 0)
def palette(x, y, z=.02, w=1.2, d=1.):
    with at(x, y, z): [bb('obois', -w/2, e*(d/2-.05)-.05, .02, w/2, e*(d/2-.05)+.05, .1, 0) for e in (-1, 0, 1)]; [bb('obois', -w/2+i*(w-.12)/5, -d/2, .1, -w/2+i*(w-.12)/5+.12, d/2, .125, 0) for i in range(6)]
def caisse(x, y, z=.02, a=0, sx=1.2, sy=.9, sz=.9, fin=True, logo=True, led=False, pal=False):      # caisse de transport : coque nervurée, sangles, coins, poignées, grenouillères
    if pal:
        with at(x, y, z, a): palette(0, 0, 0, sx+.1, sy+.1)
        z += .125
    with at(x, y, z, a):
        X, Y = sx/2, sy/2; D1, D2, D3 = dict(tint=(.62, .62, .65)), dict(tint=(.8, .8, .84)), dict(tint=(.5, .5, .53)); lid = sz*.8
        bb('ogris', -X+.03, -Y+.03, .07, X-.03, Y-.03, sz-.02, .025, **D1); bb('ogris', -X, -Y, lid-.03, X, Y, lid+.015, .01, **D3); bb('ogris', -X, -Y, sz-.06, X, Y, sz, .025, **D2); bb('ogris', -X, -Y, .05, X, Y, .12, .015, **D2); [bb('orail', e*X*.62-.08, -Y+.02, 0, e*X*.62+.08, Y-.02, .06, 0) for e in (-1, 1)]
        for e in (-1, 1):
            u = e*X*.62
            for f in (-1, 1): bb('ogris', u-.045, f*Y-.02, .05, u+.045, f*Y+.02, sz+.012, .01, **D3)
            bb('ogris', u-.045, -Y-.005, sz-.01, u+.045, Y+.005, sz+.018, .006, **D3)
            for f in (-1, 1):      # coins jaunes, haut et bas
                bb('ojaune', e*(X-.1), f*(Y-.1), sz-.17, e*(X+.016), f*(Y+.016), sz+.012, .012); bb('ojaune', e*(X-.085), f*(Y-.085), .035, e*(X+.014), f*(Y+.014), .19, .012) if fin else None; bb('ogris', e*(X-.05), f*(Y-.05), .15, e*(X+.006), f*(Y+.006), sz-.15, .01, **D3)
            if fin: bb('oblack', e*X-.012, -.16, sz*.55, e*X+.006, .16, sz*.7, 0); tube('orail', [(e*(X+.01), -.13, sz*.6), (e*(X+.05), -.11, sz*.6), (e*(X+.05), .11, sz*.6), (e*(X+.01), .13, sz*.6)], .012, 5, tint=(2.5, 2.5, 2.5))
        for f in (-1, 1):
            with at(0, f*Y, 0, 0 if f < 0 else 180):
                if fin: [(bb('ochrome', v-.035, -.035, lid-.09, v+.035, .0, lid+.05, .006), bb('orail', v-.02, -.045, lid-.05, v+.02, -.03, lid+.02, 0)) for v in (-X*.3, X*.3)]; bb('ojaune', X*.62+.08, .012, .2, min(X-.08, X*.62+.2), .024, .26, 0); bb('ojaune', -X*.45, .012, lid-.22, -X*.45+.1, .024, lid-.15, 0)
                if logo and f < 0: q = min(sz*.62, sx*.42); peint('logo', 0, sz*.38-q*.38, q, .024)
                if led: bb('oblue', -X*.86, -.006, sz*.4, -X*.86+.03, .03, sz*.62, 0)
def rayonnage(x0, y, n=2, w=2.4, niv=3, pas=1.9, d=1.15, z=.02, seed=3):       # rayonnage à palettes le long de x : montants d'acier perforés, longerons, garde-corps
    q = random.Random(seed); H = niv*pas+.5
    for i in range(n+1):
        x = x0+i*w
        for e in (-1, 1):
            bb('orail', x-.05, y+e*d/2-.045, z, x+.05, y+e*d/2+.045, H, .006, tint=(3.2, 3.6, 4.4)); [bb('oblack', x-.014, y+e*(d/2+.0465)-.001, z+.2+k*.32, x+.014, y+e*(d/2+.0465)+.001, z+.28+k*.32, 0) for k in range(int(H/.32)-1)]; bb('ojaune', x-.08, y+e*d/2-.08, z, x+.08, y+e*d/2+.08, .45, .012)
        for k in range(int(H/.95)): s = 1 if k % 2 else -1; tube('orail', [(x, y-s*d/2, .3+k*.95), (x, y+s*d/2, min(H-.1, 1.25+k*.95))], .018, 4, tint=(3, 3.4, 4))
    for k in range(niv):
        zz = .16+k*pas if k == 0 else k*pas+.12
        for e in (-1, 1): bb('ojaune', x0, y+e*d/2-.03, zz-.12, x0+n*w, y+e*d/2+.03, zz, .008) if k else None
        if k: bb('orail', x0, y-d/2, zz-.03, x0+n*w, y+d/2, zz-.005, 0)
        for i in range(n):
            for s in (-.25, .25):
                t = q.random(); u = x0+w*(i+.5)+s*w; b = zz if k else z
                if t < .1: continue
                if t < .22: palette(u, y, b, w*.42, d*.86); bb('ocarton', u-w*.19, y-d*.36, b+.125, u+w*.19, y+d*.36, b+.125+q.uniform(.6, .95), .02)
                else: caisse(u, y, b, q.uniform(-2, 2), w*.41, d*.84, q.choice((.75, 1., 1.25)), k == 0, True, False, True)
    garde([(x0, y-d/2-.02), (x0+n*w, y-d/2-.02)], (niv-1)*pas+.12, .45)
def pont(x0, x1, y, z, tx):       # pont roulant : poutre-caisson nervurée, coursive, sommiers, chariot, palan et caisse élinguée
    J = 'ojaune'; bb(J, x0, y-.2, z, x1, y+.2, z+.62, .01); [bb(J, x0, y-.27, v, x1, y+.27, v+.035, 0) for v in (z-.02, z+.61)]
    n = int((x1-x0)/1.2); [bb(J, x0+(i+.5)*(x1-x0)/n-.02, y-.255, z+.02, x0+(i+.5)*(x1-x0)/n+.02, y+.255, z+.6, 0) for i in range(n)]; bb('orail', x0, y+.27, z+.5, x1, y+.85, z+.54, 0); garde([(x0+.3, y+.83), (x1-.3, y+.83)], z+.54, .75); garde([(x0+.3, y-.24), (x1-.3, y-.24)], z+.64, .5, pas=1.9)
    for x in (x0, x1): s = 1 if x == x0 else -1; bb(J, x-.05*s, y-1.15, z-.1, x+.4*s, y+1.15, z+.45, .02); [cyl('orail', (x+.05*s, y+e*.8, z-.1), (x+.3*s, y+e*.8, z-.1), .16, n=12) for e in (-1, 1)]; bb('orubber', x+.02*s, y-1.28, z+.05, x+.3*s, y-1.15, z+.3, .02)
    bb('orail', tx-.55, y-.42, z-.2, tx+.55, y+.42, z-.05, .015); bb(J, tx-.38, y-.36, z-.62, tx+.38, y+.36, z-.2, .03); cyl('orubber', (tx+.38, y, z-.42), (tx+.72, y, z-.42), .17, n=14); zz = z-1.35; [tube('orail', [(tx+e*.09, y+f*.06, z-.6), (tx+e*.09, y+f*.06, zz+.3)], .009, 4, tint=(3, 3, 3)) for e in (-1, 1) for f in (-1, 1)]
    bb(J, tx-.15, y-.1, zz, tx+.15, y+.1, zz+.34, .04); [cyl('orail', (tx+e*.1, y-.115, zz+.2), (tx+e*.1, y+.115, zz+.2), .07, n=10, tint=(2, 2, 2)) for e in (-1, 1)]; tube('ochrome', [(tx, y, zz), (tx, y, zz-.08), (tx+.075, y, zz-.15), (tx+.06, y, zz-.25), (tx-.02, y, zz-.27), (tx-.075, y, zz-.2)], [.03, .03, .032, .032, .026, .014], 8)
    b = zz-1.95; caisse(tx, y, b, 14, 1.55, 1.2, 1., True, True, False, True)
    with at(tx, y, 0, 14): [tube('ochrome', [(0, 0, zz-.24), (e*.7, f*.52, b+1.14)], .012, 5) for e in (-1, 1) for f in (-1, 1)]
def escalier_metal(x0, x1, y0, y1, H, n=16):        # monte de x1 vers x0
    s = (x1-x0)/n
    for i in range(n): z = H*(i+1)/n; a = x1-(i+1)*s; bb('ogris', a, y0+.05, z-.045, a+s+.03, y1-.05, z, 0, tint=(.75, .75, .8)); bb('ojaune', a+s, y0+.05, z-.045, a+s+.034, y1-.05, z+.002, 0)
    for y in (y0, y1): extrude('orail', [(x0, H-.28), (x1, -.0), (x1+.05, .18), (x0, H+.05)], y-.025, y+.025, tint=(1.6, 1.6, 1.7)); P = [(x1, y, .2), (x0, y, H)]; [tube('ojaune', [(p[0], p[1], p[2]+h) for p in P], q, 6) for h, q in ((1.0, .024), (.52, .016))]; [tube('ojaune', [(x1+(x0-x1)*t, y, .2+(H-.2)*t), (x1+(x0-x1)*t, y, 1.2+(H-.2)*t)], .02, 5) for t in (0, .25, .5, .75, 1)]
def arriere_camion():        # portes, barres, feux et bavettes à l'arrière du camion (repère du camion)
    with at(-3.5, 0, 0, -90):
        for e in (-1, 1):
            bb('odark', e*.02, -.05, 1.02, e*1.1, 0, 3.02, .015, tint=(.75, .75, .8)); [tube('ochrome', [(e*u, -.08, 1.05), (e*u, -.08, 3.0)], .018, 6) for u in (.25, .75)]; [bb('orail', e*1.1-.04, -.08, v, e*1.1+.02, 0, v+.12, 0, tint=(2, 2, 2)) for v in (1.2, 2., 2.8)]
            bb('orubber', e*.7, -.1, .72, e*1.12, 0, .92, .01); bb('ored', e*.95, -.108, .76, e*1.1, -.1, .88, 0); bb('owarm', e*.82, -.108, .76, e*.92, -.1, .88, 0); bb('orubber', e*.62, .1, .18, e*1.12, .14, .6, 0)
        peint('logo', 0, 1.45, 1.3, -.09); bb('orail', -1.1, -.12, .5, 1.1, 0, .62, .01)

def paravent(x, y, a=0, w=3.8, h=3.):      # écran de verre fumé devant une porte : cache l'extérieur sans fermer le passage
    with at(x, y, 0, a): bb('oconc', -w/2, -.12, 0, w/2, .12, .2, .02); bb('omur', -w/2+.06, -.03, .2, w/2-.06, .03, h, 0, tint=(.8, .8, .8)); [bb('oblack', u-.04, -.06, .2, u+.04, .06, h+.05, .01) for u in (-w/2+.04, -w/6, w/6, w/2-.04)]; bb('oblack', -w/2, -.07, h, w/2, .07, h+.1, .01); bb('oglace', -w/2+.3, -.085, h-.12, w/2-.3, -.07, h-.09, 0); bb('oglace', -w/2+.3, .07, h-.12, w/2-.3, .085, h-.09, 0)
# ---------- salle de contrôle ----------
MUR = (4096, 1024); VUES = ((30, 285, 294, 176), (355, 90, 925, 555), (1311, 640, 333, 200), (3066, 170, 688, 413), (2452, 150, 282, 170), (1311, 170, 333, 200), (30, 760, 294, 176), (2756, 700, 282, 170))
def ell(cx, cy, rx, ry, t): t = math.radians(t); return cx+rx*math.cos(t), cy+ry*math.sin(t)
def mur_ecran(cx, cy, rx, ry, a0, a1, z0, z1, n=36):       # image continue sur paroi courbe, vue de l'intérieur ; caisson et cadres sombres derrière
    V = [a1+(a0-a1)*i/n for i in range(n+1)]; P = [ell(cx, cy, rx, ry, t) for t in V]; S = [0]
    for a, b in zip(P, P[1:]): S.append(S[-1]+math.dist(a, b))
    Q = [ell(cx, cy, rx+.03, ry+.03, t) for t in V]; R = [ell(cx, cy, rx+.22, ry+.22, t) for t in V]
    for i in range(n):
        (a, b), (c, e), (f, g) = P[i:i+2], Q[i:i+2], R[i:i+2]; u, v = S[i]/S[-1], S[i+1]/S[-1]; poly('oscreenmur', [(*a, z0), (*b, z0), (*b, z1), (*a, z1)], [(u, .002), (v, .002), (v, .998), (u, .998)])
        poly('odark', [(*c, .02), (*e, .02), (*e, 4.08), (*c, 4.08)], tint=(.7, .7, .75)); poly('odark', [(*g, .02), (*f, .02), (*f, 4.08), (*g, 4.08)]); poly('oring', [(*P[i], z1), (*P[i+1], z1), (*e, z1), (*c, z1)][::-1]); poly('oring', [(*c, z0), (*e, z0), (*P[i+1], z0), (*P[i], z0)][::-1])
    for k, t in enumerate((a0, a1)): p, q = ell(cx, cy, rx-.05, ry-.05, t), ell(cx, cy, rx+.24, ry+.24, t); m = ((p[0]+q[0])/2, (p[1]+q[1])/2); cb('odark', *m, .02, .3, .3, 4.06, .02); cb('oglace', m[0]-.16, m[1], .6, .02, .05, 3., 0)
def couronne(m, cx, cy, R0, R1, z, a0, a1, n=30, up=False, **k):       # bande plate entre deux ellipses
    V = [a0+(a1-a0)*i/n for i in range(n+1)]
    for a, b in zip(V, V[1:]): q = [(*ell(cx, cy, *R0, a), z), (*ell(cx, cy, *R1, a), z), (*ell(cx, cy, *R1, b), z), (*ell(cx, cy, *R0, b), z)]; poly(m, q if up else q[::-1], **k)
def ruban(m, cx, cy, R, z0, z1, a0, a1, n=30, dedans=True, **k):
    V = [a0+(a1-a0)*i/n for i in range(n+1)]
    for a, b in zip(V, V[1:]): p, q = ell(cx, cy, *R, a), ell(cx, cy, *R, b); w = [(*p, z0), (*q, z0), (*q, z1), (*p, z1)]; poly(m, w[::-1] if dedans else w, **k)
def moniteur(x, y, z, k, w=.62, a=0):       # écran mince incliné : image du mur, pied et bras
    with at(x, y, z, a): h = w*.6; bb('orubber', -w/2-.015, -.012, .13, w/2+.015, .02, .16+h, .006); pic('oscreenmur', 0, -.014, .145, w, h, VUES[k % len(VUES)], MUR); bb('orubber', -.03, .015, .02, .03, .05, .3, 0); bb('orubber', -.13, -.05, 0, .13, .1, .014, 0)
def pupitre(cx, cy, R0, R1, a0, a1, n=30, postes=15):       # console courbe continue ; opérateurs à l'intérieur, écrans côté extérieur
    B_ = dict(tint=(1.05, 1.05, 1.05)); couronne('owhitep', cx, cy, R0, R1, .78, a0, a1, n, True, **B_); couronne('owhitep', cx, cy, R0, R1, .72, a0, a1, n, False, tint=(.3, .3, .32)); ruban('owhitep', cx, cy, R0, .72, .78, a0, a1, n, True, **B_); ruban('owhitep', cx, cy, R1, .72, .78, a0, a1, n, False, **B_); ruban('odark', cx, cy, (R1[0]-.08, R1[1]-.08), .02, .74, a0, a1, n, False, tint=(1.3, 1.3, 1.35)); ruban('odark', cx, cy, (R1[0]-.12, R1[1]-.12), .02, .74, a0, a1, n, True, tint=(1.1, 1.1, 1.15)); ruban('oglace', cx, cy, (R1[0]-.075, R1[1]-.075), .6, .625, a0, a1, n, False)
    for i in range(postes): t = a0+(a1-a0)*(i+.5)/postes; x, y = ell(cx, cy, R1[0]-.24, R1[1]-.24, t); moniteur(x, y, .78, i*3+1, .6, t-90); x, y = ell(cx, cy, R0[0]+.2, R0[1]+.2, t); keyboard(x, y, .78, t-90) if i % 2 else None
    m = 5
    for i in range(m+1):      # caissons à voyant chaud
        t = a0+(a1-a0)*(i+(.12 if i == 0 else -.12 if i == m else 0))/m; x, y = ell(cx, cy, R0[0]+.36, R0[1]+.36, t)
        with at(x, y, .02, t-90): bb('ogris', -.3, -.3, 0, .3, .3, .7, .015, tint=(.9, .9, .92)); bb('oambre2', -.17, -.306, .56, .17, -.298, .6, 0); [bb('orail', -.26, -.306, z, .26, -.3, z+.008, 0) for z in (.5, .26)]; bb('oblack', -.1, -.306, .4, .1, -.3, .43, 0)
def poste_avant(x, y, s):       # pupitre du premier plan : plateau arrondi, liseré bleu, casque ou borne lumineuse
    with at(x, y, .02):
        P = octo(-.55, -.6, .55, .6, .12); band('ogris', P, [(-.04, 0), (-.04, .82)], tint=(.75, .75, .78)); band('owhitep', P, [(-.02, .82), (.02, .84), (.02, .9), (0, .92)]); tess('owhitep', [P], .92); bb('oglace', -.565, -.42, .62, -.545, .42, .65, 0)
        if s > 0: [lathe('orubber', .02+e*.09, .05, .93, [(.0, 0), (.055, .005), (.06, .03), (.045, .05), (0, .05)], 12) for e in (-1, 1)]; tube('orubber', [(.02+.1*math.cos(q), .05+.13*math.sin(q), .97) for q in [i*math.pi/8 for i in range(9)]], .014, 6)
        else: bb('oblack', -.2, -.1, .92, .16, .1, 1.14, .02); bb('oglace', -.206, -.08, .95, -.2, .08, .99, 0); bb('oglace', -.206, -.08, 1.1, -.2, .08, 1.115, 0)

# ---------- hangar, galerie C-01, accès A-03 ----------
def murs(P, F, H=4.4):       # murs sombres sans lambris : plinthe, bandeau et gaines côté pièce, équipements côté rue
    for i in range(len(P)):
        q, L = edge(P[i], P[(i+1) % len(P)]); O = F.get(i, ())
        with at(*q):
            if i % 2 == 0: dehors(L, H, O)
            if max([o[1]+o[3] for o in O]+[0]) < 3.55: plinthe_labo(L, O)
            else:
                X = sorted({.3, L-.3, *[v for o in O if o[1] < .4 for v in (o[0]-o[2]/2-.05, o[0]+o[2]/2+.05)]})
                [bb('oblack', a, .29, .02, b, .34, .16, 0) for a, b in zip(X, X[1:]) if b-a > .1 and not any(abs((a+b)/2-o[0]) < o[2]/2 and o[1] < .4 for o in O)]
def barre(x, y, z, L, a=0, m='oglace', v=False):       # réglette murale dans son boîtier noir ; v = verticale, z = bas
    with at(x, y, z, a):
        if v: bb('oblack', -.09, -.05, 0, .09, 0, L, .01); bb(m, -.035, -.06, .05, .035, -.05, L-.05, 0)
        else: bb('oblack', -L/2-.05, -.05, 0, L/2+.05, 0, .16, .01); bb(m, -L/2, -.06, .05, L/2, -.05, .11, 0)
def jardiniere(x, y, s=.42, h=.8):       # bac de béton à filet chaud et feuillage dense
    P = octo(x-s, y-s, x+s, y+s, .08); band('oconc', P, [(0, .02), (0, h-.04), (-.04, h), (-.1, h), (-.1, h-.1)]); tess('soil', [offset(P, -.1)], h-.1); band('oambre2', P, [(.004, h-.24), (.012, h-.24), (.012, h-.18), (.004, h-.18)]); plants(offset(P, -.14), h-.1, 9, .72, ('ivy',))
def banc(x, y, a=0, L=1.8):
    with at(x, y, .02, a): bb('orubber', -L/2, -.22, .4, L/2, .22, .47, .03, tint=(1.6, 1.6, 1.7)); bb('ogris', -L/2+.05, -.2, .34, L/2-.05, .2, .4, 0); [(bb('ochrome', e*L/2-.05, -.24, .0, e*L/2+.05, .24, .49, .02)) for e in (-1, 1)]; bb('oambre2', -L/2+.1, -.15, .325, L/2-.1, -.12, .34, 0)
def panneau_mural(x, z, w, h, y=-.13): bb('odark', x-w/2, y-.06, z, x+w/2, y, z+h, .02, tint=(.75, .75, .8)); [cb('ochrome', x+e*(w/2-.07), y-.062, z+f, .03, .012, .03, 0) for e in (-1, 1) for f in (.07, h-.1)]
def vantail(x0, x1, z0, z1, k, y=-.17):       # vantail blindé : tôle sombre, cadre en relief, lettrage, bandes de danger, poignée
    c, w = (x0+x1)/2, x1-x0; G = dict(tint=(.62, .62, .66)); bb('ogris', x0, y, z0, x1, y+.12, z1, .02, tint=(.36, .36, .39))
    for u0, u1, v0, v1 in ((x0+.05, x0+.13, z0+.06, z1-.06), (x1-.13, x1-.05, z0+.06, z1-.06), (x0+.13, x1-.13, z1-.16, z1-.06), (x0+.13, x1-.13, z0+.06, z0+.16)): bb('ogris', u0, y-.03, v0, u1, y, v1, .01, **G)
    [bb('oblack', x0+.13, y-.004, z, x1-.13, y, z+.01, 0) for z in (z0+.72, z1-.42)]; peint(k, c, z0+1.15 if k == 'logo' else z0+1.35, w*.68, y-.008); peint('bandes', c, z0+.32, w*.62, y-.008)
    e = 1 if k == 'logo' else -1; u = c+e*(w/2-.09); bb('oblack', u-.07, y-.07, z0+1.1, u+.07, y-.02, z0+1.55, .015); bb('ojaune', u-.03, y-.085, z0+1.24, u+.03, y-.07, z0+1.4, .008)
def acces_a03(H=2.7, w=1.32):       # portail d'accès sécurisé : cadre de béton chanfreiné, deux vantaux coulissés, réglettes et lecteur ; axe en x = 0, face à -Y
    vantail(-w-1.36, -w-.02, .06, H, 'logo'); vantail(w+.02, w+1.36, .06, H, 'a03'); X = w+1.4
    for e in (-1, 1):
        o = lambda P: [(e*x, z) for x, z in P][::e]
        extrude('oconc', o([(X, 0), (X+.42, 0), (X+.42, H+.45), (X, H-.1)]), -.34, .02); extrude('oconc', o([(X-.62, H+.1), (X, H-.1), (X+.42, H+.45), (X-.2, H+.78)]), -.34, .02); extrude('odark', o([(X+.08, .1), (X+.34, .1), (X+.34, .85), (X+.08, 1.05)]), -.4, -.34); bb('oambre2', e*(X+.21)-.09, -.41, .3, e*(X+.21)+.09, -.4, .34, 0); bb('oambre2', e*(X+.21)-.09, -.41, .44, e*(X+.21)+.09, -.4, .48, 0); bb('oglace', e*(X+.21)-.03, -.355, 1.75, e*(X+.21)+.03, -.34, 2.5, 0)
    bb('oconc', -X+.2, -.34, H+.1, X-.2, .02, H+.78, .03); bb('oblack', -1.15, -.36, H+.42, 1.15, -.34, H+.62, .005); bb('oglace', -1.05, -.37, H+.49, 1.05, -.36, H+.55, 0); [bb('oambre2', e*1.05-.42, -.36, H+.16, e*1.05+.42, -.34, H+.2, 0) for e in (-1, 1)]; bb('ojaune', -X, -.3, .0, X, -.26, .035, 0)
    bb('orubber', X+.08, -.43, 1.15, X+.34, -.34, 1.62, .02); pic('oscreenmur', X+.21, -.436, 1.3, .2, .27, VUES[4], MUR)
