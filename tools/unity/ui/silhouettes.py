"""Silhuetas de armas, granadas e proteção para a interface, em branco com alfa, tiradas dos modelos do próprio jogo.
Uso: python tools/unity/ui/silhouettes.py   (precisa de numpy e Pillow)"""
import json, struct, glob, os
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(__file__), '..', '..', '..')
OUT = os.path.join(ROOT, 'deadlock/Assets/Deadlock/UI/Resources/DeadlockUi')
SS = 4
# pasta de saída: tipo de modelo e tamanho. Pequenas vão para o atlas; grandes são a reserva da loja sem modelo 3D.
JOBS = [('Weapons', 'weapons', 192, 72), ('Weapons', 'grenades', 72, 72), ('WeaponsLarge', 'weapons', 1024, 384), ('WeaponsLarge', 'grenades', 384, 384)]
KIND = {5120: 'i1', 5121: 'u1', 5122: 'i2', 5123: 'u2', 5125: 'u4', 5126: 'f4'}
N = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}

def load(path):
    d = open(path, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]
    return json.loads(d[20:20 + n]), d[28 + n:]

def acc(j, b, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0); t = np.dtype('<' + KIND[a['componentType']]); k = N[a['type']]
    s = v.get('byteStride') or t.itemsize * k
    if s == t.itemsize * k: return np.frombuffer(b, t, a['count'] * k, o).reshape(-1, k)
    return np.stack([np.frombuffer(b, t, k, o + s * q) for q in range(a['count'])])

def mat(n):
    if 'matrix' in n: return np.array(n['matrix']).reshape(4, 4).T
    x, y, z, w = n.get('rotation', (0, 0, 0, 1)); m = np.eye(4)
    m[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]) * np.array(n.get('scale', (1, 1, 1)))
    m[:3, 3] = n.get('translation', (0, 0, 0)); return m

def triangles(j, b):
    out = []
    def walk(i, m):
        n = j['nodes'][i]; m = m @ mat(n); name = n.get('name', '').lower()
        if 'lod1' in name or 'lod2' in name: return
        if 'mesh' in n:
            me = j['meshes'][n['mesh']]
            if 'lod1' not in me.get('name', '').lower():
                w = np.eye(4) if 'skin' in n else m
                for p in me['primitives']:
                    v = acc(j, b, p['attributes']['POSITION']).astype(float) @ w[:3, :3].T + w[:3, 3]
                    out.append(v[acc(j, b, p['indices']).reshape(-1, 3)])
        for c in n.get('children', ()): walk(c, m)
    for i in j['scenes'][j.get('scene', 0)]['nodes']: walk(i, np.eye(4))
    return np.concatenate(out)


for folder, kind, W, H in JOBS:
    os.makedirs(os.path.join(OUT, folder), exist_ok=True)
    for f in sorted(glob.glob(os.path.join(ROOT, f'public/assets/models/{kind}/*.glb'))):
        id = os.path.basename(f)[:-4]
        if id == 'arms': continue
        t = triangles(*load(f))
        # Armas de perfil, com o cano para a direita; o resto de frente.
        p = np.stack([-t[..., 2], t[..., 1]], -1) if kind == 'weapons' else t[..., :2].copy()
        lo, hi = p.reshape(-1, 2).min(0), p.reshape(-1, 2).max(0)
        k = min((W - 4) / (hi[0] - lo[0]), (H - 4) / (hi[1] - lo[1])) * SS
        q = (p - (lo + hi) / 2) * k; q[..., 1] *= -1; q += np.array([W, H]) * SS / 2
        im = Image.new('L', (W * SS, H * SS)); d = ImageDraw.Draw(im)
        for a in q: d.polygon([tuple(x) for x in a], fill=255, outline=255)
        im = im.resize((W, H), Image.LANCZOS)
        out = Image.new('RGBA', (W, H), (255, 255, 255, 0)); out.putalpha(im)
        out.save(os.path.join(OUT, folder, id + '.png'), optimize=True)
