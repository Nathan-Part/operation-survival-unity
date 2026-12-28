"""blender -b --python blender_remesh.py -- in.npz out.npz <tris> : décimation + dépliage UV."""
import bpy, sys, numpy as np, math
src, dst, tris = sys.argv[sys.argv.index('--')+1:][:3]
d = np.load(src); V, F = d['v'], d['f']
bpy.ops.wm.read_factory_settings(use_empty=True)
me = bpy.data.meshes.new('m'); me.from_pydata(V.tolist(), [], F.tolist()); me.update()
o = bpy.data.objects.new('m', me); bpy.context.collection.objects.link(o)
bpy.context.view_layer.objects.active = o; o.select_set(True)
m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, int(tris)/len(F)); m.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.003, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')
me = o.data; me.calc_loop_triangles()
v = np.empty(len(me.vertices)*3, 'f4'); me.vertices.foreach_get('co', v)
n = np.empty(len(me.vertices)*3, 'f4'); me.vertices.foreach_get('normal', n)
t = np.empty(len(me.loop_triangles)*3, 'i4'); me.loop_triangles.foreach_get('vertices', t)
l = np.empty(len(me.loop_triangles)*3, 'i4'); me.loop_triangles.foreach_get('loops', l)
uv = np.empty(len(me.loops)*2, 'f4'); me.uv_layers.active.data.foreach_get('uv', uv)
np.savez(dst, v=v.reshape(-1, 3), n=n.reshape(-1, 3), f=t.reshape(-1, 3), uv=uv.reshape(-1, 2)[l].reshape(-1, 3, 2))
print('REMESH', len(F), '->', len(t)//3)
