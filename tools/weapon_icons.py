"""blender -b --factory-startup --python weapon_icons.py -- dossier_sortie : icône de profil (512x256, fond transparent) de chaque arme de Assets/_Game/Art/Weapons."""
import bpy, sys, math, os, glob
from mathutils import Vector
out = os.path.abspath(sys.argv[sys.argv.index('--')+1]); os.makedirs(out, exist_ok=True); only = sys.argv[sys.argv.index('--')+2:]
for f in sorted(glob.glob('Assets/_Game/Art/Weapons/*.glb')):
    n = os.path.splitext(os.path.basename(f))[0]
    if only and n not in only: continue
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; bpy.ops.import_scene.gltf(filepath=os.path.abspath(f))
    s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 32; s.render.resolution_x, s.render.resolution_y = 512, 256; s.render.film_transparent = True; s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (.75, .78, .85, 1); b.inputs[1].default_value = 1.15
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 3.2; s.collection.objects.link(l)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.type = 'ORTHO'
    P = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == 'MESH' for v in o.data.vertices]; lo, hi = [Vector([g(p[i] for p in P) for i in range(3)]) for g in (min, max)]
    side = Vector((0, 1, 0)) if n == 'ar-15' else Vector((-1, 0, 0))      # ar-15 : canon sur X
    q = side.to_track_quat('Z', 'Y'); c.rotation_euler = q.to_euler(); c.location = (lo+hi)/2+side*5; l.rotation_euler = (side+Vector((0, 0, 1.1))).to_track_quat('Z', 'Y').to_euler()
    length = (hi-lo).x if n == 'ar-15' else (hi-lo).y; c.data.ortho_scale = max(length, (hi-lo).z*2)*1.05
    s.render.image_settings.color_mode = 'RGBA'; s.render.filepath = f'{out}/{n}.png'; bpy.ops.render.render(write_still=True)
