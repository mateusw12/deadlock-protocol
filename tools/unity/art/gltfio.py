"""Leitura e escrita de glTF/GLB só com NumPy. Usado por todos os scripts desta pasta."""
import json, struct, base64, io
from pathlib import Path
import numpy as np

CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


class Gltf:
    def __init__(self, path):
        self.path = Path(path); b = self.path.read_bytes()
        if b[:4] == b'glTF':
            n = struct.unpack('<I', b[12:16])[0]; self.j = json.loads(b[20:20+n]); self.bufs = [b[28+n:]]
        else:
            self.j = json.loads(b); self.bufs = [base64.b64decode(x['uri'].split(',', 1)[1]) if x['uri'].startswith('data:') else (self.path.parent/x['uri']).read_bytes() for x in self.j['buffers']]

    def acc(self, i):
        a = self.j['accessors'][i]; v = self.j['bufferViews'][a['bufferView']]; t = np.dtype(CT[a['componentType']]); n = NC[a['type']]
        off = v.get('byteOffset', 0) + a.get('byteOffset', 0); stride = v.get('byteStride', 0) or t.itemsize*n; b = self.bufs[v.get('buffer', 0)]
        if stride == t.itemsize*n: r = np.frombuffer(b, t, a['count']*n, off).reshape(-1, n)
        else: r = np.lib.stride_tricks.as_strided(np.frombuffer(b, np.uint8, offset=off)[:(a['count']-1)*stride+t.itemsize*n], (a['count'], t.itemsize*n), (stride, 1)).copy().view(t).reshape(-1, n)
        if a.get('normalized'): r = np.maximum(r.astype(np.float32)/np.iinfo(t).max, -1)
        return np.array(r)

    def image(self, i):
        """Bytes da imagem i (embutida ou arquivo)."""
        im = self.j['images'][i]
        if 'bufferView' in im:
            v = self.j['bufferViews'][im['bufferView']]; o = v.get('byteOffset', 0); return self.bufs[v.get('buffer', 0)][o:o+v['byteLength']]
        return (self.path.parent/im['uri']).read_bytes()

    def tex_image(self, t):
        x = self.j['textures'][t['index']]; return x.get('source', x.get('extensions', {}).get('EXT_texture_webp', {}).get('source'))

    def world(self):
        """Matriz de mundo por nó."""
        N = self.j['nodes']; W = [None]*len(N)
        def go(i, P):
            W[i] = P @ local(N[i])
            for c in N[i].get('children', []): go(c, W[i])
        kids = {c for n in N for c in n.get('children', [])}
        for i in range(len(N)):
            if i not in kids: go(i, np.eye(4))
        return W


def local(n):
    if 'matrix' in n: return np.array(n['matrix'], float).reshape(4, 4).T
    x, y, z, w = n.get('rotation', (0, 0, 0, 1)); M = np.eye(4)
    M[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]) * np.array(n.get('scale', (1, 1, 1)))
    M[:3, 3] = n.get('translation', (0, 0, 0)); return M


class Part:
    """Primitiva em espaço de mundo: pos, nor, uv, idx (n,3), mat (nome) e cor opcional."""
    def __init__(s, pos, nor, uv, idx, mat, col=None): s.pos, s.nor, s.uv, s.idx, s.mat, s.col = pos, nor, uv, idx, mat, col


def parts(g, want=lambda name: True, mats=None):
    """Primitivas dos nós aceitos por want, já no espaço de mundo."""
    W, out = g.world(), []
    for i, n in enumerate(g.j['nodes']):
        if 'mesh' not in n or not want(n.get('name', '')): continue
        M = W[i]; N = np.linalg.inv(M[:3, :3]).T; flip = np.linalg.det(M[:3, :3]) < 0
        for p in g.j['meshes'][n['mesh']]['primitives']:
            A = p['attributes']; pos = g.acc(A['POSITION']) @ M[:3, :3].T + M[:3, 3]; nor = g.acc(A['NORMAL']) @ N.T; nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9)
            uv = g.acc(A['TEXCOORD_0'])[:, :2] if 'TEXCOORD_0' in A else np.zeros((len(pos), 2)); idx = g.acc(p['indices']).reshape(-1, 3).astype(np.uint32) if 'indices' in p else np.arange(len(pos), dtype=np.uint32).reshape(-1, 3)
            out.append(Part(pos.astype(np.float32), nor.astype(np.float32), uv.astype(np.float32), idx[:, ::-1] if flip else idx, g.j['materials'][p['material']]['name'] if 'material' in p else 'default'))
    return out


def merge(ps):
    """Junta por material, na ordem em que aparecem."""
    out = {}
    for p in ps: out.setdefault(p.mat, []).append(p)
    r = []
    for m, L in out.items():
        off = np.cumsum([0]+[len(p.pos) for p in L[:-1]]); r.append(Part(np.concatenate([p.pos for p in L]), np.concatenate([p.nor for p in L]), np.concatenate([p.uv for p in L]), np.concatenate([p.idx+o for p, o in zip(L, off)]).astype(np.uint32), m))
    return r


def compact(p, idx):
    """Só os vértices usados por idx."""
    u, inv = np.unique(idx.ravel(), return_inverse=True)
    return Part(p.pos[u], p.nor[u], p.uv[u], inv.reshape(-1, 3).astype(np.uint32), p.mat, None if p.col is None else p.col[u])


def weld(p):
    k = np.concatenate([np.round(p.pos, 5), np.round(p.nor, 3), np.round(p.uv, 5)], 1).astype(np.float32); u, first, inv = np.unique(k, axis=0, return_index=True, return_inverse=True)
    idx = inv.ravel()[p.idx].astype(np.uint32); ok = (idx[:, 0] != idx[:, 1]) & (idx[:, 1] != idx[:, 2]) & (idx[:, 0] != idx[:, 2])
    return Part(p.pos[first], p.nor[first], p.uv[first], idx[ok], p.mat)


class Writer:
    """GLB só com geometria, nós e nomes de material: as texturas ficam em arquivos à parte."""
    def __init__(s): s.j = {'asset': {'version': '2.0', 'generator': 'deadlock-art'}, 'scene': 0, 'scenes': [{'nodes': []}], 'nodes': [], 'meshes': [], 'materials': [], 'accessors': [], 'bufferViews': []}; s.b = bytearray(); s.m = {}

    def acc(s, a, target=None):
        a = np.ascontiguousarray(a); t = {np.float32: 5126, np.uint32: 5125, np.uint16: 5123, np.uint8: 5121}[a.dtype.type]
        while len(s.b) % 4: s.b.append(0)
        v = {'buffer': 0, 'byteOffset': len(s.b), 'byteLength': a.nbytes}
        if target: v['target'] = target
        s.b += a.tobytes(); s.j['bufferViews'].append(v); n = 1 if a.ndim == 1 else a.shape[1]
        d = {'bufferView': len(s.j['bufferViews'])-1, 'componentType': t, 'count': len(a), 'type': {1: 'SCALAR', 2: 'VEC2', 3: 'VEC3', 4: 'VEC4', 16: 'MAT4'}[n]}
        if n == 3 and a.dtype == np.float32: d['min'], d['max'] = a.min(0).tolist(), a.max(0).tolist()
        s.j['accessors'].append(d); return len(s.j['accessors'])-1

    def material(s, name):
        if name not in s.m: s.m[name] = len(s.j['materials']); s.j['materials'].append({'name': name})
        return s.m[name]

    def mesh(s, name, ps):
        P = []
        for p in ps:
            if not len(p.idx): continue
            i = p.idx.ravel(); A = {'POSITION': s.acc(p.pos.astype(np.float32), 34962), 'NORMAL': s.acc(p.nor.astype(np.float32), 34962), 'TEXCOORD_0': s.acc(p.uv.astype(np.float32), 34962)}
            if p.col is not None: A['COLOR_0'] = s.acc(p.col.astype(np.float32), 34962)
            P.append({'attributes': A, 'indices': s.acc(i.astype(np.uint16) if len(p.pos) < 65536 else i.astype(np.uint32), 34963), 'material': s.material(p.mat)})
        s.j['meshes'].append({'name': name, 'primitives': P}); return len(s.j['meshes'])-1

    def mesh_t(s, name, prims):
        """Malha com tangentes: [(Part, tangentes)]."""
        i = s.mesh(name, [p for p, _ in prims])
        for q, (_, t) in zip(s.j['meshes'][i]['primitives'], prims): q['attributes']['TANGENT'] = s.acc(t.astype(np.float32), 34962)
        return i

    def node(s, name, mesh=None, root=True, **k):
        n = {'name': name, **k}
        if mesh is not None: n['mesh'] = mesh
        s.j['nodes'].append(n); i = len(s.j['nodes'])-1
        if root: s.j['scenes'][0]['nodes'].append(i)
        return i

    def save(s, path):
        while len(s.b) % 4: s.b.append(0)
        s.j['buffers'] = [{'byteLength': len(s.b)}]; js = json.dumps(s.j, separators=(',', ':')).encode(); js += b' '*(-len(js) % 4)
        Path(path).parent.mkdir(parents=True, exist_ok=True)
        Path(path).write_bytes(struct.pack('<4sII', b'glTF', 2, 28+len(js)+len(s.b)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(s.b), b'BIN\0') + bytes(s.b))
