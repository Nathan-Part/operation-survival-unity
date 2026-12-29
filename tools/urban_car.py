"""Voiture garée d'Urban : version proche, version lointaine, collisions convexes. D'après « Dirty car », 3D Error 404, CC BY 4.0 (modifié).
blender -b --factory-startup --python tools/urban_car.py -- dirty-car-prete.glb sortie.glb"""
import bpy, sys
A = sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=A[0]); C = bpy.context.scene.collection
src = [o for o in bpy.data.objects if o.type == 'MESH']; new = []
def thumb(name, data):
    """Vignette : la vraie texture est branchée par UrbanSceneBuilder, au même nom."""
    im = bpy.data.images.new(name, 8, 8); im.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; im.pixels = [.5, .5, 1, 1]*64; im.pack(); return im
SLOTS = {'body': ('car-body-blanc', 'car-body_r', 'car-body_n'), 'glass': ('car-glass', 'car-glass_r', None), 'wheels': ('car-wheels', None, 'car-wheels_n')}
def mat(k):
    m = bpy.data.materials.new('car-'+k); m.use_nodes = True; t = m.node_tree; I = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED').inputs; c, r, n = SLOTS[k]
    def tex(name, data): x = t.nodes.new('ShaderNodeTexImage'); x.image = thumb(name, data); return x.outputs[0]
    t.links.new(tex(c, False), I['Base Color'])
    if r: s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(tex(r, True), s.inputs[0]); t.links.new(s.outputs[1], I['Roughness'])
    if r and k == 'body': t.links.new(s.outputs[2], I['Metallic'])
    if n: q = t.nodes.new('ShaderNodeNormalMap'); t.links.new(tex(n, True), q.inputs['Color']); t.links.new(q.outputs[0], I['Normal'])
    if k == 'wheels': I['Roughness'].default_value = .75
    if k == 'glass': I['Alpha'].default_value = .65; m.surface_render_method = 'BLENDED'
    return m
for o in src:
    k = next(k for k in SLOTS if k in o.name); me = o.data.copy(); me.transform(o.matrix_world); me.materials.clear(); me.materials.append(mat(k)); u = me.uv_layers
    while len(u) > 1: u.remove(u[-1])
    for lod, r in ((0, 1), (1, .24)):
        n = bpy.data.objects.new(f'LOD{lod}_{k}', me.copy()); C.objects.link(n); new.append(n)
        if lod and k != 'glass': d = n.modifiers.new('d', 'DECIMATE'); d.ratio = r
    P = [v.co.copy() for v in me.vertices]
    if k == 'glass': G = P
    if k == 'body': B = P
for o in list(bpy.data.objects):
    if o not in new: bpy.data.objects.remove(o)
def hull(name, lo, hi):
    """Tronc à 8 sommets : lo et hi = (x0, x1, demi-largeur, z)."""
    V = [(x, y, s[3]) for s in (lo, hi) for x, y in ((s[0], -s[2]), (s[1], -s[2]), (s[1], s[2]), (s[0], s[2]))]; me = bpy.data.meshes.new(name)
    me.from_pydata(V, [], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]); C.objects.link(bpy.data.objects.new(name, me))
z0 = min(v.z for v in G); zt = max(v.z for v in B); low = [v for v in G if v.z < z0+.12]; roof = [v for v in B if v.z > zt-.06]
cab, top = (min(v.x for v in low), max(v.x for v in low), max(abs(v.y) for v in low), z0), (min(v.x for v in roof), max(v.x for v in roof), max(abs(v.y) for v in roof), zt)
hull('COL_cabine', cab, top); hull('COL_caisse', (-2.17, 2.17, .84, .20), (-2.15, 2.12, .80, z0+.02)); print('STAT cabine', [round(c, 2) for c in cab+top]); g = bpy.context.evaluated_depsgraph_get()
for o in new: print('STAT', o.name, sum(len(p.vertices)-2 for p in o.evaluated_get(g).to_mesh().polygons))
bpy.ops.export_scene.gltf(filepath=A[1], export_format='GLB', export_yup=True, export_apply=True)
