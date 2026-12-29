"""Prépare le HADES-7 (modèle Meshy de Nathan) pour le jeu : viseur percé, point de visée SightLens, poignée à l'origine, canon vers +Z, taille réelle.
blender -b --factory-startup --python tools/hades_import.py -- entree.glb sortie.glb"""
import bpy, sys, math
from mathutils import Matrix
src, out = sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
gun = next(o for o in bpy.data.objects if o.type == 'MESH'); n0 = len(gun.data.polygons); gun.name = gun.data.name = 'hades-7'
dark = bpy.data.materials.new('SightTunnel'); dark.use_nodes = True
b = next(n for n in dark.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (.012, .012, .013, 1); b.inputs['Roughness'].default_value = .8
Y, Z, HY, HZ = -.003, .304, .034, .0245                       # centre et demi-ouverture de la fenêtre, x = canon (bouche vers -X)
bpy.ops.mesh.primitive_cube_add(size=2, location=(.13, Y, Z)); cut = bpy.context.object; cut.scale = (.14, HY, HZ); cut.data.materials.append(dark)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
gun.data.materials.append(dark); bpy.context.view_layer.objects.active = gun
m = gun.modifiers.new('fenetre', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cut; m.solver = 'EXACT'; m.use_hole_tolerant = True; m.material_mode = 'TRANSFER'
bpy.ops.object.modifier_apply(modifier=m.name); bpy.data.objects.remove(cut)
T = Matrix.Scale(.45, 4) @ Matrix.Rotation(math.pi/2, 4, 'Z') @ Matrix.Translation((-.37, 0, .06))
gun.data.transform(T @ gun.matrix_world); gun.matrix_world = Matrix.Identity(4)
e = bpy.data.objects.new('SightLens', None); bpy.context.scene.collection.objects.link(e); e.parent = gun; e.matrix_world.translation = T @ __import__('mathutils').Vector((.13, Y, Z)); bpy.context.view_layer.update()
print('HADES', n0, '->', len(gun.data.polygons), 'faces', [round(v, 3) for v in gun.dimensions], 'lens', e.matrix_world.translation)
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_yup=True, export_apply=False)
