"""python strip_anim_glb.py source.glb sortie.glb : ne garde que le squelette et les animations
(retire maillages, matières et textures : ~6 Mo -> quelques centaines de Ko)."""
import json, struct, sys
src, out = sys.argv[1:3]
b = open(src, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]
j = json.loads(b[20:20 + n]); data = b[28 + n:]
for k in ('meshes', 'skins', 'materials', 'textures', 'images', 'samplers', 'extensionsUsed', 'extensionsRequired'): j.pop(k, None)
for node in j['nodes']: node.pop('mesh', None); node.pop('skin', None)
acc, views, blob = [], [], b''; seen = {}
def keep(i):
    global blob
    if i in seen: return seen[i]
    a = dict(j['accessors'][i]); v = dict(j['bufferViews'][a['bufferView']])
    o = v.get('byteOffset', 0); chunk = data[o:o + v['byteLength']]
    blob += b'\0' * (-len(blob) % 4); v['byteOffset'] = len(blob); v['buffer'] = 0; v.pop('target', None); blob += chunk
    views.append(v); a['bufferView'] = len(views) - 1; acc.append(a); seen[i] = len(acc) - 1
    return seen[i]
for an in j['animations']:
    for s in an['samplers']: s['input'] = keep(s['input']); s['output'] = keep(s['output'])
blob += b'\0' * (-len(blob) % 4)
j['accessors'], j['bufferViews'], j['buffers'] = acc, views, [{'byteLength': len(blob)}]
t = json.dumps(j, separators=(',', ':')).encode(); t += b' ' * (-len(t) % 4)
open(out, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(t) + len(blob)) + struct.pack('<II', len(t), 0x4E4F534A) + t + struct.pack('<II', len(blob), 0x004E4942) + blob)
