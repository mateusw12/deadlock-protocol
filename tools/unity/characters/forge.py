"""Peças (volume ou malha) -> malha alta com atributos -> malha leve -> atlas -> bake no Cycles -> FBX com esqueleto e quatro LODs.
Reaproveita o modelador por distância e o material de tools/blender/enemies (só leitura)."""
import os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__))
OLD = os.path.normpath(os.path.join(HERE, '..', '..', 'blender', 'enemies'))
for p in (OLD, HERE):
    if p not in sys.path: sys.path.insert(0, p)
import bpy, bmesh
import numpy as np
import sdf
from sdf import A, F, smoothstep, smin, smax, norm
import pipeline as pl
from pipeline import arrays, new_mesh, select, set_attr, tri, vnormals, curvature, unwrap, pack, log
import mh, face
from shade import uber

pl.log = log
FINGERS = ('thumb', 'index', 'middle', 'ring', 'pinky')


class Vol:
    """distância com sinal de uma malha fechada, amostrada em grade"""

    def __init__(self, V, T, vox=.005, pad=.10):
        import openvdb as vdb
        g = vdb.FloatGrid.createLevelSetFromPolygons(np.asarray(V, np.float64), triangles=np.asarray(T, np.uint32), transform=vdb.createLinearTransform(voxelSize=vox), halfWidth=pad / vox)
        n = int(pad / vox) + 2
        lo = np.floor(V.min(0) / vox).astype(int) - n; hi = np.ceil(V.max(0) / vox).astype(int) + n
        a = np.zeros(hi - lo + 1, F); g.copyToArray(a, ijk=tuple(int(x) for x in lo))
        self.a, self.lo, self.v = a, (lo * vox).astype(F), vox

    def __call__(self, P, grow=0.):
        q0 = (P - self.lo) / self.v; m = np.array(self.a.shape) - 1.001
        q = np.clip(q0, 0, m); out = np.linalg.norm(q - q0, axis=1) * self.v
        i = q.astype(np.int32); f = (q - i).astype(F); a = self.a; r = 0
        for x in (0, 1):
            for y in (0, 1):
                for z in (0, 1):
                    r = r + (x * f[:, 0] + (1 - x) * (1 - f[:, 0])) * (y * f[:, 1] + (1 - y) * (1 - f[:, 1])) * (z * f[:, 2] + (1 - z) * (1 - f[:, 2])) * a[i[:, 0] + x, i[:, 1] + y, i[:, 2] + z]
        return (r + out - grow).astype(F)

    def blur(self, n=2):
        a = self.a
        for _ in range(n):
            for ax in range(3): a = (np.roll(a, 1, ax) + 2 * a + np.roll(a, -1, ax)) / 4
        self.a = a; return self


class Near:
    """pesos do corpo levados ao ponto mais próximo"""

    def __init__(self, V, W):
        from mathutils.kdtree import KDTree
        self.k = KDTree(len(V)); self.W = W
        for i, p in enumerate(V): self.k.insert(p, i)
        self.k.balance()

    def __call__(self, P, n=6):
        R = np.zeros((len(P), self.W.shape[1]), F)
        for j, p in enumerate(P):
            s = 0
            for _, i, d in self.k.find_n(p, n):
                w = 1 / (d * d + 1e-5); R[j] += self.W[i] * w; s += w
            R[j] /= s
        return R


def smooth_w(W, T, it):
    e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); a = np.concatenate([e[:, 0], e[:, 1]]); b = np.concatenate([e[:, 1], e[:, 0]])
    n = np.bincount(a, minlength=len(W)).astype(F)[:, None] + 1e-6
    for _ in range(it):
        S = np.zeros_like(W)
        for c in np.nonzero(W.any(0))[0]: S[:, c] = np.bincount(a, W[b, c], len(W))
        W = .4 * W + .6 * S / n
    return W


class Part:
    """subs: [(sdf, Mat)] ou mesh=(V, T). weight: 'body', nome de osso ou função. cull: funções; o que ficar dentro delas some.
    lines: funções que valem zero onde a pintura muda de cor; a malha densa é cortada ali. rig(V, T, W): retoque nos pesos.
    base: malha mais leve de onde sai a versão do jogo. detail: quanto a trama repetida do material aparece (canal alfa da cor)."""

    def __init__(self, name, subs=None, lo=None, hi=None, tris=500, vox=.0025, k=0., mesh=None, mat=None, weight='body', cull=(), margin=.004, smooth=60, chart=None, paint=None, uv=1., ws=2, keep=1., cage=.010, lines=(), rig=None, base=None, detail=0.):
        self.__dict__.update(locals())

    def f(self, P):
        r = None
        for s in self.subs:
            d = s[0](P); r = d if r is None else smin(r, d, self.k) if self.k else np.minimum(r, d)
        return r


def prune(V, T, extra, hid):
    T2 = T[~hid[T].all(1)]; used = np.zeros(len(V), bool); used[T2] = True; m = np.cumsum(used) - 1
    return V[used], m[T2], ([e[used] for e in extra] if extra else extra)


def slit(V, T, X, f, eps=.0003):
    """Corta a malha na linha f = 0, com uma faixa fina de cada lado: a cor por vértice muda sem serrilhar."""
    for iso in (-eps, eps):
        s = f(V) - iso; s = np.where(np.abs(s) < 1e-6, 1e-6, s); g = s > 0; n = g[T].sum(1); mix = (n == 1) | (n == 2)
        if not mix.any(): continue
        M = T[mix]; lone = np.where(n[mix] == 1, g[M].argmax(1), (~g[M]).argmax(1)); r = np.arange(len(M)); a, b, c = M[r, lone], M[r, (lone + 1) % 3], M[r, (lone + 2) % 3]
        E = np.sort(np.concatenate([np.stack([a, b], 1), np.stack([a, c], 1)]), 1); U, inv = np.unique(E, axis=0, return_inverse=True); inv = inv.reshape(-1); t = (s[U[:, 0]] / (s[U[:, 0]] - s[U[:, 1]])).astype(F); k = len(V); ab, ac = k + inv[:len(M)], k + inv[len(M):]
        m = lambda A_: np.concatenate([A_, A_[U[:, 0]] * (1 - t.reshape((-1,) + (1,) * (A_.ndim - 1))) + A_[U[:, 1]] * t.reshape((-1,) + (1,) * (A_.ndim - 1))]).astype(A_.dtype)
        V, X = m(V), [m(x) for x in X]; T = np.concatenate([T[~mix], np.stack([a, ab, ac], 1), np.stack([ab, b, c], 1), np.stack([ab, c, ac], 1)])
    return V, T, X


def surface(p, vox, detail):
    sdf.DET[0] = detail
    if p.mesh is not None:
        V, T = np.asarray(p.mesh[0], F), np.asarray(p.mesh[1]); X = list(p.mesh[2:])
        if T.shape[1] == 4: T = tri(T)
    else:
        V, Q = sdf.mesh(p.f, p.lo, p.hi, vox); T = tri(Q); X = []
        if np.einsum('ij,ij->i', V[T[:, 0]], np.cross(V[T[:, 1]], V[T[:, 2]])).sum() < 0: T = T[:, ::-1]
    if p.cull:
        hid = np.zeros(len(V), bool)
        for u in p.cull: hid |= sdf._chunk(u, V) < -p.margin
        V, T, X = prune(V, T, X, hid)
    return V, T, X


def decimate(src, name, target):
    ob = src.copy(); ob.data = src.data.copy(); ob.name = name; bpy.context.scene.collection.objects.link(ob)
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons) if len(ob.data.polygons) < 4000 else len(ob.data.polygons) * (len(ob.data.polygons[0].vertices) - 2)
    if target < n:
        m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = target / n; m.use_collapse_triangulate = True
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()), preserve_all_data_layers=True, depsgraph=bpy.context.evaluated_depsgraph_get()); ob.modifiers.clear(); ob.data = me
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(ob.data); bm.free()
    ob.data.name = name; return ob


def build(cid, H, near, parts, out, texdir, res=2048, lods=(1., .45, .18, .055), dirt=1., total=24000, preview=None, skin=None, shell=None, far=None):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    kt = total / sum(p.tris for p in parts); log('escala do orçamento %.2f' % kt)
    data = []
    for p in parts: data.append(surface(p, p.vox, 1.)); log(p.name, len(data[-1][1]))
    # oclusão: distância à união de tudo, em grade
    allV = np.concatenate([d[0] for d in data]); off = np.cumsum([0] + [len(d[0]) for d in data]); allT = np.concatenate([d[1] + o for d, o in zip(data, off)])
    occ = Occ(allV, allT); log('oclusão')
    EXP, highs, lows, W0 = 2.5, [], [], []
    for i, (p, (V, T, X)) in enumerate(zip(parts, data)):
        N = vnormals(V, T); cv = curvature(V, N, T, 3); ao = occ.ao(V, N)
        if p.lines:
            X = [N, cv, ao, *X]
            for f in p.lines: V, T, X = slit(V, T, X, f)
            N, cv, ao, *X = X; N = N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-9)
        if p.subs:
            ds = np.stack([s[0](V) for s in p.subs], 1) if len(p.subs) > 1 else np.zeros((len(V), 1)); b = ds.argmin(1); ms = [s[1] for s in p.subs]
        else: b, ms = np.zeros(len(V), int), [p.mat]
        at = {k: np.array([m[k] for m in ms], F)[b] for k in ('col', 'rough', 'metal', 'wear', 'emis', 'tex', 'dirt')}
        z = V[:, 2]; dz = .6 * smoothstep(.13, .0, z) + .32 * smoothstep(.55, .06, z) + .2 * np.exp(-((z - .52) / .08) ** 2) * (V[:, 1] > 0)
        at['dirt'] = np.maximum(at['dirt'], dirt * np.maximum(dz, .2)); at['ao'], at['cav'], at['N'], at['X'], at['sub'] = ao, np.clip(.5 + cv * .0022, 0, 1), N, X, b
        if p.paint: p.paint(V, N, at)
        hi = new_mesh('hi_' + p.name, V, T); me = hi.data; one = np.ones((len(V), 1), F)
        if p.lines: me.polygons.foreach_set('use_smooth', np.ones(len(T), bool)); me.normals_split_custom_set_from_vertices(N.tolist())
        set_attr(me, 'rest', 'FLOAT_VECTOR', V); set_attr(me, 'col', 'FLOAT_COLOR', np.hstack([at['col'], one]))
        set_attr(me, 'surf', 'FLOAT_COLOR', np.stack([at['rough'], at['metal'], at['wear'], one[:, 0]], 1)); set_attr(me, 'misc', 'FLOAT_COLOR', np.stack([at['ao'], at['cav'], at['dirt'], one[:, 0]], 1))
        set_attr(me, 'tex', 'FLOAT_COLOR', np.hstack([at['tex'][:, :3], one])); set_attr(me, 'leather', 'FLOAT', at['tex'][:, 3]); set_attr(me, 'emis', 'FLOAT_COLOR', np.hstack([np.repeat(at['emis'][:, None], 3, 1), one]))
        if skin: su = np.zeros((len(V), 3), F); (su.__setitem__((slice(None), slice(0, 2)), X[0]), su.__setitem__((slice(None), 2), at['skin'])) if 'skin' in at else None; set_attr(me, 'suv', 'FLOAT_VECTOR', su)
        if preview: hi.hide_render = False; me.color_attributes.active_color_name = 'col'; continue
        if p.base is not None: src = new_mesh('b', *surface(Part(p.name, mesh=p.base, cull=p.cull, margin=p.margin), 0, 0)[:2])
        elif p.subs is None or p.keep < 1: src = hi
        else:
            Vb, Tb, _ = surface(p, p.vox * 1.3, 0.); src = new_mesh('b', Vb, Tb)
        lo = decimate(src, 'lo_' + p.name, max(16, int(p.tris * kt)))
        if src is not hi: bpy.data.objects.remove(src)
        for a in list(lo.data.attributes):
            if a.name in ('rest', 'col', 'surf', 'misc', 'tex', 'leather', 'emis', 'suv'): lo.data.attributes.remove(a)
        lo.data.polygons.foreach_set('use_smooth', np.ones(len(lo.data.polygons), bool))
        Vl, Tl = arrays(lo); W0.append(weigh(p, H, near, Vl, Tl)); unwrap(lo, p, 1.); lo.location.x = hi.location.x = i * EXP
        highs.append(hi); lows.append(lo); log('leve', p.name, len(lo.data.polygons))
    if preview: return
    log('leves', sum(len(o.data.polygons) for o in lows))
    pack(lows); log('atlas')
    if shell:            # faixa à direita do atlas para a malha distante
        for o in lows: uv = np.empty(len(o.data.loops) * 2, F); l_ = o.data.uv_layers[0].data; l_.foreach_get('uv', uv); uv[::2] *= 1 - STRIP; l_.foreach_set('uv', uv)
    TL = [o.data.polygons[:] and range(len(o.data.polygons)) for o in lows]
    m, mode = uber(texdir, skin)
    for h in highs: h.data.materials.clear(); h.data.materials.append(m)
    cage = np.concatenate([np.full(len(w), p.cage, F) for w, p in zip(W0, parts)])
    for g in (highs, lows):
        select(g); bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
        if len(g) > 1: bpy.ops.object.join()
    HI, LO = highs[0], lows[0]
    imgs = bake(HI, LO, cage, mode, res); imgs['detail'] = detail_map(LO, np.concatenate([np.full(len(o), p.detail, F) for o, p in zip(TL, parts)]), res); bpy.data.objects.remove(HI); log('bake')
    V, T = arrays(LO); V[:, 0] -= np.concatenate([np.full(len(w), i * EXP, F) for i, w in enumerate(W0)])
    LO.data.vertices.foreach_set('co', V.ravel()); LO.data.update()
    W0 = np.concatenate(W0); sh = distant(LO, V, T, W0, shell, imgs, res) if shell else None
    finish(cid, H, LO, W0, imgs, out, lods, sh, (TL, [p.name for p in parts], far or {}))


class Occ:
    @staticmethod
    def raw(V, T, vox):
        o = Occ(V, T, vox, False); return o.a

    def __init__(self, V, T, vox=.009, ground=True):
        import openvdb as vdb
        self.v = vox; lo = np.floor(V.min(0) / vox).astype(int) - 22; hi = np.ceil(V.max(0) / vox).astype(int) + 22
        g = vdb.FloatGrid.createLevelSetFromPolygons(V.astype(np.float64), triangles=T.astype(np.uint32), transform=vdb.createLinearTransform(voxelSize=vox), halfWidth=20.)
        a = np.zeros(hi - lo + 1, F); g.copyToArray(a, ijk=tuple(int(x) for x in lo)); self.a, self.lo = a, (lo * vox).astype(F)
        z = (self.lo[2] + np.arange(a.shape[2]) * vox).astype(F); self.a = np.minimum(a, z[None, None] + .012) if ground else a

    __call__ = Vol.__call__

    def ao(self, V, N):
        s = np.zeros(len(V), F); t = 0
        for h, w in ((.018, .8), (.04, 1.), (.09, 1.), (.17, .7)): s += w * np.clip(1 - self(V + N * (h + .004)) / h, 0, 1.3); t += w
        return np.clip(1 - 1.05 * s / t, 0, 1) ** 1.1


def weigh(p, H, near, V, T):
    w = p.weight
    if isinstance(w, str) and w in H.bones: W = np.zeros((len(V), len(H.bones)), F); W[:, H.bones.index(w)] = 1
    elif callable(w): W = w(V)
    else: W = smooth_w(near(V), T, p.ws)
    if p.rig: W = p.rig(V, T, W)
    o = np.argsort(-W, 1); W = W.copy(); np.put_along_axis(W, o[:, 4:], 0, 1); W[W < .02] = 0
    return W / W.sum(1, keepdims=True)


def detail_map(lo, d, res):
    me = lo.data; uv = np.empty(len(me.loops) * 2, F); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2) * res; i = d > 0
    return face.raster(uv[i], np.repeat(d[i], 3).reshape(-1, 3, 1), (res, res))[0][..., 0]


STRIP = 1 / 16


def distant(LO, V, T, W, shell, imgs, res):
    """Malha de longe: uma casca fechada em volta de tudo, com UV próprio na faixa do atlas e cor assada da versão de perto."""
    tris, chart = shell; vox = .010; o = Occ(V, T, vox); import openvdb as vdb
    g = vdb.FloatGrid(1.); g.copyFromArray(np.abs(Occ.raw(V, T, vox)).astype(F)); P, Q = g.convertToQuads(isovalue=.011); P = (np.asarray(P, F) * vox + o.lo); Q = np.asarray(Q)
    lab = np.arange(len(P))
    while True:
        m = lab.copy(); np.minimum.at(m, Q.ravel(), np.repeat(lab[Q].min(1), 4)); m = m[m]
        if (m == lab).all(): break
        lab = m
    k, n = np.unique(lab[Q[:, 0]], return_counts=True); big = [i for i in k[np.argsort(-n)][:6]]; best = max(big, key=lambda i: np.ptp(P[lab == i], 0).sum()); Q = Q[lab[Q[:, 0]] == best]; ix, inv = np.unique(Q, return_inverse=True); P, Tq = P[ix], tri(inv.reshape(-1, 4))
    if np.einsum('ij,ij->i', P[Tq[:, 0]], np.cross(P[Tq[:, 1]], P[Tq[:, 2]])).sum() < 0: Tq = Tq[:, ::-1]
    e = np.concatenate([Tq[:, [0, 1]], Tq[:, [1, 2]], Tq[:, [2, 0]]])
    P = P - vnormals(P, Tq) * .0095; cnt = np.bincount(e[:, 0], minlength=len(P))[:, None] + 1e-6
    for _ in range(2): P = .5 * P + .5 * np.stack([np.bincount(e[:, 0], P[e[:, 1], c], len(P)) for c in range(3)], 1) / cnt
    src = new_mesh('casca', P.astype(F), Tq); s = decimate(src, 'far', tris); bpy.data.objects.remove(src); s.data.polygons.foreach_set('use_smooth', np.ones(len(s.data.polygons), bool)); unwrap(s, Part('far', chart=chart), 1.); pack([s]); uv = np.empty(len(s.data.loops) * 2, F); l = s.data.uv_layers[0].data; l.foreach_get('uv', uv); uv = uv.reshape(-1, 2); uv = np.stack([1 - STRIP * (.98 - .96 * uv[:, 0]), .002 + uv[:, 1] * STRIP * 4], 1); l.foreach_set('uv', uv.astype(F).ravel())
    Vs, _ = arrays(s); Ws = Near(V, W)(Vs, 10)
    # assa da versão de perto, já texturizada, e copia só a faixa
    m = bpy.data.materials.new('perto'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); ou, em, df, nm, t = (N.new('ShaderNode' + k) for k in ('OutputMaterial', 'Emission', 'BsdfDiffuse', 'NormalMap', 'TexImage')); L.new(t.outputs[0], em.inputs[0]); L.new(nm.outputs[0], df.inputs['Normal']); L.new(t.outputs[0], nm.inputs['Color'])
    old = LO.data.materials[0]; LO.data.materials.clear(); LO.data.materials.append(m); tm = bpy.data.materials.new('longe'); tm.use_nodes = True; nd = tm.node_tree.nodes.new('ShaderNodeTexImage'); tm.node_tree.nodes.active = nd; s.data.materials.append(tm)
    for k in ('color', 'orm', 'normal', 'base', 'rest'):
        t.image = imgs[k]; L.new((df if k == 'normal' else em).outputs[0], ou.inputs[0]); im = bpy.data.images.new('far_' + k, res, res, alpha=False, float_buffer=k in ('base', 'rest')); im.colorspace_settings.name = imgs[k].colorspace_settings.name; nd.image = im; select([LO, s], s)
        bpy.ops.object.bake(type='NORMAL' if k == 'normal' else 'EMIT', use_selected_to_active=True, cage_extrusion=.03, max_ray_distance=.08, margin=4, margin_type='EXTEND', use_clear=True, target='IMAGE_TEXTURES'); a, b = pixels(imgs[k]), pixels(im); c = int(res * (1 - STRIP)) + 1; h = int(res * STRIP * 4) + 8; a[:h, c:] = b[:h, c:]; imgs[k].pixels.foreach_set(a.ravel()); imgs[k].update()
    LO.data.materials.clear(); LO.data.materials.append(old); s.data.materials.clear(); s.data.materials.append(old); log('casca', len(s.data.polygons)); return s, Ws


def split_decimate(L0, name, target, info):
    """Reduz peça por peça: letras e rosto guardam mais, miudezas somem."""
    TL, names, far = info; n = np.array([len(t) for t in TL], float); w = np.array([far.get(x, 1.) for x in names]); lim = n * np.minimum(1, w); q = n * w; f = target / q.sum()
    for _ in range(6): q2 = np.minimum(q * f, n); f *= target / q2.sum()
    obs, s0 = [], 0
    for t, k in zip(TL, np.minimum(q * f, n)):
        a, s0 = s0, s0 + len(t)
        if k < 6: continue
        ob = L0.copy(); ob.data = L0.data.copy(); bpy.context.scene.collection.objects.link(ob); bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[p for p in bm.faces if not a <= p.index < s0], context='FACES'); bm.to_mesh(ob.data); bm.free(); obs.append(decimate(ob, 'p', int(k))); bpy.data.objects.remove(ob)
    select(obs); bpy.ops.object.join(); ob = obs[0]; ob.name = ob.data.name = name; return ob


def gpu():
    p = bpy.context.preferences.addons['cycles'].preferences
    for k in ('OPTIX', 'CUDA'):
        try:
            p.compute_device_type = k; p.get_devices(); on = False
            for d in p.devices: d.use = d.type == k; on |= d.use
            if on: return True
        except Exception: pass
    return False


def bake(H, L, off, mode, res):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU' if gpu() else 'CPU'; sc.cycles.samples = 5; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
    tm = bpy.data.materials.new('soldier'); tm.use_nodes = True; nd = tm.node_tree.nodes.new('ShaderNodeTexImage'); tm.node_tree.nodes.active = nd; L.data.materials.clear(); L.data.materials.append(tm)
    cg = L.copy(); cg.data = L.data.copy(); cg.name = 'cage'; sc.collection.objects.link(cg); V, T = arrays(cg); V += vnormals(V, T) * off[:, None]; cg.data.vertices.foreach_set('co', V.ravel()); cg.data.update(); cg.hide_render = True
    r = {}
    for k in ('color', 'orm', 'normal', 'base', 'rest'):
        im = bpy.data.images.new(k, res, res, alpha=False, float_buffer=k in ('base', 'rest')); im.colorspace_settings.name = 'sRGB' if k == 'color' else 'Non-Color'
        im.generated_color = dict(normal=(.5, .5, 1, 1), color=(.3, .3, .3, 1), orm=(.8, .8, 0, 1), base=(0, 0, 0, 1), rest=(0, 0, 0, 1))[k]; nd.image = im; mode(k); select([H, L], L)
        bpy.ops.object.bake(type='NORMAL' if k == 'normal' else 'EMIT', use_selected_to_active=True, use_cage=True, cage_object='cage', max_ray_distance=.07, margin=8, margin_type='EXTEND', use_clear=False, target='IMAGE_TEXTURES')
        r[k] = im; log('bake', k)
    bpy.data.objects.remove(cg); return r


def pixels(im):
    a = np.empty(im.size[0] * im.size[1] * 4, F); im.pixels.foreach_get(a); return a.reshape(im.size[1], im.size[0], 4)


def save(name, a, path, srgb):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True); im.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(a.astype(F).ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); return im


def armature(H, name='rig'):
    ad = bpy.data.armatures.new(name); arm = bpy.data.objects.new(name, ad); bpy.context.scene.collection.objects.link(arm); select([arm]); bpy.ops.object.mode_set(mode='EDIT'); eb = {}
    r = ad.edit_bones.new('root'); r.head = (0, 0, 0); r.tail = (0, .1, 0)
    for b in H.bones:
        e = ad.edit_bones.new(b); e.head, e.tail = H.head[b], H.tail[b]
        if (e.tail - e.head).length < .01: e.tail = e.head + (e.tail - e.head).normalized() * .02
        e.roll = 0; e.parent = eb.get(H.parent[b], r); eb[b] = e
    bpy.ops.object.mode_set(mode='OBJECT'); return arm


def skin_groups(ob, H, W):
    for i, bn in enumerate(H.bones):
        g = ob.vertex_groups.new(name=bn); idx = np.nonzero(W[:, i] > 0)[0]; q = np.round(W[idx, i], 3)
        for v in np.unique(q): g.add(idx[q == v].tolist(), float(v), 'REPLACE')


def outward(n):
    """No fundo de uma prega o raio do bake pega o pano do lado e o relevo aponta para dentro, o que na luz vira mancha preta: limita a inclinação."""
    v = n[..., :3] * 2 - 1; v[..., 2] = np.maximum(v[..., 2], .35); v /= np.linalg.norm(v, axis=-1, keepdims=True); n[..., :3] = v * .5 + .5; return n


def finish(cid, H, L0, W, imgs, out, lods, shell=None, info=None):
    os.makedirs(out, exist_ok=True)
    c, o, n = pixels(imgs['color']), pixels(imgs['orm']), pixels(imgs['normal'])
    mask = np.stack([o[..., 2], o[..., 0], np.zeros_like(o[..., 0]), 1 - o[..., 1]], -1)
    c[..., 3] = imgs['detail']; n = outward(n)
    # para as fardas: cor lisa do material (pele em magenta) e posição no corpo (+2 m)
    np.savez_compressed(f'{out}/{cid}_skin.npz', base=pixels(imgs['base'])[..., :3].astype(np.float16), rest=pixels(imgs['rest'])[..., :3].astype(np.float16))
    ims = dict(color=save('c', c, f'{out}/{cid}_color.png', True), mask=save('m', mask, f'{out}/{cid}_mask.png', False), normal=save('n', n, f'{out}/{cid}_normal.png', False))
    m = L0.data.materials[0]; m.name = cid; nt = m.node_tree; nt.nodes.clear(); N, L = nt.nodes, nt.links; ou = N.new('ShaderNodeOutputMaterial'); b = N.new('ShaderNodeBsdfPrincipled'); L.new(b.outputs[0], ou.inputs[0])
    def tex(k): t = N.new('ShaderNodeTexImage'); t.image = ims[k]; return t
    L.new(tex('color').outputs[0], b.inputs['Base Color']); t = tex('mask'); s = N.new('ShaderNodeSeparateColor'); L.new(t.outputs[0], s.inputs[0]); L.new(s.outputs[0], b.inputs['Metallic'])
    iv = N.new('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1; L.new(t.outputs[1], iv.inputs[1]); L.new(iv.outputs[0], b.inputs['Roughness'])
    nm = N.new('ShaderNodeNormalMap'); L.new(tex('normal').outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal'])
    skin_groups(L0, H, W)
    L0.name = L0.data.name = cid + '_LOD0'; base = len(L0.data.polygons); obs = [L0]
    for i, r in enumerate(lods[1:], 1):
        if i == len(lods) - 1 and shell:
            s, Ws = shell; o_ = np.argsort(-Ws, 1); np.put_along_axis(Ws, o_[:, 4:], 0, 1); Ws[Ws < .02] = 0; Ws /= Ws.sum(1, keepdims=True); skin_groups(s, H, Ws); s.name = s.data.name = f'{cid}_LOD{i}'; obs.append(s)
        else: obs.append(split_decimate(L0, f'{cid}_LOD{i}', int(base * r), info if i > 1 else (info[0], info[1], {a: b for a, b in info[2].items() if b > 1})) if info else decimate(L0, f'{cid}_LOD{i}', int(base * r)))
    arm = armature(H, cid)
    for ob in obs: ob.parent = arm; ob.modifiers.new('arm', 'ARMATURE').object = arm; log(ob.name, len(ob.data.polygons))
    bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{cid}.blend', compress=True)
