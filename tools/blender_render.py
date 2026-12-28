"""blender -b --python blender_render.py -- scene.npz out_dir : rend chaque maillage posé (Workbench texturé)."""
import bpy, sys, numpy as np, math, mathutils
src, out = sys.argv[sys.argv.index('--')+1:][:2]; d = np.load(src, allow_pickle=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_cavity = False
sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = [int(q) for q in d['res']]; sc.render.film_transparent = False
w = bpy.data.worlds.new('w'); sc.world = w; w.color = (.35, .37, .4)
cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co; cam.type = 'ORTHO'
img = bpy.data.images.load(str(d['tex'])) if str(d['tex']) else None
mat = bpy.data.materials.new('m'); mat.use_nodes = True
if img:
    t = mat.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; mat.node_tree.nodes.active = t
f, uv = d['f'], d['uv']; objs = []
for i, v in enumerate(d['poses']):
    me = bpy.data.meshes.new(f'p{i}'); me.from_pydata(np.stack([v[:, 0], -v[:, 2], v[:, 1]], -1).tolist(), [], f.tolist())
    l = me.uv_layers.new(); l.data.foreach_set('uv', uv.reshape(-1).astype('f4')); me.materials.append(mat)
    me.polygons.foreach_set('use_smooth', [True]*len(f)); me.update(); o = bpy.data.objects.new(f'p{i}', me); sc.collection.objects.link(o); objs.append(o)
if not img: sh.color_type = 'SINGLE'
for i, o in enumerate(objs):
    for q in objs: q.hide_render = q is not o
    c = np.array(o.bound_box); mid = (c.min(0)+c.max(0))/2
    cam.ortho_scale = float(d['ortho'])
    for a in d['views'][i]:
        a = math.radians(float(a)); el = math.radians(6); r = mathutils.Vector((math.sin(a)*math.cos(el), -math.cos(a)*math.cos(el), math.sin(el)))
        co.location = mathutils.Vector((mid[0], mid[1], mid[2] if d['center'] else .88))+r*6; co.rotation_euler = r.to_track_quat('Z', 'Y').to_euler()
        sc.render.filepath = f'{out}/r_{i}_{int(round(math.degrees(a)))%360}.png'; bpy.ops.render.render(write_still=True)
