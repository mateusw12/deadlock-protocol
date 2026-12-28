"""Armas e itens a partir dos GLB de tools/models: geometria sem textura, texturas WebP viradas em PNG, máscara do shader e versão leve com LOD.
Uso: python tools/unity/art/weapons.py [armas: refaz só os modelos delas, sem mexer em textura e manifesto]
     python tools/unity/art/weapons.py add <armas>   (arma nova: modelo, textura e a linha dela no manifesto)
     python tools/unity/art/weapons.py skin <armas>  (só as texturas de armas de FINISH, com o acabamento de metal.py)"""
import json, sys
from io import BytesIO
import numpy as np
from PIL import Image
import ph
from gltfio import Gltf, Writer, Part, local, weld, merge
from props import Simplifier, tangents, srgb

WEB = ph.ROOT/'tools/models'
ART = ph.ROOT/'deadlock/Assets/Deadlock/Art'
TEX, MAN = ART/'Textures/Weapons', ART/'Manifest'
# Triângulos da versão leve, de perto e de longe.
BUDGET = (2800, 700)
GUNS = 'pistol smg carbine shotgun marksman revolver bullpup drum dmr lmg autopistol pdw battle scout lever rotary minigun pump antimat precision knife karambit magnum grease sawnoff support silent machete'.split()

# Armas com riscos, digitais e quina gasta de foto por cima do que veio gravado.
FINISH = ('magnum', 'grease', 'sawnoff', 'support', 'silent', 'machete')

# Mira que já vem na arma: vira o nó `optic`, para sumir quando entra outra no lugar. Altura do topo do trilho.
OPTIC = {'smg': .111, 'pdw': .107, 'carbine': .118, 'bullpup': .121, 'drum': .117, 'battle': .117, 'silent': .111, 'grease': .106, 'support': .117}


def optic(g, p, rail):
    """Separa as peças soltas que formam a mira, acima do trilho e perto do nó `sight`. Devolve (resto, mira)."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    s = point(g, 'sight'); q, inv = np.unique(np.round(p.pos, 5), axis=0, return_inverse=True); f = inv.ravel()[p.idx.astype(int)]; k = len(q)
    n, lab = connected_components(coo_matrix((np.ones(len(f)*2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), shape=(k, k)), directed=False)
    on = np.zeros(n, bool)
    for i in range(n):
        v = q[lab == i]; a, b = v.min(0), v.max(0); on[i] = a[1] >= rail-.002 and b[1] > s[1]-.03 and a[2] > s[2]-.12 and b[2] < s[2]+.12
    m = on[lab[f[:, 0]]]; return [Part(p.pos, p.nor, p.uv, p.idx[t], p.mat, p.col) for t in (~m, m)]

# Onde os acessórios encaixam, só pelo Z (cano para -Z): mira, embaixo e lado. A altura e a largura saem do próprio modelo.
MOUNT = {
    'pistol': (.035, None, -.085), 'autopistol': (.035, None, -.115), 'revolver': (-.055, None, None), 'lever': (-.03, None, None),
    'smg': (-.03, -.245, -.225), 'pdw': (-.1, -.2, -.185), 'carbine': (-.045, -.275, -.27), 'bullpup': (-.03, -.2, -.19), 'battle': (-.03, -.31, -.33),
    'scout': (None, -.33, -.3), 'dmr': (None, -.33, -.34), 'marksman': (None, -.37, None), 'precision': (None, -.37, None), 'antimat': (None, -.38, None),
    'shotgun': (-.04, -.35, -.3), 'pump': (-.05, -.43, -.36), 'drum': (-.035, -.34, -.34), 'lmg': (-.1, -.4, -.34),
    'magnum': (.02, None, -.1), 'grease': (-.02, None, None), 'support': (-.03, -.27, -.28), 'silent': (-.02, -.2, -.2),
}

STOCK = 'lever smg pdw carbine bullpup battle scout dmr marksman precision shotgun pump drum lmg support silent'.split()


def mark(w, name, at, scale, root): return w.node(name, None, root, translation=at, **({'scale': scale} if scale else {}))


def hits(tris, axis, u, v):
    """Coordenadas em que a reta paralela ao eixo, passando por (u, v) nos outros dois, corta os triângulos."""
    o = [k for k in range(3) if k != axis]; a, b, c = (tris[:, i] for i in range(3))
    d = (b[:, o[1]]-c[:, o[1]])*(a[:, o[0]]-c[:, o[0]])+(c[:, o[0]]-b[:, o[0]])*(a[:, o[1]]-c[:, o[1]]); ok = np.abs(d) > 1e-12; e = np.where(ok, d, 1)
    s = ((b[:, o[1]]-c[:, o[1]])*(u-c[:, o[0]])+(c[:, o[0]]-b[:, o[0]])*(v-c[:, o[1]]))/e; t = ((c[:, o[1]]-a[:, o[1]])*(u-c[:, o[0]])+(a[:, o[0]]-c[:, o[0]])*(v-c[:, o[1]]))/e
    m = ok & (s >= 0) & (t >= 0) & (s+t <= 1); return (s*a[:, axis]+t*b[:, axis]+(1-s-t)*c[:, axis])[m]


def mounts(g, name):
    """Nós vazios mount_sight, mount_under, mount_side, mount_mag e mount_stock, no espaço da arma: [(nome, lugar, escala ou None)]."""
    if name not in MOUNT: return []
    sight, under, side = MOUNT[name]; body, mag = [], []
    for chain, p in placed(g):
        if chain[0] in ('body', 'bolt', 'pump'):
            if chain[0] == 'body' and name in OPTIC: p = optic(g, p, OPTIC[name])[0]
            body.append(p.pos[p.idx.astype(int)])
        elif 'mag' in chain: mag.append(p.pos[p.idx.astype(int)])
    T = np.concatenate(body).astype(float); out = []
    # Mediana ao longo da peça: um parafuso ou uma ranhura não levanta o encaixe.
    if sight is not None: out.append(('mount_sight', [0, float(np.median([max(hits(T, 1, .0011, sight+k*.004)) for k in range(-4, 5)])), sight], None))
    if under is not None: out.append(('mount_under', [0, float(np.median([min(hits(T, 1, .0011, under+k*.004)) for k in range(-4, 5)])), under], None))
    if side is not None:
        # Na altura em que a peça é mais larga.
        lo, hi = (f([f(hits(T, 1, .0011, side+k*.004)) for k in range(-2, 3)]) for f in (min, max)); at = {}
        for y in np.linspace(lo+.008, hi-.008, 9):
            x = [min(h) for k in range(-3, 4) if len(h := hits(T, 0, float(y)+.0007, side+k*.004))]
            if len(x) > 4: at[float(y)] = float(np.median(x))
        wide = min(at.values()); y = float(np.median([k for k, x in at.items() if x < wide+.002])); out.append(('mount_side', [wide, y, side], None))
    if mag: v = np.concatenate(mag).reshape(-1, 3); y = v[:, 1].min(); low = v[v[:, 1] < y+.012]; out.append(('mount_mag', [0, float(y), float((low[:, 2].min()+low[:, 2].max())/2)], None))
    if name in STOCK:
        # Soleira: a peça é feita para 36 x 100 mm e estica até a da arma.
        v = np.concatenate([p.pos[np.unique(p.idx)] for _, p in placed(g)]); z = float(v[:, 2].max()); b = v[v[:, 2] > z-.02]; a, c = b.min(0), b.max(0)
        out.append(('mount_stock', [0, float(a[1]+c[1])/2, z], [float(c[0]-a[0])/.036, float(c[1]-a[1])/.1, 1]))
    return out


def skin(g, name):
    import metal
    by = {i['name']: k for k, i in enumerate(g.j['images'])}; im = [Image.open(BytesIO(g.image(by[k]))).convert('RGB') for k in ('basecolor' if 'basecolor' in by else 'color', 'normal', 'orm')]
    for tag, x in zip('cnm', metal.finish([p for _, p in placed(g) if p.mat == 'gun'], *im)): x.save(TEX/f'{name}_{tag}.png')


def textures(g, name, side):
    """basecolor, normal e orm (oclusão, aspereza, metal) viram cor, normal e máscara (R metal, G oclusão, B altura, A lisura)."""
    by = {i['name']: k for k, i in enumerate(g.j.get('images', []))}; out = {}
    if name in FINISH and not (TEX/f'{name}_c.png').exists(): skin(g, name)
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


def copy(g, w, sim, rail=None, marks=()):
    """A mesma árvore de nós, com as malhas inteiras; com `rail`, a mira do corpo sai num nó próprio."""
    ids = [w.node(n.get('name', f'n{i}'), None, False, **{k: n[k] for k in ('translation', 'rotation', 'scale', 'matrix') if k in n}) for i, n in enumerate(g.j['nodes'])]; tri, loose = 0, None
    for i, n in enumerate(g.j['nodes']):
        q = w.j['nodes'][ids[i]]
        if 'children' in n: q['children'] = [ids[c] for c in n['children']]
        if 'mesh' in n:
            got, aim = [], []
            for p in prims(g, n['mesh']):
                tri += len(p.idx); rest, own = optic(g, p, rail) if rail and n.get('name') == 'body' else (p, None)
                for x, to in ((rest, got), (own, aim)):
                    if x is not None and len(x.idx): (t,) = with_tan(sim, x, [len(x.idx)]); to.append(t)
            q['mesh'] = w.mesh_t(n.get('name', f'n{i}'), got)
            if aim:
                loose = (ids[i], w.node('optic', w.mesh_t('optic', aim), False))
    if loose: next(q for q in w.j['nodes'] if loose[0] in q.get('children', []))['children'].append(loose[1])
    for name, at, scale in marks: next(q for q in w.j['nodes'] if 'children' in q and any(w.j['nodes'][k]['name'] == 'body' for k in q['children']))['children'].append(mark(w, name, at, scale, False))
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


def light(g, w, sim, budget, rail=None, marks=()):
    """Versão leve: corpo, carregador (que some na recarga) e, com `rail`, a mira de fábrica (que some quando entra outra), dois níveis cada."""
    groups = {'body': [], 'mag': [], 'optic': []}
    for chain, p in placed(g):
        if rail and chain[0] == 'body': rest, own = optic(g, p, rail); groups['body'].append(rest); groups['optic'].append(own)
        else: groups['mag' if 'mag' in chain else 'optic' if rail and 'lens' in chain else 'body'].append(p)
    groups = {k: [p for p in L if len(p.idx)] for k, L in groups.items()}
    total = sum(len(p.idx) for L in groups.values() for p in L); tri = [0, 0]
    for key, L in groups.items():
        if not L: continue
        levels = [[], []]
        for p in merge(L):
            p = weld(p); share = len(p.idx)/total; t = [max(12, min(len(p.idx), int(b*share))) for b in budget]
            for i, x in enumerate(with_tan(sim, p, t)): levels[i].append(x); tri[i] += len(x[0].idx)
        far = w.node(f'{key}_lod1', w.mesh_t(f'{key}_lod1', levels[1]), key == 'body')
        w.node(key, w.mesh_t(key, levels[0]), True, **({'children': [far]} if key != 'body' else {}))
    at = point(g, 'muzzle')
    if at: w.node('muzzle', None, True, translation=at)
    for m in marks: mark(w, *m, True)
    return tri


def bounds(g):
    a = np.concatenate([p.pos[np.unique(p.idx)] for _, p in placed(g)]); return [round(float(x), 3) for x in a.max(0)-a.min(0)]


def only(sim, names):
    for name in names:
        g = Gltf(WEB/f'weapons/{name}.glb'); w = Writer(); at = mounts(g, name); tri = copy(g, w, sim, OPTIC.get(name), at); w.save(ART/f'Models/Weapons/{name}.glb')
        w = Writer(); low = light(g, w, sim, BUDGET, OPTIC.get(name), at); w.save(ART/f'Models/WeaponsWorld/{name}.glb'); print(name, tri, low, {k: [round(x, 3) for x in v] for k, v, _ in at})


def build(sim, new=()):
    TEX.mkdir(parents=True, exist_ok=True); items = []
    jobs = [('Weapons', i, f'weapons/{i}.glb', 2048) for i in GUNS] + [('Items', 'arms', 'weapons/arms.glb', 2048)] + [('Items', f'grenades/{i}', f'grenades/{i}.glb', 1024) for i in ('frag', 'smoke', 'flash')] + [('Items', 'gear/shield', 'gear/shield.glb', 1024)]
    if new: jobs = [j for j in jobs if j[0] == 'Weapons' and j[1] in new]; items = [e for e in json.loads((MAN/'weapons.json').read_text('utf8'))['items'] if e['id'] not in new]
    for folder, rid, src, side in jobs:
        g = Gltf(WEB/src); name = rid.split('/')[-1]; maps = textures(g, name, side); mats = materials(g, name, maps); w = Writer(); tri0 = copy(g, w, sim, OPTIC.get(name), mounts(g, name)) if folder == 'Weapons' else copy(g, w, sim)
        model = f'Models/{folder}/{name}.glb'; e = {'id': rid, 'folder': folder, 'model': model, 'size': bounds(g), 'tris': [tri0], 'side': side, 'materials': mats}
        if folder == 'Items' and name != 'arms':
            # Segundo nível: a peça inteira numa malha só.
            ps = [weld(p) for p in merge([p for _, p in placed(g)])]; got = []
            for p in ps: got.append(with_tan(sim, p, [max(12, len(p.idx)//5)])[0])
            w.node('lod1', w.mesh_t('lod1', got)); e['tris'].append(sum(len(x[0].idx) for x in got))
        w.save(ART/model); items.append(e)
        if folder == 'Weapons':
            w2 = Writer(); t = light(g, w2, sim, BUDGET, OPTIC.get(name), mounts(g, name)); m2 = f'Models/WeaponsWorld/{name}.glb'; w2.save(ART/m2)
            items.append({**e, 'folder': 'WeaponsWorld', 'model': m2, 'tris': t})
        print(folder, rid, e['size'], e['tris'], items[-1]['tris'], [m['name'] for m in mats], flush=True)
    (MAN/'weapons.json').write_text(json.dumps({'items': items}, indent=0), 'utf8')


if __name__ == '__main__': build(Simplifier(), sys.argv[2:]) if sys.argv[1:2] == ['add'] else [skin(Gltf(WEB/f'weapons/{n}.glb'), n) for n in sys.argv[2:]] if sys.argv[1:2] == ['skin'] else only(Simplifier(), sys.argv[1:]) if sys.argv[1:] else build(Simplifier())
