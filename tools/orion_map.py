"""Map Orion Research d'après le plan « MAP OVERVIEW » (1 px du plan = 8 cm : le site de 1 km devient une cour de 120 m x 77 m, à l'échelle d'une vague d'ennemis).
blender -b --factory-startup --python tools/orion_map.py -- dossier_textures sortie.glb dossier_polyhaven dossier_textures_jeu [apercu.jpg [vues]]"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
from orion_kit import *
A = sys.argv[sys.argv.index('--')+1:]; D = os.path.abspath(A[0]).replace('\\', '/'); M = lambda n, t=None, tile=2., **k: omat(n, t, tile, d=D, **k)
for n, t in dict(opanel=4., oconc=3., odark=3.2, ofloor=5., oroad=6., oint=3., oroof=5., ogris=2.4, ocrate=1., orock=7., osea=22.).items(): M(n, n, t)
M('soil', 'soil', 2.); M('bark', 'bark', 1.)
for n in ('olive', 'ivy', 'grass'): M(n, n, 1., mask=True)
M('omark', 'omark', 1., mask=True); M('osign', 'osign', 1., emtex=True, emit=1.6, rough=.5); M('oscreen', 'oscreen', 1., emtex=True, emit=2.2, rough=.3); M('ocity', 'ocity', 1., emtex=True, emit=.7, rough=.6)
for n, c, e in (('oblue', (.10, .42, 1.), 6.), ('owarm', (1., .52, .18), 5.), ('owhite', (.80, .90, 1.), 4.), ('ored', (1., .06, .04), 5.), ('oholo', (.16, .55, 1.), 4.)): M(n, color=c, emit=e)
for n, c, ro, me in (('orail', (.028, .030, .034), .42, .6), ('orubber', (.018, .018, .020), .85, 0), ('oyellow', (.50, .205, .015), .42, .1), ('owhitep', (.52, .54, .56), .38, 0), ('olaq', (1., 1., 1.), .26, .3), ('oblack', (.008, .010, .014), .05, 0), ('ofabric', (.045, .06, .10), .9, 0)): M(n, color=c, rough=ro, metal=me)
M('oglass', color=(.10, .16, .20), alpha=.16, rough=.05); M('ocrystal', color=(.10, .45, 1.), alpha=.28, emit=.9, rough=.05)
R0 = 4.4     # niveau des toits-terrasses et des passerelles
RIM = [(12, -42), (12, -34.5), (30, -34.5), (37, -27), (46, -18), (48.5, -5), (50, 0), (59, -.5), (65.5, 5), (65.5, 14), (60, 18.5), (50, 18.5), (46, 24), (30, 34), (8, 35.5), (-34, 35.5), (-40, 23), (-54, 17.5), (-55, -4), (-50.5, -9), (-50.5, -26), (-40, -31), (-16, -34.5), (-12, -34.5), (-12, -42)]
def inside(x, y, P): return sum((P[i][1] > y) != (P[i-1][1] > y) and x < (P[i-1][0]-P[i][0])*(y-P[i][1])/(P[i-1][1]-P[i][1])+P[i][0] for i in range(len(P))) % 2 == 1
A03, A02, A01, ANX = octo(-29, 17, -7, 30.5, 2.2), octo(-50, 1, -30, 14.4, 2.2), octo(-46, -23.6, -29, -8, 2.2), octo(12, 18.6, 21, 30.5, 1.4)
B02, B01, C01, C02 = octo(24.5, 7, 40, 20.6, 2.2), octo(30, -13.6, 43.5, -1, 2.2), octo(-8.5, -30.4, 8.5, -18, 1.6), octo(12.5, -31.5, 28.5, -17, 1.6)
INS = dict(a03=A03, a02=A02, a01=A01, anx=ANX, b02=B02, b01=B01, c01=C01, c02=C02)
def region(p):
    if p.z < 7:
        for n, P in INS.items():
            if (p.z < R0-.31 or n == 'c02') and inside(p.x, p.y, offset(P, -.31)): return 'in'+n
    if not inside(p.x, p.y, offset(RIM, 1.5)) or p.z < -.5: return 'loin'
    return ('n' if p.y > 8 else 's' if p.y < -8 else 'c')+('o' if p.x < -14 else 'e' if p.x > 14 else 'm')
K.region = region; K.occlusion = lambda *a, **k: (lambda p, n: 1); K.shade = lambda m, p: .93+.1*mn.noise(p*.4)
# ---------- sol et marquages ----------
tess('ofloor', [RIM], 0)
def road(x0, y0, x1, y1): poly('oroad', [(x0, y0, .008), (x1, y0, .008), (x1, y1, .008), (x0, y1, .008)])
road(-3.2, -42, 3.2, -13); road(-3.2, 13, 3.2, 35); road(13, -2.6, 29.5, 2.6)
for s in (-1, 1): line(s*3.2, -42, s*3.2, -30.6); line(s*3.2, -17.8, s*3.2, -13); line(s*3.2, 13, s*3.2, 34.6); line(13, s*2.6, 29.5, s*2.6)
for y in range(-40, -13, 3): line(0, y, 0, y+1.5, .12, True) if not -31 < y < -17 else None
for y in range(14, 33, 3): line(0, y, 0, y+1.5, .12, True)
for i in range(6): [mark((272+i*28, 780, 56, 232), -2.6+i*1.04, y, .55, 2.2) for y in (-14.6, 14.6)]
hatch(0, -17.2, 6.2, .7); hatch(0, -31.4, 6.2, .7); mark((768, 514, 254, 252), -18, 9.2, 3, 3); mark((768, 514, 254, 252), 0, -11.6, 2.4, 2.4); mark((514, 514, 252, 252), -23, -.6, 2, 2, 90); mark((514, 514, 252, 252), 20, 0, 2, 2, -90)
for k, (x, y) in enumerate(((-14.6, 12.6), (14.6, -12.4), (-22, -15))): mark((576+k*128, 832, 128, 128), x, y, 2.2, 2.2)
for i in range(5): line(16+i*2.9, 11.6, 16+i*2.9, 6.6)
for i in range(4): line(-28+i*3., -24, -28+i*3., -29.4)
# ---------- place du cristal ----------
def ring(m, r0, r1, z, n=48, **k):
    for i in range(n): a, b = 2*math.pi*i/n, 2*math.pi*(i+1)/n; poly(m, [(r0*math.cos(a), r0*math.sin(a), z), (r1*math.cos(a), r1*math.sin(a), z), (r1*math.cos(b), r1*math.sin(b), z), (r0*math.cos(b), r0*math.sin(b), z)], **k)
lathe('oconc', 0, 0, 0, [(4.1, 0), (4.1, .3), (4.02, .36), (3.4, .36), (3.4, .62), (3.32, .68), (2.2, .68), (2.2, .95), (2.1, 1.0), (0, 1.0)], 24)
lathe('oblue', 0, 0, .1, [(4.12, 0), (4.14, .0), (4.14, .1), (4.12, .1)], 24); lathe('oblue', 0, 0, .43, [(3.42, 0), (3.44, 0), (3.44, .1), (3.42, .1)], 24); lathe('oblue', 0, 0, 1.0, [(1.5, .0), (1.5, .03), (1.35, .03), (1.35, 0)], 24)
ring('oblue', 6.1, 6.25, .014); ring('oblue', 5.3, 5.36, .014); ring('oroad', 6.5, 13.8, .006); [line(8.75*math.cos(a), 8.75*math.sin(a), 8.75*math.cos(b), 8.75*math.sin(b), .12) for a, b in ((math.radians(i*7.5), math.radians(i*7.5+7.5)) for i in range(48))]
plants([(3.2*math.cos(i*.785), 3.2*math.sin(i*.785)) for i in range(8)], .72, 26, .55)
def crystal(z, s):
    V = [(1.35*math.cos(i*math.pi/3), 1.35*math.sin(i*math.pi/3), 1.75) for i in range(6)]; W = [(.75*math.cos((i+.5)*math.pi/3), .75*math.sin((i+.5)*math.pi/3), 2.45) for i in range(6)]; P = lambda p: tuple(Vector(p)*s+Vector((0, 0, z))); E = set()
    F = [((0, 0, 0), V[i], V[(i+1) % 6]) for i in range(6)]+[(V[i], W[i], V[(i+1) % 6]) for i in range(6)]+[(V[(i+1) % 6], W[i], W[(i+1) % 6]) for i in range(6)]+[(W[i], (0, 0, 2.75), W[(i+1) % 6]) for i in range(6)]
    for f in F: f = [P(p) for p in f]; poly('ocrystal', f[::-1]); [E.add(tuple(sorted((f[i], f[(i+1) % 3])))) for i in range(3)]
    for a, b in E: tube('oholo', [a, b], .035, 5, False)
crystal(1.15, 1.25); cb('oblue', 0, 0, 1.0, .5, .5, .25, 0); light('bleu', 0, 0, 5.4); [light('bleu', 5*math.cos(a), 5*math.sin(a), 1.4) for a in (.8, 2.4, 3.9, 5.5)]
def arc(r0, r1, a0, a1, n=4): t = [math.radians(a0+(a1-a0)*i/n) for i in range(n+1)]; return [(r1*math.cos(a), r1*math.sin(a)) for a in t]+[(r0*math.cos(a), r0*math.sin(a)) for a in t[::-1]]
for i in range(8): planter(arc(6.9, 8.5, 45*i+22.5-13, 45*i+22.5+13), .7, 1 if i % 2 else 0, 22, s=.8)
for a in ():      # murets extérieurs de la rotonde
    P = arc(11.8, 12.2, a-13, a+13, 5); band('oconc', P, [(0, 0), (0, 1.0), (-.06, 1.06)]); tess('oconc', [offset(P, -.06)], 1.06); band('owarm', P, [(.004, .12), (.03, .12), (.03, .18), (.004, .18)], skip=range(5, 12))
for x, y, a in ((-4.4, -14.6, 0), (4.4, -14.6, 0), (-14.6, 3.6, 90), (-14.6, -5.2, 90), (14.9, 3.9, 90), (20.4, -3.6, 0), (4.4, 14.8, 0), (-4.4, 14.8, 0)): banner(x, y, a, 4.2, 'aile' if x > 14 or y > 14 else 'ban')
for a in range(0, 360, 30): bollard(8.2*math.cos(math.radians(a+15)), 8.2*math.sin(math.radians(a+15))) if a % 90 == 0 else None
# jardins octogonaux du plan
for x, y, s, t in ((-22.2, -7., 2., 1), (-24, 7.2, 1.9, 1), (-9.6, -16.2, 0, 0), (21.6, -6.8, 2.5, 2), (19.4, 6.0, 0, 0), (-3.2, 21, 0, 0), (7.2, 17.6, 1.9, 1), (-17., -14., 1.8, 1), (45.6, 3.6, 1.6, 1), (44.4, 15.2, 1.9, 1), (-43, 21.6, 0, 0), (-36, 19, 1.8, 1), (-22, -30, 1.7, 1), (33, -22.5, 2.1, 2), (27.4, 28, 1.8, 1), (-6.4, 33.2, 1.2, 0), (-49, -.2, 0, 0)):
    if s: planter(octo(x-s, y-s, x+s, y+s, s*.55), .75, t, None, True, 1.1)
# ---------- A-03 Research : façade principale ----------
hole3 = octo(-23.05, 17.4, -12.95, 26.75, 2.5)
block(A03, R0, {0: [(8.8, 0, 7., 3.9, 'auto*blue'), (3.1, .7, 2.1, 2.6, 'glass'), (14.5, .7, 2.1, 2.6, 'glass')], 2: [(4., 0, 2.8, 2.8, 'auto*warm'), (7.6, .9, 2., 2., 'glass')], 4: [(5., 0, 2.4, 2.7, 'auto*warm'), (11., .9, 4., 2., 'glass')], 6: [(3., .9, 2.6, 2.2, 'glass'), (7., .9, 2.6, 2.2, 'glass')]}, gaps={0: [(.0, 1.9), (15.7, 17.6)], 2: [(3.5, 6.1)]}, hole=hole3, tin=(.95, .97, 1.05), wains=('odark', 'owhite', 3.2))
UP = octo(-23.4, 17-.45, -12.6, 27.4, 1.7)     # étage de la verrière et grand panneau
for i in range(8):
    q, L = edge(UP[i], UP[(i+1) % 8])
    with at(*q): wall(L, 9.6, {0: [(1.3, 5., 1.9, 3.6, 'glass'), (L-1.3, 5., 1.9, 3.6, 'glass')], 1: [(L/2, 5., L-.5, 3.6, 'glass')], 7: [(L/2, 5., L-.5, 3.6, 'glass')], 2: [(L/2, 5.4, L-1., 3.1, 'glass')], 6: [(L/2, 5.4, L-1., 3.1, 'glass')], 4: [(L/2, 5.4, L-1., 2.6, 'glass')]}.get(i, ()), z0=R0-.3)
tess('odark', [offset(UP, -.2)], 9.3, False, tint=(.8, .82, .88)); tess('oroof', [UP], 9.6); [bb('oconc', p[0]-.24, p[1]-.24, R0, p[0]+.24, p[1]+.24, 8.9, .05) for p in UP]; band('oconc', UP, [(.02, 8.6), (.5, 8.85), (.5, 9.5), (.35, 9.7), (-.4, 9.7), (-.4, 9.55)]); band('oblue', UP, [(.505, 9.05), (.53, 9.05), (.53, 9.13), (.505, 9.13)], skip=(0, 4)); rails([(*p, ) for p in offset(UP, -.1)], 9.65, .9, True)
with at(-18, 16.55, 0):
    bb('odark', -2.15, -.75, 4.5, 2.15, .1, 9.75, .12); [bb('orail', s*2.0-.03, -.77, 4.6, s*2.0+.03, -.74, 9.6, 0) for s in (-1, 1)]; pic('osign', 0, -.757, 5.05, 3.9, 3.9, SIGN['logo']); bb('odark', -3.3, -.75, 4.0, 3.3, .1, 4.5, .06); bb('oblue', -2.6, -.72, 4.14, 2.6, -.55, 4.22, 0)
    for s in (-1, 1):      # jambes inclinées de l'entrée
        extrude('oconc', [(s*3.6, 0), (s*4.5, 0), (s*4.5, 4.6), (s*3.6, 4.6)][::s], -.75, .5); q = [(s*3.2, 4.4), (s*4.4, 3.1), (s*4.5, 3.1), (s*4.5, 5.6), (s*3.2, 5.6)][::-s]; extrude('odark', q, -.8, .4); q = [(s*3.25, 4.3), (s*4.3, 3.15), (s*4.38, 3.22), (s*3.33, 4.37)][::s]; extrude('oblue', q, -.84, -.8)
        for x in (3.9,): bb('owarm', s*x-.06, -.8, .6, s*x+.06, -.74, 2.2, 0)
for x0 in (-26.8, -11.1):
    with at(x0+1.9, 17-6.6-.05, 0, 90): stairs(R0, 1.9)
with on(A03, 1): sign('A-03', 1.55, 1.5, 2.3)
with on(A03, 7): sign('A-03', 1.55, 1.5, 2.3)
for x, y in ((-22.7, 13.2), (-13.3, 13.2)): planter([(x-1., y-.6), (x+1., y-.6), (x+1., y+.6), (x-1., y+.6)], .6, 1, 12, s=.42)
banner(-22.6, 15.3); banner(-13.4, 15.3); [bollard(x, 14.9) for x in (-21, -15)]
mast(-9.5, 27.8, R0, 7); mast(-26.6, 28, R0, 5.5); hvac(-26.4, 22.5, R0, 90); hvac(-9.4, 19.6, R0, 90, .8); hvac(-18, 24, 9.6); hvac(-15, 21, 9.6, 90, .8); duct(-27.2, 25, -24, 25, R0); mast(-20.6, 25.6, 9.6, 4)
# intérieur A-03 : atrium, accueil, ADN, salle sécurisée et serveurs au nord
lathe('odark', -18, 21.6, .02, [(1.5, 0), (1.5, .25), (1.2, .4), (0, .4)], 20); lathe('oblue', -18, 21.6, .3, [(1.52, 0), (1.53, .04), (1.5, .04)], 20); dna(-18, 21.6, .5, 4.6, .6); ring_ = lathe('orail', -18, 21.6, 6.6, [(2., 0), (2., .15), (1.8, .15), (1.8, 0)], 24); lathe('oblue', -18, 21.6, 6.56, [(1.8, .02), (1.9, 0), (2., .02)][::1], 24); light('bleu', -18, 21.6, 3.2)
with at(-29, 27, .02): wall(21.6, R0-.32, [(4.6, 0, 1.9, 2.5, 'open*blue'), (11, 0, 2.6, 2.6, 'open*blue'), (17.6, 0, 1.9, 2.5, 'open*blue'), (7.8, .9, 2.6, 1.8, 'glass'), (14.4, .9, 2.6, 1.8, 'glass')], 'odark', 'ogris', .22, x0=.4)
with at(-18, 26.98, 0): sign('secure', 3.4, 2.95, 1.9, -.05); sign('secure', -3.4, 2.95, 1.9, -.05); bb('oblue', 1.55, -.06, 1.1, 1.75, 0, 1.4, 0); bb('orail', 1.5, -.05, 1.05, 1.8, 0, 1.5, 0)
counter(-24.6, 22.4, -90, 4.2); counter(-11.4, 22.4, 90, 4.2); sofa(-25.4, 18.7, 180, 2.2); sofa(-10.6, 18.7, 180, 2.2)
for x in (-27.6, -8.4): ipot(x, 26.2); ipot(x, 20.8)
for i, x in enumerate((-26.8, -25.9, -25., -21.8, -20.9, -20., -11., -10.1, -9.2)): server(x, 29.6 if abs(x+18) < 8 else 29.2)
for x, a in ((-22.4, 0), (-13.8, 0)): ocrate(x, 28.1, .02, 12, 1.1, .8, .8)
with at(-22.55, 26.95): screen(4, -2.6, -.08, 1.2, 1.7)
with at(-13.4, 26.95): screen(2, 2.4, -.08, 1.2, 1.7)
for y in (19.2, 24.2): lampbar(-25.8, y, R0-.34, 3., 0, kind='int'); lampbar(-10.2, y, R0-.34, 3., 0, kind='int')
for x in (-25, -18, -11): lampbar(x, 28.6, R0-.34, 3.2, 0, 'oblue', 'bleu')
for x in (-21.6, -18, -14.4): lampbar(x, 21.6, 9.26, 6, 90, kind='int')
WAINS[0] = None
carpet(-27., 19.4, -23.4, 25.4); carpet(-12.6, 19.4, -9., 25.4)
for x, y, a in ((-28.62, 23.5, 90), (-7.38, 20.1, -90)):
    with at(x, y, 0, a): [bb('odark', u-.75, -.1, 1.3, u+.75, 0, 2.9, .02) for u in (0,)]; screen(3 if a > 0 else 11, 0, -.11, 1.45, 1.3, .7, False); pic('osign', 0, -.11, 2.2, 1.2, .375, SIGN['wide'])
tank(-26.2, 28.3); tank(-9.6, 27.9); holotable(-18, 28.2, 0, .02, 2.2, 1.1)
for x in (-22.9, -13.1): bb('orail', x-.03, 18.6, .02, x+.03, 19.6, 1.02, 0)
with at(-18, 19.2, 0, 0): [(cb('ogris', u, 0, .02, .22, .9, 1., .03, tint=(1.6, 1.6, 1.7)), bb('oblue', u-.02, -.46, .9, u+.02, .46, 1.025, 0)) for u in (-3.4, -2.2, 2.2, 3.4)]
# ---------- annexe (poste de sécurité, départ de la passerelle nord) ----------
block(ANX, R0, {0: [(1.2, 1., 1.4, 1.6, 'glass*warm')], 2: [(4.5, 0, 2.4, 2.6, 'auto*warm')], 6: [(4.5, 0, 2.4, 2.6, 'auto*warm')], 4: [(3.1, 1.1, 3.4, 1.6, 'glass')]}, gaps={0: [(2.2, 4.1)], 6: [(3.8, 6.4)]}, tin=(.8, .84, .95), wains=('odark', 'oyellow', 2.6))
with at(16.5+1, 12, 0, 90): stairs(R0, 1.9)
YB = 19.2+4.8; bridge((-7, YB), (12, YB), R0, posts=(3., 14.8))
desk(14.2, 28.6, 0, 2., 5); desk(18.4, 28.6, 0, 2., 9); lockers(13., 20., 0, 3); rack(20, 27.3, 90, 2., 2, 1.2, .7); ocrate(19.2, 20.6, .02, 20); lampbar(16.5, 22, R0-.34, 3, 90, kind='int'); lampbar(16.5, 27, R0-.34, 3, 90, kind='int')
with at(14, 30.18): [screen(5+k % 2, k*1.7, -.05, 2.75, 1.5) for k in range(3)]
hvac(18.8, 28.4, R0); mast(13.8, 28.6, R0, 6)
holotable(16.4, 21.6, 0, .02, 2.4, 1.3); portique(15.1, 24.6, 90); shelf(18.2, 30.15, 0, 1.8); wrapped(13.2, 27.4, 5, .02, 1.); servante(20.1, 22.2, 90)
with at(12.34, 21.4, 0, 90): bb('odark', -.9, -.12, 1.1, .9, 0, 2.6, .02); [(bb('orail', -.75, -.2, 1.3+i*.4, .75, -.12, 1.34+i*.4, 0), bb('orubber', -.6, -.26, 1.35+i*.4, .45, -.2, 1.46+i*.4, .02), bb('orubber', -.1, -.26, 1.2+i*.4, .02, -.2, 1.36+i*.4, .01)) for i in range(3)]
# ---------- A-02 Labs ----------
block(A02, R0, {2: [(4.5, 0, 6.4, 3.3, 'auto*blue')], 0: [(3.6, .7, 4.4, 2.6, 'glass'), (8.4, 0, 2.6, 2.7, 'auto*blue'), (12.6, .7, 4., 2.6, 'glass')], 4: [(4., .7, 4., 2.6, 'glass'), (9.4, 0, 2.4, 2.7, 'auto*warm'), (13., .7, 3., 2.6, 'glass')], 6: [(4.5, 1.2, 5., 2., 'glass')]}, gaps={2: [(.1, 2.8)], 0: [(7.1, 9.7)]}, tin=(1.15, 1.18, 1.28), wains=('owhitep', 'oblue', 3.))
with on(A02, 1): sign('A-02', 1.55, 1.3, 2.3)
with on(A02, 3): sign('logo', 1.55, 1., 2.1)
LX, LY = -40, 7.7
lathe('odark', LX, LY, .02, [(1.7, 0), (1.7, .3), (1.5, .45), (0, .45)], 24); lathe('oblue', LX, LY, .34, [(1.6, .12), (1.45, .13), (1.4, .12)][::1], 24); lathe('oglass', LX, LY, .45, [(1.25, 0), (1.25, 2.9)], 20); lathe('odark', LX, LY, 3.35, [(1.3, 0), (1.6, .15), (1.6, .75)], 24); lathe('oblue', LX, LY, 3.3, [(1.32, .06), (1.6, .19), (1.62, .24)], 24); dna(LX, LY, .6, 2.7, .5); light('bleu', LX, LY-1.9, 2.4); light('bleu', LX, LY+1.9, 2.4)
ringp = [(LX+2.7*math.cos(i*math.pi/14), LY+2.7*math.sin(i*math.pi/14)) for i in range(28)]
for a, b in zip(ringp, ringp[1:]+ringp[:1]): line(*a, *b, .1, z=.03)
for x, y, a in ((-46.6, 11.6, 0), (-46.6, 8.8, 180), (-46.6, 5.4, 0), (-43.6, 12.6, 0), (-36.2, 12.4, 0), (-34, 9.8, 180), (-45.4, 2.8, 180), (-35.4, 3., 180)): bench_lab(x, y, a, 2.6); chair(x+.3, y-(.8 if a == 0 else -.8), a+180)
with at(-49.66, 7.7, 0, 90): [screen(k, u, -.09, 3.15, 1.7) for k, u in ((2, -1.9), (12, 0), (4, 1.9))]
for x, y in ((-48.6, 13.2), (-31.4, 12.2), (-31.6, 2.8)): ipot(x, y)
server(-47.9, 2.2, 0)
for x in (-46, -34): 
    for y in (4.4, 10.8): lampbar(x, y, R0-.34, 3.4, 0, kind='int')
lampbar(-40, 12.4, R0-.34, 3.4, 0); lampbar(-40, 3., R0-.34, 3.4, 0)
for y in (4.4, 6.2, 9.6): tank(-49.1, y, .02, 1.9)
tank(-31., 10.6, .02, 1.7); lathe('orail', LX, LY, 3.72, [(2.2, 0), (2.9, 0), (2.95, .06), (2.9, .16), (2.2, .16), (2.2, 0)], 36, tint=(2.5, 2.5, 2.6)); lathe('oblue', LX, LY, 3.7, [(2.42, .01), (2.68, .01)][::-1], 36); [tube('orail', [(LX+1.5*math.cos(a), LY+1.5*math.sin(a), 3.8), (LX+2.4*math.cos(a), LY+2.4*math.sin(a), 3.8)], .05, 5) for a in (0, 1.57, 3.14, 4.71)]
with at(-32.9, 14.08): sign('A-02', 0, 1.7, 1.7, -.06)
for x0, x1, y in ((-47.9, -43.2, 10.2), (-47.9, -43.2, 7.2), (-37.6, -32.6, 11.2), (-37.6, -33.4, 4.4)): line(x0, y, x1, y, .1, z=.03)
hvac(-46, 11, R0); hvac(-46, 6, R0, 90); hvac(-34, 11.6, R0, 0, .8); duct(-44, 11, -36, 11, R0); mast(-48, 3.4, R0, 5); ocrate(-41, 3, R0, 15); ocrate(-37.8, 9, R0, 80); stack(-33, 8.8, 20, 2, 1, 1, R0)
# tour d'accès et passerelles ouest
TW = [(-19.4, 2.6), (-15.6, 2.6), (-15.6, 6.6), (-19.4, 6.6)]; YA = 4.7
for i in range(4):
    q, L = edge(TW[i], TW[(i+1) % 4])
    with at(*q): wall(L, R0-.02, {1: [(2., 0, 2.4, 2.6, 'open*warm')], 3: [(2., 0, 2.4, 2.6, 'open*warm')]}.get(i, ()))
tess('ogris', [offset(TW, -.1)], R0-.3, False); tess('oroof', [TW], R0); band('oconc', TW, [(.02, R0-.9), (.3, R0-.7), (.3, R0-.1), (.2, R0)]); parapet(TW, R0, {0: [(1.6, 3.5)], 3: [(.55, 3.25)]}); light('mur', -17.5, 4.6, 3.4)
with at(-15.9, 2.6-6.65, 0, 90): stairs(R0, 1.9)
bridge((-30, YA), (-19.4, YA), R0, 2.4)
bridge((-39.4, -8), (-39.4, 1), R0, 2.6)
# ---------- A-01 Admin ----------
block(A01, R0, {2: [(3.4, .8, 3., 2.4, 'glass'), (8., 0, 3.4, 2.9, 'auto*blue')], 4: [(8.2, 0, 2.6, 2.7, 'auto*warm'), (3., .9, 3.2, 2., 'glass')], 6: [(5.6, 0, 2.4, 2.7, 'auto*warm'), (9.4, .9, 2.4, 2., 'glass')], 0: [(3.2, .9, 3.6, 2.2, 'glass'), (9., .9, 3.6, 2.2, 'glass')]}, gaps={4: [(6.9, 9.5)], 0: [(8.9, 10.8)]}, tin=(.9, .88, .88), wains=('ofabric', 'owarm', 2.8))
with on(A01, 1): sign('A-01', 1.55, 1.5, 2.3)
with on(A01, 3): sign('logo', 1.55, 1., 2.1)
with at(-41.5, -26., 0): stairs(R0, 1.9, 1.9, (True, False))
bb('oconc', -34.9, -24.12, R0-.3, -33., -23.5, R0, 0)
counter(-32.4, -13.4, 90, 4.); sofa(-31., -21., 0+180, 2.); sofa(-33.6, -21.6, 180, 2.); ipot(-30.4, -11.); ipot(-30.2, -19.6)
for x in (-43., -39.8):      # plateau de bureaux et cloisons basses
    for y in (-19.8, -16.6): desk(x, y, 0, 1.9); desk(x, y+1.05, 180, 1.9)
with at(-45.7, -12.2, .02): wall(6.4, 3.2, [(1.9, .5, 2.8, 2.3, 'glass'), (4.9, 0, 1.9, 2.5, 'open')], 'odark', 'ogris', .14)
bb('owhitep', -44.6, -10.8, .74, -41., -9.6, .8, .02); bb('odark', -43.4, -10.4, .02, -42.2, -10, .74, 0); [chair(x, y, a) for x in (-44.2, -42.8, -41.4) for y, a in ((-9.1, 0), (-11.3, 180))]
with at(-36.6, -15.8, .02, 90): wall(5.4, 1.5, (), 'odark', 'odark', .16); pic('osign', 2.7, -.01, .3, 3.2, 1.0, SIGN['wide'])
with at(-36.76, -10.4, .02, 270): pic('osign', 2.7, -.01, .3, 3.2, 1.0, SIGN['wide'])
lockers(-37.6, -23., 0, 4)
for x, y in ((-42, -18.2), (-42.6, -10.6), (-33, -18.6), (-33, -12.4)): lampbar(x, y, R0-.34, 3.4, 0, kind='int')
for x in (-42, -33): lampbar(x, -15, R0-.34, 3.2, 0, 'owarm')
carpet(-44.4, -21., -38.6, -14.6); carpet(-33.9, -21.6, -30.2, -18.4); carpet(-45., -11.9, -40.6, -8.9)
for y in (-21.4, -18.6): shelf(-45.66, y, 90, 1.8)
shelf(-35.2, -23.28, 180, 1.8); bb('odark', -32.9, -20.2, .02, -32.1, -19.8, .32, .02); bb('owhitep', -33.1, -20.4, .32, -31.9, -19.6, .37, .015)
with at(-42.6, -8.32): bb('odark', -1.5, -.09, 1.1, 1.5, 0, 2.7, .02); screen(3, -.7, -.1, 1.3, 1.3, 1.1, False); screen(13, .7, -.1, 1.3, 1.3, 1.1, False)
with at(-29.32, -18.2, 0, -90): sign('A-01', 0, 3.25, 1.9, -.06)
hvac(-43, -20, R0); hvac(-33, -20.6, R0, 0, .8); mast(-44.4, -11, R0, 5); stack(-34, -13, 30, 2, 1, 1, R0); ocrate(-41.4, -15, R0, 10)
# ---------- B-02 Operations : hangar, parabole ----------
block(B02, R0, {6: [(5.2, 0, 5.6, 3.6, 'gar*warm')], 0: [(5.6, 0, 3., 3., 'auto*blue'), (9.2, .9, 2., 2., 'glass')], 4: [(3., .9, 3., 2., 'glass'), (8.4, 0, 2.4, 2.7, 'auto*warm')], 2: [(4.6, .9, 5., 2., 'glass')]}, mo='odark', gaps={0: [(6.5, 9.1)], 2: [(7.4, 9.2)]}, tin=(.55, .57, .63), wains=('odark', 'oyellow', 2.8))
with on(B02, 7): sign('B-02', 1.55, 1.5, 2.4)
with on(B02, 5): sign('logo', 1.55, 1., 2.1)
with on(B02, 6): sign('wide', 5.2, 4.55, 4.2)
jeep(32.3, 15.4, 178, .02)
with at(36.4, 20.24): [screen(k, u, -.06, 1.25, 1.75) for k, u in ((9, -1.2), (8, .7))]
ocrate(27.5, 10.4, .02, 68, 1.7, 1., .82); laptop(27.35, 10.6, .85, -62); ocrate(29.3, 9.4, .02, 12, 1.1, .8, .62); drone(29.3, 9.4, .87, 35, .75); drone(36.9, 10.4, 2.5, 220, .9); desk(35.4, 18.9, 0, 2.2, 9); bench_lab(38.4, 11., 90, 2.8); drone(38.3, 10.3, .98, 40, .9)
rack(38.7, 15.6, 90, 2.6, 2, 1.4, .9); stack(36.4, 8.9, 0, 2, 1, 2, .02); ocrate(35.6, 10.6, .02, 20); ocrate(26.6, 18.6, .02, 40); servante(34.6, 12.4, 80); servante(28.2, 18.9, 175); tyres(39.1, 18.6, 4); tyres(38.2, 19.2, 2); wrapped(25.7, 10.6, 90); shelf(33., 20.26, 0, 1.6); lockers(26.9, 20.2, 0, 2); odrum(26, 19.4, .02)
for s in (12.6, 18.2): line(26.4, s, 35.6, s, .14, z=.03)
line(35.6, 12.6, 35.6, 18.2, .14, z=.03); line(29.4, 12.6, 29.4, 18.2, .1, z=.03)
with at(39.66, 13., 0, -90): sign('B-02', 1.1, 3.1, 1.7, -.06)
for x in (28, 33, 37.4):
    for y in (11, 16.6): lampbar(x, y, R0-.34, 3., 0, kind='int')
def bigdish(x, y, z, s=1., az=215):
    lathe('oconc', x, y, z, [(1.5, 0), (1.5, .6), (1.1, .9), (.8, 1.5)], 14); lathe('odark', x, y, z+1.5, [(.8, 0), (.8, 1.2), (0, 1.3)], 12); M0 = T[-1] @ Matrix.Translation((x, y, z+3.2)) @ Matrix.Rotation(math.radians(az), 4, 'Z') @ Matrix.Rotation(math.radians(48), 4, 'Y'); T.append(M0)
    P = [(3.6*k/6, 1.15*(k/6)**2) for k in range(7)]; lathe('owhitep', 0, 0, 0, [(a, b) for a, b in P], 28, tint=(.9, .9, .9)); lathe('owhitep', 0, 0, .06, [(a, b) for a, b in P[::-1]], 28, tint=(1.1, 1.1, 1.1)); lathe('orail', 0, 0, 1.12, [(3.6, 0), (3.66, .05), (3.58, .1)], 28)
    for k in range(3): a = k*2.094; tube('orail', [(2.9*math.cos(a), 2.9*math.sin(a), .8), (0, 0, 2.9)], .05, 5)
    lathe('odark', 0, 0, 2.7, [(0, 0), (.25, .05), (.25, .5), (0, .55)], 10); T.pop()
with at(42.35, 10., 0, 90): stairs(R0, 1.9, 1.8, (True, False))
bb('oconc', 39.95, 16.6, R0-.3, 40.47, 18.4, R0, 0)
bigdish(35.4, 15.6, R0); hvac(27.8, 17.6, R0); hvac(27.8, 9.4, R0, 90, .8); mast(38.4, 9.2, R0, 6); stack(31, 11, 15, 2, 1, 1, R0); ocrate(31.4, 17.8, R0, 60)
XBR = 24.5+2.2+6.5+1.3; bridge((XBR, -1), (XBR, 7), R0, 2.6)
# ---------- B-01 Control ----------
block(B01, R0, {6: [(4.2, 0, 3.4, 2.9, 'auto*blue')], 4: [(2.6, 0, 2.2, 2.7, 'auto*warm')], 0: [(4.6, 1.2, 4., 1.6, 'glass')]}, mo='odark', gaps={4: [(43.5-2.2-XBR-1.3, 43.5-2.2-XBR+1.3)], 0: [(7.4, 9.1)]}, tin=(.8, .85, 1.05), wains=('odark', 'oblue', 2.6))
with at(33., -16., 0): stairs(R0, 1.9, 1.7, (True, False))
bb('oconc', 39.6, -14.12, R0-.3, 41.3, -13.5, R0, 0)
with on(B01, 7): sign('B-01', 1.55, 1.5, 2.4)
with on(B01, 5): sign('B-01', 1.55, 1.5, 2.4)
CX, CY = 36.2, -7.3
for i in range(8):      # mur d'écrans courbe
    a = -58+i*14.5; t = math.radians(a)
    with at(CX+5.6*math.cos(t), CY+5.2*math.sin(t), 0, a-90+0):
        bb('odark', -.74, 0, .02, .74, .18, 3.9, 0); screen((1, 5, 8, 0, 3, 11, 6, 14)[i], 0, -.05, 1.9, 1.36, .95); screen((9, 13, 15, 2, 7, 10, 12, 4, 6)[i], 0, -.05, .95, 1.36, .8); bb('oblue', -.72, -.03, .3, .72, .0, .35, 0)
for i in range(5):
    a = -48+i*24; t = math.radians(a)
    with at(CX+2.5*math.cos(t), CY+2.5*math.sin(t), .02, a-90): bb('odark', -.62, -.3, 0, .62, .4, .74, .02); bb('owhitep', -.66, -.42, .74, .66, .45, .79, .01); monitor(-.3, .1, .79, i, .52); monitor(.3, .1, .79, i+6, .52); bb('oblue', -.55, -.31, .1, .55, -.3, .14, 0); chair(0, -.95, 180, 0) if i in (0, 2, 4) else None
with at(CX, CY): lathe('oblue', 0, 0, .03, [(1.25, 0), (1.3, .004), (1.35, 0)][::-1], 48); mark((768, 514, 254, 252), 0, 0, 1.7, 1.7, -90, .035); lathe('orail', 0, 0, 3.55, [(2.5, 0), (2.5, .2), (2.1, .2), (2.1, 0)], 48); lathe('owhite', 0, 0, 3.5, [(2.1, .04), (2.3, 0), (2.5, .04)], 48); light('bleu', 0, 0, 2.9); light('int', 0, 0, 3.2)
holotable(33.4, -7.4, 90, .02, 2., 1.2); server(31.2, -11.2, 90); server(31.2, -10.2, 90); ipot(31., -3.2); ipot(33.4, -12.8)
lampbar(32.4, -4.6, R0-.34, 2.4, 90, kind='int'); lampbar(32.4, -10, R0-.34, 2.4, 90); light('bleu', 40, -4.4, 2.); light('bleu', 40, -10.2, 2.)
hvac(40.6, -4.4, R0, 90); hvac(39.6, -10.8, R0); mast(42, -8, R0, 5); ocrate(36, -7, R0, 25); stack(33.6, -5, 80, 2, 1, 1, R0)
# ---------- C-01 Logistics : passage couvert depuis Gate 01 ----------
block(C01, 5.4, {0: [(6.9, 0, 5.6, 4., 'gar*warm')], 4: [(6.9, 0, 5.6, 4., 'gar*warm')], 2: [(4.6, 0, 2.4, 2.7, 'auto*warm')], 6: [(4.6, 0, 2.4, 2.7, 'auto*warm')]}, tin=(.8, .8, .82), wains=('odark', 'oyellow', 3.2))
with at(0, -18, 0, 180): bb('odark', -3.4, -.62, 4.5, 3.4, -.1, 6.7, .08); pic('osign', 0, -.627, 4.72, 4.6, 1.84, SIGN['C-01'])
with at(0, -30.4): bb('odark', -3.6, -.62, 4.4, 3.6, -.1, 6.9, .08); pic('osign', 0, -.627, 4.55, 6.6, 2.06, SIGN['wide'])
for x in (-6.9, 6.9):      # tapis roulants et quais
    s = 1 if x > 0 else -1; bb('odark', x-.45, -28.6, .02, x+.45, -25.4, .62, .03) ; bb('orubber', x-.4, -28.6, .62, x+.4, -25.4, .7, 0); [tube('orail', [(x-.42, -28.5+i*.5, .7), (x+.42, -28.5+i*.5, .7)], .05, 6) for i in range(7)]; [bb('oyellow', x+q*.5-.04, -28.6, .7, x+q*.5+.04, -25.4, .82, 0) for q in (-1, 1)]; ocrate(x, -27.8, .75, 90, .8, .6, .55); ocrate(x, -26.4, .75, 85, .7, .6, .5)
    rack(x+s*.55, -20.8, 90, 2.4, 3, 1.4, .9); hatch(s*3.9, -24.2, 11, .4, 90, .03)
stack(4.9, -28.8, 90, 1, 1, 2, .02); stack(-4.9, -20.2, 90, 1, 1, 2, .02); ocrate(-4.8, -28.8, .02, 5); ibc(4.9, -20., 0, .02); stack(-3.7, -22.9, 8, 1, 1, 1, .02); wrapped(3.7, -25.6, 84, .02, 1.); ocrate(3.6, -22.6, .02, 12)
for s in (-1, 1): bb('oyellow', s*3.7-.08, -29.6, .02, s*3.7+.08, -28.2, 1., .02); bb('oyellow', s*3.7-.08, -20.4, .02, s*3.7+.08, -19., 1., .02)
for y in (-27.4, -24.2, -21): lampbar(0, y, 5.06, 5., 0, kind='haut'); [lampbar(s*6.4, y, 5.06, 1.8, 0, 'owarm') for s in (-1, 1)]
[light('mur', s*6., -24.2, 3.4) for s in (-1, 1)]
for s in (-1, 1):       # convoyeur aérien, bornes de tri et palettes
    [bb('oyellow', s*3.9-.06+q, -29.6, 3.9, s*3.9+.06+q, -18.8, 4.05, 0) for q in (-.35, .35)]; [tube('orail', [(s*3.9-.36, -29.4+i*.45, 4.08), (s*3.9+.36, -29.4+i*.45, 4.08)], .045, 6) for i in range(24)]; [tube('orail', [(s*3.9+q, y, 4.), (s*3.9+q, y, 5.1)], .025, 5) for q in (-.35, .35) for y in (-28.6, -24.2, -19.8)]; [ocrate(s*3.9, y, 4.13, 90, .8, .6, .5) for y in (-28., -25.6, -22.6, -20.4)]
wrapped(-6.6, -22.6, 0); wrapped(5.1, -21.6, 90, .02, 1.3); wrapped(-5., -26.9, 8, .02, .9); forklift(5.2, -26.6, 100, .02, False); shelf(7.9, -19.4, -90, 1.4)
desk(-6.4, -18.95, 0, 1.6, 9, .02, False)
with at(0, -24.2, 4.5): bb('odark', -2.4, -.08, 0, 2.4, .08, .72, .02); pic('osign', -1.2, -.086, .06, 1.9, .6, SIGN['wide']); pic('osign', 1.2, -.086, .06, 1.2, .6, SIGN['dirs'])
hvac(-5, -27, 5.4); hvac(5, -27, 5.4); hvac(4.6, -21.4, 5.4, 90, .8); mast(-6, -21, 5.4, 5)
# ---------- C-02 Storage : entrepôt, pont roulant, mezzanine ----------
H2 = 7.2
block(C02, H2, {4: [(8.6, 0, 5.2, 4.4, 'gar*warm'), (3.1, 4.75, 4.4, 1.6, 'glass')], 6: [(5.6, 0, 2.6, 2.7, 'auto*warm')], 2: [(3.2, 0, 2.6, 2.7, 'auto*warm'), (8., 4.4, 5., 1.7, 'glass')], 0: [(6.4, 4.4, 8., 1.7, 'glass')]}, mo='opanel', tin=(.5, .52, .57), wains=('odark', 'oyellow', 3.))
with on(C02, 3): sign('C-02', 1.13, 2., 1.9)
with on(C02, 5): sign('C-02', 1.13, 2., 1.9)
for x in (13.3, 22.4): bb('oyellow', x-.16, -30.4, 5.0, x+.16, -18.2, 5.3, .02); bb('orail', x-.05, -30.4, 5.3, x+.05, -18.2, 5.38, 0); [(cb('odark', x, y, .02, .3, .3, 5., .01), bb('oyellow', x-.2, y-.2, .02, x+.2, y+.2, .9, .02), [bb('orubber', x-.21, y-.21, .2+j*.22, x+.21, y+.21, .3+j*.22, 0) for j in range(3)]) for y in (-30.1, -21.4)]
for y in (-23.7, -22.5):      # double poutre à raidisseurs
    bb('oyellow', 13.1, y-.05, 5.42, 22.6, y+.05, 6.1, 0); [bb('oyellow', 13.1, y-.17, z, 22.6, y+.17, z+.06, 0) for z in (5.4, 6.08)]; [bb('oyellow', 13.6+j*1.05, y-.15, 5.45, 13.65+j*1.05, y+.15, 6.1, 0) for j in range(9)]
rails([(13.2, -23.85), (22.5, -23.85)], 6.14, .55); [bb('oyellow', x-.3, -24.2, 5.36, x+.3, -22., 5.85, .04) for x in (13.3, 22.4)]
bb('oyellow', 17.3, -23.6, 6.14, 18.9, -22.6, 6.6, .05); bb('orubber', 17.6, -23.4, 5.75, 18.6, -22.8, 6.15, .04); [tube('orail', [(18.1+e*.12, -23.1, 5.8), (18.1+e*.12, -23.1, 4.75)], .018, 5) for e in (-1, 1)]; bb('oyellow', 17.9, -23.22, 4.4, 18.3, -22.98, 4.78, .04); tube('orail', [(18.1, -23.1, 4.42), (18.18, -23.1, 4.3), (18.1, -23.1, 4.2), (18.02, -23.1, 4.26)], .03, 6)
ocrate(18.1, -23.1, 2.75, 0, 1.6, 1.1, 1.0); [tube('orail', [(18.1, -23.1, 4.22), (18.1+a*.75, -23.1+b*.5, 3.75)], .014, 4) for a in (-1, 1) for b in (-1, 1)]
for x in (15.4, 18.6): rack(x, -30.4, 0, 2.9, 3, 1.4, 1.1)
bb('ogris', 24., -31., 2.95, 28.2, -21.6, 3.2, .02, tint=(1.1, 1.1, 1.1)); [cb('oyellow', 24.1, y, .02, .2, .2, 2.95, .01) for y in (-30.6, -26.6, -21.9)]; rails([(24.05, -25.2), (24.05, -31.)], 3.2); rails([(28.1, -21.65), (24.1, -21.65), (24.05, -23.2)], 3.2)
n2 = 16      # escalier de la mezzanine, monte vers l'est
for i in range(n2): bb('ogris', 19.2+i*.3, -25.15, max(0, 3.2*(i+1)/n2-.2), 19.2+(i+1)*.3+.03, -23.25, 3.2*(i+1)/n2, 0)
for y in (-25.2, -23.2): extrude('oyellow', [(19.1, .1), (24., 2.95), (24., 3.25), (19.1, .4)], y-.04, y+.04); tube('oyellow', [(19.2, y, 1.1), (24., y, 4.2)], .03, 6); [tube('oyellow', [(19.2+q*1.2, y, .3+q*.78), (19.2+q*1.2, y, 1.1+q*.78)], .02, 4) for q in range(5)]
desk(26.4, -28.6, 0, 2., 11, 3.22); desk(26.4, -26.2, 180, 2., 15, 3.22, False); stack(27., -22.8, 0, 1, 1, 1, 3.2)
for x, y, a in ((26.2, -30.3, 0), (26.4, -23.6, 0)): rack(x, y, a, 3., 2, 1.3, 1.)
forklift(15.5, -27.1, 68); stack(26.4, -19.6, 0, 2, 1, 2, .02); ocrate(14.4, -20., .02, 15); ibc(13.6, -29.7, 0, .02); odrum(13.6, -28.4, .02); odrum(14.3, -28.5, .02, (.4, .22, .03)); ocrate(22.4, -20.4, .02, 40)
hatch(20.3, -18.6, 5, .5, 0, .03); line(16.6, -22.6, 23., -22.6, z=.03); line(16.6, -22.6, 16.6, -29, z=.03)
for y in (-19.4, -26.6, -30.): [lampbar(x, y, H2-.75, 2.6, 0, kind='haut') for x in (15.4, 20.4, 25.6)]
for y in (-24, -29): lampbar(26.2, y, 2.9, 2.4, 0, 'owarm', 'mur')
with at(14.25, -17.33): sign('C-02', 0, 2.9, 2.7, -.08); [bb('oyellow', -.7+i*.5, -.09, 2.35, -.6+i*.5, -.08, 2.6, 0) for i in range(3)]
wrapped(22.9, -27., 0); wrapped(21.9, -20.9, 90, .02, .9); [lathe('oyellow', x, y, .02, [(.1, 0), (.1, 1.), (.06, 1.06), (0, 1.06)], 10) for x, y in ((14.9, -17.9), (21.7, -17.9), (13.2, -22.5), (13.2, -25.9))]
hvac(16, -20, H2); hvac(25, -28, H2, 90); mast(26, -19.4, H2, 5); duct(15, -24, 24, -24, H2)
# ---------- compléments des intérieurs ----------
WAINS[0] = None
# A-01 : hall à couronne lumineuse, poteaux, mur d'images, îlot de travail et plan holographique
anneau(-34.2, -16.6, 3.0, 1.9, 'owhite', 'int'); mark((768, 514, 254, 252), -34.2, -16.6, 2.4, 2.4, -90, .03); [lathe('oblue', -34.2, -16.6, .022, [(1.75, 0), (1.79, .006), (1.83, 0)][::-1], 40)]
for x, y in ((-37.9, -20.6), (-37.9, -9.6), (-31.4, -9.6)): pilier(x, y, R0-.3, 'owarm')
for y in (-20.9, -18.3): desk(-35.6 if y < -20 else -36.2, y-.4, 90, 1.9, None)
holotable(-31.4, -16.8, 90, .02, 1.9, 1.1); shelf(-30.2, -23.28, 180, 1.2); server(-45.4, -22.6, 90)
with at(-29.31, -15.9, 0, -90): [screen((3, 11)[j], -.8+j*1.7, -.07, 2.75, 1.55) for j in ()]
with at(-36.53, -13.1, 0, 90): bb('odark', -2.6, -.05, 1.5, 2.6, .12, 3.0, .02); [screen(q, -1.72+j*1.72, -.06, 1.62, 1.62, 1.2, False) for j, q in enumerate((0, 7, 8))]
for x in (-43., -39.8):
    for y in (-19.27, -16.07): bb('ocrystal', x-.95, y-.012, .76, x+.95, y+.012, 1.15, 0); bb('orail', x-.95, y-.02, 1.15, x+.95, y+.02, 1.17, 0)
# annexe : poste de garde, mur d'écrans, baies, râtelier et couronne
anneau(16.5, 24.6, 3.2, 1.25, 'owhite', None); hatch(16.5, 24.6, 3.2, .35, 90, .03); mark((514, 514, 252, 252), 18.2, 24.5, 1.1, 1.1, 90, .03)
with at(16.5, 30.17): bb('odark', -2.9, -.05, 1.05, 2.9, .02, 3.7, .02); [screen(q, u, -.07, 1.2, 1.35, .72, False) for u, q in ((-2.1, 5), (-.7, 6), (.7, 10), (2.1, 14))]
desk(16.3, 28.6, 0, 1.8, 13); ocrate(19.9, 29.2, .02, 0, 1., .8, .8); ocrate(19.9, 29.2, .86, 8, .8, .6, .5); extincteur(12.75, 26.6); pilier(19.4, 22., R0-.3); lathe('olaq', 20.2, 26.9, .02, [(.1, 0), (.1, 1.)], 8, tint=(.1, .1, .1))
# A-02 : armoires vitrées, cuves et rail de lumière autour de la colonne
for u in (-1, 1): bb('odark', LX+u*8.6-.5, 13.5, .02, LX+u*8.6+.5, 13.98, 2.2, .02); [(bb('owhitep', LX+u*8.6-.44, 13.47, .3+j*.45, LX+u*8.6+.44, 13.9, .33+j*.45, 0), tubes(LX+u*8.6-.2, 13.6, .33+j*.45, 0, ('oblue', 'owarm', 'oholo', 'owhite')[j])) for j in range(4)]
# B-02 : établi, écrans de contrôle, projecteurs sur pied, bidons et portique de levage
with at(33.4, 20.27): bb('odark', -2.2, -.05, 1., 2.2, .02, 2.9, .02); [screen(q, u, -.07, 1.5, 1.3, .8, False) for u, q in ((-1.4, 9), (0, 1), (1.4, 8))]
for x, y, a in ((31.3, 19.5, 190), (36.9, 13.6, 100)):
    with at(x, y, .02, a): cb('orail', 0, 0, 0, .08, .08, 1.9, 0); [tube('orail', [(0, 0, .5), (.45*math.cos(t), .45*math.sin(t), 0)], .02, 5) for t in (0, 2.1, 4.2)]; bb('oyellow', -.45, -.06, 1.75, .45, .06, 1.95, .02); [(bb('orubber', e*.24-.18, -.14, 1.95, e*.24+.18, .04, 2.2, .02), bb('owhite', e*.24-.15, -.15, 1.98, e*.24+.15, -.14, 2.17, 0)) for e in (-1, 1)]
ocrate(38.9, 17.4, .02, 90); [ocrate(25.6, y, .02, 90, 1., .8, .8) for y in (17.9,)]; ocrate(25.6, 17.9, .88, 84, .8, .6, .5)
# C-02 : grandes caisses au premier plan, réserve près de la porte
ocrate(21.6, -27.2, .02, 4, 1.7, 1.3, 1.35); ocrate(22.4, -18.4, .02, 6, 1.3, 1., 1.); ocrate(23.7, -18.4, .02, -4, 1.1, 1., .9); ocrate(14.2, -18.3, .02, 0, 1.4, 1., 1.1); hatch(16.2, -25.4, 5.6, .35, 90, .03); line(17., -29.6, 17., -20., .14, z=.03); line(21.2, -20., 17., -20., .14, z=.03)
# ---------- habillage des pièces : poutres, tuyaux, colonnes lumineuses, plinthes ----------
WAINS[0] = None
plafond(A03, R0-.3, hole3, .12, .86); plafond(ANX, R0-.3, None, .3, .7); plafond(A02, R0-.3, None, .2, .84); plafond(A01, R0-.3, None, .3, .76); plafond(B02, R0-.3, None, .24, .8); plafond(B01, R0-.3, None, .14, .88); plafond(C01, 5.1, None, .2, .8); plafond(C02, H2-.3, None, .16, .86)
[lisere(P) for P in (A02, ANX, B02, C01, C02, B01)]
dress(A03, R0-.3, 'owhite', hole3); dress(ANX, R0-.3, 'owarm'); dress(A02, R0-.3, 'oblue'); dress(A01, R0-.3, 'owarm'); dress(B02, R0-.3, 'owarm'); dress(B01, R0-.3, 'oblue'); dress(C01, 5.1, 'owarm'); dress(C02, H2-.3, 'owhite')
# équipement mural et petits objets
for x, y, a, k in ((-28.66, 27.5, 90, 0), (-7.34, 25.9, -90, 1), (-49.66, 3.9, 90, 2), (-45.66, -12.9, 90, 1), (24.84, 17., 90, 0), (39.64, 9.9, -90, 2), (-8.14, -21.4, 90, 1), (8.14, -27.4, -90, 0), (12.86, -27.4, 90, 2), (43.14, -10.2, -90, 1), (20.64, 21.4, -90, 0)): panneau(x, y, a, k)
for x, y in ((-26.6, 27.8), (-31.2, 5.), (-34.6, -8.9), (25.6, 8.9), (-7.6, -19.2), (27.2, -18.2), (31.3, -12.2)): extincteur(x, y)
# ---------- héliport ----------
HP = [(57.4+6.6*math.cos(math.radians(22.5+45*i)), 9.2+6.6*math.sin(math.radians(22.5+45*i))) for i in range(8)]; ZH = 1.2
band('oconc', HP, [(0, 0), (0, ZH-.3), (.35, ZH-.2), (.35, ZH-.02), (.2, ZH)]); tess('oroad', [offset(HP, .2)], ZH); mark((0, 768, 256, 256), 57.4, 9.2, 8.4, 8.4, 0, ZH+.012); band('owarm', HP, [(.355, ZH-.16), (.38, ZH-.16), (.38, ZH-.1), (.355, ZH-.1)])
for p in offset(HP, -.1): lathe('ored', p[0], p[1], ZH, [(.12, 0), (.12, .12), (0, .16)], 8); light('rouge', p[0]*.94+57.4*.06, p[1]*.94+.55, ZH+.5)
rails([HP[k % 8] for k in range(4, 12)], ZH, .9)
with at(51.3-1.8, 9.2-2., 0, 0):
    for i in range(6): bb('oconc', i*.3, 0, 0, 1.85, 4., .2*(i+1), 0, tint=(.75, .75, .78)); bb('oblue', i*.3-.01, .1, .2*(i+1)-.05, i*.3, 3.9, .2*(i+1)-.02, 0)
stack(50.6, 14.6, 20, 2, 1, 1)
# ---------- Gate 01, tours de garde, enceinte ----------
def tower(x, y, a=0, h=6.2):
    with at(x, y, 0, a):
        extrude('oconc', [(-1.3, 0), (1.3, 0), (.95, h), (-.95, h)], -.95, .95); P = octo(-1.9, -1.9, 1.9, 1.9, .8); band('odark', P, [(-.5, h-.5), (0, h), (0, h+.9)]); band('oglass', P, [(0, h+.9), (.15, h+2.1)]); band('odark', P, [(.15, h+2.1), (.35, h+2.2), (.35, h+2.6), (-.2, h+2.8)]); tess('odark', [offset(P, -.2)], h+2.8); tess('ogris', [P], h+2.1, False); tess('ogris', [P], h+.02); band('oblue', P, [(.352, h+2.35), (.37, h+2.35), (.37, h+2.42), (.352, h+2.42)]); lampbar(0, 0, h+2.08, 1.4, 0, 'owarm'); tube('orail', [(0, 0, h+2.8), (0, 0, h+5)], .04, 5); cb('ored', 0, 0, h+5, .12, .12, .12, 0)
def rim(a, b, kind):
    q, L = edge(a, b)
    with at(*q):
        if kind == 'h':     # mur haut à barbelés
            n = max(1, round(L/4)); wall(L, 4., (), 'opanel', 'opanel', .5); bb('oconc', 0, -.1, 4., L, .6, 4.2, .04); [bb('oconc', L*i/n-.25, -.2, 0, L*i/n+.25, .75, 4.35, .06) for i in range(n+1)]; [tube('orail', [(L*i/n, .25, 4.3), (L*i/n, .7, 4.95)], .025, 4) for i in range(n+1)]; m = int(L/.42)*7; [tube('orail', [(L*i/m, .45+.24*math.cos(i*.8976), 4.66+.24*math.sin(i*.8976)) for i in range(q_, min(q_+36, m)+1)], .011, 3, False) for q_ in range(0, m, 36)]; bb('oyellow', 0, .5, .5, L, .512, .72, 0)
            [bb('owarm', L*(i+.5)/n-.5, .5, 2.6, L*(i+.5)/n+.5, .54, 2.68, 0) for i in range(0, n, 2)]
        else:
            bb('oconc', 0, -.35, -.3, L, .15, .95, .06); rails([(0, -.1), (L, -.1)], .95, .5); n = max(1, round(L/5)); [bb('oconc', L*i/n-.3, -.5, -.4, L*i/n+.3, .3, 1.25, .06) for i in range(n+1)]; [bb('owarm', L*(i+.5)/n-.35, .15, .2, L*(i+.5)/n+.35, .175, .27, 0) for i in range(n)]
KH = {0, 1, 15, 19, 22, 23}
for i in range(len(RIM)-1): rim(RIM[i], RIM[i+1], 'h' if i in KH else 'b')
rim((-12, -42), (-4.6, -42), 'h'); rim((4.6, -42), (12, -42), 'h')
for s in (-1, 1): bb('odark', s*4., -43., 0, s*5.4, -41., 6.2, .1); bb('oblue', s*4.7-.05, -40.98, 1., s*4.7+.05, -40.95, 4.6, 0); bb('oblue', s*4.7-.05, -43.04, 1., s*4.7+.05, -43., 4.6, 0)
bb('odark', -5.4, -43.1, 5., 5.4, -40.9, 7., .1)
with at(0, -43.1): pic('osign', 0, -.01, 5.1, 4.4, 1.76, SIGN['GATE'])
with at(0, -40.9, 0, 180): pic('osign', 0, -.01, 5.1, 4.4, 1.76, SIGN['GATE']); bb('owarm', -3.8, .1, 4.92, 3.8, .3, 4.99, 0); light('mur', 0, -.6, 4.4)
bb('ogris', -4., -42.2, .05, 4., -41.9, 4.6, .03, tint=(.6, .6, .65)); [bb('odark', x-.08, -42.3, .05, x+.08, -41.8, 4.7, .02) for x in (-4, -2, 0, 2, 4)]; pic('osign', 0, -42.3, .3, 7.6, .46, SIGN['hazard'])
with at(0, -41.88, 0, 180): pic('osign', 0, -.02, .3, 7.6, .46, SIGN['hazard'])
if True:      # guérite et barrière
    block([(5., -38.6), (8., -38.6), (8., -35.8), (5., -35.8)], 2.9, {3: [(1.4, .95, 1.8, 1.4, 'glass')], 0: [(1.5, .95, 1.8, 1.4, 'glass')], 2: [(1.5, 0, 1.4, 2.3, 'open')]}, mo='odark', par=False, fascia=False); tess('odark', [offset([(5., -38.6), (8., -38.6), (8., -35.8), (5., -35.8)], .4)], 3.05); band('odark', offset([(5., -38.6), (8., -38.6), (8., -35.8), (5., -35.8)], .4), [(-.4, 2.86), (0, 2.86), (0, 3.05)]); lampbar(6.5, -37.2, 2.55, 1.6, 0, 'owarm', 'mur')
bb('oyellow', 3.6, -36.1, 0, 4.1, -35.7, 1.05, .04); [tube('olaq', [(3.85-i*.4, -35.9, 1.0+i*.5), (3.85-(i+1)*.4, -35.9, 1.0+(i+1)*.5)], .065, 8, tint=(.5, .03, .02) if i % 2 else (.8, .8, .8)) for i in range(9)]; bb('owarm', 3.58, -35.95, .7, 3.6, -35.85, .9, 0)
for x, y, a in ((-6.6, -33.6, 90), (6.8, -32.6, 80), (-8.6, -37.6, 20)): barrier(x, y, a, 2.6, None)
for p in ((-10.2, -36., 0), (43.4, 21.4, 30), (-49, 15.2, 120), (-37.6, 31.6, 0)): tower(p[0], p[1], p[2])
for x in (-3.8, 3.8): [bollard(x, y) for y in (-33.6, -39.6)]
truck(-23.6, -26.6, 90)
with at(-8.2, -41.5, 0, 180): pic('osign', 0, -.03, 1.1, 4.2, 1.68, SIGN['GATE'])
desk(6.5, -36.4, 180, 1.8, 9); hvac(6.1, -37.4, 3.05, 0, .6)
for x, y, a in ((-3.4, -30.6, 0), (4., -30.6, 0), (-11.4, -36, 90), (3.6, -17.8, 180), (-28.8, -14.9, 90), (-29.8, 5.8, 90), (24.3, 9.4, -90), (29.8, -4.9, -90), (15.2, -16.8, 180), (21.2, 26.6, 90), (-13.6, 16.8, 0), (28.7, -24.8, 90)): camera(x, y, 3.3, a)
for x, y, a in ((-10.6, -41.2, 150), (10.6, -41.2, 210), (-11., -31.6, 40)):      # projecteurs
    with at(x, y, 0, a): cb('orail', 0, 0, 0, .14, .14, 5.4, .01); bb('orail', -.5, -.05, 5.3, .5, .05, 5.4, 0); [(bb('orubber', e*.3-.2, -.22, 5.4, e*.3+.2, .02, 5.72, .03), bb('owhite', e*.3-.17, -.235, 5.43, e*.3+.17, -.22, 5.69, 0)) for e in (-1, 1)]
# ---------- cour : couverts ----------
for a in ((-10.6, -20.4, 90, 2, 1, 2), (12.6, -15.9, 0, 1, 1, 2), (-15.6, -10.4, 130, 2, 1, 1), (29., 4.8, 90, 1, 1, 2), (-5.6, 15.6, 90, 1, 1, 2), (6.4, 16., 0, 2, 1, 1), (-25.6, 3.8, 90, 2, 1, 1), (4.9, 26.6, 90, 2, 1, 2), (-4.8, 25., 90, 2, 1, 1), (23., 23.6, 90, 2, 1, 2), (42.6, 5., 0, 1, 1, 2), (34.4, 25., 10, 2, 2, 2), (-36, 25, 45, 2, 1, 2), (-52.4, 8, 90, 2, 1, 1), (-48.4, -19.6, 90, 2, 1, 2), (-20.6, -20.6, 0, 2, 1, 2), (-27, -30.8, 0, 2, 1, 1), (32.6, -29, 45, 2, 1, 2), (45., -9.4, 90, 2, 1, 2), (10.4, -37.6, 90, 2, 1, 2), (-9.4, -32., 0, 1, 1, 1), (52.4, 14.8, 90, 2, 1, 1), (10.3, -20.2, 90, 1, 1, 2), (-20.4, 10.2, 0, 1, 1, 1), (-32, 33, 0, 2, 1, 2), (22, 32.6, 0, 2, 1, 1)): stack(*a)
for x, y, a in ((-18.6, -10.8, 0), (20.4, 13.6, 0), (-7.6, 15.6, 90), (6.6, 21.8, 80), (-23, 32., 0), (-27.6, -8.4, 60), (-46, 16.6, 10), (38.6, 23.8, 0), (30.2, -16.8, 0)): barrier(x, y, a, 2.4)
for x, y in ((-12.2, -24.6), (-12.9, -24.2), (29.8, -19.), (22.2, 27.2), (-38, 16.2)): odrum(x, y)
ibc(-13., -26.4, 10); ibc(41.6, -16.2, 40); ibc(-51.8, 12.6, 0); forklift(-14.6, -22.4, 60, 0)
for x, y in ((-25, -1), (-29.2, -.6), (29.5, -3.6), (29.5, 3.2), (-20.4, 15.6), (3.9, 17), (-3.9, 17), (3.9, 29.6), (-3.9, 29.6), (47.6, 6.4), (47.6, 12), (-32.8, -4.4), (-44, -4), (41.6, 1.6), (22.2, -15.6), (-24.6, -12), (-31, 16.4), (10, 32), (-28, 33), (36.6, -18.6)): bollard(x, y)
planter([(-53.6, -2.8), (-51.4, -2.8), (-51.4, 3.6), (-53.6, 3.6)], .6, 2, 20)
pot(-31.2, -6.8); pot(29., 1.2); pot(9.8, -17.4); pot(-9.9, -28.6)
def lampost(x, y, a, h=5.2):
    with at(x, y, 0, a): cb('odark', 0, 0, 0, .4, .4, .5, .03); cb('orail', 0, 0, .5, .14, .14, h, .01); bb('odark', -.1, -.12, h+.35, 1.7, .12, h+.5, .02); bb('owarm', .4, -.08, h+.33, 1.6, .08, h+.355, 0); light('rue', 1., 0, h+.2)
for l in ((-15.2, -8.2, 200), (14.6, 8.4, 20), (-12.4, 10.6, 0), (22.6, -3.4, 90), (-30.8, -27.4, 90), (30.4, 24.4, 180), (47, -13., 180), (-52.6, -7., 0), (8.8, -33.2, 100), (-3.9, 31.6, 0), (47, 20.4, 220), (-32, 16.4, 90)): lampost(*l)
# ---------- falaise, mer, ville ----------
K.FAR[0] = True; Q = []
for i in range(len(RIM)):
    a, b = Vector((*RIM[i], 0)), Vector((*RIM[(i+1) % len(RIM)], 0)); n = max(1, round((b-a).length/2.6)); Q += [tuple(a.lerp(b, k/n)[:2]) for k in range(n)]
C0 = Vector((3, -2, 0)); N0 = len(Q)
def ringpt(i, k):
    d, z = ((-.5, -.12), (1.4, -.3), (4.5, -2.4), (7.5, -8), (11, -14), (17, -21.5))[k]; p, q, s = Q[i-1], Q[i], Q[(i+1) % N0]; t = Vector((s[0]-p[0], s[1]-p[1], 0)).normalized(); n = Vector((t.y, -t.x, 0)); o = Vector((*q, 0)); n = (n+(o-C0).normalized()*.7).normalized(); w = mn.noise(o*.13+Vector((0, 0, k*1.7)))*(0, .5, 2.6, 3.4, 4.5, 6)[k]; return o+n*(d+w)+Vector((0, 0, z+mn.noise(o*.21+Vector((k, 0, 0)))*(0, .15, 1.6, 2.2, 2.4, 0)[k]))
G_ = [[ringpt(i, k) for i in range(N0)] for k in range(6)]
for k in range(5):
    for i in range(N0): j = (i+1) % N0; q = [G_[k+1][i], G_[k+1][j], G_[k][j], G_[k][i]]; poly('orock', q, [(u*.371, (0, .3, .75, 1.6, 2.6, 4.)[v]) for u, v in ((i, k+1), (i+1, k+1), (i+1, k), (i, k))])
for i in range(0, N0, 3):
    p = G_[1][i].lerp(G_[2][i], r.uniform(.2, .9)); 
    if abs(p.x) < 8 and p.y < -38: continue
    [card(r.choice(('ivy', 'olive')), p+Vector((r.gauss(0, .8), r.gauss(0, .8), -.2)), (r.gauss(0, .3), r.gauss(0, .3), 1), (r.gauss(0, 1), r.gauss(0, 1), 0), 2., 1.5, p-Vector((0, 0, 1)), (1, 1, .7)) for _ in range(4)]
    if i % 9 == 0 and math.hypot(p.x-57.4, p.y-9.2) > 17: tree(p.x, p.y, p.z, r.uniform(1.2, 1.9), 22)
bb('oconc', -4.4, -75, -.6, 4.4, -42.2, 0); road(-3.6, -75, 3.6, -42.3); [bb('oconc', s*4.4-.2, -75, 0, s*4.4+.2, -43.2, .9) for s in (-1, 1)]; [bb('oconc', -3, y-1, -22, 3, y+1, -.6) for y in (-55, -70)]
for i in range(-6, 6):
    for j in range(-6, 6): poly('osea', [(i*130, j*130, -21), (i*130+130, j*130, -21), (i*130+130, j*130+130, -21), (i*130, j*130+130, -21)])
for i in range(-2, 2):      # large : la mer rejoint l'horizon
    for j in range(-2, 2): poly('osea', [(i*1500, j*1500, -21.4), (i*1500+1500, j*1500, -21.4), (i*1500+1500, j*1500+1500, -21.4), (i*1500, j*1500+1500, -21.4)])
def tower_c(x, y, w, h, z=-21):      # quatre familles : gradins, octogone effilé, lame à arête lumineuse, dalle à couronne
    f = r.random(); kind = 0 if f < .35 else 1 if f < .6 else 2 if f < .82 else 3; a = r.uniform(0, 1.5); tn = r.uniform(.55, 1.5); L_ = [(1, 0, .55), (.78, .55, .82), (.5, .82, 1.)] if kind == 0 else [(1, 0, .35), (.86, .35, .7), (.7, .7, .92), (.4, .92, 1.)] if kind == 1 else [(1, 0, 1.)] if kind == 2 else [(1, 0, .94), (.8, .94, 1.)]; n = 8 if kind == 1 else 4
    for sx, h0, h1 in L_:
        R_ = [w*sx*.55*(1.0 if n == 8 else 1.2)]*n; P = [(x+R_[i]*math.cos(a+i*2*math.pi/n)*(1 if kind != 2 else 1.25), y+R_[i]*math.sin(a+i*2*math.pi/n)*(1 if kind != 2 else .7)) for i in range(n)]; z0, z1 = z+h*h0, z+h*h1; u = r.randrange(16)/16
        for i in range(n): p, q = P[i], P[(i+1) % n]; l = math.dist(p, q); z2 = z1-(h*.16 if kind == 2 and i in (0, 1) else 0); z3 = z1-(h*.16 if kind == 2 and i in (1, 2) else 0); poly('ocity', [(*p, z0), (*q, z0), (*q, z3), (*p, z2)], [(u, z0/110), (u+l/64, z0/110), (u+l/64, z3/110), (u, z2/110)], tint=(tn, tn, tn*1.08)); u += l/64
        if kind == 2: poly('odark', [(*P[0], z1), (*P[1], z1-h*.16), (*P[2], z1-h*.16), (*P[3], z1)])
        else: tess('odark', [P], z1)
    if kind == 2 or r.random() < .25: p = P[0]; bb('oblue', p[0]-.25, p[1]-.25, z+h*.35, p[0]+.25, p[1]+.25, z+h*(.97 if kind != 0 else .84), 0)
    tube('orail', [(x, y, z+h*.98), (x, y, z+h*r.uniform(1.08, 1.25))], .3, 4)
CA = math.radians(62); CC = Vector((math.cos(CA), math.sin(CA), 0))*330; SD = Vector((-CC.y, CC.x, 0)).normalized()
for i in range(64): p = CC+SD*r.gauss(0, 105)+CC.normalized()*r.uniform(-25, 90); c = math.exp(-((p-CC).length/85)**2); tower_c(p.x, p.y, r.uniform(8, 19), r.uniform(18, 44)+58*c*r.uniform(.4, 1.1))
for d in (-13, 13): p = CC+SD*d*1.4; tower_c(p.x, p.y, 15, 172)
def torus(c, R, rr, tilt):
    M1 = Matrix.Translation(c) @ Matrix.Rotation(tilt, 4, SD); T.append(M1)
    lathe('odark', 0, 0, 0, [(R, -rr), (R+rr*2, -rr*.3), (R+rr*2, rr*.6), (R, rr), (R-rr, 0), (R, -rr)], 56, tint=(2.2, 2.2, 2.5)); lathe('oblue', 0, 0, 0, [(R+rr*2.03, -.5), (R+rr*2.05, .5)], 56); lathe('oblue', 0, 0, 0, [(R-rr*1.02, .8), (R-rr*1.02, -.8)][::1], 56); T.pop()
torus(CC+Vector((0, 0, 118)), 62, 3.4, .16)
def relief(t, k):      # crêtes : bruit replié, plus haut au large de la ville
    q = Vector((math.cos(t)*4.2, math.sin(t)*4.2, k*.33)); f = sum((1-abs(2*mn.noise(q*2**o+Vector((o*7.1, 0, 0)))))*.5**o for o in range(5))/1.94; g = .5+.5*math.cos(t-math.radians(170)); gap = min(1, abs((math.degrees(t)-62+180) % 360-180)/30)**1.5
    return (42+80*g)*gap*max(0, f*1.5-.42)*(0, .16, .38, .66, .9, 1., .7)[k]
NA, NK = 150, 7; GR = [[Vector((math.cos(t), math.sin(t), 0))*(430+k*62+30*mn.noise(Vector((math.cos(t)*5, math.sin(t)*5, k))))+Vector((0, 0, -24 if k == 0 else -21+relief(t, k))) for k in range(NK)] for t in (2*math.pi*i/NA for i in range(NA))]
for i in range(NA):
    for k in range(NK-1):
        q = [GR[(i+1) % NA][k], GR[i][k], GR[i][k+1], GR[(i+1) % NA][k+1]]
        if max(p.z for p in q) < -20.5: continue
        m_ = sum((p.z for p in q))/4+21; n_ = (q[1]-q[0]).cross(q[3]-q[0]).normalized(); e = .75+.35*max(0, n_.dot(Vector((.64, .77, .1))))+.004*m_
        for tr in ((0, 1, 2), (0, 2, 3)): poly('orock', [q[j] for j in tr], [((q[j].x-q[j].y)/55, (q[j].z*1.6+(q[j].x+q[j].y)*.35)/55) for j in tr], tint=(.62*e, .56*e, .62*e))
K.VEGETAL = ('olive', 'ivy', 'grass')
finish(None, None)
OUT = os.path.abspath(A[1])
if len(A) > 4:
    sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); e = nt.nodes.new('ShaderNodeTexEnvironment'); e.image = bpy.data.images.load(D+'/orion-sky.hdr'); mp = nt.nodes.new('ShaderNodeMapping'); g = nt.nodes.new('ShaderNodeTexCoord'); mp.inputs['Rotation'].default_value = (0, 0, math.radians(180-50)); nt.links.new(g.outputs['Generated'], mp.inputs[0]); nt.links.new(mp.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = 1.
    s = bpy.data.lights.new('s', 'SUN'); s.energy = 2.2; s.angle = .03; s.color = (1, .55, .3); so = bpy.data.objects.new('s', s); t = math.radians(50); so.rotation_euler = Vector((math.cos(t), math.sin(t), .2)).to_track_quat('Z', 'Y').to_euler(); bpy.context.collection.objects.link(so)
    PW = dict(rue=(260, (1, .6, .3)), mur=(45, (1, .55, .22)), int=(110, (.85, .93, 1)), bleu=(60, (.2, .5, 1)), rouge=(12, (1, .08, .05)))
    for k, p in LIGHTS: l = bpy.data.lights.new('l', 'POINT'); l.energy, l.color = PW[k]; l.shadow_soft_size = .15; lo = bpy.data.objects.new('l', l); lo.location = p; bpy.context.collection.objects.link(lo)
    for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
        try: sc.render.engine = e; break
        except TypeError: pass
    try: sc.eevee.use_raytracing = True; sc.eevee.taa_render_samples = 24
    except AttributeError: pass
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except TypeError: pass
    sc.render.resolution_x, sc.render.resolution_y = 1672, 941; sc.render.image_settings.file_format = 'JPEG'; c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(co); sc.camera = co; c.clip_end = 900; ONLY = A[5].split(',') if len(A) > 5 else None
    V = dict(plan=((2, -3, 118), (2, -2.9, 0), 32), ensemble=((-4, -78, 46), (4, 0, 0), 26), place=((-24, -20, 8.2), (6, 6, 2.2), 24), facade=((-18, 7.3, 1.7), (-18, 20, 4.2), 17), rue=((-12, -16, 1.7), (12, 8, 2.6), 22), a03=((-24.2, 18.4, 1.8), (-15, 25, 2.2), 18), a02=((-31.2, 3.4, 1.8), (-44, 9.6, 1.6), 18), a01=((-30.4, -21.8, 1.8), (-42, -11.4, 1.4), 18), b02=((26., 11.8, 1.8), (37, 17.6, 1.4), 18), b01=((31., -9.2, 1.9), (41, -6.4, 1.7), 18), c01=((-3.4, -29.4, 1.8), (3.2, -18, 1.8), 18), c02=((14, -18.4, 2.2), (24, -28.6, 2.4), 18), anx=((13, 20.6, 1.8), (18, 29, 1.6), 18), porte=((-8, -39.8, 1.8), (3, -30, 3.), 20), heliport=((46.4, 1.8, 2.6), (60, 12, 1.6), 22), toits=((-31.4, 4.7, R0+1.7), (14, 12, 4.2), 22))
    for n, (p, t, f) in V.items():
        if ONLY and n not in ONLY: continue
        c.lens = f; co.location = p; co.rotation_euler = (Vector(t)-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.abspath(A[4]).replace('.jpg', f'-{n}.jpg'); bpy.ops.render.render(write_still=True)
if A[1] != '-': export(OUT, os.path.abspath(A[3]))
