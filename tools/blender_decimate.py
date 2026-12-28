"""blender -b --factory-startup --python blender_decimate.py -- source.glb sortie.glb triangles : version allégée d'un objet rigide."""
import bpy, sys
src, out, target = sys.argv[sys.argv.index('--')+1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
total = sum(len(p.vertices)-2 for o in meshes for p in o.data.polygons)
for o in meshes:
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.object.mode_set(mode='OBJECT')
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, int(target)/total); bpy.ops.object.modifier_apply(modifier='d')
for i in bpy.data.images:
    if max(i.size) > 1024: i.scale(1024, 1024)
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_image_format='JPEG', export_image_quality=88)
print('TRIANGLES', total, '->', sum(len(p.vertices)-2 for o in meshes for p in o.data.polygons))
