"""Armas e itens a partir dos GLB da web: geometria sem textura, texturas WebP viradas em PNG, máscara do shader e versão leve com LOD.
Uso: python tools/unity/art/weapons.py"""
import json
from io import BytesIO
import numpy as np
from PIL import Image
import ph
from gltfio import Gltf, Writer, Part, local, weld, merge
from props import Simplifier, tangents, srgb

WEB = ph.ROOT/'public/assets/models'
ART = ph.ROOT/'deadlock/Assets/Deadlock/Art'
TEX, MAN = ART/'Textures/Weapons', ART/'Manifest'
GUNS = 'pistol smg carbine shotgun marksman revolver bullpup drum dmr lmg autopistol pdw battle scout lever rotary minigun pump antimat precision knife karambit'.split()


def textures(g, name, side):
    """basecolor, normal e orm (oclusão, aspereza, metal) viram cor, normal e máscara (R metal, G oclusão, B altura, A lisura)."""
    by = {i['name']: k for k, i in enumerate(g.j.get('images', []))}; out = {}
    for key, tag in (('basecolor', 'c'), ('color', 'c'), ('normal', 'n'), ('orm', 'm')):
        if key not in by: continue
        p = TEX/f'{name}_{tag}.png'; out[tag] = p.name
        if p.exists(): continue
        im = Image.open(BytesIO(g.image(by[key]))).convert('RGB')
        if max(im.size) > side: im = im.resize((side, side), Image.LANCZOS)
        if tag == 'm':
            a = np.asarray(im.resize((im.width//2, im.height//2), Image.BOX)); o = np.zeros((*a.shape[:2], 4), np.uint8)
            o[..., 0] = a[..., 2]; o[..., 1] = a[..., 0]; o[..., 2] = 128; o[..., 3] = 255-a[..., 1]; im = Image.fromarray(o)
        im.save(p)
    return out


def materials(g, name, maps):
    out = []
    for m in g.j['materials']:
        P = m.get('pbrMetallicRoughness', {}); f = P.get('baseColorFactor', [1, 1, 1, 1]); textured = 'baseColorTexture' in P
        e = {'name': m['name'], 'kind': 'glass' if m.get('alphaMode') == 'BLEND' else 'opaque', 'color': [round(srgb(x), 4) for x in f[:3]]+[round(f[3], 4)], 'metal': P.get('metallicFactor', 1), 'rough': P.get('roughnessFactor', 1)}
        if textured: e.update({k: v for k, v in maps.items()})
        if any(m.get('emissiveFactor', [0, 0, 0])):
            e['emit'] = [round(srgb(x), 4) for x in m['emissiveFactor']]; e['glow'] = m.get('extensions', {}).get('KHR_materials_emissive_strength', {}).get('emissiveStrength', 1)
        out.append(e)
    return out


def prims(g, mesh):
    for p in g.j['meshes'][mesh]['primitives']:
        A = p['attributes']; pos = g.acc(A['POSITION']).astype(np.float32); nor = g.acc(A['NORMAL']).astype(np.float32); uv = g.acc(A['TEXCOORD_0'])[:, :2].astype(np.float32) if 'TEXCOORD_0' in A else np.zeros((len(pos), 2), np.float32)
        idx = g.acc(p['indices']).reshape(-1, 3).astype(np.uint32); col = g.acc(A['COLOR_0']).astype(np.float32) if 'COLOR_0' in A else None
        yield Part(pos, nor, uv, idx, g.j['materials'][p['material']]['name'], col)


def with_tan(sim, p, targets):
    """[(Part, tangentes)] por alvo de triângulos."""
    out = []
    for idx, tan, _ in sim.run(p.pos, p.nor, p.uv, p.idx, targets):
        a, b, c, d, ii = tangents(p, idx, tan.reshape(-1, 4)); out.append((Part(a, b, c, ii, p.mat), d))
    return out


def copy(g, w, sim):
    """A mesma árvore de nós, com as malhas inteiras."""
    ids = [w.node(n.get('name', f'n{i}'), None, False, **{k: n[k] for k in ('translation', 'rotation', 'scale', 'matrix') if k in n}) for i, n in enumerate(g.j['nodes'])]; tri = 0
    for i, n in enumerate(g.j['nodes']):
        q = w.j['nodes'][ids[i]]
        if 'children' in n: q['children'] = [ids[c] for c in n['children']]
        if 'mesh' in n:
            got = []
            for p in prims(g, n['mesh']):
                tri += len(p.idx); (t,) = with_tan(sim, p, [len(p.idx)]); got.append(t)
            q['mesh'] = w.mesh_t(n.get('name', f'n{i}'), got)
    kids = {c for n in g.j['nodes'] for c in n.get('children', [])}; w.j['scenes'][0]['nodes'] = [ids[i] for i in range(len(ids)) if i not in kids]
    return tri


def placed(g):
    """(nome do nó de 1º nível sob a raiz, peça) já no espaço do modelo."""
    N = g.j['nodes']; W = g.world(); parent = {c: i for i, n in enumerate(N) for c in n.get('children', [])}; out = []
    for i, n in enumerate(N):
        if 'mesh' not in n: continue
        chain, k = [n.get('name', '')], i
        while k in parent: k = parent[k]; chain.append(N[k].get('name', ''))
        M = W[i]; R = np.linalg.inv(M[:3, :3]).T
        for p in prims(g, n['mesh']):
            p.pos = (p.pos @ M[:3, :3].T + M[:3, 3]).astype(np.float32); p.nor = p.nor @ R.T; p.nor = (p.nor/np.maximum(np.linalg.norm(p.nor, axis=1, keepdims=True), 1e-9)).astype(np.float32)
            if np.linalg.det(M[:3, :3]) < 0: p.idx = p.idx[:, ::-1]
            out.append((chain, p))
    return out


def point(g, name):
    for i, n in enumerate(g.j['nodes']):
        if n.get('name') == name: return [float(x) for x in g.world()[i][:3, 3]]


def light(g, w, sim, budget):
    """Versão leve: corpo e carregador (que some na recarga), dois níveis cada."""
    groups = {'body': [], 'mag': []}
    for chain, p in placed(g): groups['mag' if 'mag' in chain else 'body'].append(p)
    total = sum(len(p.idx) for L in groups.values() for p in L); tri = [0, 0]
    for key, L in groups.items():
        if not L: continue
        levels = [[], []]
        for p in merge(L):
            p = weld(p); share = len(p.idx)/total; t = [max(12, min(len(p.idx), int(b*share))) for b in budget]
            for i, x in enumerate(with_tan(sim, p, t)): levels[i].append(x); tri[i] += len(x[0].idx)
        far = w.node(f'{key}_lod1', w.mesh_t(f'{key}_lod1', levels[1]), key == 'body')
        w.node(key, w.mesh_t(key, levels[0]), True, **({'children': [far]} if key == 'mag' else {}))
    at = point(g, 'muzzle')
    if at: w.node('muzzle', None, True, translation=at)
    return tri


def bounds(g):
    a = np.concatenate([p.pos[np.unique(p.idx)] for _, p in placed(g)]); return [round(float(x), 3) for x in a.max(0)-a.min(0)]


def build(sim):
    TEX.mkdir(parents=True, exist_ok=True); items = []
    jobs = [('Weapons', i, f'weapons/{i}.glb', 2048) for i in GUNS] + [('Items', 'arms', 'weapons/arms.glb', 2048)] + [('Items', f'grenades/{i}', f'grenades/{i}.glb', 1024) for i in ('frag', 'smoke', 'flash')] + [('Items', 'gear/shield', 'gear/shield.glb', 1024)]
    for folder, rid, src, side in jobs:
        g = Gltf(WEB/src); name = rid.split('/')[-1]; maps = textures(g, name, side); mats = materials(g, name, maps); w = Writer(); tri0 = copy(g, w, sim)
        model = f'Models/{folder}/{name}.glb'; e = {'id': rid, 'folder': folder, 'model': model, 'size': bounds(g), 'tris': [tri0], 'side': side, 'materials': mats}
        if folder == 'Items' and name != 'arms':
            # Segundo nível: a peça inteira numa malha só.
            ps = [weld(p) for p in merge([p for _, p in placed(g)])]; got = []
            for p in ps: got.append(with_tan(sim, p, [max(12, len(p.idx)//5)])[0])
            w.node('lod1', w.mesh_t('lod1', got)); e['tris'].append(sum(len(x[0].idx) for x in got))
        w.save(ART/model); items.append(e)
        if folder == 'Weapons':
            w2 = Writer(); t = light(g, w2, sim, (2800, 700)); m2 = f'Models/WeaponsWorld/{name}.glb'; w2.save(ART/m2)
            items.append({**e, 'folder': 'WeaponsWorld', 'model': m2, 'tris': t})
        print(folder, rid, e['size'], e['tris'], items[-1]['tris'], [m['name'] for m in mats], flush=True)
    (MAN/'weapons.json').write_text(json.dumps({'items': items}, indent=0), 'utf8')


if __name__ == '__main__': build(Simplifier())
