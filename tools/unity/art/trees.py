"""Árvores de folha a partir de modelos CC0 do Poly Haven (milhões de triângulos): tronco simplificado com a casca
do original e copa em cartões recortados justos, com cor, recorte, normal e oclusão assados de ramos do próprio modelo.
Uso, um id por vez (tree_a, tree_b, tree_c):
  python -I tools/unity/art/trees.py fetch <id>     (baixa o modelo, 45 a 100 MB, para tools/_cache/ph)
  python -I tools/unity/art/trees.py prep <id>
  lock.sh heavy blender -b --factory-startup --python tools/unity/art/trees.py -- bake <id>
  python -I tools/unity/art/trees.py build <id>"""
import json, math, sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ART = ROOT/'deadlock/Assets/Deadlock/Art'
CACHE, PH = ROOT/'tools/_cache/trees', ROOT/'tools/_cache/ph'

# half: meio lado do ramo assado (m). lift: quanto o tronco sobe para a copa passar da cabeça. high: altura final.
# floor: abaixo disto não há folha (m). cards: cartões por nível. grow: tamanho do cartão em relação ao ramo assado. wood: triângulos do tronco por nível.
TREES = {
    'tree_a': dict(src='tree_small_02', bark='tree_small_02', half=.30, lift=0.0, floor=2.2, high=4.72, cards=(520, 230, 85), grow=(1.0, 1.4, 2.15), wood=(2600, 900, 240), seed=3),
    'tree_b': dict(src='island_tree_02', bark='island_tree_02', half=.30, lift=.55, floor=2.0, high=3.95, cards=(540, 240, 90), grow=(1.0, 1.4, 2.15), wood=(2800, 900, 240), seed=5),
    'tree_c': dict(src='island_tree_01', bark='island_tree_01', half=.34, lift=1.10, floor=2.5, high=5.60, cards=(560, 250, 95), grow=(1.0, 1.4, 2.15), wood=(2800, 900, 240), seed=8),
}
SPRIGS, CELL, SIDE, IMP = 8, 512, 2048, 1024
UP = np.array((0.0, 1.0, 0.0))


def norm(v): return v/np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def frame(d):
    """Direita e cima de uma câmera que olha na direção d."""
    r = np.cross(d, UP); r = np.array((1.0, 0, 0)) if np.linalg.norm(r) < 1e-3 else norm(r)
    return r, norm(np.cross(r, d))


def fetch(tid):
    sys.path.insert(0, str(HERE))
    import ph
    slug = TREES[tid]['src']; ph.model(slug, '1k'); f = ph.files(slug)
    for key in f:
        part = key.split('_', 1)
        if key in ('Diffuse', 'nor_gl', 'arm') or (part[0] in ('leaves', 'branch', 'branches') and part[-1] in ('diff', 'alpha', 'nor_gl', 'arm')):
            e = f[key]['2k']; e = e.get('jpg') or e['png']; ph.get(e['url'], PH/'tex'/e['url'].rsplit('/', 1)[1])
    print(tid, 'baixado', slug)


# ---------------------------------------------------------------- preparo
def prep(tid):
    sys.path.insert(0, str(HERE))
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    from scipy.cluster.vq import kmeans2
    from gltfio import Gltf, parts
    T = TREES[tid]; slug = T['src']; g = Gltf(PH/f'{slug}@1k/{slug}.gltf'); P = {}
    for p in parts(g):
        kind = 'leaf' if p.mat.endswith('leaves') else 'twig' if 'branch' in p.mat else 'wood'; P[kind] = p

    def islands(p):
        _, w = np.unique(np.round(p.pos, 5), axis=0, return_inverse=True); w = w.ravel(); f = w[p.idx]; n = w.max()+1
        _, lab = connected_components(coo_matrix((np.ones(len(f)*2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (n, n)), False)
        _, face = np.unique(lab[f[:, 0]], return_inverse=True); cnt = np.bincount(face)
        tc = p.pos[p.idx].mean(1); c = np.stack([np.bincount(face, tc[:, a])/cnt for a in range(3)], 1)
        return face, c

    # O tronco sobe: a copa fica acima da cabeça sem engrossar nada.
    crown = float(np.percentile(P['leaf'].pos[:, 1], 3))
    def lift(pos):
        t = np.clip(pos[:, 1]/max(crown, .5), 0, 1); pos[:, 1] += T['lift']*t*t*(3-2*t)
    for p in P.values(): lift(p.pos)
    top = float(P['leaf'].pos[:, 1].max()); k = T['high']/top
    for p in P.values(): p.pos *= k
    # A copa fica sobre o pé: torta para um lado, entraria na fachada conforme o giro.
    off = (np.percentile(P['leaf'].pos, 2, 0)+np.percentile(P['leaf'].pos, 98, 0))/2; off[1] = 0
    for p in P.values():
        t = np.clip(p.pos[:, 1]/T['floor'], 0, 1); p.pos -= (off*(t*t*(3-2*t))[:, None]).astype(np.float32)

    (lf, lc), (tf, tc) = islands(P['leaf']), islands(P['twig'])
    # Ramagem baixa sai: ficaria na altura dos olhos.
    for name, face, c in (('leaf', lf, lc), ('twig', tf, tc)):
        keep = c[:, 1] >= T['floor']; new = np.cumsum(keep)-1; sel = keep[face]; P[name].idx = P[name].idx[sel]
        if name == 'leaf': lf, lc = new[face[sel]], c[keep]
        else: tf, tc = new[face[sel]], c[keep]
    rng = np.random.default_rng(T['seed']); np.random.seed(T['seed'])
    mid = (np.percentile(lc, 2, 0)+np.percentile(lc, 98, 0))/2; half_ext = (np.percentile(lc, 98, 0)-np.percentile(lc, 2, 0))/2
    out = CACHE/tid; out.mkdir(parents=True, exist_ok=True); arrays = {}

    def take(p, faces):
        i = p.idx[faces].ravel(); return p.pos[i].astype(np.float32), p.uv[i].astype(np.float32)

    # Ramos típicos: entre os mais folhudos, longe uns dos outros.
    half = T['half']*k; near = lambda c, pts, r: np.flatnonzero(((pts-c)**2).sum(1) < r*r)
    cand = lc[rng.choice(len(lc), 400, replace=False)]; cnt = np.array([len(near(c, lc, half*.82)) for c in cand])
    good = np.flatnonzero(cnt >= np.percentile(cnt, 60)); pick = [good[0]]
    while len(pick) < SPRIGS:
        d = np.min([((cand[good]-cand[i])**2).sum(1) for i in pick], 0); pick.append(good[int(np.argmax(d*(.5+rng.random(len(good)))))])
    views = []
    for n, i in enumerate(pick):
        c = cand[i]; ids = near(c, lc, half*.82); c = lc[ids].mean(0); ids = near(c, lc, half*.82)
        tw = near(c, tc, half*.85)
        lp, lu = take(P['leaf'], np.flatnonzero(np.isin(lf, ids))); tp, tu = take(P['twig'], np.flatnonzero(np.isin(tf, tw)))
        # Olha de fora da copa, um pouco de cima.
        o = c-mid; o[1] = o[1]*.35+.25*np.linalg.norm(o); d = -norm(o)
        arrays.update({f'lp{n}': lp, f'lu{n}': lu, f'tp{n}': tp, f'tu{n}': tu})
        views.append(dict(c=c.tolist(), d=d.tolist(), half=float(half)))

    # Imagem inteira, para longe: um terço das folhas, maiores.
    def thin(p, face, c, keep, grow):
        sel = rng.random(len(c)) < keep; faces = np.flatnonzero(sel[face]); i = p.idx[faces].ravel(); cen = np.repeat(c[face[faces]], 3, axis=0)
        return (cen+(p.pos[i]-cen)*grow).astype(np.float32), p.uv[i].astype(np.float32)
    lp, lu = thin(P['leaf'], lf, lc, .34, 1.6); tp, tu = thin(P['twig'], tf, tc, .2, 1.0)
    w = P['wood']; wp, wu = take(w, np.arange(len(w.idx)))
    arrays.update(ip=lp, iu=lu, itp=tp, itu=tu, iwp=wp, iwu=wu)
    everything = np.concatenate([lp, wp]); lo, hi = everything.min(0), everything.max(0)
    centre = np.array((mid[0], 0, mid[2])); reach = float(np.max(np.abs(everything-centre)[:, [0, 2]]))
    size = max(float(hi[1]), 2*reach)*1.03
    info = dict(views=views, imp=dict(c=[float(mid[0]), size/2-.02, float(mid[2])], size=size), mid=mid.tolist(), ext=half_ext.tolist(), half=float(half), scale=float(k))
    np.savez(out/'bake.npz', **arrays)
    np.savez(out/'geo.npz', lc=lc.astype(np.float32), wpos=w.pos.astype(np.float32), wnor=w.nor.astype(np.float32), wuv=w.uv.astype(np.float32), widx=w.idx)
    (out/'info.json').write_text(json.dumps(info))
    print(tid, 'folhas', len(lc), 'ramos', [len(arrays[f'lp{n}'])//3 for n in range(SPRIGS)], 'longe', len(lp)//3, 'lado', round(size, 2), 'escala', round(k, 3))


# ---------------------------------------------------------------- assar (Blender)
def bake(tid):
    import bpy
    from mathutils import Matrix, Vector
    T = TREES[tid]; slug = T['src']; out = CACHE/tid; info = json.loads((out/'info.json').read_text()); A = np.load(out/'bake.npz')
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 128; s.cycles.max_bounces = 2; s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.cycles.filter_width = 1.2; s.render.dither_intensity = 0
    w = bpy.data.worlds.new('w'); s.world = w
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'
    tex = PH/'tex'
    maps = dict(leaf=(tex/f'{slug}_leaves_diff_2k.jpg', tex/f'{slug}_leaves_alpha_2k.jpg'),
                twig=(tex/f'{slug}_{"branch" if (tex/f"{slug}_branch_diff_2k.jpg").exists() else "branches"}_diff_2k.jpg', None),
                wood=(tex/f'{slug}_diff_2k.jpg', None))

    def material(kind):
        """Só emissão: cada passada troca o que emite; o recorte é sempre o da folha."""
        m = bpy.data.materials.new(kind); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear()
        def img(path, data=False):
            n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(str(path), check_existing=True)
            if data: n.image.colorspace_settings.name = 'Non-Color'
            return n.outputs[0]
        out_ = N.new('ShaderNodeOutputMaterial'); em = N.new('ShaderNodeEmission'); colour = img(maps[kind][0]); final = em.outputs[0]
        if maps[kind][1]:
            mix = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); L.new(img(maps[kind][1], True), mix.inputs[0]); L.new(tr.outputs[0], mix.inputs[1]); L.new(em.outputs[0], mix.inputs[2]); final = mix.outputs[0]
        L.new(final, out_.inputs[0])
        return m, em.inputs[0], colour
    mats = {k: material(k) for k in maps}

    def mesh(name, pos, uv, kind):
        n = len(pos); me = bpy.data.meshes.new(name); me.vertices.add(n); me.vertices.foreach_set('co', pos.ravel()); me.loops.add(n); me.loops.foreach_set('vertex_index', np.arange(n, dtype=np.int32))
        me.polygons.add(n//3); me.polygons.foreach_set('loop_start', np.arange(0, n, 3, dtype=np.int32))
        u = uv.copy(); u[:, 1] = 1-u[:, 1]; me.uv_layers.new(name='UVMap').data.foreach_set('uv', u.ravel()); me.materials.append(mats[kind][0]); me.update(calc_edges=True)
        o = bpy.data.objects.new(name, me); s.collection.objects.link(o); return o

    def aim(c, d, scale):
        d = norm(np.array(d)); r, u = frame(d); at = np.array(c)-d*30
        cam.matrix_world = Matrix(((r[0], u[0], -d[0], at[0]), (r[1], u[1], -d[1], at[1]), (r[2], u[2], -d[2], at[2]), (0, 0, 0, 1))); cam.data.ortho_scale = scale
        return r, u, -d

    def wire(mode, basis):
        for kind, (m, emit, colour) in mats.items():
            N, L = m.node_tree.nodes, m.node_tree.links
            for l in list(emit.links): L.remove(l)
            if mode == 'color': L.new(colour, emit)
            elif mode == 'ao':
                ao = N.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = info['half']*.6; ao.samples = 8; L.new(ao.outputs['Color'], emit)
            else:
                geo = N.new('ShaderNodeNewGeometry'); comb = N.new('ShaderNodeCombineXYZ'); front = None; vals = []
                for v in basis:
                    dot = N.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; L.new(geo.outputs['True Normal'], dot.inputs[0]); dot.inputs[1].default_value = tuple(v); vals.append(dot.outputs['Value'])
                sign = N.new('ShaderNodeMath'); sign.operation = 'SIGN'; L.new(vals[2], sign.inputs[0])
                for i, v in enumerate(vals):
                    a = N.new('ShaderNodeMath'); a.operation = 'MULTIPLY'; L.new(v, a.inputs[0]); L.new(sign.outputs[0], a.inputs[1])
                    b = N.new('ShaderNodeMath'); b.operation = 'MULTIPLY_ADD'; L.new(a.outputs[0], b.inputs[0]); b.inputs[1].default_value = .5; b.inputs[2].default_value = .5; L.new(b.outputs[0], comb.inputs[i])
                L.new(comb.outputs[0], emit)

    def shoot(name, side, c, d, scale):
        basis = aim(c, d, scale); s.render.resolution_x = s.render.resolution_y = side
        for mode, samples, view in (('color', 24, 'Standard'), ('normal', 24, 'Raw'), ('ao', 24, 'Raw')):
            wire(mode, basis); s.cycles.samples = samples; s.view_settings.view_transform = view; s.render.filepath = str(out/f'{name}_{mode}.png'); bpy.ops.render.render(write_still=True)

    for n, v in enumerate(info['views']):
        got = [mesh('l', A[f'lp{n}'], A[f'lu{n}'], 'leaf'), mesh('t', A[f'tp{n}'], A[f'tu{n}'], 'twig')]
        shoot(f's{n}', CELL, v['c'], v['d'], v['half']*2)
        for o in got: bpy.data.objects.remove(o)
    got = [mesh('l', A['ip'], A['iu'], 'leaf'), mesh('t', A['itp'], A['itu'], 'twig'), mesh('w', A['iwp'], A['iwu'], 'wood')]
    I = info['imp']
    for n, d in enumerate(((0, 0, -1), (-1, 0, 0))): shoot(f'i{n}', IMP, I['c'], d, I['size'])
    print('assado', tid)


# ---------------------------------------------------------------- montar
def build(tid):
    sys.path.insert(0, str(HERE))
    from PIL import Image
    from scipy.ndimage import distance_transform_edt, uniform_filter
    from scipy.cluster.vq import kmeans2
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    from gltfio import Writer, Part
    from props import Simplifier, tangents
    T = TREES[tid]; slug = T['src']; out = CACHE/tid; info = json.loads((out/'info.json').read_text()); G = np.load(out/'geo.npz')
    TEX, MODELS, MAN = ART/'Textures/Props', ART/'Models/Props', ART/'Manifest/props'

    col = np.zeros((SIDE, SIDE, 3), np.float32); alpha = np.zeros((SIDE, SIDE), np.float32); nor = np.zeros((SIDE, SIDE, 3), np.float32); ao = np.ones((SIDE, SIDE), np.float32)
    boxes = [((n % 4)*CELL, (n//4)*CELL, CELL) for n in range(SPRIGS)]+[(n*IMP, 1024, IMP) for n in range(2)]
    names = [f's{n}' for n in range(SPRIGS)]+['i0', 'i1']; shapes = []
    for name, (x, y, w) in zip(names, boxes):
        c, n_, o = (np.asarray(Image.open(out/f'{name}_{m}.png').convert('RGBA'), np.float32)/255 for m in ('color', 'normal', 'ao'))
        a = c[..., 3].copy(); a[:3] = a[-3:] = 0; a[:, :3] = a[:, -3:] = 0
        solid = a > .5
        # A cor de fora é a da folha mais próxima: sem borda clara nem escura nos mipmaps.
        near = distance_transform_edt(~solid, return_distances=False, return_indices=True)
        shade = .55+.45*np.clip(o[..., 0], 0, 1)
        col[y:y+w, x:x+w] = (c[..., :3]*(.82+.18*shade)[..., None])[near[0], near[1]]
        v = n_[..., :3][near[0], near[1]]*2-1; v[..., 2] = np.maximum(v[..., 2], .2)
        v = np.stack([uniform_filter(v[..., i], 3) for i in range(3)], -1); v[..., :2] *= .6
        nor[y:y+w, x:x+w] = norm(v)
        alpha[y:y+w, x:x+w] = a; ao[y:y+w, x:x+w] = shade[near[0], near[1]]
        ys, xs = np.nonzero(a > .25); pts = np.stack([xs+.5, ys+.5], 1)
        dirs = np.array([(math.cos(i*math.pi/4), math.sin(i*math.pi/4)) for i in range(8)]); sup = (pts @ dirs.T).max(0)+1
        poly = []
        for i in range(8):
            j = (i+1) % 8; poly.append(np.linalg.solve(dirs[[i, j]], sup[[i, j]]))
        shapes.append((np.clip(np.array(poly), 0, w), (x, y, w)))

    TEX.mkdir(parents=True, exist_ok=True)
    u8 = lambda a: np.clip(a*255+.5, 0, 255).astype(np.uint8)
    Image.fromarray(np.dstack([u8(col), u8(alpha)]), 'RGBA').save(TEX/f'{tid}_leaf_a_c.png', optimize=True)
    Image.fromarray(u8(nor*.5+.5)).save(TEX/f'{tid}_leaf_n.jpg', quality=93, subsampling=0)
    m = np.zeros((SIDE//2, SIDE//2, 4), np.uint8); m[..., 1] = np.asarray(Image.fromarray(u8(ao)).resize((SIDE//2, SIDE//2), Image.BOX)); m[..., 3] = 55
    Image.fromarray(m, 'RGBA').save(TEX/f'{tid}_leaf_m.png', optimize=True)
    src = PH/'tex'; bark = T['bark']
    Image.open(src/f'{bark}_diff_2k.jpg').convert('RGB').save(TEX/f'{tid}_bark_c.jpg', quality=92)
    Image.open(src/f'{bark}_nor_gl_2k.jpg').convert('RGB').save(TEX/f'{tid}_bark_n.jpg', quality=93, subsampling=0)
    arm = np.asarray(Image.open(src/f'{bark}_arm_2k.jpg').convert('RGB').resize((1024, 1024), Image.BOX)); m = np.zeros((1024, 1024, 4), np.uint8); m[..., 1] = arm[..., 0]; m[..., 3] = (255-arm[..., 1])//2
    Image.fromarray(m, 'RGBA').save(TEX/f'{tid}_bark_m.png', optimize=True)

    # ---- tronco: só madeira de verdade (os gravetos vivem nos cartões)
    pos, nrm, uv, idx = G['wpos'].copy(), G['wnor'], G['wuv'], G['widx'].astype(np.int64)
    # O pé do modelo se abre num disco que flutua no canteiro: fica pouco mais largo que o tronco.
    ring = pos[(pos[:, 1] > .3) & (pos[:, 1] < .6) & (np.hypot(pos[:, 0], pos[:, 2]) < .6)][:, [0, 2]]
    mid_ = np.median(ring, 0); wide = float(np.median(np.linalg.norm(ring-mid_, axis=1)))
    away = np.linalg.norm(pos[:, [0, 2]]-mid_, axis=1); limit = wide*(1.15+.25*np.clip(1-pos[:, 1]/.35, 0, 1))
    low = (pos[:, 1] < .35) & (away > limit); pos[low, 0] = mid_[0]+(pos[low, 0]-mid_[0])*(limit/away)[low]; pos[low, 2] = mid_[1]+(pos[low, 2]-mid_[1])*(limit/away)[low]
    _, w = np.unique(np.round(pos, 4), axis=0, return_inverse=True); w = w.ravel(); f = w[idx]; nv = w.max()+1
    _, lab = connected_components(coo_matrix((np.ones(len(f)*2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (nv, nv)), False)
    _, face = np.unique(lab[f[:, 0]], return_inverse=True)
    lo = np.full((face.max()+1, 3), 1e9); hi = -lo; tri = pos[idx]; np.minimum.at(lo, face, tri.min(1)); np.maximum.at(hi, face, tri.max(1))
    ext = np.linalg.norm(hi-lo, axis=1); flat = (hi[:, 1] < .3) & (ext > .4) & (ext < 2.5) & (lo[:, 1] < .05) & (ext != ext.max())
    sim = Simplifier(); woods = []
    for level, target in enumerate(T['wood']):
        keep = (ext > (.25, .8, 2.0)[level]) & ~flat
        keep[np.argmax(ext)] = True; sel = idx[keep[face]]
        u, inv = np.unique(sel.ravel(), return_inverse=True); p, n_, t_ = pos[u], nrm[u], uv[u]; ii = inv.reshape(-1, 3).astype(np.uint32)
        # O teto de erro do simplificador cresce com o número do nível: pede os anteriores junto.
        ii2, tan, _ = sim.run(p, n_, t_, ii, [min(target, len(ii))]*(level+1))[-1]
        a, b, c, d, i3 = tangents(Part(p, n_, t_, ii2, 'b'), ii2, tan.reshape(-1, 4)); woods.append((Part(a, b, c, i3, f'{tid}__bark'), d))
    base = woods[0][0].pos[:, 1].min()

    # ---- copa
    lc = G['lc']; mid = np.array(info['mid']); ext_ = np.array(info['ext']); half = info['half']

    def outward(p): return norm((p-mid)/np.maximum(ext_, .3)+np.array((0, .22, 0)))

    class Mesh:
        def __init__(s): s.p, s.n, s.u, s.t, s.i = [], [], [], [], []
        def add(s, pts, nors, uvs, tans, tris):
            b = len(s.p); s.p += list(pts); s.n += list(nors); s.u += list(uvs); s.t += list(tans); s.i += [(b+a, b+c, b+d) for a, c, d in tris]
        def part(s): return Part(np.array(s.p, np.float32), np.array(s.n, np.float32), np.array(s.u, np.float32), np.array(s.i, np.uint32), f'{tid}__leaf'), np.array(s.t, np.float32)

    def tangent(n, r, u):
        t = norm(r-n*(n @ r)); return (*t, 1.0 if np.cross(n, t) @ u > 0 else -1.0)

    def crown(level):
        count, grow = T['cards'][level], T['grow'][level]; rng = np.random.default_rng(T['seed']+level*7); np.random.seed(T['seed']+level*7)
        cen, label = kmeans2(lc.astype(np.float64), count, minit='points', iter=12, missing='warn')
        M = Mesh(); used = np.bincount(label, minlength=count)
        for k in np.flatnonzero(used):
            pts = lc[label == k]; c = pts.mean(0); spread = float(np.sqrt(((pts-c)**2).sum(1).mean()))
            size = np.clip(.72+spread/half*.55, .75, 1.25)*grow*(.8 if used[k] < used.mean()*.35 else 1)
            o = outward(c)
            # Cada cartão olha para um lado diferente, puxado para fora: de nenhum ângulo todos ficam de perfil.
            n = norm(o*.8+norm(rng.normal(size=3))*1.0); r, u = frame(-n)
            a = rng.normal()*.6; r, u = r*math.cos(a)+u*math.sin(a), u*math.cos(a)-r*math.sin(a)
            v = int(rng.integers(SPRIGS)); poly, (x, y, w) = shapes[v]; flip = rng.random() < .5
            local = (poly/w-.5)*2*half*size; local[:, 1] *= -1
            if flip: local[:, 0] *= -1
            verts = [c+r*px+u*py for px, py in local]; tex = [((x+px)/SIDE, (y+py)/SIDE) for px, py in poly]
            tr = r*(-1 if flip else 1)
            if level == 0:
                fold = c+n*half*size*.22; verts.append(fold); tex.append(((x+w/2)/SIDE, (y+w/2)/SIDE))
                faces = [(8, i, (i+1) % 8) for i in range(8)]
            else:
                faces = [(0, i, i+1) for i in range(1, 7)]
            vn = [outward(p) for p in verts]
            M.add(verts, vn, tex, [tangent(q, tr, u) for q in vn], faces)
        return M.part()

    def flat_tree():
        # Dois planos cruzados vistos na diagonal encolhem: a largura compensa.
        M = Mesh(); I = info['imp']; S = I['size']; c = np.array(I['c'])
        for i, d in enumerate(((0, 0, -1), (-1, 0, 0))):
            r, u = frame(np.array(d, float)); poly, (x, y, w) = shapes[SPRIGS+i]
            lo_, hi_ = poly.min(0), poly.max(0); xs = np.linspace(lo_[0], hi_[0], 3); ys = np.linspace(lo_[1], hi_[1], 4)
            verts, tex = [], []
            for py in ys:
                for px in xs: verts.append(c+r*(px/w-.5)*S*1.15+u*(.5-py/w)*S); tex.append(((x+px)/SIDE, (y+py)/SIDE))
            faces = []
            for row in range(3):
                for k in range(2):
                    a = row*3+k; faces += [(a, a+3, a+4), (a, a+4, a+1)]
            vn = [outward(p) for p in verts]; M.add(verts, vn, tex, [tangent(q, r, u) for q in vn], faces)
        return M.part()

    crowns = [crown(0), crown(1), crown(2)]
    w_ = Writer(); tris = []
    for level in range(4):
        prims = [woods[level], crowns[level]] if level < 3 else [flat_tree()]
        for p, _ in prims: p.pos[:, 1] -= base
        w_.node(f'{tid}_LOD{level}', w_.mesh_t(f'{tid}_LOD{level}', prims)); tris.append(int(sum(len(p.idx) for p, _ in prims)))
        if level == 0:
            every = np.concatenate([p.pos for p, _ in prims]); size = [round(float(x), 3) for x in every.max(0)-every.min(0)]; box = (every.min(0).round(2), every.max(0).round(2))
    w_.save(MODELS/f'{tid}.glb')
    white = dict(color=[1, 1, 1, 1], metal=0, bump=1)
    mats = [dict(white, name=f'{tid}__bark', kind='opaque', wood=True, rough=1, cutoff=0, twoSided=False, leaf=False, c=f'{tid}_bark_c.jpg', n=f'{tid}_bark_n.jpg', m=f'{tid}_bark_m.png'),
            dict(white, name=f'{tid}__leaf', kind='clip', color=[.84, .9, .84, 1], rough=.8, cutoff=.45, twoSided=True, leaf=True, c=f'{tid}_leaf_a_c.png', n=f'{tid}_leaf_n.jpg', m=f'{tid}_leaf_m.png')]
    e = dict(id=tid, size=size, tris=tris, err=[0, 0, 0, 0], src='tools/unity/art/trees.py', tris0=tris[0], big=True, leaf=True, materials=mats, order=[m['name'] for m in mats])
    (MAN/f'{tid}.json').write_text(json.dumps(e), 'utf8')
    print(tid, 'tris', tris, 'medida', size, 'caixa', box, 'copa de', round(float(np.percentile(crowns[0][0].pos[:, 1], 2)), 2))


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    {'fetch': fetch, 'prep': prep, 'bake': bake, 'build': build}[args[0]](args[1])
