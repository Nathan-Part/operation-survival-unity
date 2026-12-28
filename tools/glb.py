"""Lecture / écriture GLB minimale (NumPy)."""
import json, struct, numpy as np
DT = {5126: 'f4', 5123: 'u2', 5125: 'u4', 5121: 'u1', 5120: 'i1', 5122: 'i2'}
K = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}

def read(path):
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]
    return json.loads(b[20:20+n]), b[20+n+8:]

def view(j, B, i):
    v = j['bufferViews'][i]; o = v.get('byteOffset', 0); return B[o:o+v['byteLength']]

def acc(j, B, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; dt = np.dtype(DT[a['componentType']]); k = K[a['type']]
    o = v.get('byteOffset', 0)+a.get('byteOffset', 0); st = v.get('byteStride', 0)
    if st and st != dt.itemsize*k:
        r = np.frombuffer(B, 'u1', st*(a['count']-1)+dt.itemsize*k, o)
        ix = np.arange(a['count'])[:, None]*st+np.arange(dt.itemsize*k)
        return r[ix].copy().view(dt).reshape(-1, k)
    return np.frombuffer(B, dt, a['count']*k, o).reshape(-1, k)

class Writer:
    def __init__(s): s.b = bytearray(); s.j = {'asset': {'version': '2.0', 'generator': 'operation-survie tools'}, 'bufferViews': [], 'accessors': []}
    def raw(s, data, target=None):
        while len(s.b) % 4: s.b.append(0)
        v = {'buffer': 0, 'byteOffset': len(s.b), 'byteLength': len(data)}
        if target: v['target'] = target
        s.b += data; s.j['bufferViews'].append(v); return len(s.j['bufferViews'])-1
    def add(s, a, typ, target=None, minmax=False):
        a = np.ascontiguousarray(a); ct = {v: k for k, v in DT.items()}[a.dtype.str[1:]]
        d = {'bufferView': s.raw(a.tobytes(), target), 'componentType': ct, 'count': a.size//K[typ], 'type': typ}
        if minmax: r = a.reshape(-1, K[typ]); d['min'] = r.min(0).tolist(); d['max'] = r.max(0).tolist()
        s.j['accessors'].append(d); return len(s.j['accessors'])-1
    def save(s, path):
        s.j['buffers'] = [{'byteLength': len(s.b)}]
        js = json.dumps(s.j, separators=(',', ':')).encode(); js += b' '*(-len(js) % 4); s.b += b'\0'*(-len(s.b) % 4)
        open(path, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28+len(js)+len(s.b))+struct.pack('<II', len(js), 0x4E4F534A)+js+struct.pack('<II', len(s.b), 0x4E4942)+bytes(s.b))
