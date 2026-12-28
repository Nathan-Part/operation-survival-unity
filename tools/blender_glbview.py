"""blender -b --python blender_glbview.py -- out.png ortho angle,angle,... fichier.glb [fichier.glb ...] : rendu PBR EEVEE d'objets, une ligne par fichier."""
import bpy, sys, math, mathutils, os
a = sys.argv[sys.argv.index('--')+1:]; out, orth, ang, fs = os.path.abspath(a[0]), float(a[1]), [float(q) for q in a[2].split(',')], a[3:]
for r, f in enumerate(fs):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; bpy.ops.import_scene.gltf(filepath=f)
    s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 8; s.render.resolution_x = s.render.resolution_y = 420; s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.45, .47, .5, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.5; l.rotation_euler = (.7, .2, .5); s.collection.objects.link(l)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.type = 'ORTHO'
    P = [o.matrix_world @ mathutils.Vector(q) for o in bpy.data.objects if o.type == 'MESH' for q in o.bound_box]; lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]
    mid = mathutils.Vector([(x+y)/2 for x, y in zip(lo, hi)]); c.data.ortho_scale = orth or max(y-x for x, y in zip(lo, hi))*1.25
    for i, d in enumerate(ang):
        d = math.radians(d); e = math.radians(10); v = mathutils.Vector((math.sin(d)*math.cos(e), -math.cos(d)*math.cos(e), math.sin(e))); c.location = mid+v*8; c.rotation_euler = v.to_track_quat('Z', 'Y').to_euler()
        s.render.filepath = f'{out}.{r}.{i}.png'; bpy.ops.render.render(write_still=True)
