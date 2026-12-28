"""Objetos: junta as peças, normaliza a origem (centro da base), gera os LODs e grava GLB só de geometria + texturas soltas + manifesto.
Uso: python tools/unity/art/props.py [ids...]   (sem ids refaz o que falta)"""
import json, sys, re, math, subprocess, tempfile, concurrent.futures as cf
from io import BytesIO
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import ph
from gltfio import Gltf, Writer, Part, parts, merge, compact, weld
from catalog import WEB, BEDS, FROM_WEB, NEW

ART = ph.ROOT/'deadlock/Assets/Deadlock/Art'
MODELS, TEX, MAN = ART/'Models/Props', ART/'Textures/Props', ART/'Manifest/props'
Image.MAX_IMAGE_PIXELS = None


class Simplifier:
    def __init__(s):
        s.p = subprocess.Popen(['node', str(ph.ROOT/'tools/unity/art/meshopt.mjs'), str(ph.ROOT/'tools/_cache/node/node_modules/meshoptimizer/index.js')], stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True)
        s.tmp = Path(tempfile.mkdtemp())/'m.bin'

    def run(s, pos, nor, uv, idx, targets, **k):
        s.tmp.write_bytes(pos.astype(np.float32).tobytes()+nor.astype(np.float32).tobytes()+uv.astype(np.float32).tobytes()+idx.astype(np.uint32).tobytes())
        s.p.stdin.write(json.dumps({'file': str(s.tmp), 'nv': len(pos), 'targets': targets, **k})+'\n'); s.p.stdin.flush(); r = json.loads(s.p.stdout.readline()); out = []
        for i, q in enumerate(r):
            b = Path(f'{s.tmp}.{i}').read_bytes(); out.append((np.frombuffer(b, np.uint32, q['n']).reshape(-1, 3), np.frombuffer(b, np.float32, offset=q['n']*4).reshape(-1, 4), q['err']))
        return out


def thin(pos, idx, target, seed=1):
    """Folhagem: fica com parte das folhas (ilhas) e aumenta as que sobram, para a copa não ralear."""
    _, w = np.unique(np.round(pos, 5), axis=0, return_inverse=True); w = w.ravel(); f = w[idx]; n = w.max()+1
    _, lab = connected_components(coo_matrix((np.ones(len(f)*2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (n, n)), False)
    fl = lab[f[:, 0]]; ids, cnt = np.unique(fl, return_counts=True); r = np.random.default_rng(seed); o = r.permutation(len(ids)); c = np.cumsum(cnt[o]); keep = ids[o[:max(1, np.searchsorted(c, target))]]
    k = np.isin(fl, keep); s = min(1.9, math.sqrt(len(ids)/len(keep))); p = pos.copy(); vl = lab[w]; m = np.zeros((lab.max()+1, 3)); q = np.bincount(vl, minlength=lab.max()+1)
    for a in range(3): m[:, a] = np.bincount(vl, pos[:, a], lab.max()+1)/np.maximum(q, 1)
    on = np.isin(vl, keep); p[on] = m[vl[on]]+(pos[on]-m[vl[on]])*s; return p, idx[k]


def tangents(p, idx, tan):
    """Tangente por canto vira tangente por vértice, separando onde difere."""
    v = idx.ravel(); k = np.concatenate([v[:, None].astype(np.float64), np.round(tan, 2)], 1); _, first, inv = np.unique(k, axis=0, return_index=True, return_inverse=True); o = v[first]
    return p.pos[o], p.nor[o], p.uv[o], tan[first], inv.reshape(-1, 3).astype(np.uint32)


# Atlas com fundo preto e sem canal alfa na fonte: o recorte sai do próprio preto.
KEYED = {'flower_gazania'}


def safe(s): return re.sub(r'[^A-Za-z0-9_]', '_', s)


def image_out(g, i, kind, slug, cap=None):
    """Grava a imagem i em Textures/Props e devolve o nome do arquivo."""
    im = g.j['images'][i]; base = safe(Path(im.get('uri', im.get('name', f'{slug}_{i}'))).stem); base = re.sub(r'_(1k|2k)$', '', base); base = re.sub(r'_(diff|nor_gl|arm|color|orm)$', '', base)
    if slug.lower() not in base.lower(): base = f'{slug}_{base}'
    raw = g.image(i); pic = Image.open(BytesIO(raw))
    if kind == 'a':  # cor com transparência
        p = TEX/f'{base}_a_c.png'
        if not p.exists():
            q = pic.convert('RGBA'); a = np.asarray(q).copy()
            if slug in KEYED: a[..., 3] = np.where(a[..., :3].max(-1) > 28, 255, 0)
            if a[..., 3].min() < 250: a[..., :3] = bleed(a)
            Image.fromarray(a).save(p)
    else:
        p = TEX/f'{base}_{kind}.jpg'
        if not p.exists():
            if pic.format == 'JPEG': p.write_bytes(raw)
            else: pic.convert('RGB').save(p, quality=94, subsampling=0)
    return p.name


def bleed(a):
    """Espalha a cor das bordas para dentro do transparente, para o mipmap não puxar preto."""
    c = a[..., :3].astype(np.float32); w = (a[..., 3] > 100).astype(np.float32); acc, tw = c*w[..., None], w.copy(); base = (acc.sum((0, 1))/max(w.sum(), 1))
    im = np.where(w[..., None] > 0, c, 0); filled = w.copy()
    for s in (2, 6, 18, 54):
        from scipy.ndimage import uniform_filter
        f = uniform_filter(filled, s*2+1); m = np.stack([uniform_filter(im[..., k]*filled, s*2+1) for k in range(3)], -1); ok = (filled == 0) & (f > 1e-3); im[ok] = (m[ok]/f[ok][:, None]); filled[ok] = 1
    im[filled == 0] = base; return np.clip(im, 0, 255).astype(np.uint8)


def mask_out(g, m, slug, metal=None):
    """arm do glTF (oclusão, rugosidade, metal) vira máscara do URP: R metal, G oclusão, A suavidade, com metade do lado da cor."""
    P = m.get('pbrMetallicRoughness', {}); i = g.tex_image(P['metallicRoughnessTexture']); im = g.j['images'][i]; base = re.sub(r'_(1k|2k)$', '', safe(Path(im.get('uri', im.get('name', str(i)))).stem)); base = re.sub(r'_(arm|orm|rough|metal)$', '', base)
    if slug.lower() not in base.lower(): base = f'{slug}_{base}'
    mf, rf = P.get('metallicFactor', 1), P.get('roughnessFactor', 1); tag = '' if (mf, rf) == (1, 1) else f'_{round(mf*100)}_{round(rf*100)}'; p = TEX/f'{base}{tag}_m.png'
    if not p.exists():
        a = Image.open(BytesIO(g.image(i))).convert('RGB'); has_ao = 'arm' in im.get('uri', im.get('name', '')) or 'orm' in im.get('name', '') or ('occlusionTexture' in m and g.tex_image(m['occlusionTexture']) == i)
        side = 512 if a.size[0] <= 1024 else a.size[0]//2; a = np.asarray(a.resize((side, side*a.size[1]//a.size[0]), Image.BOX)).astype(float); o = np.zeros((*a.shape[:2], 4), np.uint8)
        o[..., 0] = np.clip(a[..., 2]*mf, 0, 255); o[..., 1] = a[..., 0] if has_ao else 255; o[..., 3] = 255-np.clip(a[..., 1]*rf, 0, 255); Image.fromarray(o).save(p)
    return p.name


GLASS = re.compile(r'glass|window(?!s$)|lens', re.I)


def material(g, m, slug, spec):
    """Entrada de material do manifesto."""
    P = m.get('pbrMetallicRoughness', {}); f = P.get('baseColorFactor', [1, 1, 1, 1]); mode = m.get('alphaMode', 'OPAQUE'); ext = m.get('extensions', {})
    kind = 'opaque' if mode == 'OPAQUE' or spec.get('opaque') else 'glass' if mode == 'BLEND' and GLASS.search(m['name']) and 'paper' not in m['name'] else 'clip'
    if 'KHR_materials_transmission' in ext and kind == 'opaque' and 'wine' not in m['name']: kind = 'glass'
    if spec.get('dark_glass') and kind == 'glass': kind = 'darkglass'
    if slug in KEYED: kind = 'clip'
    e = {'name': safe(f'{slug}__{m["name"]}' if slug.lower() not in m['name'].lower() else m['name']).lower(), 'kind': kind, 'color': [round(srgb(x), 4) for x in f[:3]]+[round(f[3], 4)], 'metal': P.get('metallicFactor', 1), 'rough': P.get('roughnessFactor', 1), 'cutoff': m.get('alphaCutoff', .4) if kind == 'clip' else 0, 'twoSided': (bool(m.get('doubleSided')) or slug in KEYED) and kind == 'clip', 'leaf': bool(spec.get('leaf')) and kind == 'clip', 'bump': m.get('normalTexture', {}).get('scale', 1)}
    if 'baseColorTexture' in P and kind != 'darkglass': e['c'] = image_out(g, g.tex_image(P['baseColorTexture']), 'a' if kind in ('clip', 'glass') else 'c', slug)
    if 'normalTexture' in m and kind not in ('glass', 'darkglass'): e['n'] = image_out(g, g.tex_image(m['normalTexture']), 'n', slug)
    if 'metallicRoughnessTexture' in P and kind not in ('glass', 'darkglass'): e['m'] = mask_out(g, m, slug)
    if 'emissiveTexture' in m: e['e'] = image_out(g, g.tex_image(m['emissiveTexture']), 'e', slug); e['glow'] = min(6, ext.get('KHR_materials_emissive_strength', {}).get('emissiveStrength', 1)*3)
    return e


def srgb(x): return x*12.92 if x <= .0031308 else 1.055*x**(1/2.4)-.055


def bed(slug, layout):
    g = Gltf(ph.model(slug)); names = {n['name']: i for i, n in enumerate(g.j['nodes']) if 'mesh' in n}; got = []
    for key, x, y, ry, k in layout:
        nm = next(n for n in names if key in n.replace(slug, '')); a = math.radians(ry); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]); s = np.array(g.j['nodes'][names[nm]].get('scale', (1, 1, 1)))
        saved, g.world = g.world, lambda: [np.eye(4)]*len(g.j['nodes'])
        for p in parts(g, lambda n: n == nm): p.pos = ((p.pos*s*k) @ R.T + np.array([x, 0, -y])).astype(np.float32); p.nor = (p.nor @ R.T).astype(np.float32); got.append(p)
        g.world = saved
    return g, got


def build(pid, sim):
    flat = False
    if pid in BEDS: slug, layout, lod = BEDS[pid]; spec = {'leaf': True}; g, ps = bed(slug, layout); center = False
    elif pid in FROM_WEB:
        slug, lod, spec, center = pid, FROM_WEB[pid], {'leaf': pid.startswith('tree'), 'big': True}, False; g = Gltf(ph.ROOT/f'tools/models/props/{pid}.glb'); ps = parts(g, lambda n: n == 'lod0')
    else:
        spec = {**WEB, **NEW}[pid]; slug, lod, center = spec['src'], spec['lod'], True; g = Gltf(ph.model(slug, spec['res'])); W = g.world(); N = g.j['nodes']; pat = re.compile(spec['want'])
        fit = spec.get('fit', {})
        for i, n in enumerate(N):
            if n.get('name') in fit: n.pop('matrix', None); n['translation'] = [fit[n['name']], *n.get('translation', [0, 0, 0])[1:]]
        ps = parts(g, lambda n: bool(pat.search(n)))
    assert ps, f'{pid}: nenhuma peça'
    if 'pose' in spec:
        x, z = np.radians(spec['pose']); R = np.array([[1, 0, 0], [0, np.cos(x), -np.sin(x)], [0, np.sin(x), np.cos(x)]])@np.array([[np.cos(z), -np.sin(z), 0], [np.sin(z), np.cos(z), 0], [0, 0, 1]])
        for p in ps: p.pos = (p.pos@R.T).astype(np.float32); p.nor = (p.nor@R.T).astype(np.float32)
    k = spec.get('scale', 1); allp = np.concatenate([p.pos[np.unique(p.idx)] for p in ps])*k; lo, hi = allp.min(0), allp.max(0); lo[1] += spec.get('sink', 0); org = np.array([(lo[0]+hi[0])/2, lo[1], (lo[2]+hi[2])/2]) if center else np.array([0, lo[1], 0])
    mats = {m['name']: material(g, m, slug, spec) for m in g.j['materials'] if any(p.mat == m['name'] for p in ps)}
    for m in g.j['materials']:  # UV transformada (cartões de copa)
        t = m.get('pbrMetallicRoughness', {}).get('baseColorTexture', {}).get('extensions', {}).get('KHR_texture_transform')
        if t:
            for p in ps:
                if p.mat == m['name']: p.uv = p.uv*np.array(t.get('scale', (1, 1)), np.float32)+np.array(t.get('offset', (0, 0)), np.float32)
    for p in ps: p.pos = ((p.pos*k)-org).astype(np.float32); p.mat = mats[p.mat]['name']
    ps = [weld(p) for p in merge(ps)]; off = np.cumsum([0]+[len(p.pos) for p in ps]); A = Part(np.concatenate([p.pos for p in ps]), np.concatenate([p.nor for p in ps]), np.concatenate([p.uv for p in ps]), np.concatenate([p.idx+o for p, o in zip(ps, off)]), '')
    n0 = len(A.idx); R = sim.run(A.pos, A.nor, A.uv, A.idx, [min(n0, t) for t in lod]); w = Writer(); tri, errs = [], []; cur = A
    for i, (idx, tan, err) in enumerate(R):
        P = A
        if spec.get('leaf') and len(idx) > lod[i]*1.2:
            pos, idx = thin(A.pos, idx, lod[i], i+1); P = Part(pos, A.nor, A.uv, idx, ''); (idx, tan, _), = sim.run(P.pos, P.nor, P.uv, idx, [len(idx)])
        prim, vm = [], np.searchsorted(off, idx[:, 0], 'right')-1
        for j, p in enumerate(ps):
            s = vm == j
            if s.any(): a, b, c, d, ii = tangents(P, idx[s], tan.reshape(-1, 3, 4)[s].reshape(-1, 4)); prim.append((Part(a, b, c, ii, p.mat), d))
        w.node(f'{pid}_LOD{i}', w.mesh_t(f'{pid}_LOD{i}', prim)); tri.append(len(idx)); errs.append(round(float(err), 5))
    w.save(MODELS/f'{pid}.glb'); used = [p.mat for p in ps]; size = [round(float(x), 3) for x in hi-lo]
    e = {'id': pid, 'size': size, 'tris': tri, 'err': errs, 'src': slug if pid not in FROM_WEB else 'tools/blender', 'tris0': n0, 'big': bool(spec.get('big')), 'leaf': bool(spec.get('leaf')), 'materials': [m for m in mats.values() if m['name'] in used], 'order': used}
    MAN.mkdir(parents=True, exist_ok=True); (MAN/f'{pid}.json').write_text(json.dumps(e), 'utf8'); return e


if __name__ == '__main__':
    ids = sys.argv[1:] or [i for i in [*WEB, *BEDS, *FROM_WEB, *NEW] if not (MAN/f'{i}.json').exists()]
    TEX.mkdir(parents=True, exist_ok=True); MODELS.mkdir(parents=True, exist_ok=True); sim = Simplifier(); ref = json.loads((ph.ROOT/'tools/unity/art/props.generated.json').read_text())
    for i in ids:
        try:
            e = build(i, sim); d = max(abs(a-b) for a, b in zip(e['size'], ref[i]['size'])) if i in ref else 0
            print(i, e['size'], e['tris0'], e['tris'], e['err'], [f"{m['name']}:{m['kind']}" for m in e['materials']], f'!!! MEDIDA {ref[i]["size"]}' if d > .02 else '', flush=True)
        except Exception as x: print('ERRO', i, repr(x), flush=True); sim = Simplifier()
