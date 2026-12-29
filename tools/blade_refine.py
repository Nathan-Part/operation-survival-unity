"""blender -b --factory-startup --python blade_refine.py -- ancien.glb sortie.glb : lame sculptée d'origine gardée,
silhouette lissée (subdivision), textures 2048 plus nettes, relief, métal/rugosité et lueur tirés de sa propre couleur."""
import bpy, sys, os, numpy as np
src, out = [os.path.abspath(a) for a in sys.argv[sys.argv.index('--')+1:]][:2]; d = os.path.dirname(out); name = os.path.splitext(os.path.basename(out))[0]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); ob = next(o for o in bpy.data.objects if o.type == 'MESH'); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
for i in bpy.data.images: print('IMAGE', i.name, i.size[:])
im = next(n.image for n in ob.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE'); w, h = im.size; px = np.empty(w*h*4, np.float32); im.pixels.foreach_get(px); c = px.reshape(h, w, 4)[..., :3].astype(np.float64)
import bmesh
bm = bmesh.new(); bm.from_mesh(ob.data); n0 = len(bm.verts); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); print('SOUDURE', n0, len(bm.verts), 'bords', sum(e.is_boundary for e in bm.edges)); bm.to_mesh(ob.data); bm.free()
if 'custom_normal' in ob.data.attributes: ob.data.attributes.remove(ob.data.attributes['custom_normal'])
m = ob.modifiers.new('l', 'SMOOTH'); m.factor = .45; m.iterations = 2; m = ob.modifiers.new('s', 'SUBSURF'); m.levels = 1; m.uv_smooth = 'PRESERVE_BOUNDARIES'
for m in list(ob.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
bpy.ops.object.shade_smooth()
K = 2048
def up(a):                                      # agrandissement cubique (Catmull-Rom) puis netteté
    def ax(a, n):
        s = a.shape[0]; x = (np.arange(n)+.5)*s/n-.5; i = np.floor(x).astype(int); t = (x-i)[:, None, None]; g = lambda k: a[np.clip(i+k, 0, s-1)]
        p, q, r, u = g(-1), g(0), g(1), g(2); return q+.5*t*(r-p+t*(2*p-5*q+4*r-u+t*(3*(q-r)+u-p)))
    return ax(ax(a, K).transpose(1, 0, 2), K).transpose(1, 0, 2)
def blur(a, r):
    k = np.exp(-np.arange(-3*r, 3*r+1)**2/(2*r*r)); k /= k.sum(); pad = [(3*r, 3*r), (0, 0)]
    for _ in range(2): b = np.pad(a, pad, 'edge'); a = sum(k[i]*b[i:i+a.shape[0]] for i in range(len(k))).T
    return a
c = np.clip(up(c), 0, 1); L = c@[.3, .59, .11]; sh = L-blur(L, 3); grain = np.random.default_rng(3).normal(0, 1, (K, K)); grain = blur(grain, 1)
mx, mn = c.max(2), c.min(2); sat = (mx-mn)/np.maximum(mx, .02)
if 'bowie' in name: glow = np.clip((c[..., 0]-1.9*np.maximum(c[..., 1], c[..., 2])-.12)/.2, 0, 1); metal = np.clip((L-.14)/.3, .2, .7); rough = np.clip(.62-.5*L, .28, .7)
else: glow = np.clip((c[..., 2]-c[..., 0]-.07)/.16, 0, 1); gold = np.clip((c[..., 0]-c[..., 2]-.03)/.10, 0, 1); metal = .65*gold; rough = .26+.1*gold
glow = np.maximum(glow, np.clip((blur(glow, 22)-.5)/.2, 0, 1)*np.clip((L-.6)/.2, 0, 1)); glow = blur(glow, 2);  # coeur blanc des zones lumineuses
metal = metal*(1-glow); rough = np.clip(rough*(1-glow)+.25*glow+.03*grain, .15, .9)
col = np.clip(c+(.55*sh+.006*grain)[..., None], 0, 1)
H = 1.6*(L-blur(L, 14))*(1-.6*glow)+.9*sh+.006*grain*(1-glow); S = 1.15; gx = (np.roll(H, -1, 1)-np.roll(H, 1, 1))*S; gy = (np.roll(H, -1, 0)-np.roll(H, 1, 0))*S; nz = 1/np.sqrt(1+gx*gx+gy*gy); nor = np.stack([-gx*nz, -gy*nz, nz], 2)*.5+.5
def img(n, a, data=False):
    i = bpy.data.images.new(n, K, K); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; i.pixels.foreach_set(np.dstack([a, np.ones((K, K))]).astype(np.float32).ravel()); i.filepath_raw = f'{d}/{n}.png'; i.file_format = 'PNG'; i.save(); return i
M = bpy.data.materials.new(name); M.use_nodes = True; T = M.node_tree; b = next(n for n in T.nodes if n.type == 'BSDF_PRINCIPLED')
def tex(i): n = T.nodes.new('ShaderNodeTexImage'); n.image = i; return n
T.links.new(tex(img('base', col)).outputs[0], b.inputs['Base Color']); T.links.new(tex(img('glow', col*glow[..., None])).outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1
s = T.nodes.new('ShaderNodeSeparateColor'); T.links.new(tex(img('rm', np.stack([np.ones((K, K)), rough, metal], 2), True)).outputs[0], s.inputs[0]); T.links.new(s.outputs[1], b.inputs['Roughness']); T.links.new(s.outputs[2], b.inputs['Metallic'])
q = T.nodes.new('ShaderNodeNormalMap'); T.links.new(tex(img('normal', nor, True)).outputs[0], q.inputs['Color']); T.links.new(q.outputs[0], b.inputs['Normal'])
ob.data.materials.clear(); ob.data.materials.append(M); ob.name = ob.data.name = name
bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', use_selection=True, export_image_format='JPEG', export_image_quality=88, export_animations=False)
