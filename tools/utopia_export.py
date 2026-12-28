"""blender -b --factory-startup --python tools/utopia_export.py -- copie.blend sortie.glb
Exporte la map Utopia pour mobile À PARTIR D'UNE COPIE du .blend (jamais enregistrée) :
- plantes : les instances de particules deviennent de la vraie géométrie (leurs matrices sont saines
  dans Blender ; c'est l'export glTF des émetteurs à échelle non uniforme qui les écrasait) ;
- objets lourds allégés (arbres, tour, topiaires) ;
- tout est fusionné par case de CELL mètres : SOLID_x_y (avec collider côté Unity) et VEG_x_y (sans).
"""
import bpy, sys, collections, math, re
import numpy as np
from mathutils import Matrix

src, out = sys.argv[sys.argv.index('--') + 1:][:2]
CELL = 24.0
FOLIAGE = re.compile(r'^(Feuillage|FleurExport|FleursMulti|crown|Leaves|Mat\.[12]|material)')
PROTO_TRIS = {'Proto_Fleur': 14, 'Proto_Touffe': 20}
# plafond de triangles par objet, selon le nom de l'objet
CAPS = [(r'^Plane\.002_crown', 3200), (r'^Plane\.002_trunk', 600), (r'^Object_2$', 9000), (r'^FLW_', 5000),
        (r'Spirale', 700), (r'^PlanteMonstera', 1600), (r'^Leaves_Mat', 1600), (r'^tree_Bark', 900), (r'.*', 1500)]

bpy.ops.wm.open_mainfile(filepath=src, load_ui=False, use_scripts=False)
sc = bpy.context.scene
dg = bpy.context.evaluated_depsgraph_get()

# 1. Relever les instances de plantes et les objets évalués (modificateurs et courbes compris)
plants = collections.defaultdict(list)
for i in dg.object_instances:
    if i.is_instance and i.object.name in PROTO_TRIS:
        plants[i.object.name].append(np.array(i.matrix_world))
animated = {o.name for o in bpy.data.objects if o.animation_data and o.animation_data.action}
keep = {o for o in sc.objects if o.name in animated}
for o in list(keep):
    p = o.parent
    while p: keep.add(p); p = p.parent

def tris(me): return sum(len(p.vertices) - 2 for p in me.polygons)

def decimated(me, target):
    n = tris(me)
    if n <= target * 1.15: return me
    o = bpy.data.objects.new('tmp', me); sc.collection.objects.link(o)
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = target / n
    r = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    return r

def one_uv(me):
    act = next((u.name for u in me.uv_layers if u.active_render), None)
    for name in [u.name for u in me.uv_layers if u.name != act]: me.uv_layers.remove(me.uv_layers[name])
    if act: me.uv_layers[act].name = 'UVMap'
    for name in [a.name for a in me.color_attributes]: me.color_attributes.remove(me.color_attributes[name])

todo = []
for o in sc.objects:
    if o.type not in ('MESH', 'CURVE') or o in keep or o.name.startswith(('Proto_', 'Ref_Humain')): continue
    for ps in [m for m in o.modifiers if m.type == 'PARTICLE_SYSTEM']: ps.show_viewport = False
    if o.type == 'CURVE' and o.data.resolution_u > 6: o.data.resolution_u = 6
    if o.type == 'CURVE' and o.data.bevel_resolution > 2: o.data.bevel_resolution = 2
    todo.append(o)
dg = bpy.context.evaluated_depsgraph_get()

cells, light, before, after = collections.defaultdict(list), {}, 0, 0
for o in todo:
    if not o.visible_get() and o.hide_render: continue
    cap = next(c for r, c in CAPS if re.match(r, o.name))
    key = (o.data.name, cap, tuple(m.type for m in o.modifiers)) if not o.modifiers else o.name
    if key not in light:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
        n = tris(me); one_uv(me); light[key] = (decimated(me, cap), n)
    me, n = light[key]
    if not me.polygons: continue
    me = me.copy(); w = o.matrix_world
    me.transform(w)
    if w.determinant() < 0: me.flip_normals()
    before += n; after += tris(me)
    names = [m.name for m in me.materials if m]
    veg = bool(names) and all(FOLIAGE.match(x) for x in names)
    co = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('co', co); c = co.reshape(-1, 3)
    c = (c.min(0) + c.max(0)) / 2
    size = np.ptp(co.reshape(-1, 3), axis=0)[:2].max()
    cell = 'grand' if size > 3 * CELL else f'{math.floor(c[0] / CELL)}_{math.floor(c[1] / CELL)}'
    cells[('VEG_' if veg else 'SOLID_') + cell].append(me)

# 2. Plantes : prototype allégé recopié avec sa matrice monde. Une seule matière à palette (une case de
#    couleur par fleur) : dans Blender la couleur vient d'un tirage par objet que le glTF ne connaît pas.
def srgb(c): return 12.92 * c if c <= .0031308 else 1.055 * c ** (1 / 2.4) - .055
def base(name): return next(n for n in bpy.data.materials[name].node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value
PAL = ['Feuillage.002'] + [f'FleurExport{i}' for i in range(7)]
img = bpy.data.images.new('PalettePlantes', 32, 4, alpha=False)
img.pixels = [v for _ in range(4) for n in PAL for _ in range(4) for v in (*map(srgb, base(n)[:3]), 1.0)]
img.pack()
mat = bpy.data.materials.new('PalettePlantes'); mat.use_nodes = True
bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); bsdf.inputs['Roughness'].default_value = .8
tex = mat.node_tree.nodes.new('ShaderNodeTexImage'); tex.image = img
mat.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
rng = np.random.default_rng(7)

for name, mats in plants.items():
    p = bpy.data.objects[name]
    me = decimated(p.data, PROTO_TRIS[name])
    nv = len(me.vertices); co = np.empty(nv * 3, 'f4'); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    faces = [list(q.vertices) for q in me.polygons]
    petal = np.array([(me.materials[q.material_index].name.startswith('FleursMulti')) for q in me.polygons for _ in q.vertices])
    M = np.stack(mats); s = np.linalg.norm(M[:, :3, :3], axis=1)
    print('PLANTES', name, len(M), 'échelles', s.min().round(2), s.max().round(2), 'ratio max', (s.max(1) / s.min(1)).max().round(3), 'tris', tris(me))
    groups = collections.defaultdict(list)
    for k, m in enumerate(M): groups[(math.floor(m[0, 3] / CELL), math.floor(m[1, 3] / CELL))].append(k)
    for (cx, cy), ks in groups.items():
        R = M[ks]; v = np.einsum('nij,vj->nvi', R[:, :3, :3], co) + R[:, None, :3, 3]
        f = [[a + k * nv for a in q] for k in range(len(ks)) for q in faces]
        g = bpy.data.meshes.new(name); g.from_pydata(v.reshape(-1, 3).tolist(), [], f)
        g.materials.append(mat); g.polygons.foreach_set('use_smooth', [True] * len(f))
        col = np.where(petal[None], rng.integers(1, 8, len(ks))[:, None], 0).ravel()
        g.uv_layers.new(name='UVMap').data.foreach_set('uv', np.stack([(col + .5) / 8, np.full(len(col), .5)], 1).ravel().astype('f4'))
        before += len(ks) * tris(p.data); after += tris(g)
        cells[f'VEG_{cx}_{cy}'].append(g)

# 3. Fusion par case, export
for o in list(bpy.data.objects):
    if o not in keep: bpy.data.objects.remove(o)
for name, meshes in cells.items():
    obs = []
    for me in meshes:
        o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); obs.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    obs[0].name = obs[0].data.name = name
    bpy.ops.object.material_slot_remove_unused()
for im in bpy.data.images:
    if im.size[0] > 1024: im.scale(1024, max(1, round(1024 * im.size[1] / im.size[0])))
print(f'TRIANGLES {before} -> {after} ; cases {len(cells)} ; sous-maillages {sum(len(bpy.data.objects[n].material_slots) for n in cells)}')
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_apply=True, export_cameras=False, export_lights=False,
                          export_image_format='AUTO', export_yup=True)
