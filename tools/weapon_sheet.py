"""blender -b --python weapon_sheet.py -- dossier fichier.glb... : grand profil + trois-quarts de chaque arme (PNG par arme)."""
import bpy, sys, math, os
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; out = os.path.abspath(a[0])
for f in a[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; bpy.ops.import_scene.gltf(filepath=os.path.abspath(f)); n = os.path.splitext(os.path.basename(f))[0]
    s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 16; s.render.resolution_x, s.render.resolution_y = 1000, 520; s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (.45, .47, .5, 1); b.inputs[1].default_value = .8
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.5; l.rotation_euler = (.6, -.6, .3); s.collection.objects.link(l)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.type = 'ORTHO'
    P = [o.matrix_world @ Vector(q) for o in bpy.data.objects if o.type == 'MESH' for q in o.bound_box]; lo, hi = [Vector([g(p[i] for p in P) for i in range(3)]) for g in (min, max)]
    for i, (d, e) in enumerate(((-90, 0), (-135, 22))):
        d, e = math.radians(d), math.radians(e); v = Vector((math.sin(d)*math.cos(e), -math.cos(d)*math.cos(e), math.sin(e))); c.location = (lo+hi)/2+v*5; c.rotation_euler = v.to_track_quat('Z', 'Y').to_euler(); c.data.ortho_scale = max((hi-lo).y*1.08, (hi-lo).z*2.1)
        s.render.filepath = f'{out}/{n}.{i}.png'; bpy.ops.render.render(write_still=True)
