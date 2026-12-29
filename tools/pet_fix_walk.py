"""Remet à l'endroit la marche de la créature, enregistrée à l'envers (pattes posées qui avançaient).
Usage : python tools/pet_fix_walk.py entrée.glb sortie.glb"""
import json, struct, sys
import numpy as np

src, dst = sys.argv[1:3]
b = bytearray(open(src, 'rb').read())
n = struct.unpack('<I', b[12:16])[0]
j = json.loads(b[20:20 + n]); base = 28 + n
W = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}

def view(i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    assert a['componentType'] == 5126 and 'byteStride' not in v
    return np.frombuffer(b, '<f4', a['count'] * W[a['type']], base + v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1)

walk = [a for a in j['animations'] if 'Walk' in a['name']]
assert len(walk) == 1
other = {s['output'] for a in j['animations'] if a is not walk[0] for s in a['samplers']}
done = set()
for s in walk[0]['samplers']:
    v = view(s['output'])
    if np.allclose(v, v[0], atol=1e-6): continue  # piste constante (parfois partagée avec les autres clips)
    assert s.get('interpolation', 'LINEAR') == 'LINEAR' and s['output'] not in other
    t = view(s['input'])[:, 0]
    assert np.allclose(t + t[::-1], t[0] + t[-1], atol=2e-3), 'images clés irrégulières'
    if s['output'] in done: continue
    done.add(s['output']); v[:] = v[::-1].copy()
open(dst, 'wb').write(b)
print('marche inversée :', walk[0]['name'], len(done), 'pistes')
