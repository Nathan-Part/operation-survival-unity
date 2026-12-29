"""Perce la fenêtre du viseur holographique de l'AR-15 (modèle web, plein) et ajoute son point de visée SightLens.
blender -b --factory-startup --python tools/ar15_sight.py -- entree.glb sortie.glb"""
import bpy, sys
src, out = sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
gun = next(o for o in bpy.data.objects if o.type == 'MESH'); n0 = len(gun.data.polygons)
if any(o.name.startswith('SightLens') for o in bpy.data.objects): sys.exit('déjà percé')
dark = bpy.data.materials.new('SightTunnel'); dark.use_nodes = True
b = next(n for n in dark.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (.012, .012, .013, 1); b.inputs['Roughness'].default_value = .8
Y, Z, HY, HZ = .017, .3325, .043, .0245                       # centre et demi-ouverture de la fenêtre, x = canon
bpy.ops.mesh.primitive_cube_add(size=2, location=(.125, Y, Z)); cut = bpy.context.object; cut.scale = (.16, HY, HZ); cut.data.materials.append(dark)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
gun.data.materials.append(dark); bpy.context.view_layer.objects.active = gun
m = gun.modifiers.new('fenetre', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cut; m.solver = 'EXACT'; m.use_hole_tolerant = True; m.material_mode = 'TRANSFER'
bpy.ops.object.modifier_apply(modifier=m.name); bpy.data.objects.remove(cut)
e = bpy.data.objects.new('SightLens', None); bpy.context.scene.collection.objects.link(e); e.parent = gun
e.matrix_world.translation = (.08, Y, Z); bpy.context.view_layer.update()
print('AR15', n0, '->', len(gun.data.polygons), 'faces', [s.name for s in gun.data.materials])
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_yup=True, export_apply=False)
# Unity identifie le modèle par le nom et le rang de son nœud : on garde le GLB sans nom, comme l'original, sinon default.asset perd sa référence.
import json, struct
d = open(out, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20+n]); rest = d[20+n:]
for s in j['scenes']: s.pop('name', None)
for x in j['nodes']+j['meshes']:
    if 'mesh' in x or 'primitives' in x: x.pop('name', None)
if 'mesh' not in j['nodes'][0]:                               # l'arme reste le nœud 0
    j['nodes'].reverse(); j['nodes'][0]['children'] = [1]; j['scenes'][0]['nodes'] = [0]
assert len(j['nodes']) == 2
t = json.dumps(j, separators=(',', ':')).encode(); t += b' '*(-len(t) % 4)
open(out, 'wb').write(d[:8]+struct.pack('<II', 20+len(t)+len(rest), len(t))+d[16:20]+t+rest)
