"""Plantes de la map Utopia : chaque touffe est modélisée puis photographiée sur fond transparent ; les images deviennent des cartes de feuillage.
blender -b --factory-startup --python tools/utopia_plants.py -- dossier_sortie"""
import bpy, sys, os, math, random
import numpy as np
from mathutils import Vector
OUT = sys.argv[sys.argv.index('--')+1]; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; R = random.Random(3)
V, F, C = [], [], []
def add(verts, faces, col):
    k = len(V); V.extend(verts); F.extend([[a+k for a in f] for f in faces]); C.extend([col]*len(faces))
def vary(c, a=.18): k = 1+R.uniform(-a, a); return tuple(max(0, x*k*(1+R.uniform(-.05, .05))) for x in c)
def leaf(p, d, L, w, col, bend=.35, n=4, side=None, cup=.25):       # feuille ou pétale courbé
    p, d = Vector(p), Vector(d).normalized(); s = Vector(side) if side else Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, .3))); s = (s-d*s.dot(d)).normalized(); vs, fs = [], []; q = p.copy(); dd = d.copy()
    for i in range(n+1):
        t = i/n; ww = w*math.sin(math.pi*min(.985, .12+.88*t))**.8 if i < n else w*.05; nn = s.cross(dd); vs += [q-s*ww/2+nn*ww*cup, q.copy(), q+s*ww/2+nn*ww*cup]
        dd = (dd+Vector((0, 0, -bend/n))).normalized(); q = q+dd*L/n
    for i in range(n): a = i*3; fs += [(a, a+1, a+4, a+3), (a+1, a+2, a+5, a+4)]
    add(vs, fs, vary(col))
def stem(a, b, r, col):
    a, b = Vector(a), Vector(b)
    for s in (Vector((r, 0, 0)), Vector((0, r, 0))): add([a-s, a+s, b+s*.7, b-s*.7], [(0, 1, 2, 3)], vary(col))
def flower(p, up, r, col, heart, n=8, layers=1):
    up = Vector(up).normalized(); a = up.orthogonal().normalized(); b = up.cross(a); o = R.random()*6
    for l in range(layers):
        for i in range(n): t = o+l*.4+i*2*math.pi/n; d = a*math.cos(t)+b*math.sin(t); leaf(p, d+up*(.25+.55*l), r*(1-.28*l), r*.62, col, .2, 3, side=d.cross(up), cup=.12)
    if heart: leaf(Vector(p)+up*r*.1, up+a*.01, r*.35, r*.55, heart, 0, 2)
G1, G2, G3 = (.055, .17, .025), (.10, .26, .04), (.16, .33, .07)
def dome(n, rx, h, f):
    for _ in range(n):
        a, u = R.random()*2*math.pi, math.sqrt(R.random()); z = h*math.sqrt(max(0, 1-u*u))*R.uniform(.72, 1); f(Vector((rx*u*math.cos(a), rx*.6*u*math.sin(a), z)), Vector((u*math.cos(a), u*math.sin(a)-.35, .9)))
def bush(n=520, rx=.46, h=.62, L=.11, cols=(G1, G2, G2, G3)): dome(n, rx, h, lambda p, d: leaf(p*R.uniform(.55, 1), d+Vector((R.gauss(0, .4), R.gauss(0, .4), R.gauss(0, .3))), L*R.uniform(.7, 1.2), L*.5, R.choice(cols)))
def tulipe():
    for _ in range(34): x, y = R.uniform(-.42, .42), R.uniform(-.2, .2); leaf((x, y, 0), (R.gauss(0, .25), R.gauss(0, .2), 1), R.uniform(.35, .55), .075, R.choice((G1, G2, (.09, .22, .08))), .5, 6)
    for i in range(17):
        x, y, h = -.42+.84*(i+R.random())/17, R.uniform(-.2, .2), R.uniform(.56, .86); t = Vector((x*1.08, y, h)); stem((x, y, 0), t, .008, G3); c = R.choice(((.78, .10, .22), (.86, .20, .32), (.72, .07, .20), (.88, .34, .42)))
        for k in range(6): a = k*math.pi/3+R.random()*.2; d = Vector((math.cos(a), math.sin(a), 0)); leaf(t+d*.012, d*.42+Vector((0, 0, 1)), .125, .085, c, -.45, 5, side=d.cross(Vector((0, 0, 1))), cup=-.22)
def epis(cols, n=20, h=(.62, .95), dens=30, s=.026, w=.42):
    bush(200, .42, .36, .13)
    for i in range(n):
        x, y, H = -w+2*w*(i+R.random())/n, R.uniform(-.18, .18), R.uniform(*h); e = Vector((x*1.12+R.gauss(0, .02), y, H)); b = Vector((x, y, 0)); stem(b, e, .006, G2); c = R.choice(cols)
        for k in range(dens):
            t = .48+.52*k/dens; a = k*2.4; d = Vector((math.cos(a), math.sin(a), .45)); q = b.lerp(e, t)
            for _ in range(2): leaf(q, d+Vector((R.gauss(0, .3), R.gauss(0, .3), 0)), s*(1.5-.8*(k/dens)), s, c, .2, 2)
def massif(cols, heart, n=125, r=.05, pet=9, lay=2): bush(420); dome(n, .47, .69, lambda p, d: flower(p, d, r*R.uniform(.8, 1.2), R.choice(cols), heart, pet, lay))
def boules(cols, n=34):       # hortensias
    bush(420, .46, .56, .14)
    def f(p, d):
        c = R.choice(cols)
        for _ in range(46): v = Vector((R.gauss(0, 1), R.gauss(0, 1), R.gauss(.3, 1))).normalized(); flower(p+v*.075, v, .021, c, None, 4, 1)
    dome(n, .42, .62, f)
def lierre():
    for i in range(15):
        x = -.45+.9*(i+R.random())/15; L = R.uniform(.45, .98); p = Vector((x, 0, 1.)); d = Vector((R.gauss(0, .1), -.1, -1))
        for k in range(int(L/.018)):
            d = (d+Vector((R.gauss(0, .08), R.gauss(0, .05), -.05))).normalized(); q = p+d*.018; stem(p, q, .003, G1); p = q
            for _ in range(2): leaf(p, (R.gauss(0, 1), -.5, R.gauss(-.3, .4)), R.uniform(.045, .075), .055, R.choice((G1, G2, G2, G3, (.2, .36, .08))), .5, 3)
def buis():
    for _ in range(2600): leaf((R.gauss(0, .22), R.uniform(-.1, .1), .5+R.gauss(0, .22)), (R.gauss(0, 1), -.4, R.gauss(.3, 1)), .06, .032, R.choice((G1, (.04, .13, .02), G2)), .2, 2)
def herbe():
    for _ in range(300): x = R.gauss(0, .16); leaf((x, R.uniform(-.1, .1), 0), (x*1.5+R.gauss(0, .3), R.gauss(0, .3), 1), R.uniform(.5, 1), .016, R.choice((G2, G3, (.25, .36, .12))), .8, 7)
def palme():        # grandes feuilles d'intérieur
    for i in range(22): a = R.random()*6.28; d = Vector((math.cos(a)*.6, math.sin(a)*.4, R.uniform(.6, 1.3))); b = Vector((d.x*.08, 0, 0)); e = b+d.normalized()*R.uniform(.35, .68); stem(b, e, .007, G2); leaf(e, d+Vector((0, 0, -.35)), .32, .19, R.choice((G1, G1, G2)), 1.1, 7)
S = dict(tulipe=tulipe, lavande=lambda: epis(((.22, .10, .55), (.32, .16, .68), (.27, .14, .62))), jaune=lambda: massif(((.90, .52, .015), (.92, .62, .04), (.86, .40, .01)), (.30, .12, .01)), orange=lambda: massif(((.86, .22, .01), (.90, .34, .02)), (.35, .10, .01), 105),
  rose=lambda: boules(((.74, .22, .42), (.82, .36, .54), (.62, .14, .36))), bleu=lambda: boules(((.24, .26, .72), (.36, .32, .80), (.45, .28, .70))), blanc=lambda: epis(((.86, .80, .56), (.90, .86, .74), (.80, .62, .70)), 16, (.6, .95), 26, .034), feuillage=bush, lierre=lierre, buis=buis, rouge=lambda: epis(((.55, .03, .02), (.68, .08, .03)), 18, (.55, .9), 40, .024), herbe=herbe, palme=palme,
  violet=lambda: massif(((.40, .16, .66), (.55, .26, .76), (.70, .42, .82)), (.85, .62, .06), 150, .042, 6, 1))
m = bpy.data.materials.new('p'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = next(n for n in N if n.type == 'BSDF_PRINCIPLED'); v = N.new('ShaderNodeVertexColor'); v.layer_name = 'Col'; L.new(v.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .7; b.inputs['Specular IOR Level'].default_value = .2
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.9, .95, 1, 1); bg.inputs[1].default_value = .75
for e, rot in ((2.1, (38, 0, -28)), (.7, (62, 0, 50))): l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.angle = .3; o = bpy.data.objects.new('s', l); o.rotation_euler = [math.radians(a) for a in rot]; sc.collection.objects.link(o)
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 1.04; co = bpy.data.objects.new('c', c); co.location = (0, -4, .5); co.rotation_euler = (math.radians(90), 0, 0); sc.collection.objects.link(co); sc.camera = co
sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 48; sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 512; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
for n, f in S.items():
    V.clear(); F.clear(); C.clear(); R.seed(n); f(); me = bpy.data.meshes.new(n); me.from_pydata(V, [], F); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.array([(*c_, 1) for c_, f_ in zip(C, F) for _ in f_], 'f4').ravel()); me.polygons.foreach_set('use_smooth', [True]*len(F)); me.materials.append(m)
    o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); sc.render.filepath = os.path.abspath(f'{OUT}/{n}.png'); bpy.ops.render.render(write_still=True); bpy.data.objects.remove(o); print('PLANTE', n, len(F))
