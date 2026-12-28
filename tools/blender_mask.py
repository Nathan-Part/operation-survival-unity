"""blender -b --python blender_mask.py -- in.glb out.glb tris dx dy dz scale
Allège le masque Crâne Bélier : 22 matériaux -> 3, décimation, origine recentrée sur la tête du porteur."""
import bpy, sys, mathutils, math
a = sys.argv[sys.argv.index('--')+1:]; src, dst, tris = a[0], a[1], int(a[2]); off = [float(q) for q in a[3:6]]; sc = float(a[6])
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
M = bpy.data.materials; ob = [o for o in bpy.data.objects if o.type == 'MESH']
keep = {'proj': M['eye_proj'], 'cloth': M['hood_uni'], 'uni': M['horn_uni']}
def group(n): return 'proj' if n.endswith('_proj') else 'cloth' if n in ('hood_uni', 'scarf_uni') else 'uni'
for o in ob:
    for s in o.material_slots: s.material = keep[group(s.material.name)]
for k, r, m in (('proj', .45, .1), ('uni', .45, .35)):
    b = next(n for n in keep[k].node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    for i, v in (('Roughness', r), ('Metallic', m)):
        if not b.inputs[i].is_linked: b.inputs[i].default_value = v
for o in ob: o.select_set(True)
bpy.context.view_layer.objects.active = ob[0]; bpy.ops.object.make_single_user(object=True, obdata=True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); bpy.ops.object.join(); o = bpy.context.object
bpy.ops.object.material_slot_remove_unused()
n0 = sum(len(p.vertices)-2 for p in o.data.polygons)
if tris < n0:
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.object.mode_set(mode='OBJECT')
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = tris/n0; bpy.ops.object.modifier_apply(modifier='d')
for v in o.data.vertices: v.co = (v.co-mathutils.Vector((off[0], -off[2], off[1])))*sc
o.name = o.data.name = 'mask'
print('MASK', n0, '->', sum(len(p.vertices)-2 for p in o.data.polygons), [s.material.name for s in o.material_slots], [a.name for a in o.data.color_attributes])
bpy.ops.export_scene.gltf(filepath=dst, export_format='GLB', export_image_format='JPEG', export_jpeg_quality=85, export_vertex_color='ACTIVE', export_animations=False, use_selection=True, export_yup=True)
